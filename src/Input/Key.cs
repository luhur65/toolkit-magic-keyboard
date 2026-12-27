using System.Collections.Generic;
using System.Drawing;

namespace KeyboardMelayang.Input
{
    /// <summary>Satu tombol di kotak keyboard. X, Y, Width dalam satuan lebar tombol biasa.</summary>
    class Key
    {
        public string Id, Label, Shifted;
        public int Vk;
        public float X, Y, Width;
        public bool Extended;                   // tombol navigasi (Home, panah, Del, ...)
        public bool Modifier;                   // Shift, Ctrl, Alt, Win
        public RectangleF Bounds;               // posisi terakhir di layar, diisi saat digambar

        public bool IsWide { get { return Label.Length > 1; } }
        public bool IsFunction { get { return Vk >= VKey.F1 && Vk <= VKey.F12; } }
        public string DisplayName { get { return Label.Length == 1 ? Label.ToUpper() : Id; } }

        /// <summary>Karakter yang dihasilkan, atau \0 kalau bukan huruf/angka/simbol.</summary>
        public char CharacterFor(bool shift, bool caps)
        {
            if (Label.Length != 1 || Extended) return '\0';
            if (VKey.IsLetter(Vk)) return shift != caps ? (char)Vk : (char)(Vk + 32);
            return shift && Shifted != null ? Shifted[0] : Label[0];
        }
    }

    /// <summary>Susunan tombol QWERTY.</summary>
    static class KeyLayout
    {
        public const float Columns = 15f, Rows = 6f;

        public static List<Key> Build()
        {
            List<Key> k = new List<Key>();
            Add(k, "Esc", "Esc", VKey.Escape, 0, 0, 1);
            for (int i = 0; i < 12; i++) Add(k, "F" + (i + 1), "F" + (i + 1), VKey.F1 + i, 1 + i, 0, 1);
            Navigation(k, "Home", "Home", 0x24, 13, 0, 1);
            Navigation(k, "End", "End", 0x23, 14, 0, 1);

            Row(k, "`1234567890-=", "~!@#$%^&*()_+", new int[] { 0xC0, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30, 0xBD, 0xBB }, 0, 1);
            Add(k, "Backspace", "\u232B Hapus", VKey.Backspace, 13, 1, 2);

            Add(k, "Tab", "Tab", VKey.Tab, 0, 2, 1.5f);
            Letters(k, "qwertyuiop", 1.5f, 2);
            Row(k, "[]", "{}", new int[] { 0xDB, 0xDD }, 11.5f, 2);
            Add(k, "\\", "\\", 0xDC, 13.5f, 2, 1.5f).Shifted = "|";

            Add(k, "Caps", "Caps", VKey.Caps, 0, 3, 1.75f);
            Letters(k, "asdfghjkl", 1.75f, 3);
            Row(k, ";'", ":\"", new int[] { 0xBA, 0xDE }, 10.75f, 3);
            Add(k, "Enter", "Enter", VKey.Enter, 12.75f, 3, 2.25f);

            ModifierKey(k, "Shift", VKey.Shift, 0, 4, 2.25f);
            Letters(k, "zxcvbnm", 2.25f, 4);
            Row(k, ",./", "<>?", new int[] { VKey.Comma, VKey.Period, VKey.Slash }, 9.25f, 4);
            Navigation(k, "Del", "Del", VKey.Delete, 12.25f, 4, 0.75f);
            Navigation(k, "Up", "\u2191", 0x26, 13, 4, 1);
            Navigation(k, "PgUp", "PgUp", 0x21, 14, 4, 1);

            ModifierKey(k, "Ctrl", VKey.Ctrl, 0, 5, 1.5f);
            ModifierKey(k, "Win", VKey.Win, 1.5f, 5, 1.25f).Extended = true;
            ModifierKey(k, "Alt", VKey.Alt, 2.75f, 5, 1.25f);
            Add(k, "Spasi", "Spasi", VKey.Space, 4, 5, 7);
            Navigation(k, "PgDn", "PgDn", 0x22, 11, 5, 1);
            Navigation(k, "Left", "\u2190", 0x25, 12, 5, 1);
            Navigation(k, "Down", "\u2193", 0x28, 13, 5, 1);
            Navigation(k, "Right", "\u2192", 0x27, 14, 5, 1);
            return k;
        }

        static Key Add(List<Key> keys, string id, string label, int vk, float x, float y, float width)
        {
            Key k = new Key();
            k.Id = id; k.Label = label; k.Vk = vk; k.X = x; k.Y = y; k.Width = width;
            keys.Add(k);
            return k;
        }

        static void Navigation(List<Key> keys, string id, string label, int vk, float x, float y, float width) { Add(keys, id, label, vk, x, y, width).Extended = true; }

        static Key ModifierKey(List<Key> keys, string id, int vk, float x, float y, float width)
        {
            Key k = Add(keys, id, id, vk, x, y, width);
            k.Modifier = true;
            return k;
        }

        static void Letters(List<Key> keys, string letters, float x, float y)
        {
            for (int i = 0; i < letters.Length; i++) Add(keys, letters[i].ToString(), letters[i].ToString(), char.ToUpper(letters[i]), x + i, y, 1);
        }

        static void Row(List<Key> keys, string labels, string shifted, int[] vks, float x, float y)
        {
            for (int i = 0; i < labels.Length; i++) Add(keys, labels[i].ToString(), labels[i].ToString(), vks[i], x + i, y, 1).Shifted = shifted[i].ToString();
        }
    }
}
