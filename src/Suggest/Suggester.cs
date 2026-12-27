using System;
using System.Collections.Generic;

namespace KeyboardMelayang.Suggest
{
    class Suggestions
    {
        public readonly List<string> Items = new List<string>();
        /// <summary>true = yang diketik sudah kata yang benar ("kamu"), jadi saran ("kamus") hanya ditawarkan, tidak lewat Tab.</summary>
        public bool Weak;
        /// <summary>true = tebakan kata berikutnya, jadi ditambahkan sesudah spasi, bukan mengganti kata yang diketik.</summary>
        public bool IsNext;
        /// <summary>Kemungkinan lain yang lebih jarang. Baru ditampilkan kalau diminta (Ctrl+0).</summary>
        public readonly List<string> More = new List<string>();

        public void Expand() { Items.AddRange(More); More.Clear(); }
    }

    /// <summary>Menebak kata yang kehilangan huruf rusak. Contoh dengan S rusak: "aya" -> "saya".</summary>
    class Suggester
    {
        const int MaxItems = 3, MaxWithMore = 9;
        const int CommonFrequency = 45;         // mulai dari sini sebuah kata dianggap umum
        const int TermFrequency = 48;           // istilah teknis tidak punya data frekuensi; dianggap cukup umum
        const int AcronymFrequency = 80;        // "AW" huruf besar semua = hampir pasti singkatan
        const int AffixMinFrequency = 32;
        const int CorrectionMinLength = 4;
        const double CorrectionMinScore = 33;
        const double NextFirstScore = 83, NextOtherScore = 79;     // 83 = peluang 20%, 79 = 8%
        const int NextHabit = 3;                // dipakai minimal sekian kali supaya dianggap kebiasaan
        const int SingleLetterScore = 55;       // syarat menebak dari satu huruf
        const int CertainPair = 76;             // skor pasangan yang cukup kuat untuk menebak dari satu huruf
        static readonly string[] Prefixes = { "", "di", "se" };
        static readonly string[] Suffixes = { "", "nya", "ku", "mu", "lah", "kan", "kannya" };

        public readonly PersonalDictionary Personal;
        public readonly LearningStore Learning;
        WordList words;                         // dimuat saat pertama dibutuhkan
        volatile TypoIndex typos;               // diisi PrepareCorrection(); selama belum siap, tidak ada koreksi

        public Suggester(PersonalDictionary personal, string learningFile)
        {
            Personal = personal;
            Learning = new LearningStore(learningFile, IsKnown);
        }

        public void Load()
        {
            if (words != null) return;
            Personal.Refresh();                 // lebih dulu, supaya hasil belajar kata pribadi dikenali
            words = WordList.FromResources();
            Learning.Load();
        }

        public bool IsKnown(string word)
        {
            Load();
            return TextBuffer.IsPlainWord(word) && word.Length <= TextBuffer.MaxWord && (words.Contains(word) || Personal.Contains(word));
        }

        public bool IsCommon(string word) { Load(); return words.FrequencyOf(word) >= CommonFrequency; }

        class Guess { public string Word; public double Score, Base; }

        /// <summary>Konteks khusus untuk awal perintah di terminal, lihat baris "$" di command-pairs.txt.</summary>
        public const string CommandStart = "$";

        /// <summary>Saran ini memang lazim sesudah kata sebelumnya, misalnya "add" sesudah "git".</summary>
        public bool IsCertainAfter(string context, string word)
        {
            Load();
            string p2, p1;
            LearningStore.SplitContext(context, out p2, out p1);
            return words.PairScore(p1, word.ToLowerInvariant()) >= CertainPair;
        }

