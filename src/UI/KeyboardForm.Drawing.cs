using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using KeyboardMelayang.Input;

namespace KeyboardMelayang.UI
{
    // Tata letak dan gambar.
    partial class KeyboardForm
    {
        float unit;                                             // sisi satu tombol biasa, dalam piksel

        // ---------- tata letak ----------
        float BarHeight { get { return settings.Mini ? Math.Max(24f, Height * 0.30f) : Math.Max(26f, Height * 0.105f); } }

        List<Key> VisibleKeys()
        {
            if (!settings.Mini) return keys;
            List<Key> l = new List<Key>();
            foreach (Key k in keys) if (marks.ContainsKey(k.Id)) l.Add(k);
            if (!marks.ContainsKey("Shift")) l.Add(FindKey("Shift"));
            return l;
        }

        void LayOut()
        {
            float bar = BarHeight, pad = Math.Max(4f, bar * 0.18f), top = bar + (setup ? bar * 0.95f : 0);
            RectangleF area = new RectangleF(pad, top, ClientSize.Width - 2 * pad, ClientSize.Height - top - pad);
            foreach (Key k in keys) k.Bounds = RectangleF.Empty;
            if (settings.Mini) LayOutMini(area); else LayOutFull(area);
            LayOutButtons(bar, ClientSize.Width - pad);
        }

        void LayOutFull(RectangleF area)
        {
            float w = area.Width / KeyLayout.Columns, h = area.Height / KeyLayout.Rows;
            unit = Math.Min(w, h);
            foreach (Key k in keys) k.Bounds = Theme.Inset(new RectangleF(area.X + k.X * w, area.Y + k.Y * h, k.Width * w, h), Math.Max(1.5f, unit * 0.05f));
        }

        void LayOutMini(RectangleF area)
        {
            List<Key> visible = VisibleKeys();
            int rows = BestMiniRows(visible.Count, area.Width, area.Height), columns = (visible.Count + rows - 1) / rows;
            float w = area.Width / columns, h = area.Height / rows;
            unit = Math.Min(w, h);
            for (int i = 0; i < visible.Count; i++) visible[i].Bounds = Theme.Inset(new RectangleF(area.X + i % columns * w, area.Y + i / columns * h, w, h), 2);
        }

        // Jumlah baris yang membuat tombolnya paling besar
        static int BestMiniRows(int count, float width, float height)
        {
            int best = 1; float largest = 0;
            for (int rows = 1; rows <= 4; rows++)
            {
                float side = Math.Min(width / (float)Math.Ceiling(count / (double)rows), height / rows);
                if (side > largest * 1.05f) { largest = side; best = rows; }
            }
            return best;
        }

        // Banyak tombol rusak: besarkan kotak mini supaya tombolnya tetap bisa diklik
        void FitMini()
        {
            int count = VisibleKeys().Count, rows = (count + 6) / 7;
            if (count > 5) settings.MiniSize = new Size(Math.Max(settings.MiniSize.Width, 24 + 52 * Math.Min(count, 7)), Math.Max(settings.MiniSize.Height, 34 + 46 * rows));
        }

        void LayOutButtons(float bar, float right)
        {
            BuildButtons();
            float total = 0;
            foreach (BarButton b in buttons) total += ButtonWidth(b, bar);
            float scale = Math.Min(1, right / total);           // rapatkan kalau tidak muat
            foreach (BarButton b in buttons)
            {
                float w = ButtonWidth(b, bar) * scale;
                right -= w;
                b.Bounds = Theme.Inset(new RectangleF(right, 0, w, bar), 2.5f);
            }
        }

        static float ButtonWidth(BarButton b, float bar)
        {
            int n = b.Text.Length;
            return n == 1 ? bar * 1.1f : n <= 6 ? bar * 2.3f : bar * (0.7f + 0.28f * n);
        }

