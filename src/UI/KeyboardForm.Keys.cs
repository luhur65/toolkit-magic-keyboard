using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using KeyboardMelayang.Input;
using KeyboardMelayang.Interop;
using Timer = System.Windows.Forms.Timer;

namespace KeyboardMelayang.UI
{
    // Penangkap tombol, tombol pengganti, dan pengiriman ketikan.
    partial class KeyboardForm
    {
        enum StickyState { Off, Once, Locked }                  // Shift/Ctrl/Alt/Win yang diklik di kotak

        const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        const uint InjectedFlag = 0x10;
        const int CapsTapMilliseconds = 400;

        readonly LowLevelHook keyHook;
        readonly Dictionary<int, StickyState> sticky = new Dictionary<int, StickyState>();
        readonly HashSet<int> swallowed = new HashSet<int>();                   // tombol yang ditelan sampai dilepas
        readonly Dictionary<int, int> heldModifiers = new Dictionary<int, int>(); // tombol fisik -> Shift/Ctrl/Alt yang sedang ditahankan
        readonly Timer repeatTimer = new Timer();
        int lastKeyDown;                                        // untuk mengenali pengulangan otomatis
        bool capsOn;
        Key pressed, flashing; DateTime flashUntil = DateTime.MinValue;

        void RefreshKeyHook()
        {
            bool reading = settings.Suggest && (settings.Correct || BrokenLetters() != "");
            bool needed = setup || marks.Count > 0 || reading;  // tombol pengganti juga lewat sini, jadi tetap aktif walau Saran mati
            if (reading) { suggester.Load(); PrepareCorrectionInBackground(); }
            if (needed && !keyHook.Install()) Say("Penangkap tombol tidak bisa aktif di Windows ini.");
            ReleaseHeldModifiers(); swallowed.Clear();
            if (!needed) keyHook.Remove();
            ForgetText();
        }

        // true = tombol ditelan (tidak diteruskan ke aplikasi)
        bool OnKeyHook(int message, IntPtr data)
        {
            try
            {
                Native.KBDLL k = (Native.KBDLL)Marshal.PtrToStructure(data, typeof(Native.KBDLL));
                if (k.extra == Native.OWN) return false;
                if (hold.IsFakeCtrl((int)k.vk, k.scan) && !setup) return true;
                bool isDown = message == WM_KEYDOWN || message == WM_SYSKEYDOWN;
                return isDown ? OnKeyDownHook((int)k.vk, (k.flags & InjectedFlag) == 0) : OnKeyUpHook((int)k.vk);
            }
            catch (Exception) { typed.Clear(); return false; }  // kesalahan di sini tidak boleh membuat keyboard pengguna macet
        }

        // physical = ditekan di keyboard fisik, bukan kiriman program
        bool OnKeyDownHook(int vk, bool physical)
        {
            if (physical && check.Active && !VKey.IsWin(vk) && !VKey.IsAltSide(vk) && !KeyEvents.IsDown(VKey.Alt))
            {
                swallowed.Add(vk); check.Press(vk); Invalidate();
                return true;
            }
            if (physical && !setup && hold.Ready && HandleHoldLayer(vk)) return true;
            if (VKey.IsModifier(vk)) return false;              // tidak memutus kata
            if (physical && setup && selected != null && VKey.CanSubstitute(vk))
            {
                swallowed.Add(vk); Post(delegate { AssignSubstitute(vk); });
                return true;
            }
            if (physical && !setup && !KeyEvents.IsDown(VKey.Alt) && !KeyEvents.IsWinDown && HandleSubstitute(vk)) return true;
            if (hotKeys.IsRegistered(vk)) return false;
            LogUnusualKey(vk, physical);
            lastKeyDown = vk;
            return Guessing && TrackTyping(vk);
        }

        bool HandleHoldLayer(int vk)
        {
            if (vk == hold.Vk)
            {
                if (!hold.Down) { hold.Down = true; hold.Used = false; hold.PressedAt = DateTime.Now; }
                swallowed.Add(vk);
                return true;
            }
            if (!hold.Down) return false;
            hold.Used = true;
            Key broken;
            if (!hold.TryGetTarget(vk, out broken)) return false;
            Substitute(vk, broken);
            return true;
        }

        bool HandleSubstitute(int vk)
        {
            foreach (KeyValuePair<string, int> m in marks)
            {
                if (m.Value != vk) continue;
                if (vk != lastKeyDown) probe.Write(VKey.NameOf(vk) + " ditekan");
                lastKeyDown = vk;
                Substitute(vk, FindKey(m.Key));
                return true;
            }
            return false;
        }

        // Shift/Ctrl/Alt ditahan selama penggantinya ditahan; tombol lain langsung diketik.
        void Substitute(int vk, Key target)
        {
            swallowed.Add(vk);
            if (!target.Modifier) { Post(delegate { TypeSubstitute(target); }); return; }
            if (heldModifiers.ContainsKey(vk)) return;          // pengulangan otomatis
            heldModifiers[vk] = target.Vk;
            Post(delegate { KeyEvents.Modifier(target.Vk, false); Flash(target); Invalidate(); });
        }