        /// <param name="typed">kata yang diketik, huruf kecil</param>
        /// <param name="broken">huruf-huruf yang rusak, misalnya "sd"</param>
        /// <param name="caps">diketik huruf besar semua</param>
        /// <param name="context">maksimal dua kata sebelumnya, dipisah spasi</param>
        public Suggestions Find(string typed, string broken, bool caps, string context)
        {
            Load();
            Suggestions result = new Suggestions();
            int maxMissing = broken.Length > 4 ? 8 : 5;
            string p2, p1;
            LearningStore.SplitContext(context, out p2, out p1);

            AddPersonal(result.Items, typed, broken, maxMissing);
            if (AddDimension(result, typed, broken, p2, p1)) return result;
            List<Guess> strong = new List<Guess>(), weak = new List<Guess>(), rare = new List<Guess>();
            int own = words.FrequencyOf(typed);
            double ownScore = ThresholdOf(typed, own, p2, p1);
            AddTerms(strong, weak, rare, typed, broken, caps, ownScore, p2, p1);
            AddWords(strong, weak, rare, typed, broken, maxMissing, ownScore, p2, p1);
            if (result.Items.Count == 0 && strong.Count == 0 && weak.Count == 0 && own == 0 && typed.Length >= 4 && TextBuffer.IsPlainWord(typed))
                AddAffixed(strong, typed, broken, maxMissing);

            rare.AddRange(weak); rare.AddRange(strong);
            if (result.Items.Count == 0 && strong.Count == 0) { result.Weak = true; strong = weak; }
            TakeBest(result.Items, strong);
            TakeRest(result, rare);
            return result;
        }

        /// <summary>Buat indeks untuk Correct(). Perlu sepersekian detik, jadi panggil dari thread latar belakang sesudah Load().</summary>
        public void PrepareCorrection()
        {
            Load();
            if (typos == null) typos = new TypoIndex(words.Words);
        }

        /// <summary>
        /// Koreksi salah ketik biasa: "sayq" -> "saya", "tidka" -> "tidak". Hanya untuk kata yang tidak dikenal,
        /// dan selalu Weak, supaya nama orang atau kata asing tidak terganti tanpa sengaja.
        /// </summary>
        public Suggestions Correct(string typed, string context)
        {
            Load();
            Suggestions result = new Suggestions(); result.Weak = true;
            TypoIndex index = typos;
            if (index == null || typed.Length < CorrectionMinLength || !TextBuffer.IsPlainWord(typed) || IsKnown(typed)) return result;
            string p2, p1;
            LearningStore.SplitContext(context, out p2, out p1);
            List<Guess> guesses = new List<Guess>();
            foreach (string word in index.Find(typed))
            {
                double frequency = words.FrequencyOf(word), penalty = EditDistance.Penalty(typed, word);
                if (frequency - penalty < CorrectionMinScore) continue;                 // terlalu jarang untuk diyakini
                Guess g = new Guess(); g.Word = word; g.Base = frequency - penalty; g.Score = Score(word, frequency, p2, p1) - penalty;
                guesses.Add(g);
            }
            TakeBest(result.Items, guesses);
            return result;
        }

        /// <summary>
        /// Menebak kata berikutnya sebelum diketik: "terima" -> "kasih". Kosong kalau tidak ada yang cukup mungkin,
        /// dan selalu Weak, karena Tab sesudah spasi biasanya untuk pindah kolom.
        /// </summary>
        /// <param name="context">maksimal dua kata terakhir, dipisah spasi</param>
        public Suggestions Next(string context)
        {
            Load();
            Suggestions result = new Suggestions(); result.Weak = result.IsNext = true;
            foreach (Guess g in NextWords(context))
            {
                if (result.Items.Count == MaxItems || g.Score < (result.Items.Count == 0 ? NextFirstScore : NextOtherScore)) break;
                result.Items.Add(DisplayOf(g.Word));
            }
            return result;
        }

        List<Guess> NextWords(string context)
        {
            string p2, p1;
            LearningStore.SplitContext(context, out p2, out p1);
            List<Guess> guesses = new List<Guess>();
            if (p1 == "") return guesses;
            Dictionary<string, int> usual = words.PairsAfter(p1);
            HashSet<string> candidates = new HashSet<string>(usual.Keys);
            candidates.UnionWith(Learning.WordsAfter(p1, NextHabit));
            foreach (string word in candidates)
            {
                if (words.IsHidden(word) || word == p1) continue;
                int pair = Counter.Get(usual, word);
                Guess g = new Guess(); g.Word = word;
                g.Score = 10 * Math.Log10(Learning.AdjustContext(pair > 0 ? Math.Pow(10, pair / 10.0 - 9) : 0, p2, p1, word, 8, 4) + 1e-9) + 90;
                guesses.Add(g);
            }
            Sort(guesses);
            return guesses;
        }

