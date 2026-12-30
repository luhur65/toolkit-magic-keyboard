using System;
using System.Drawing;
using System.Text;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.Focus
{
    /// <summary>
    /// Pencarian Windows dan menu Start. Windows menaruh panel ini di lapisan ("band") di atas semua program biasa,
    /// termasuk yang selalu di atas. Jadi saran di area panel pasti tertutup, dan harus ditaruh di luarnya.
    /// </summary>
    static class ShellPanel
    {
        const int Gap = 6;
        const uint DesktopBand = 1;

        public static bool Is(IntPtr window)
        {
            if (window == IntPtr.Zero) return false;
            StringBuilder name = new StringBuilder(80);
            Native.GetClassName(window, name, name.Capacity);
            // Aplikasi Store biasa memakai ApplicationFrameWindow. CoreWindow di depan berarti milik Windows sendiri.
            if (name.ToString() == "Windows.UI.Core.CoreWindow") return true;
            uint band;
            try { return Native.GetWindowBand(window, out band) && band > DesktopBand; }
            catch (EntryPointNotFoundException) { return false; }           // fungsi ini tidak didokumentasikan Microsoft
        }

        /// <summary>Area panel yang sedang terbuka, atau kosong.</summary>
        public static Rectangle Current()
        {
            IntPtr window = Native.GetForegroundWindow(); Native.RECT r;
            return Is(window) && Native.GetWindowRect(window, out r) ? Rectangle.FromLTRB(r.left, r.top, r.right, r.bottom) : Rectangle.Empty;
        }

        /// <summary>Tempat di luar panel yang paling dekat dengan teks.</summary>
        /// <param name="size">ukuran jendela saran</param>
        /// <param name="line">kursor teks</param>
        /// <param name="area">layar tanpa taskbar</param>
        /// <param name="avoid">kotak keyboard, atau kosong</param>
        public static Point Beside(Size size, Rectangle line, Rectangle panel, Rectangle area, Rectangle avoid)
        {
            int x = Clamp(line.X, area.Left, area.Right - size.Width), y = Clamp(line.Y, area.Top, area.Bottom - size.Height);
            Point[] places = { new Point(panel.Right + Gap, y), new Point(panel.Left - Gap - size.Width, y), new Point(x, panel.Top - Gap - size.Height), new Point(x, panel.Bottom + Gap) };
            // Di samping, sejajar dengan teksnya, lebih mudah dilihat daripada di atas, jadi jaraknya dihitung separuh.
            int[] distances = { (panel.Right - line.X) / 2, (line.X - panel.Left) / 2, line.Y - panel.Top, panel.Bottom - line.Y };
            int best = -1;
            for (int i = 0; i < places.Length; i++)
                if (area.Contains(new Rectangle(places[i], size)) && (best < 0 || distances[i] < distances[best])) best = i;
            // Tidak ada yang muat: menempel di tepi layar yang ruangnya paling lebar, walau sebagian tertutup.
            Point p = best >= 0 ? places[best] : new Point(area.Right - panel.Right >= panel.Left - area.Left ? area.Right - size.Width : area.Left, y);
            if (!avoid.IsEmpty && avoid.IntersectsWith(new Rectangle(p, size)))
                p.Y = avoid.Top - Gap - size.Height >= area.Top ? avoid.Top - Gap - size.Height : Math.Min(avoid.Bottom + Gap, area.Bottom - size.Height);
            return p;
        }

        static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    }
}
