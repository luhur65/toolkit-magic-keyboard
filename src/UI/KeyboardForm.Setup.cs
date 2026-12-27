using System.Collections.Generic;
using KeyboardMelayang.Input;

namespace KeyboardMelayang.UI
{
    // Menu Atur: menandai tombol rusak, memilih penggantinya, dan cek tombol.
    partial class KeyboardForm
    {
        const int EasyToRemember = 4;                           // lebih dari ini, mode tahan+huruf menyala sendiri
        // F8, F9, F10, F7, F6, F4, F3, F2: dibagikan berurutan sebagai pengganti
        static readonly int[] FunctionKeys = { 0x77, 0x78, 0x79, 0x76, 0x75, 0x73, 0x72, 0x71 };

        bool setup, welcome;                                    // welcome: program baru pertama kali dibuka
        Key selected;                                           // tombol yang penggantinya sedang dipilih

        void LeaveSetup() { setup = false; check.Stop(); selected = null; }

        void SelectInSetup(Key k)
        {
            if (k.IsFunction && selected != null) { AssignSubstitute(k.Vk); return; }
            if (check.Active) return;
            if (k.IsFunction || k.Vk == VKey.Win) { Say("Tombol ini tidak bisa ditandai."); return; }
            welcome = false;
            if (!marks.ContainsKey(k.Id)) { Mark(k); selected = k; }
            else if (k != selected) selected = k;               // klik pertama memilih, klik kedua membatalkan tandanya
            else { hotKeys.Unregister(marks[k.Id]); marks.Remove(k.Id); selected = null; }
            message = "";
            MarksChanged();
        }

        void Mark(Key k)
        {
            int f = NextFreeFunctionKey();
            hotKeys.Register(f);
            marks[k.Id] = f;
        }

        int NextFreeFunctionKey()
        {
            foreach (int vk in FunctionKeys) if (!marks.ContainsValue(vk)) return vk;
            return 0;
        }

        // Huruf sudah dipilih, lalu tombol fisik apa pun ditekan: jadi penggantinya.
        void AssignSubstitute(int vk)
        {
            if (selected == null) return;
            foreach (KeyValuePair<string, int> m in marks)
                if (m.Value == vk && m.Key != selected.Id) { Say(VKey.NameOf(vk) + " sudah dipakai untuk " + FindKey(m.Key).DisplayName + "."); return; }
            if (marks[selected.Id] != vk) { hotKeys.Unregister(marks[selected.Id]); hotKeys.Register(vk); }
            marks[selected.Id] = vk;
            MarksChanged();
            Say(VKey.NameOf(vk) + " sekarang = " + selected.DisplayName);
        }

        void MarksChanged()
        {
            bool tooMany = marks.Count > EasyToRemember || marks.ContainsValue(0);
            if (tooMany && !hold.ChosenByUser && !hold.Enabled) hold.Mode = HoldKey.RightAlt;
            hold.Rebuild(keys); RefreshKeyHook(); SaveSettings(); Invalidate();
        }

        // "F8", "AltKa+W", atau null
        string SubstituteOf(Key k)
        {
            Key host = hold.Enabled ? hold.HostOf(k) : null;
            string f = marks[k.Id] != 0 ? VKey.NameOf(marks[k.Id]) : null, h = host != null ? hold.ShortName + "+" + host.DisplayName : null;
            return f != null && h != null ? f + " atau " + h : f ?? h;
        }

        // ---------- cek tombol ----------
        void StartCheck() { welcome = false; selected = null; message = ""; check.Start(); RefreshKeyHook(); }

        void FinishCheck()
        {
            List<Key> missing = check.Missing();
            if (check.NeedsConfirmation()) { Say(missing.Count + " tombol belum ditekan 2 kali. Lanjutkan, atau klik lagi kalau memang rusak semua."); return; }
            check.Stop();
            string names = "";
            foreach (Key k in missing) { names += " " + k.DisplayName; if (!marks.ContainsKey(k.Id)) Mark(k); }
            MarksChanged();
            Say(missing.Count == 0 ? "Semua tombol normal." : "Ditandai:" + names, 8);
        }
    }
}