        // Tulisan yang benar untuk kata pribadi dan istilah: "sudirman" -> "Sudirman", "aws" -> "AWS".
        string DisplayOf(string word)
        {
            foreach (PersonalEntry e in Personal.Entries) if (!e.Abbreviation && e.Key == word) return e.Output;
            int term = words.IsWord(word) ? -1 : words.TermKeys.IndexOf(word);
            return term >= 0 ? words.Terms[term] : word;
        }

        // Kalau yang diketik sendiri kata umum ("ini"), saran lain ("sini") baru boleh pakai Tab kalau konteksnya jelas mendukung.
        double ThresholdOf(string typed, int frequency, string p2, string p1)
        {
            if (frequency == 0) return -99;
            return Score(typed, frequency, p2, p1) + (frequency < CommonFrequency ? -5 : typed.Length < 3 ? 0 : 5);
        }

        void AddPersonal(List<string> items, string typed, string broken, int maxMissing)
        {
            foreach (PersonalEntry e in Personal.Entries)
            {
                if (items.Count == MaxItems) return;
                int missing = e.Key.Length - typed.Length;
                if (missing < (e.Abbreviation ? 0 : 1) || missing > maxMissing || !Fits(typed, e.Key, broken)) continue;
                if (!items.Contains(e.Output)) items.Add(e.Output);
            }
        }

        // "asset 3" -> "asset 3D". Angka tanpa konteks seperti "beli 3" dibiarkan.
        bool AddDimension(Suggestions result, string typed, string broken, string p2, string p1)
        {
            if ((typed != "2" && typed != "3") || broken.IndexOf('d') < 0) return false;
            Dimension d = (Dimension)Math.Max((int)words.DimensionOf(p1), (int)words.DimensionOf(p2));
            if (d == Dimension.None) return false;
            result.Items.Insert(0, typed + "D");
            result.Weak = d == Dimension.Possible;
            return true;
        }

        /// <summary>"3" lalu "design" -> "3D design", atau null kalau tidak cocok. weak = bisa juga angka biasa ("3 gambar").</summary>
        public string DimensionPhrase(string number, string word, string broken, out bool weak)
        {
            Load();
            Dimension d = number != null && broken.IndexOf('d') >= 0 ? words.DimensionOf(word.ToLowerInvariant()) : Dimension.None;
            weak = d == Dimension.Possible;
            return d == Dimension.None ? null : number + "D " + word;
        }

        void AddTerms(List<Guess> strong, List<Guess> weak, List<Guess> rare, string typed, string broken, bool caps, double ownScore, string p2, string p1)
        {
            for (int n = 0; n < words.Terms.Count; n++)
            {
                string key = words.TermKeys[n], term = words.Terms[n];
                int missing = key.Length - typed.Length;
                if (missing < 1 || missing > (typed.Length == 1 ? 2 : 4) || !Fits(typed, key, broken)) continue;
                bool acronym = caps && term == term.ToUpperInvariant();
                double score = Score(key, TermFrequency, p2, p1);
                Guess g = new Guess();
                g.Word = term;
                g.Base = acronym ? AcronymFrequency : TermFrequency;
                g.Score = score + (g.Base - TermFrequency) - 2 * (missing - 1) - n * 0.005;
                bool tooShort = typed.Length == 1 && score < SingleLetterScore;     // "y" -> "sys" baru muncul kalau diminta atau sudah dipelajari
                (tooShort ? rare : ownScore > score && !acronym ? weak : strong).Add(g);
            }
        }

        void AddWords(List<Guess> strong, List<Guess> weak, List<Guess> rare, string typed, string broken, int maxMissing, double ownScore, string p2, string p1)
        {
            for (int n = 0; n < words.Words.Count; n++)
            {
                string w = words.Words[n];
                int frequency = words.Frequencies[n], missing = w.Length - typed.Length;
                if (missing < 1 || missing > maxMissing) continue;
                if (!Fits(typed, w, broken)) continue;
                double score = Score(w, frequency, p2, p1);
                bool lessLikely = ownScore > score;             // yang diketik lebih masuk akal daripada kata ini
                // Satu huruf cocok dengan terlalu banyak kata: hanya yang sangat umum, lazim di konteksnya, atau sudah dipelajari.
                bool hidden = typed.Length == 1
                    ? Math.Max(score, frequency) < SingleLetterScore && words.PairScore(p1, w) < CertainPair
                    : lessLikely && (missing > 2 || Math.Max(score, frequency) < (typed.Length < 3 ? 45 : 35));
                Guess g = new Guess(); g.Word = w; g.Base = frequency; g.Score = score - 2 * (missing - 1);
                (hidden ? rare : lessLikely ? weak : strong).Add(g);
            }
        }

