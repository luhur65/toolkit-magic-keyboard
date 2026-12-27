using System;

namespace KeyboardMelayang.Suggest
{
    /// <summary>Langkah untuk mengganti kata di aplikasi: geser ke ujung kata, hapus mundur, lalu ketik sisanya.</summary>
    class Replacement
    {
        public int MoveRight, Backspaces;
        public string Insert;
        public bool AtTypingEnd;        // kata terakhir yang baru diketik, bukan perbaikan kata lama
        public string Context;
    }

    /// <summary>
    /// Tiruan teks di sekitar kursor (paling banyak 200 huruf), hanya di memori.
    /// Isinya diikuti dari tombol yang ditekan, atau dibaca dari aplikasi lewat Seed().
    /// </summary>
    class TextBuffer
    {
        public const int MaxWord = 30;
        const int MaxLength = 200, KeepLength = 100;
        static readonly char[] LineEnds = { '\r', '\n', '\t', '\v', '\uFFFC' };

        string text = "";
        int position, seeded, finished; // seeded: bagian yang dibaca dari aplikasi, bukan diketik; finished: batas kata yang sudah diambil
        bool selected;                  // kata sedang diblok (klik dua kali)
        int wordStart, wordEnd;

        public string Word { get; private set; }        // kata di posisi kursor
        public string Tail { get; private set; }        // satu spasi/koma/titik sesudahnya
        public string Content { get { return text; } }
        public int Position { get { return position; } }

        public TextBuffer() { Word = ""; Tail = ""; }

        public static bool IsWordChar(char c) { return char.IsLetterOrDigit(c) || c == '_' || c == '@'; }

        public static bool IsPlainWord(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if (c < 'a' || c > 'z') return false;
            return true;
        }

        /// <summary>Huruf dan angka, misalnya "saya", "3", atau "mp3".</summary>
        public static bool IsToken(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s) if ((c < 'a' || c > 'z') && (c < '0' || c > '9')) return false;
            return true;
        }

        public void Clear() { text = ""; position = seeded = finished = 0; selected = false; Word = ""; Tail = ""; }

        /// <summary>Isi dari teks yang dibaca di aplikasi. Hanya baris tempat kursor berada yang dipakai.</summary>
        public void Seed(string before, string after, bool isSelected)
        {
            before = before.Replace('\u00A0', ' '); after = after.Replace('\u00A0', ' ');
            int i = before.LastIndexOfAny(LineEnds); if (i >= 0) before = before.Substring(i + 1);
            i = after.IndexOfAny(LineEnds); if (i >= 0) after = after.Substring(0, i);
            text = before + after; position = before.Length; selected = isSelected;
            seeded = finished = text.Length;
        }

        /// <summary>true kalau huruf c memulai kata baru di ujung teks, artinya kata sebelumnya sudah selesai.</summary>
        public bool StartsNewWord(char c)
        {
            return !selected && IsWordChar(c) && position == text.Length && position > 0 && !IsWordChar(text[position - 1]);
        }

        public void Insert(char c)
        {
            if (selected) { text = ""; position = 0; selected = false; }
            text = text.Insert(position, c.ToString()); position++;
            if (text.Length <= MaxLength) return;
            int cut = Math.Min(position, KeepLength);
            text = text.Substring(cut); position -= cut;
            seeded = Math.Max(0, seeded - cut); finished = Math.Max(0, finished - cut);
        }

        // Keempat gerakan berikut mengembalikan false kalau posisinya sudah di luar yang diketahui.
        public bool Backspace()
        {
            if (selected || position == 0) return false;
            text = text.Remove(--position, 1);
            seeded = Math.Min(seeded, text.Length); finished = Math.Min(finished, text.Length);
            return true;
        }
        public bool Delete()
        {
            if (selected || position >= text.Length) return false;
            text = text.Remove(position, 1);
            return true;
        }
        public bool MoveLeft() { if (selected || position == 0) return false; position--; return true; }
        public bool MoveRight() { if (selected || position >= text.Length) return false; position++; return true; }

        /// <summary>Tentukan Word dan Tail: kata yang disentuh kursor, atau kata tepat sebelum satu spasi/koma/titik.</summary>
        public void FindWord()
        {
            Word = ""; Tail = "";
            int a = position, b = position;
            string tail = "";
            while (a > 0 && IsWordChar(text[a - 1])) a--;
            while (b < text.Length && IsWordChar(text[b])) b++;
            if (a == b && position >= 2 && " ,.".IndexOf(text[position - 1]) >= 0 && IsWordChar(text[position - 2]))
            {
                b = position - 1; a = b; tail = text.Substring(b, 1);
                while (a > 0 && IsWordChar(text[a - 1])) a--;
            }
            if (b - a > MaxWord || !IsToken(text.Substring(a, b - a).ToLowerInvariant())) return;
            wordStart = a; wordEnd = b; Tail = tail; Word = text.Substring(a, b - a);
        }

