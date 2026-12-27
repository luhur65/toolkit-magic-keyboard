using System.Collections.Generic;
using System.Runtime.InteropServices;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Input
{
    /// <summary>Menyusun dan mengirim ketikan ke aplikasi yang sedang fokus.</summary>
    static class KeyEvents
    {
        /// <summary>Tombol biasa. Terlihat oleh penangkap tombol kita seperti ketikan lain.</summary>
        public static Native.INPUT Plain(int vk, bool extended, bool up)
        {
            Native.INPUT i = new Native.INPUT();
            i.type = 1;
            i.u.ki.vk = (ushort)vk;
            i.u.ki.scan = (ushort)Native.MapVirtualKey((uint)vk, 0);
            i.u.ki.flags = (extended ? Native.EXTENDED : 0) | (up ? Native.KEYUP : 0);
            return i;
        }

        /// <summary>Ketikan bertanda "milik sendiri", sehingga diabaikan oleh penangkap tombol kita.</summary>
        public static Native.INPUT Own(int vk, int scan, uint flags)
        {
            Native.INPUT i = new Native.INPUT();
            i.type = 1; i.u.ki.vk = (ushort)vk; i.u.ki.scan = (ushort)scan; i.u.ki.flags = flags; i.u.ki.extra = Native.OWN;
            return i;
        }

        public static void AddTap(List<Native.INPUT> list, int vk, int scan, bool extended)
        {
            uint e = extended ? Native.EXTENDED : 0;
            list.Add(Own(vk, scan, e)); list.Add(Own(vk, scan, e | Native.KEYUP));
        }

        public static void AddCharacter(List<Native.INPUT> list, char c)
        {
            list.Add(Own(0, c, Native.UNICODE)); list.Add(Own(0, c, Native.UNICODE | Native.KEYUP));
        }

        /// <summary>Tahan atau lepas Shift/Ctrl/Alt.</summary>
        public static void Modifier(int modifier, bool up)
        {
            int vk = modifier == VKey.Shift ? VKey.LeftShift : modifier == VKey.Ctrl ? VKey.LeftCtrl : VKey.LeftAlt;
            int scan = modifier == VKey.Shift ? 0x2A : modifier == VKey.Ctrl ? 0x1D : 0x38;
            List<Native.INPUT> l = new List<Native.INPUT>();
            l.Add(Own(vk, scan, up ? Native.KEYUP : 0));
            Send(l);
        }

        /// <summary>Mengembalikan jumlah yang diterima Windows. 0 berarti diblokir.</summary>
        public static uint Send(List<Native.INPUT> list)
        {
            return Native.SendInput((uint)list.Count, list.ToArray(), Marshal.SizeOf(typeof(Native.INPUT)));
        }

        public static bool IsDown(int vk) { return (Native.GetAsyncKeyState(vk) & 0x8000) != 0; }
        public static bool IsCapsOn { get { return (Native.GetKeyState(VKey.Caps) & 1) != 0; } }
        public static bool IsWinDown { get { return IsDown(VKey.Win) || IsDown(VKey.RightWin); } }
    }
}