        // Tidak ada yang cocok: coba kata umum yang diberi imbuhan ("atenya" -> "satenya", "iiolakan" -> "diidolakan").
        void AddAffixed(List<Guess> strong, string typed, string broken, int maxMissing)
        {
            foreach (string prefix in Prefixes)
            {
                string healthy = WithoutBroken(prefix, broken);  // huruf sehat dari awalan harus ada di depan
                if (healthy != "" && !(typed.IndexOf(healthy, StringComparison.Ordinal) == 0 || typed.IndexOf(healthy, StringComparison.Ordinal) == 1)) continue;
                foreach (string suffix in Suffixes)
                {
                    if (prefix == "" && suffix == "") continue;
                    if (WithoutBroken(suffix, broken) == suffix && !typed.EndsWith(suffix, StringComparison.Ordinal)) continue;
                    for (int n = 0; n < words.Words.Count && words.Frequencies[n] >= AffixMinFrequency; n++)
                    {
                        string w = words.Words[n];
                        if (w.Length < 4) continue;
                        int missing = prefix.Length + w.Length + suffix.Length - typed.Length;
                        if (missing < 1 || missing > maxMissing) continue;
                        string full = prefix + w + suffix;
                        if (!Fits(typed, full, broken)) continue;
                        Guess g = new Guess(); g.Word = full; g.Base = words.Frequencies[n];
                        g.Score = g.Base - 2 * (missing - 1) - (prefix != "" && suffix != "" ? 8 : 0);
                        strong.Add(g);
                    }
                }
            }
        }

        static void TakeRest(Suggestions result, List<Guess> guesses)
        {
            Sort(guesses);
            foreach (Guess g in guesses)
            {
                if (result.Items.Count + result.More.Count >= MaxWithMore) return;
                if (!ContainsWord(result.Items, g.Word) && !ContainsWord(result.More, g.Word)) result.More.Add(g.Word);
            }
        }

        static void Sort(List<Guess> guesses)
        {
            guesses.Sort(delegate(Guess a, Guess b) { int c = b.Score.CompareTo(a.Score); return c != 0 ? c : string.CompareOrdinal(a.Word, b.Word); });
        }

        static void TakeBest(List<string> items, List<Guess> guesses)
        {
            Sort(guesses);
            double top = 0;
            foreach (Guess g in guesses) top = Math.Max(top, g.Base);
            foreach (Guess g in guesses)                        // pilihan umum tetap tampil walau hasil belajar condong ke kata lain
            {
                if (items.Count >= MaxItems) return;
                if ((g.Score > guesses[0].Score - 25 || g.Base > top - 25) && !ContainsWord(items, g.Word)) items.Add(g.Word);
            }
        }

        // Peluang sebuah kata dengan melihat dua kata sebelumnya, dalam skala daftar frekuensi (log10 x 10 + 90).
        double Score(string word, double frequency, string p2, string p1)
        {
            double p = Learning.AdjustWord(Math.Pow(10, frequency / 10 - 9), word);
            if (p1 != "" && (words.IsWord(p1) || words.HasPairs(p1)))
            {
                int pair = words.PairScore(p1, word);
                p = 0.2 * p + (pair > 0 ? 0.8 * Math.Pow(10, pair / 10.0 - 9) : 0);
            }
            return 10 * Math.Log10(Learning.AdjustContext(p, p2, p1, word)) + 90;
        }

        /// <summary>Apakah word bisa menjadi typed kalau sebagian huruf rusaknya hilang?</summary>
        public static bool Fits(string typed, string word, string broken)
        {
            int i = 0;
            foreach (char c in word)
            {
                if (i < typed.Length && typed[i] == c) i++;
                else if (broken.IndexOf(c) < 0) return false;
            }
            return i == typed.Length;
        }

        static string WithoutBroken(string text, string broken)
        {
            string healthy = "";
            foreach (char c in text) if (broken.IndexOf(c) < 0) healthy += c;
            return healthy;
        }

        static bool ContainsWord(List<string> list, string word)
        {
            foreach (string x in list) if (string.Equals(x, word, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
