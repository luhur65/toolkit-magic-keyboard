using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Focus
{
    // Pemeriksaan jalan di thread terpisah supaya aplikasi yang lambat tidak membuat keyboard macet.
    class FocusProbe
    {
        readonly AutoResetEvent go = new AutoResetEvent(false);
        readonly Action<int, FocusInfo> done;                      // nomor permintaan, hasil
        readonly string log;
        volatile int seq;
        IUIAutomation uia;
        string info = "";

        public FocusProbe(Action<int, FocusInfo> d, string logFile)
        {
            done = d; log = logFile;
            Thread t = new Thread(Loop); t.IsBackground = true; t.Start();
        }
        public int Request() { int n = ++seq; go.Set(); return n; }

        void Loop()
        {
            try { uia = (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))); }
            catch (Exception e) { Write("UI Automation tidak tersedia: " + e.GetType().Name); }
            while (true)
            {
                go.WaitOne();
                int me = seq; FocusInfo found = new FocusInfo();
                foreach (int wait in new int[] { 90, 160, 300 })   // sebagian kolom baru aktif sesaat setelah diklik
                {
                    Thread.Sleep(wait);
                    if (me != seq) break;
                    found = Check();
                    if (found.IsText) break;
                }
                if (me != seq) continue;
                Write((found.IsTerminal ? "TERMINAL " : found.IsText ? "TEKS   " : "bukan  ") + info);
                done(me, found);
            }
        }

        FocusInfo Check()
        {
            FocusInfo r = new FocusInfo();
            Native.GUITHREADINFO gi = new Native.GUITHREADINFO();
            gi.size = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
            bool caret = Native.GetGUIThreadInfo(0, ref gi) && gi.caret != IntPtr.Zero;
            StringBuilder window = new StringBuilder(80);
            Native.GetClassName(Native.GetForegroundWindow(), window, window.Capacity);
            r.IsTerminal = FocusInfo.IsTerminalClass(window.ToString());
            r.IsText = caret || r.IsTerminal;
            info = "caret=" + caret;
            if (uia == null) return r;
            try
            {
                IUIAutomationElement el = uia.GetFocusedElement();
                if (el == null) return r;
                int type = Convert.ToInt32(el.GetCurrentPropertyValue(30003));
                string cls = el.GetCurrentPropertyValue(30012) as string ?? "";
                r.IsPassword = True(el.GetCurrentPropertyValue(30019));
                bool hasValue = True(el.GetCurrentPropertyValue(30043));
                bool readOnly = hasValue && True(el.GetCurrentPropertyValue(30046));
                Marshal.ReleaseComObject(el);
                info += " jenis=" + type + " kelas=" + cls + " baca-saja=" + readOnly;
                r.IsTerminal |= FocusInfo.IsTerminalClass(cls);
                bool edit = type == 50004, document = type == 50030, comboBox = type == 50003 && hasValue;     // halaman web = document baca-saja
                r.IsText = caret || r.IsTerminal || ((edit || document || comboBox) && !readOnly);
            }
            catch (Exception e) { info += " gagal=" + e.GetType().Name; }
            return r;
        }
        static bool True(object o) { return o is bool && (bool)o; }

        // Hanya mencatat jenis kolom, tidak pernah mencatat isi ketikan.
        readonly object gate = new object();
        public void Write(string s)
        {
            lock (gate) try
            {
                if (File.Exists(log) && new FileInfo(log).Length > 60000) File.Delete(log);
                File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss") + " " + s + "\r\n");
            }
            catch (Exception) { }
        }
    }
}
