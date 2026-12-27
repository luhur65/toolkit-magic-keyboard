using System;
using System.Collections.Generic;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Input
{
    /// <summary>
    /// Pendaftaran tombol ke Windows. Untuk F1-F11 ini hanya cadangan: tombol pengganti
    /// ditangkap langsung oleh LowLevelHook, jadi tetap jalan walau pendaftarannya gagal.
    /// </summary>
    class HotKeys
    {
        public const int ToggleId = 1;                          // Ctrl+Alt+K
        const int FirstId = 100;
        const uint AltCtrlNoRepeat = 1 | 2 | 0x4000;
        static readonly uint[] Combinations = { 0, 4, 2, 6 };   // polos, Shift, Ctrl, Ctrl+Shift

        readonly HashSet<int> registered = new HashSet<int>();
        IntPtr window;

        public void Attach(IntPtr handle) { window = handle; Native.RegisterHotKey(window, ToggleId, AltCtrlNoRepeat, 0x4B); }

        public bool IsRegistered(int vk) { return registered.Contains(vk); }

        public void Register(int vk)
        {
            if (vk < VKey.F1 || vk > VKey.F11) return;          // F12 dicadangkan Windows untuk debugger
            bool plain = false;
            for (int i = 0; i < Combinations.Length; i++)
                if (Native.RegisterHotKey(window, IdOf(vk) + i, Combinations[i], (uint)vk) && i == 0) plain = true;
            registered.Add(vk);
            if (!plain) Unregister(vk);
        }

        public void Unregister(int vk)
        {
            if (!registered.Remove(vk)) return;
            for (int i = 0; i < Combinations.Length; i++) Native.UnregisterHotKey(window, IdOf(vk) + i);
        }

        public void Detach()
        {
            foreach (int vk in new List<int>(registered)) Unregister(vk);
            Native.UnregisterHotKey(window, ToggleId);
        }

        static int IdOf(int vk) { return FirstId + (vk - VKey.F1) * Combinations.Length; }
        public static int VkOf(int id) { return VKey.F1 + (id - FirstId) / Combinations.Length; }
    }
}