        void TypeSubstitute(Key k) { Flash(k); Send(k); }

        // Tombolnya menyala sebentar di kotak, tanda bahwa penggantinya diterima.
        void Flash(Key k) { flashing = k; flashUntil = DateTime.Now.AddMilliseconds(250); }

        bool OnKeyUpHook(int vk)
        {
            if (vk == lastKeyDown) lastKeyDown = 0;
            check.Release(vk);
            if (!swallowed.Remove(vk)) return false;
            int modifier;
            if (heldModifiers.TryGetValue(vk, out modifier)) { heldModifiers.Remove(vk); Post(delegate { KeyEvents.Modifier(modifier, true); }); }
            if (hold.Down && vk == hold.Vk)
            {
                hold.Down = false;
                bool tapped = !hold.Used && (DateTime.Now - hold.PressedAt).TotalMilliseconds < CapsTapMilliseconds;
                if (tapped && vk == VKey.Caps) Post(TapCaps);   // ditekan sebentar saja = CapsLock biasa
            }
            return true;
        }

        static void TapCaps()
        {
            List<Native.INPUT> l = new List<Native.INPUT>();
            KeyEvents.AddTap(l, VKey.Caps, 0x3A, false);
            KeyEvents.Send(l);
        }

        void ReleaseHeldModifiers()
        {
            foreach (int m in heldModifiers.Values) KeyEvents.Modifier(m, true);
            heldModifiers.Clear(); hold.Down = false;
        }

        // Petunjuk untuk mencari masalah. Tidak pernah mencatat isi ketikan.
        void LogUnusualKey(int vk, bool physical)
        {
            if (vk == lastKeyDown) return;
            if (VKey.IsMedia(vk)) probe.Write("tombol media/khusus ditekan, kode=" + vk.ToString("X2"));
            if (physical && VKey.IsLetter(vk) && marks.ContainsKey(((char)(vk + 32)).ToString())) probe.Write("tombol fisik yang ditandai: sinyalnya masuk ke Windows");
        }

        void OnHotKey(int id)
        {
            if (id == HotKeys.ToggleId) { ToggleByHand(); return; }
            foreach (KeyValuePair<string, int> m in marks) if (m.Value == HotKeys.VkOf(id)) { TypeSubstitute(FindKey(m.Key)); return; }
        }

        // ---------- kirim ketikan ----------
        bool IsSticky(int modifier) { return sticky[modifier] != StickyState.Off; }

        void Send(Key k)
        {
            GiveBackFocus(true);
            if ((DateTime.Now - focusReturnedAt).TotalMilliseconds < 200) Thread.Sleep(80);     // beri waktu aplikasi menerima fokusnya kembali
            bool combination = IsSticky(VKey.Ctrl) || IsSticky(VKey.Alt) || IsSticky(VKey.Win)
                || KeyEvents.IsDown(VKey.Ctrl) || KeyEvents.IsDown(VKey.Alt) || KeyEvents.IsWinDown;
            char c = combination ? '\0' : k.CharacterFor(IsSticky(VKey.Shift) || KeyEvents.IsDown(VKey.Shift), KeyEvents.IsCapsOn);

            List<Native.INPUT> l = new List<Native.INPUT>();
            // Kirim karakternya langsung, bukan tombolnya, jadi tidak ikut terblokir kalau ada program yang menahan tombol itu.
            if (c != '\0') KeyEvents.AddCharacter(l, c); else AddCombination(l, k);
            uint sent = KeyEvents.Send(l);
            int error = sent == 0 ? Marshal.GetLastWin32Error() : 0;
            if (marks.ContainsKey(k.Id))
                probe.Write("kirim: " + (k == flashing ? "lewat pengganti" : "lewat klik") + " cara=" + (c != '\0' ? "karakter" : "tombol") + " terkirim=" + sent + "/" + l.Count + " kode=" + error);
            if (sent == 0) Say("Diblokir Windows (aplikasi itu berjalan sebagai Administrator?)");
            else if (c != '\0' && Guessing) TrackCharacter(c);
            ReleaseSticky(c != '\0');
            Invalidate();
        }

        static readonly int[] StickyOrder = { VKey.Win, VKey.Ctrl, VKey.Alt, VKey.Shift };

        void AddCombination(List<Native.INPUT> l, Key k)
        {
            foreach (int m in StickyOrder) if (IsSticky(m)) l.Add(KeyEvents.Plain(m, m == VKey.Win, false));
            l.Add(KeyEvents.Plain(k.Vk, k.Extended, false));
            l.Add(KeyEvents.Plain(k.Vk, k.Extended, true));
            for (int i = StickyOrder.Length - 1; i >= 0; i--) if (IsSticky(StickyOrder[i])) l.Add(KeyEvents.Plain(StickyOrder[i], StickyOrder[i] == VKey.Win, true));
        }

        void ReleaseSticky(bool shiftOnly)
        {
            foreach (int m in StickyOrder) if (sticky[m] == StickyState.Once && (!shiftOnly || m == VKey.Shift)) sticky[m] = StickyState.Off;
        }
    }
}
