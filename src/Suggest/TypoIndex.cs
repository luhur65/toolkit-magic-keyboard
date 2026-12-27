using System;
using System.Collections.Generic;

namespace KeyboardMelayang.Suggest
{
    /// <summary>
    /// Pencarian kata mirip dengan cara SymSpell. Semua bentuk "kata dengan satu huruf dihapus" dicatat di awal.
    /// Kata yang salah ketik lalu dihapus satu hurufnya juga, dan dicari bentuk yang sama.
    /// Jadi cukup belasan pencarian, bukan membandingkan dengan puluhan ribu kata satu per satu.
    ///
    /// Supaya hemat memori, yang disimpan bukan teksnya, melainkan hash dan nomor katanya, diurutkan menurut hash.
    /// Hash bisa kebetulan sama, jadi hasilnya selalu diperiksa lagi dengan jarak Damerau-Levenshtein.
    /// </summary>
    class TypoIndex
    {
        const int MinLength = 3;

        readonly List<string> words;
        readonly uint[] hashes;
        readonly int[] owners;

        public TypoIndex(List<string> words)
        {
            this.words = words;
            List<uint> h = new List<uint>(words.Count * 9); List<int> o = new List<int>(words.Count * 9);
            for (int n = 0; n < words.Count; n++)
            {
                if (words[n].Length < MinLength || !TextBuffer.IsPlainWord(words[n])) continue;
                h.Add(Hash(words[n], -1)); o.Add(n);
                for (int skip = 0; skip < words[n].Length; skip++) { h.Add(Hash(words[n], skip)); o.Add(n); }
            }
            hashes = h.ToArray(); owners = o.ToArray();
            Array.Sort(hashes, owners);
        }

        public int Size { get { return hashes.Length; } }

        /// <summary>Semua kata yang jaraknya tepat satu salah ketik dari typed.</summary>
        public List<string> Find(string typed)
        {
            HashSet<int> seen = new HashSet<int>();
            List<string> result = new List<string>();
            for (int skip = -1; skip < typed.Length; skip++)
            {
                uint hash = Hash(typed, skip);
                for (int i = FirstOf(hash); i < hashes.Length && hashes[i] == hash; i++)
                    if (seen.Add(owners[i]) && EditDistance.Damerau(typed, words[owners[i]]) == 1) result.Add(words[owners[i]]);
            }
            return result;
        }

        int FirstOf(uint hash)
        {
            int low = 0, high = hashes.Length;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (hashes[middle] < hash) low = middle + 1; else high = middle;
            }
            return low;
        }

        // FNV-1a, melewati satu huruf
        static uint Hash(string s, int skip)
        {
            uint h = 2166136261;
            unchecked { for (int i = 0; i < s.Length; i++) if (i != skip) h = (h ^ s[i]) * 16777619; }
            return h;
        }
    }
}
