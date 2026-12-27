using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace KeyboardMelayang.Suggest
{
    /// <summary>Data kata bawaan: kosakata, istilah teknis, dan pasangan kata. Dibaca dari resource yang ditanam saat build.</summary>
    class WordList
    {
        public readonly List<string> Words = new List<string>();        // urut dari yang paling umum
        public readonly List<int> Frequencies = new List<int>();        // log10 frekuensi x 10
        public readonly List<string> Terms = new List<string>();        // "AWS", "MySQL", "server"
        public readonly List<string> TermKeys = new List<string>();     // sama, huruf kecil

        readonly Dictionary<string, int> known = new Dictionary<string, int>();
        HashSet<string> hidden;                                         // dikenal, tetapi tidak pernah ditawarkan
        readonly HashSet<string> termSet = new HashSet<string>();
        readonly Dictionary<string, Dimension> dimensionWords = new Dictionary<string, Dimension>();
        readonly Dictionary<string, string> pairs = new Dictionary<string, string>();   // diurai saat dibutuhkan saja
        string pairWord;
        Dictionary<string, int> pairScores = new Dictionary<string, int>();

        public static WordList FromResources()
        {
            WordList w = new WordList();
            w.hidden = new HashSet<string>(ReadResource("hidden.txt"));
            foreach (string term in ReadResource("terms.txt"))
            {
                w.Terms.Add(term); w.TermKeys.Add(term.ToLowerInvariant()); w.termSet.Add(term.ToLowerInvariant());
            }
            foreach (string line in ReadResource("dimension-words.txt"))    // "pasti asset design ..."
            {
                string[] p = line.Split(' ');
                for (int i = 1; i < p.Length; i++) w.dimensionWords[p[i]] = p[0] == "pasti" ? Dimension.Certain : Dimension.Possible;
            }
            w.AddWords("words.txt");
            w.AddWords("words-en.txt");
            w.AddPairs("pairs.txt");
            w.AddPairs("command-pairs.txt");
            return w;
        }

        void AddPairs(string resource)                                  // "sumber 89 daya 82 jenis ..."
        {
            foreach (string line in ReadResource(resource))
            {
                int space = line.IndexOf(' ');
                string first = line.Substring(0, space), rest = line.Substring(space + 1), earlier;
                pairs[first] = pairs.TryGetValue(first, out earlier) ? earlier + " " + rest : rest;
            }
        }

        void AddWords(string resource)          // "65 saya kamu ..."
        {
            foreach (string line in ReadResource(resource))
            {
                string[] p = line.Split(' ');
                int frequency = int.Parse(p[0]);
                for (int i = 1; i < p.Length; i++)
                {
                    known[p[i]] = frequency;
                    if (hidden.Contains(p[i])) continue;
                    Words.Add(p[i]); Frequencies.Add(frequency);
                }
            }
        }

        static IEnumerable<string> ReadResource(string name)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidOperationException("Data '" + name + "' tidak ikut ditanam saat build.");
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                        if (line != "" && line[0] != '#') yield return line;
                }
            }
        }

        /// <summary>Frekuensi kata, atau 0 kalau tidak ada di kosakata.</summary>
        public int FrequencyOf(string word) { return Counter.Get(known, word); }
        public bool IsWord(string word) { return known.ContainsKey(word); }
        public bool HasPairs(string word) { return pairs.ContainsKey(word); }
        public bool IsHidden(string word) { return hidden.Contains(word); }
        public bool Contains(string word) { return known.ContainsKey(word) || termSet.Contains(word); }

        /// <summary>Seberapa wajar kata ini berdampingan dengan "3D".</summary>
        public Dimension DimensionOf(string word) { Dimension d; return dimensionWords.TryGetValue(word, out d) ? d : Dimension.None; }

        /// <summary>Skor "word" sesudah "previous" (log10 peluang x 10 + 90), atau 0 kalau pasangan itu tidak ada.</summary>
        public int PairScore(string previous, string word) { return Counter.Get(PairsAfter(previous), word); }

        /// <summary>Semua kata yang lazim sesudah "previous" beserta skornya.</summary>
        public Dictionary<string, int> PairsAfter(string previous)
        {
            if (previous != pairWord)
            {
                pairWord = previous;
                pairScores = new Dictionary<string, int>();
                string raw; int score = 0, number;
                if (pairs.TryGetValue(previous, out raw))
                    foreach (string t in raw.Split(' '))
                        if (int.TryParse(t, out number)) score = number; else pairScores[t] = score;
            }
            return pairScores;
        }
    }

    enum Dimension { None, Possible, Certain }

    static class Counter
    {
        public static int Get(Dictionary<string, int> d, string key) { int n; return d.TryGetValue(key, out n) ? n : 0; }
        public static void Add(Dictionary<string, int> d, string key, int by) { d[key] = Math.Min(1000000, Get(d, key) + by); }
    }
}
