using System;

namespace KeyboardMelayang.Suggest
{
    /// <summary>Jarak Damerau-Levenshtein dan penilaian jenis salah ketiknya.</summary>
    static class EditDistance
    {
        /// <summary>
        /// Jumlah paling sedikit huruf yang harus diganti, ditambah, dihapus, atau ditukar dengan sebelahnya supaya a menjadi b.
        /// (Varian "optimal string alignment": satu pasang huruf tidak ditukar dua kali.)
        /// </summary>
        public static int Damerau(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int replace = d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                    d[i, j] = Math.Min(replace, Math.Min(d[i - 1, j], d[i, j - 1]) + 1);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            return d[a.Length, b.Length];
        }

        /// <summary>
        /// Seberapa tidak lazim salah ketik ini, untuk dua kata yang jaraknya 1. Makin kecil makin lazim.
        /// Skalanya sama dengan skor kata (log10 x 10): 10 berarti sepuluh kali lebih jarang.
        /// </summary>
        public static double Penalty(string typed, string word)
        {
            int i = 0;
            while (i < typed.Length && i < word.Length && typed[i] == word[i]) i++;     // huruf pertama yang berbeda
            double first = i == 0 ? 8 : 0;                                              // huruf awal jarang salah
            if (typed.Length > word.Length)                                             // huruf berlebih
            {
                bool doubled = i > 0 && typed[i] == typed[i - 1];                       // "sayaa": tombol memantul
                bool slipped = (i > 0 && AreNeighbors(typed[i], typed[i - 1])) || (i + 1 < typed.Length && AreNeighbors(typed[i], typed[i + 1]));
                return first + (doubled ? 2 : slipped ? 6 : 12);
            }
            if (typed.Length < word.Length) return first + (i > 0 && word[i] == word[i - 1] ? 3 : 7);       // huruf kurang
            bool swapped = i + 1 < typed.Length && typed[i] == word[i + 1] && typed[i + 1] == word[i];      // "tidka"
            return first + (swapped ? 3 : AreNeighbors(typed[i], word[i]) ? 5 : 15);
        }

        static readonly string[] Rows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        static readonly double[] Offsets = { 0, 0.25, 0.75 };

        /// <summary>Apakah kedua tombol bersebelahan di keyboard QWERTY?</summary>
        public static bool AreNeighbors(char a, char b)
        {
            double ax, bx; int ay, by;
            if (a == b || !Locate(a, out ax, out ay) || !Locate(b, out bx, out by)) return false;
            return Math.Abs(ay - by) <= 1 && Math.Abs(ax - bx) <= 1;
        }

        static bool Locate(char c, out double x, out int y)
        {
            for (y = 0; y < Rows.Length; y++)
            {
                int i = Rows[y].IndexOf(c);
                if (i >= 0) { x = i + Offsets[y]; return true; }
            }
            x = 0;
            return false;
        }
    }
}
