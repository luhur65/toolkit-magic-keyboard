using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using KeyboardMelayang.Focus;
using KeyboardMelayang.Input;
using KeyboardMelayang.Interop;
using KeyboardMelayang.Settings;
using KeyboardMelayang.Suggest;
using Timer = System.Windows.Forms.Timer;

namespace KeyboardMelayang.UI
{
    /// <summary>
    /// Kotak keyboard. File ini berisi keadaan dan siklus hidupnya; sisanya dibagi per tugas:
    ///   .Keys         penangkap tombol, tombol pengganti, pengiriman ketikan
    ///   .Suggestions  saran kata
    ///   .Mouse        klik dan geser
    ///   .Placement    tampil/sembunyi, posisi, fokus
    ///   .Setup        menu Atur dan cek tombol
    ///   .Buttons      tombol di bar atas
    ///   .Drawing      tata letak dan gambar
    /// </summary>
    partial class KeyboardForm : OverlayForm
    {
        readonly UserSettings settings = new UserSettings();
        readonly Dictionary<string, int> marks;                 // sama dengan settings.Marks
        readonly List<Key> keys = KeyLayout.Build();
        readonly HoldLayer hold;
        readonly KeyCheck check;
        readonly HotKeys hotKeys = new HotKeys();
        readonly PersonalDictionary personal = new PersonalDictionary(AppInfo.PersonalFile);
        readonly Suggester suggester;
        readonly FocusProbe probe;
        readonly CaretReader caretReader;
        readonly SuggestForm popup;
        readonly NotifyIcon tray = new NotifyIcon();
        readonly Timer housekeeping = new Timer(), mouseWatch = new Timer();

        string message = "";
        DateTime messageUntil = DateTime.MinValue, learningSavedAt = DateTime.Now, hooksCheckedAt = DateTime.MinValue;
        readonly bool ready;                                    // konstruktor selesai; sebelum itu pengaturan belum boleh ditulis

        public KeyboardForm() : base(AppInfo.Name)
        {
            marks = settings.Marks;
            hold = new HoldLayer(marks);
            check = new KeyCheck(keys);
            suggester = new Suggester(personal, AppInfo.LearningFile);
            foreach (int m in new int[] { VKey.Shift, VKey.Ctrl, VKey.Alt, VKey.Win }) sticky[m] = StickyState.Off;

            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            LoadSettings(area);

            probe = new FocusProbe(delegate(int n, FocusInfo info) { Post(delegate { OnFocusChecked(n, info); }); }, AppInfo.LogFile);
            caretReader = new CaretReader(delegate(int n, bool text, CaretInfo c) { Post(delegate { OnCaretRead(n, text, c); }); }, probe.Write);
            lastClick = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
            popup = new SuggestForm(Math.Max(15f, area.Height / 58f));
            popup.Picked = delegate(int i) { if (i == SuggestForm.More) ShowMore(); else Accept(i); };
            caretTimeout.Interval = 250;
            caretTimeout.Tick += delegate { PlacePopup(); };

            keyHook = new LowLevelHook(LowLevelHook.Keyboard, OnKeyHook);
            mouseHook = new LowLevelHook(LowLevelHook.Mouse, OnMouseHook);
            repeatTimer.Tick += delegate { repeatTimer.Interval = 35; if (pressed != null) Send(pressed); };
            housekeeping.Interval = 200; housekeeping.Tick += delegate { Housekeeping(); }; housekeeping.Start();
            mouseWatch.Interval = 25; mouseWatch.Tick += delegate { GiveBackFocus(false); WatchClick(); }; mouseWatch.Start();

            tray.Icon = Theme.TrayIcon();
            tray.Text = AppInfo.Name + " (Ctrl+Alt+K)";
            tray.MouseClick += delegate { ToggleByHand(); };
            tray.Visible = true;
            ready = true;
        }

        void Housekeeping()
        {
            bool caps = KeyEvents.IsCapsOn;
            if (caps != capsOn) { capsOn = caps; Invalidate(); }
            personal.Refresh();
            ReviveHooks();
            if (flashing != null && DateTime.Now > flashUntil) { flashing = null; Invalidate(); }
            if (check.IsIdle) { check.Stop(); Say("Cek tombol dihentikan karena tidak ada tombol yang ditekan."); }
            if ((DateTime.Now - learningSavedAt).TotalSeconds > 30) { learningSavedAt = DateTime.Now; suggester.Learning.Save(); }
            if (message != "" && DateTime.Now > messageUntil) { message = ""; Invalidate(); }
        }

