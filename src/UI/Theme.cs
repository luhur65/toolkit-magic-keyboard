using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace KeyboardMelayang.UI
{
    /// <summary>Warna dan alat gambar yang dipakai bersama.</summary>
    static class Theme
    {
        public const string FontName = "Segoe UI";
        public static readonly Color Background = Color.FromArgb(28, 30, 36), KeyFill = Color.FromArgb(52, 56, 66), WideKeyFill = Color.FromArgb(41, 44, 53),
            Hover = Color.FromArgb(70, 76, 90), Pressed = Color.FromArgb(94, 160, 255), Sticky = Color.FromArgb(62, 100, 156),
            Text = Color.FromArgb(240, 242, 246), Muted = Color.FromArgb(160, 166, 180), Accent = Color.FromArgb(255, 190, 70),
            CheckPassed = Color.FromArgb(46, 125, 80), CheckPartial = Color.FromArgb(150, 110, 30);

        public static RectangleF Inset(RectangleF r, float d) { r.Inflate(-d, -d); return r; }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath(); float d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRounded(Graphics g, RectangleF r, float radius, Color fill)
        {
            using (GraphicsPath p = Rounded(r, radius)) using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
        }

        public static void DrawText(Graphics g, string text, float size, Color color, RectangleF r, StringAlignment horizontal, StringAlignment vertical)
        {
            using (Font f = new Font(FontName, Math.Max(8f, size), GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(color))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = horizontal; sf.LineAlignment = vertical; sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(text, f, b, r, sf);
            }
        }

        public static void DrawCentered(Graphics g, string text, float size, Color color, RectangleF r)
        {
            DrawText(g, text, size, color, r, StringAlignment.Center, StringAlignment.Center);
        }

        public static float MeasureWidth(Graphics g, string text, float size)
        {
            using (Font f = new Font(FontName, size, GraphicsUnit.Pixel)) return g.MeasureString(text, f).Width;
        }

        public static Icon TrayIcon()
        {
            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    FillRounded(g, new RectangleF(1, 6, 30, 20), 4, Pressed);
                    using (SolidBrush s = new SolidBrush(Background))
                    {
                        for (int row = 0; row < 2; row++) for (int c = 0; c < 5; c++) g.FillRectangle(s, 5 + c * 5, 10 + row * 5, 3, 3);
                        g.FillRectangle(s, 9, 20, 14, 3);
                    }
                }
                return Icon.FromHandle(b.GetHicon());
            }
        }
    }
}
