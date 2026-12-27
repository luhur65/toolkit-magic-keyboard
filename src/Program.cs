using System;
using System.Threading;
using System.Windows.Forms;
using KeyboardMelayang.Interop;
using KeyboardMelayang.UI;

namespace KeyboardMelayang
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (new Mutex(true, "KeyboardMelayang_SatuSaja", out first))
            {
                if (!first) return;                             // sudah berjalan
                Native.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new KeyboardForm());
            }
        }
    }
}
