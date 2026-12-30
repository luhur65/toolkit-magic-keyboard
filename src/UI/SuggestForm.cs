using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace KeyboardMelayang.UI
{
    /// <summary>Jendela kecil berisi saran kata.</summary>
    class SuggestForm : OverlayForm
    {
        public const int More = -1;                             // yang dipilih adalah "lainnya"
        public Action<int> Picked;
        readonly float fontSize;
        string[] items = new string[0];
        RectangleF[] cells = new RectangleF[0];
        bool weak, more;                                        // more: item terakhir adalah "lainnya"

        public SuggestForm(float fontSize) : base("Saran") { this.fontSize = fontSize; }

        string ShortcutOf(int i) { return more && i == items.Length - 1 ? "Ctrl+0" : i == 0 ? (weak ? "Ctrl+1" : "Tab") : (weak ? "" : "Ctrl+") + (i + 1); }

        /// <summary>Ganti isinya. Mengembalikan ukuran yang dibutuhkan.</summary>
        /// <param name="vertical">disusun ke bawah, supaya muat di samping panel pencarian Windows</param>
        public Size SetItems(List<string> words, bool isWeak, bool hasMore, bool vertical)
        {
            List<string> list = new List<string>(words);
            if (hasMore) list.Add("\u2026");
            items = list.ToArray(); weak = isWeak; more = hasMore; cells = new RectangleF[items.Length];
            float x = 4, y = 4, widest = 0, height = fontSize * 1.9f;
            using (Bitmap b = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(b))
                for (int i = 0; i < items.Length; i++)
                {
                    float w = Theme.MeasureWidth(g, items[i], fontSize) + Theme.MeasureWidth(g, ShortcutOf(i), fontSize * 0.7f) + fontSize * 1.1f;
                    cells[i] = new RectangleF(x, y, w, height);
                    if (vertical) { y += height + 4; widest = Math.Max(widest, w); } else x += w + 4;
                }
            if (vertical) for (int i = 0; i < cells.Length; i++) cells[i].Width = widest;
            Invalidate();
            return vertical ? new Size((int)Math.Ceiling(widest + 8), (int)Math.Ceiling(y)) : new Size((int)Math.Ceiling(x), (int)Math.Ceiling(height + 8));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(BackColor);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (Font word = new Font(Theme.FontName, fontSize, GraphicsUnit.Pixel)) using (Font shortcut = new Font(Theme.FontName, fontSize * 0.7f, GraphicsUnit.Pixel))
            using (StringFormat left = new StringFormat(StringFormatFlags.NoWrap)) using (StringFormat right = new StringFormat(StringFormatFlags.NoWrap))
            {
                left.LineAlignment = right.LineAlignment = StringAlignment.Center; right.Alignment = StringAlignment.Far;
                for (int i = 0; i < items.Length; i++)
                {
                    bool main = i == 0 && !weak;
                    RectangleF text = cells[i], key = cells[i];
                    text.X += fontSize * 0.4f; key.Width -= fontSize * 0.4f;
                    using (SolidBrush fill = new SolidBrush(main ? Theme.Accent : Theme.KeyFill)) g.FillRectangle(fill, cells[i]);
                    using (SolidBrush b = new SolidBrush(main ? Theme.Background : Theme.Text)) g.DrawString(items[i], word, b, text, left);
                    using (SolidBrush b = new SolidBrush(main ? Theme.Background : Theme.Muted)) g.DrawString(ShortcutOf(i), shortcut, b, key, right);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e) { ClickAt(e.Location); }

        public void ClickAt(Point p)
        {
            for (int i = 0; i < cells.Length; i++) if (cells[i].Contains(p) && Picked != null) { Picked(more && i == items.Length - 1 ? More : i); return; }
        }
    }
}
