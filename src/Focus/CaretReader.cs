using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Focus
{
    // Mencari posisi kursor teks (dan kata di sekitarnya) di thread terpisah.
    class CaretReader
    {
        readonly AutoResetEvent go = new AutoResetEvent(false);
        readonly Action<int, bool, CaretInfo> done;
        readonly Action<string> log;
        volatile int seq; volatile bool wantText;
        IUIAutomation uia;

        public CaretReader(Action<int, bool, CaretInfo> d, Action<string> l)
        {
            done = d; log = l;
            Thread t = new Thread(Loop); t.IsBackground = true; t.Start();
        }
        public int Request(bool text) { wantText = text; int n = ++seq; go.Set(); return n; }

        void Loop()
        {
            try { uia = (IUIAutomation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))); }
            catch (Exception) { }
            string last = "";
            while (true)
            {
                go.WaitOne();
                int me = seq; bool text = wantText;
                CaretInfo c = null;
                foreach (int wait in text ? new int[] { 120, 200, 350 } : new int[] { 25, 60 }) // beri waktu aplikasi memproses ketikan
                {
                    Thread.Sleep(wait);
                    if (me != seq) break;
                    c = Read(text);
                    if (text ? c.Before != null : !c.Caret.IsEmpty) break;
                }
                if (me != seq || c == null) continue;
                string note = "posisi: " + c.How + (text ? ", baca kata: " + (c.Before != null ? "bisa" : "tidak bisa") : "");
                if (note != last) { log(note); last = note; }
                done(me, text, c);
            }
        }

        static Rectangle Box(double x, double y, double w, double h) { return new Rectangle((int)x, (int)y, Math.Max(1, (int)w), (int)h); }

        IntPtr awake = IntPtr.Zero;

        static bool CaretFrom(IntPtr h, CaretInfo r)
        {
            try
            {
                Guid iid = new Guid("618736e0-3c3d-11cf-810c-00aa00389b71"); object o;
                if (Native.AccessibleObjectFromWindow(h, 0xFFFFFFF8, ref iid, out o) != 0) return false;
                Accessibility.IAccessible acc = o as Accessibility.IAccessible;
                if (acc == null) return false;
                int x, y, w, ht;
                acc.accLocation(out x, out y, out w, out ht, 0);
                if (ht < 6 || (x == 0 && y == 0)) return false;
                r.Caret = Box(x, y, w, ht); r.How = "MSAA";
                return true;
            }
            catch (Exception) { return false; }
        }

        // Terminal VS Code menaruh kolom ketiknya jauh di luar layar. Posisi seperti itu dibuang, supaya saran tidak ikut ke sana.
        CaretInfo Read(bool text)
        {
            CaretInfo r = new CaretInfo();
            Native.RECT w;
            if (Native.GetWindowRect(Native.GetForegroundWindow(), out w)) r.Window = Rectangle.FromLTRB(w.left, w.top, w.right, w.bottom);
            Fill(r, text);
            if (!r.Window.IsEmpty)
            {
                if (!r.Caret.IsEmpty && !r.Window.Contains(r.Caret.Location)) { r.Caret = Rectangle.Empty; r.How += " (di luar jendela)"; }
                if (!r.Field.IsEmpty && !r.Window.IntersectsWith(r.Field)) r.Field = Rectangle.Empty;
            }
            return r;
        }

        void Fill(CaretInfo r, bool text)
        {
            Native.GUITHREADINFO gi = new Native.GUITHREADINFO();
            gi.size = Marshal.SizeOf(typeof(Native.GUITHREADINFO));
            bool gui = Native.GetGUIThreadInfo(0, ref gi);
            // 1. kursor teks klasik (Explorer, Notepad lama, dll.)
            if (gui && gi.caret != IntPtr.Zero && gi.bottom - gi.top >= 6)
            {
                Native.POINT a = new Native.POINT(); a.x = gi.left; a.y = gi.top;
                if (Native.ClientToScreen(gi.caret, ref a)) { r.Caret = Box(a.x, a.y, gi.right - gi.left, gi.bottom - gi.top); r.How = "caret"; }
            }
            // 2. kursor lewat MSAA (Chrome, Edge, aplikasi Electron)
            if (r.Caret.IsEmpty && gui)
            {
                IntPtr h = gi.focus != IntPtr.Zero ? gi.focus : gi.active;
                IntPtr page = Native.FindWindowEx(h, IntPtr.Zero, "Chrome_RenderWidgetHostHWND", null);
                if (page != IntPtr.Zero && page != awake)
                {
                    // Aplikasi berbasis Chromium baru memberi posisi teks setelah diminta seperti ini (cara yang sama dipakai pembaca layar).
                    awake = page; IntPtr res;
                    Native.SendMessageTimeout(page, 0x3D, IntPtr.Zero, (IntPtr)1, 2, 200, out res);
                }
                if (!CaretFrom(h, r) && page != IntPtr.Zero) CaretFrom(page, r);
            }
            // 3. UI Automation
            if (uia == null || (!text && !r.Caret.IsEmpty)) return;
            try
            {
                IUIAutomationElement el = uia.GetFocusedElement();
                if (el == null) return;
                double[] f = el.GetCurrentPropertyValue(30001) as double[];
                if (f != null && f.Length == 4 && f[3] > 0) r.Field = Box(f[0], f[1], f[2], f[3]);
                object ro = el.GetCurrentPropertyValue(30046), pw = el.GetCurrentPropertyValue(30019);
                if ((pw is bool && (bool)pw) || (ro is bool && (bool)ro)) return;   // password atau halaman baca-saja
                IUIAutomationTextPattern tp = el.GetCurrentPattern(10014) as IUIAutomationTextPattern;
                if (tp == null) return;
                IUIAutomationTextRangeArray sel = tp.GetSelection();
                if (sel == null || sel.GetLength() < 1) return;
                IUIAutomationTextRange at = sel.GetElement(0);
                if (r.Caret.IsEmpty)
                {
                    double[] b = at.GetBoundingRectangles(); bool right = false;
                    if (b == null || b.Length < 4) { IUIAutomationTextRange q = at.Clone(); q.MoveEndpointByUnit(0, 0, -1); b = q.GetBoundingRectangles(); right = true; }
                    if (b != null && b.Length >= 4)
                    {
                        int i = b.Length / 4 * 4 - 4;
                        if (b[i + 3] >= 6) { r.Caret = Box(right ? b[i] + b[i + 2] : b[i], b[i + 1], 1, b[i + 3]); r.How = "UIA"; }
                    }
                }
                if (!text) return;
                string chosen = at.GetText(40); if (chosen == null) chosen = "";
                if (chosen.Length >= 40) return;                 // blok panjang: bukan satu kata
                IUIAutomationTextRange pre = at.Clone(); pre.MoveEndpointByUnit(0, 0, -40);
                string before = pre.GetText(200); if (before == null) before = "";
                string after = "";
                if (chosen == "")
                {
                    IUIAutomationTextRange post = at.Clone(); post.MoveEndpointByUnit(1, 0, 40);
                    after = post.GetText(200); if (after == null) after = "";
                }
                r.Selected = chosen != "";
                r.Before = before; r.After = after;
            }
            catch (Exception) { }
        }
    }
}