        // ---------- gambar ----------
        protected override void OnPaint(PaintEventArgs e)
        {
            LayOut();
            Graphics g = e.Graphics;
            g.Clear(Theme.Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            foreach (BarButton b in buttons) DrawButton(g, b);
            bool messageInBar = DrawTitle(g);
            foreach (Key k in VisibleKeys()) DrawKey(g, k);
            if (message != "" && !messageInBar) DrawMessageStrip(g);
            DrawGrip(g);
        }

        void DrawButton(Graphics g, BarButton b)
        {
            bool hovered = hoveredButton != null && hoveredButton.Action == b.Action;
            Theme.FillRounded(g, b.Bounds, 4, b.On ? Theme.Accent : hovered ? Theme.Hover : Theme.WideKeyFill);
            Theme.DrawCentered(g, b.Text, BarHeight * 0.42f, b.On ? Theme.Background : Theme.Text, b.Bounds);
        }

        // Mengembalikan false kalau pesannya tidak muat di bar.
        bool DrawTitle(Graphics g)
        {
            float bar = BarHeight, left = buttons[buttons.Count - 1].Bounds.X;
            if (setup)
            {
                RectangleF line = new RectangleF(bar * 0.3f, bar, ClientSize.Width - bar * 0.5f, bar * 0.95f);
                Theme.DrawText(g, message != "" ? message : SetupHint(), bar * 0.45f, Theme.Accent, line, StringAlignment.Near, StringAlignment.Center);
                return true;
            }
            bool fits = message == "" || Theme.MeasureWidth(g, message, bar * 0.42f) <= left - bar * 0.4f, showMessage = message != "" && fits;
            string text = showMessage ? message : settings.Mini ? "" : AppInfo.Name;
            RectangleF area = new RectangleF(bar * 0.3f, 0, Math.Max(1, left - bar * 0.4f), bar);
            Theme.DrawText(g, text, bar * 0.42f, showMessage ? Theme.Accent : Theme.Muted, area, StringAlignment.Near, StringAlignment.Center);
            return fits;
        }

        string SetupHint()
        {
            if (check.Active) return "Tekan setiap tombol fisik 2 kali. Hijau = normal. Belum: " + check.Missing().Count;
            if (welcome) return "Selamat datang! Klik 'Cek tombol' untuk mencari tombol rusak, atau klik langsung huruf yang rusak.";
            if (selected == null) return "Klik huruf yang rusak di bawah.";
            return "'" + selected.DisplayName + "' = " + (SubstituteOf(selected) ?? "belum ada pengganti") + ". Tekan tombol fisik lain = ganti, klik lagi = batal.";
        }

        // Pesan panjang melintang di bagian bawah, supaya tombol di bar tetap bisa diklik.
        void DrawMessageStrip(Graphics g)
        {
            float bar = BarHeight, y = ClientSize.Height - bar;
            using (SolidBrush b = new SolidBrush(Theme.Background)) g.FillRectangle(b, 0, y, ClientSize.Width, bar);
            Theme.DrawText(g, message, bar * 0.42f, Theme.Accent, new RectangleF(bar * 0.3f, y, ClientSize.Width - bar * 0.5f, bar), StringAlignment.Near, StringAlignment.Center);
        }

        void DrawKey(Graphics g, Key k)
        {
            bool shift = IsSticky(VKey.Shift), marked = marks.ContainsKey(k.Id), active = k == pressed || k == flashing || IsLocked(k);
            using (GraphicsPath p = Theme.Rounded(k.Bounds, Math.Max(3f, unit * 0.12f)))
            {
                using (SolidBrush b = new SolidBrush(FillOf(k, active))) g.FillPath(b, p);
                if (marked) using (Pen pen = new Pen(Theme.Accent, k == selected ? 3f : 1.6f)) g.DrawPath(pen, p);
            }
            string label = k.Shifted != null && shift ? k.Shifted : k.Label.Length == 1 && VKey.IsLetter(k.Vk) && shift != capsOn ? k.Label.ToUpper() : k.Label;
            Theme.DrawCentered(g, label, k.IsWide ? unit * 0.28f : unit * 0.42f, active ? Theme.Background : Theme.Text, k.Bounds);
            if (k.Shifted != null && !shift) DrawCornerText(g, k, k.Shifted, unit * 0.24f, Theme.Muted, StringAlignment.Far, StringAlignment.Near);
            DrawTags(g, k, marked);
        }

        bool IsLocked(Key k) { return k.Modifier ? sticky[k.Vk] == StickyState.Locked : k.Vk == VKey.Caps && capsOn; }

        Color FillOf(Key k, bool active)
        {
            if (check.Active && KeyCheck.Applies(k))
                return check.HitsOf(k) >= KeyCheck.RequiredHits ? Theme.CheckPassed : check.HitsOf(k) > 0 ? Theme.CheckPartial : Theme.KeyFill;
            if (active) return Theme.Pressed;
            if (k.Modifier && sticky[k.Vk] == StickyState.Once) return Theme.Sticky;
            return k == hoveredKey ? Theme.Hover : k.IsWide ? Theme.WideKeyFill : Theme.KeyFill;
        }

        // Tanda kuning kecil: pengganti tombol ini, atau tombol yang digantikannya
        void DrawTags(Graphics g, Key k, bool marked)
        {
            float size = unit * 0.22f;
            Key broken;
            if (hold.Enabled && !settings.Mini && !check.Active && !k.Extended && hold.TryGetTarget(k.Vk, out broken))
                DrawCornerText(g, k, "= " + broken.DisplayName, size, Theme.Accent, StringAlignment.Near, StringAlignment.Far);
            if (k.IsFunction)
                foreach (KeyValuePair<string, int> m in marks)
                    if (m.Value == k.Vk) DrawCornerText(g, k, "= " + FindKey(m.Key).DisplayName, size, Theme.Accent, StringAlignment.Near, StringAlignment.Far);
            if (!marked) return;
            Key host = hold.Enabled ? hold.HostOf(k) : null;
            string tag = marks[k.Id] != 0 ? VKey.NameOf(marks[k.Id]) : host != null ? hold.ShortName + "+" + host.DisplayName : null;
            if (tag != null) DrawCornerText(g, k, tag, size, k == pressed ? Theme.Background : Theme.Accent, StringAlignment.Near, StringAlignment.Near);
        }

        void DrawCornerText(Graphics g, Key k, string text, float size, Color color, StringAlignment horizontal, StringAlignment vertical)
        {
            Theme.DrawText(g, text, size, color, Theme.Inset(k.Bounds, unit * 0.05f), horizontal, vertical);
        }

        void DrawGrip(Graphics g)
        {
            int w = ClientSize.Width - 2, h = ClientSize.Height - 2;
            using (Pen pen = new Pen(Theme.Muted, 1.4f)) for (int i = 4; i <= 8; i += 4) g.DrawLine(pen, w - i, h, w, h - i);
        }
    }
}
