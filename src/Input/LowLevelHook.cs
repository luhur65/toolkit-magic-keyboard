using System;
using System.Runtime.InteropServices;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Input
{
    /// <summary>Penangkap tombol atau mouse tingkat sistem. Handler mengembalikan true kalau kejadiannya ditelan.</summary>
    class LowLevelHook
    {
        public const int Keyboard = 13, Mouse = 14;
        const int StallMilliseconds = 500;

        readonly int kind;
        readonly Func<int, IntPtr, bool> handler;
        readonly Native.HookProc callback;                      // disimpan supaya tidak dihapus garbage collector
        IntPtr handle = IntPtr.Zero;
        static int lastEvent = Environment.TickCount;           // kejadian terakhir yang diterima penangkap mana pun

        public LowLevelHook(int kind, Func<int, IntPtr, bool> handler)
        {
            this.kind = kind; this.handler = handler;
            callback = OnEvent;
        }

        public bool Active { get { return handle != IntPtr.Zero; } }

        public bool Install()
        {
            if (!Active) handle = Native.SetWindowsHookEx(kind, callback, Native.GetModuleHandle(null), 0);
            return Active;
        }

        public void Remove()
        {
            if (!Active) return;
            Native.UnhookWindowsHookEx(handle); handle = IntPtr.Zero;
        }

        /// <summary>
        /// Windows melepas penangkap yang pernah terlambat menjawab, tanpa memberi tahu programnya.
        /// Tandanya: ada input baru di sistem, tetapi tidak satu pun penangkap menerimanya.
        /// </summary>
        public static bool IsStalled()
        {
            Native.LASTINPUTINFO info = new Native.LASTINPUTINFO();
            info.size = Marshal.SizeOf(typeof(Native.LASTINPUTINFO));
            return Native.GetLastInputInfo(ref info) && (int)info.time - lastEvent > StallMilliseconds;
        }

        public void Reinstall()
        {
            if (!Active) return;
            Remove(); Install();
            lastEvent = Environment.TickCount;
        }

        IntPtr OnEvent(int code, IntPtr message, IntPtr data)
        {
            lastEvent = Environment.TickCount;
            if (code == 0 && handler((int)message.ToInt64(), data)) return (IntPtr)1;
            return Native.CallNextHookEx(handle, code, message, data);
        }
    }
}