        // Tanpa ini, saran kata bisa berhenti di tengah jalan, sedangkan F8/F9 tetap jalan lewat cadangan HotKeys.
        void ReviveHooks()
        {
            if ((DateTime.Now - hooksCheckedAt).TotalSeconds < 2 || !LowLevelHook.IsStalled()) return;
            hooksCheckedAt = DateTime.Now;
            ReleaseHeldModifiers(); swallowed.Clear();
            keyHook.Reinstall(); mouseHook.Reinstall();
            probe.Write("penangkap tombol dilepas Windows, dipasang ulang");
        }

        void Say(string text) { Say(text, 3); }
        void Say(string text, int seconds) { message = text; messageUntil = DateTime.Now.AddSeconds(seconds); Invalidate(); }

        /// <summary>Jalankan di thread jendela, setelah pekerjaan yang sekarang selesai.</summary>
        void Post(MethodInvoker action)
        {
            try { BeginInvoke(action); }
            catch (InvalidOperationException) { }               // jendelanya sudah ditutup
        }

        // ---------- pengaturan ----------
        void LoadSettings(Rectangle area)
        {
            int w = Math.Min(area.Width - 40, Math.Max(720, area.Width * 45 / 100));
            settings.FullSize = new Size(w, w * 40 / 100);
            settings.MiniSize = new Size(w * 45 / 100, w * 13 / 100);
            settings.Location = new Point(area.Left + (area.Width - w) / 2, area.Bottom - settings.FullSize.Height - 12);
            welcome = setup = !settings.Load(AppInfo.SettingsFile, delegate(string id) { return FindKey(id) != null; });
            hold.Mode = settings.Hold; hold.ChosenByUser = settings.HoldChosenByUser;
            suggester.Learning.Enabled = settings.Learning;
            Opacity = settings.OpacityPercent / 100.0;
            Location = settings.Location;
            Size = settings.Mini ? settings.MiniSize : settings.FullSize;
            DockToCorner(); KeepOnScreen();
        }

        void SaveSettings()
        {
            if (!ready) return;
            settings.Location = Location;
            settings.OpacityPercent = (int)Math.Round(Opacity * 100);
            settings.Hold = hold.Mode; settings.HoldChosenByUser = hold.ChosenByUser;
            settings.Learning = suggester.Learning.Enabled;
            settings.Save(AppInfo.SettingsFile);
        }

        // ---------- siklus hidup ----------
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            hotKeys.Attach(Handle);
            foreach (string id in new List<string>(marks.Keys))
            {
                if (marks[id] == 0) marks[id] = NextFreeFunctionKey();      // versi lama bisa menyimpan huruf tanpa tombol pengganti
                hotKeys.Register(marks[id]);
            }
            hold.Rebuild(keys);
            RefreshKeyHook();
            mouseHook.Install();
            LogStart();
            SaveSettings();
        }

        void LogStart()
        {
            string substitutes = "";
            foreach (KeyValuePair<string, int> m in marks) substitutes += " " + VKey.NameOf(m.Value) + "=" + m.Key + (hotKeys.IsRegistered(m.Value) ? "" : "(tanpa cadangan)");
            probe.Write("mulai versi " + AppInfo.Version + ", tombol ditandai=" + marks.Count + ", mode tahan=" + (hold.Enabled ? hold.Name : "mati")
                + ", belajar=" + suggester.Learning.Enabled + ", penangkap klik=" + mouseHook.Active + ", penangkap tombol=" + keyHook.Active + "," + substitutes);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SaveSettings(); suggester.Learning.Save(); ReleaseHeldModifiers();
            hotKeys.Detach(); mouseHook.Remove(); keyHook.Remove();
            tray.Visible = false; tray.Dispose();
            base.OnFormClosed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY) { OnHotKey(m.WParam.ToInt32()); return; }
            base.WndProc(ref m);
        }

        Key FindKey(string id) { foreach (Key k in keys) if (k.Id == id) return k; return null; }
    }
}
