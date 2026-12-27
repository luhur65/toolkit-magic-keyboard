using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Focus
{
    // Pemeriksaan jalan di thread terpisah supaya aplikasi yang lambat tidak membuat keyboard macet.
    class FocusProbe
    {
        readonly AutoResetEvent go = new AutoResetEvent(false);
        readonly Action<int, bool, bool> done;                     // nomor, kolom teks?, password?
        readonly string log;
        volatile int seq;
        IUIAutomation uia;
        string info = "";

        public FocusProbe(Action<int, bool, bool> d, string logFile)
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
                int me = seq; bool text = false, pw = false;
                foreach (int wait in new int[] { 90, 160, 300 })   // sebagian kolom baru aktif sesaat setelah diklik
                {
                    Thread.Sleep(wait);
                    if (me != seq) break;
                    text = Check(out pw);
                    if (text) break;
                }
                if (me != seq) continue;
                Write((text ? "TEKS   " : "bukan  ") + info);
                done(me, text, pw);
            }
        }

        bool Check(out bool pw)
        {
            pw = false;
            Native.GUITHREADINFO gi = new Native.GUITHREADINFO();
            gi.size = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
            bool caret = Native.GetGUIThreadInfo(0, ref gi) && gi.caret != IntPtr.Zero;
            info = "caret=" + caret;
            if (uia == null) return caret;
            try
            {
                IUIAutomationElement el = uia.GetFocusedElement();
                if (el == null) return caret;
                int type = Convert.ToInt32(el.GetCurrentPropertyValue(30003));
                string cls = el.GetCurrentPropertyValue(30012) as string; if (cls == null) cls = "";
                pw = True(el.GetCurrentPropertyValue(30019));
                bool hasValue = True(el.GetCurrentPropertyValue(30043));
                bool readOnly = hasValue && True(el.GetCurrentPropertyValue(30046));
                Marshal.ReleaseComObject(el);
                info += " jenis=" + type + " kelas=" + cls + " baca-saja=" + readOnly;
                if (caret) return true;
                if (type == 50004) return !readOnly;                         // Edit
                if (type == 50030) return !readOnly;                         // Document: Notepad, Word (halaman web = baca-saja)
                if (type == 50003) return hasValue && !readOnly;             // ComboBox yang bisa diketik
                return cls.IndexOf("TermControl", StringComparison.Ordinal) >= 0 || cls == "ConsoleWindowClass";
            }
            catch (Exception e) { info += " gagal=" + e.GetType().Name; return caret; }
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
