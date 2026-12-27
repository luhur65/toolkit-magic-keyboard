using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using KeyboardMelayang.Focus;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.UI
{
    // Tampil dan sembunyi, posisi di layar, dan menjaga fokus tetap di aplikasi pengguna.
    partial class KeyboardForm
    {
        const int CornerMargin = 8, SnapDistance = 50;
        const double ShownByHandSeconds = 1.5;

        readonly uint ownProcess = (uint)Process.GetCurrentProcess().Id;
        readonly IntPtr textCursor = Native.LoadCursor(IntPtr.Zero, (IntPtr)Native.IDC_IBEAM);
        IntPtr lastApp = Native.GetForegroundWindow();          // diambil sebelum jendela kita dibuat
        DateTime focusReturnedAt = DateTime.MinValue, focusLoggedAt = DateTime.MinValue, shownByHandAt = DateTime.MinValue;
        bool mouseWasDown, clickedText, clickedOurs;
        Point lastClick;
        int clickRequest; bool clickPending;

        // ---------- tampil dan sembunyi ----------
        void ToggleVisible()
        {
            if (Visible)
            {
                repeatTimer.Stop(); pressed = null;
                LeaveSetup(); RefreshKeyHook();
                Hide(); probe.Write("kotak: sembunyi");
                return;
            }
            Show(); KeepOnScreen(); Native.KeepOnTop(Handle);
            probe.Write("kotak: tampil di " + Bounds + " layar " + Screen.FromRectangle(Bounds).WorkingArea + " auto=" + settings.Auto);
        }

        // Lewat ikon tray atau Ctrl+Alt+K
        void ToggleByHand() { shownByHandAt = DateTime.Now; ToggleVisible(); }

        // Mode Auto: klik di kolom teks = muncul, klik di tempat lain = sembunyi.
        void WatchClick()
        {
            short state = Native.GetAsyncKeyState(SystemInformation.MouseButtonsSwapped ? 2 : 1);
            bool down = (state & 0x8000) != 0, tapped = !down && !mouseWasDown && (state & 1) != 0;     // ketukan touchpad yang sangat singkat
            if (tapped) { OnOutsidePress(); OnOutsideRelease(); return; }
            if (down == mouseWasDown) return;
            mouseWasDown = down;
            if (down) OnOutsidePress(); else OnOutsideRelease();
        }

        void OnOutsidePress()
        {
            Point p = Cursor.Position;
            clickedOurs = IsOverOurWindows(p);
            if (clickedOurs) return;
            lastClick = p; caret = new CaretInfo(); ForgetText();
            Native.CURSORINFO c = new Native.CURSORINFO();
            c.size = Marshal.SizeOf(typeof(Native.CURSORINFO));
            clickedText = Native.GetCursorInfo(ref c) && c.cursor == textCursor;
        }

        void OnOutsideRelease()
        {
            if (clickedOurs) return;
            if (Guessing) ReadTextAgain();                      // klik kata yang terlewat = saran muncul lagi
            clickPending = true; clickRequest = probe.Request();                     // jawabannya datang di OnFocusChecked
            if (clickedText && settings.Auto && !setup) ShowDocked(lastClick);
        }

        void OnFocusChecked(int request, FocusInfo focus)
        {
            bool changed = inTerminal != focus.IsTerminal || inPassword != focus.IsPassword;
            inPassword = focus.IsPassword; inTerminal = focus.IsTerminal;
            if (request == clickRequest) clickPending = false;
            if (inPassword) HidePopup();
            else if (changed && typed.Content != "") QueueGuess();              // jenis kolomnya baru diketahui: tebak ulang
            if (request != clickRequest || !settings.Auto || setup) return;
            if (focus.IsText || clickedText) ShowDocked(lastClick);
            else if (Visible && (DateTime.Now - shownByHandAt).TotalSeconds > ShownByHandSeconds) ToggleVisible();     // klik ikon tray jangan langsung menyembunyikan lagi
        }

        // ---------- posisi ----------
        static Rectangle CornerBounds(int corner, Size s, Rectangle area)
        {
            bool right = corner == 0 || corner == 3, bottom = corner < 2;
            return new Rectangle(right ? area.Right - s.Width - CornerMargin : area.Left + CornerMargin, bottom ? area.Bottom - s.Height - CornerMargin : area.Top + CornerMargin, s.Width, s.Height);
        }

        void ShowDocked(Point click)
        {
            if (Visible) { Native.KeepOnTop(Handle); return; }
            if (settings.Corner >= 0)
            {
                Rectangle area = Screen.FromPoint(click).WorkingArea, target = CornerBounds(settings.Corner, Size, area), zone = target;
                zone.Inflate(20, 40);
                if (zone.Contains(click)) target = CornerBounds(settings.Corner ^ 1, Size, area);       // kolomnya ada di sudut itu: pakai sisi seberang
                Bounds = target;
            }
            ToggleVisible();
        }

        void DockToCorner() { if (settings.Corner >= 0) Bounds = CornerBounds(settings.Corner, Size, Screen.FromRectangle(Bounds).WorkingArea); }

        // Sesudah digeser: menempel ke sudut kalau dekat, kalau tidak tetap di tempat itu.
        void SnapToCorner()
        {
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            settings.Corner = -1;
            for (int c = 0; c < 4; c++)
            {
                Rectangle b = CornerBounds(c, Size, area);
                if (Math.Abs(b.X - Left) < SnapDistance && Math.Abs(b.Y - Top) < SnapDistance) { settings.Corner = c; Bounds = b; }
            }
        }

        void KeepOnScreen()
        {
            Rectangle area = Screen.FromRectangle(Bounds).WorkingArea;
            int w = Math.Min(Width, area.Width), h = Math.Min(Height, area.Height);
            Bounds = new Rectangle(Math.Max(area.Left, Math.Min(Left, area.Right - w)), Math.Max(area.Top, Math.Min(Top, area.Bottom - h)), w, h);
        }

        // ---------- fokus ----------
        // Jaring pengaman: kalau fokus ada di jendela kita (misalnya saat baru dibuka), kembalikan ke aplikasi terakhir.
        void GiveBackFocus(bool sending)
        {
            IntPtr window = Native.GetForegroundWindow(); uint process;
            if (window == IntPtr.Zero) return;
            Native.GetWindowThreadProcessId(window, out process);
            bool ours = process == ownProcess, taskbar = !ours && window != lastApp && IsTaskbar(window);
            if (taskbar && !sending) return;                    // habis klik ikon tray: tunggu sampai ada yang mau dikirim
            if (!ours && !taskbar) { lastApp = window; return; }
            if (lastApp == IntPtr.Zero) return;
            bool ok = Native.SetForegroundWindow(lastApp);
            focusReturnedAt = DateTime.Now;
            if ((DateTime.Now - focusLoggedAt).TotalSeconds < 5) return;
            focusLoggedAt = DateTime.Now;
            probe.Write("fokus: ada di " + (ours ? "keyboard" : "taskbar") + ", dikembalikan=" + ok);
        }

        static bool IsTaskbar(IntPtr window)
        {
            StringBuilder b = new StringBuilder(80);
            Native.GetClassName(window, b, b.Capacity);
            string name = b.ToString();
            return name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd" || name == "NotifyIconOverflowWindow" || name == "TopLevelWindowForOverflowXamlIsland";
        }
    }
}