        /// <summary>Angka "2" atau "3" yang berdiri sendiri tepat sebelum Word, atau null. Contoh: "3 design".</summary>
        public string NumberBefore
        {
            get
            {
                int i = wordStart - 2;
                if (Word == "" || i < 0 || text[i + 1] != ' ' || (text[i] != '2' && text[i] != '3')) return null;
                return i == 0 || !IsWordChar(text[i - 1]) && text[i - 1] != '.' && text[i - 1] != ',' ? text[i].ToString() : null;
            }
        }

        /// <summary>Perluas Word supaya mencakup NumberBefore, untuk mengganti "3 design" menjadi "3D design".</summary>
        public void IncludeNumberBefore()
        {
            if (NumberBefore == null) return;
            wordStart -= 2;
            Word = text.Substring(wordStart, wordEnd - wordStart);
        }

        /// <summary>Word sudah selesai ditulis: diikuti spasi atau tanda baca, atau dibaca dari aplikasi, bukan sedang diketik.</summary>
        public bool WordIsFinished { get { return Tail != "" || wordStart < seeded; } }

        /// <summary>Baru saja mengetik spasi sesudah Word di ujung teks, jadi kata berikutnya bisa ditebak.</summary>
        public bool AwaitsNextWord { get { return Word != "" && Tail == " " && !selected && position == text.Length && position > seeded; } }

        /// <summary>Word adalah perintahnya sendiri: di awal baris, sesudah prompt ("$ cd"), atau sesudah tanda seperti "&&" dan "|".</summary>
        public bool AtCommandStart
        {
            get
            {
                string before = text.Substring(0, wordStart).TrimEnd(' ');
                return before == "" || (text[wordStart - 1] == ' ' && "$>#%|;&".IndexOf(before[before.Length - 1]) >= 0);
            }
        }

        /// <summary>Konteks untuk Word: maksimal dua kata sebelumnya.</summary>
        public string Context { get { return ContextAt(wordStart); } }

        /// <summary>Konteks untuk kata sesudah kursor.</summary>
        public string NextContext { get { return ContextAt(position); } }

        // Tidak melintasi akhir kalimat, angka, atau simbol.
        string ContextAt(int end)
        {
            string p1 = "", p2 = "", t = "";
            for (int i = 0; i <= end && i <= text.Length; i++)
            {
                char c = i < end && i < text.Length ? char.ToLowerInvariant(text[i]) : ' ';
                if (c >= 'a' && c <= 'z') { t += c; continue; }
                if (t != "") { p2 = p1; p1 = t; t = ""; }
                if (c != ' ' && c != ',' && c != '-' && c != '\'' && c != '"') { p1 = ""; p2 = ""; }
            }
            return p1 == "" ? "" : p2 == "" ? p1 : p2 + " " + p1;
        }

        /// <summary>Kata terakhir yang selesai diketik (huruf kecil), sekali saja per kata. Kata hasil Seed tidak ikut.</summary>
        public bool TakeFinishedWord(out string word, out string context)
        {
            word = ""; context = "";
            int b = text.Length;
            while (b > 0 && !IsWordChar(text[b - 1])) b--;
            int a = b;
            while (a > 0 && IsWordChar(text[a - 1])) a--;
            if (a == b || a < seeded || b <= finished) return false;
            finished = b;
            word = text.Substring(a, b - a).ToLowerInvariant();
            context = ContextAt(a);
            return true;
        }

        /// <summary>Tambahkan kata berikutnya di posisi kursor.</summary>
        public Replacement AppendWord(string word)
        {
            Replacement r = new Replacement();
            r.Insert = word; r.AtTypingEnd = true; r.Context = NextContext;
            foreach (char c in word) Insert(c);
            return r;
        }

        /// <summary>Ganti Word dengan kata lain. Mengembalikan langkah yang harus dilakukan di aplikasi.</summary>
        public Replacement ReplaceWord(string word)
        {
            string now = Word + Tail, want = word + Tail;
            int end = wordEnd + Tail.Length, same = 0;
            while (same < now.Length && same < want.Length && now[same] == want[same]) same++;
            Replacement r = new Replacement();
            r.MoveRight = selected ? 1 : end - position;        // ke ujung kata, atau lepas bloknya
            r.Backspaces = now.Length - same;
            r.Insert = want.Substring(same);
            r.AtTypingEnd = wordStart >= seeded && end == text.Length && !selected;
            r.Context = ContextAt(wordStart);
            text = text.Substring(0, wordStart) + want + text.Substring(end);
            position = wordStart + want.Length; selected = false;
            Word = word;
            return r;
        }
    }
}
