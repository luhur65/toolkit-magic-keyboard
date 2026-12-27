using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KeyboardMelayang.Suggest
{
    /// <summary>
    /// Hasil belajar: berapa kali sebuah kata dipakai sesudah dua kata sebelumnya.
    /// Hanya disimpan di komputer ini. Kata yang tidak dikenal program tidak pernah dicatat (lihat isKnown).
    /// </summary>
    class LearningStore
    {
        const int MaxEntries = 20000;

        public bool Enabled = true;
        readonly string path;
        readonly Predicate<string> isKnown;
        readonly Dictionary<string, int> triples = new Dictionary<string, int>();       // "p2|p1|kata"
        readonly Dictionary<string, int> words = new Dictionary<string, int>();
        readonly Dictionary<string, int> pairs = new Dictionary<string, int>();         // "p1|kata"
        readonly Dictionary<string, int> pairTotals = new Dictionary<string, int>();
        readonly Dictionary<string, int> tripleTotals = new Dictionary<string, int>();
        int total;
        bool dirty;

        public LearningStore(string path, Predicate<string> isKnown) { this.path = path; this.isKnown = isKnown; }

        public void Add(string context, string word)
        {
            word = word.ToLowerInvariant();
            if (!Enabled || !isKnown(word)) return;
            string p2, p1;
            SplitContext(context, out p2, out p1);
            Count(isKnown(p1) && isKnown(p2) ? p2 : "", isKnown(p1) ? p1 : "", word, 1);
            dirty = true;
        }

        /// <summary>Geser peluang dasar p menurut kebiasaan pengguna.</summary>
        public double AdjustWord(double p, string word) { return (500 * p + Counter.Get(words, word)) / (500 + total); }

        public double AdjustContext(double p, string p2, string p1, string word) { return AdjustContext(p, p2, p1, word, 3, 2); }

        /// <param name="pairTrust">berapa kali pemakaian yang sebanding dengan p; makin besar, makin lambat terpengaruh kebiasaan</param>
        /// <param name="tripleTrust">sama, untuk konteks dua kata</param>
        public double AdjustContext(double p, string p2, string p1, string word, double pairTrust, double tripleTrust)
        {
            if (p1 == "") return p;
            p = (pairTrust * p + Counter.Get(pairs, p1 + "|" + word)) / (pairTrust + Counter.Get(pairTotals, p1));
            if (p2 == "") return p;
            return (tripleTrust * p + Counter.Get(triples, p2 + "|" + p1 + "|" + word)) / (tripleTrust + Counter.Get(tripleTotals, p2 + "|" + p1));
        }

        /// <summary>Kata yang sudah dipakai minimal "times" kali sesudah p1. Sekali saja belum tentu kebiasaan.</summary>
        public List<string> WordsAfter(string p1, int times)
        {
            List<string> result = new List<string>();
            if (Counter.Get(pairTotals, p1) < times) return result;
            string start = p1 + "|";
            foreach (KeyValuePair<string, int> pair in pairs)
                if (pair.Value >= times && pair.Key.StartsWith(start, StringComparison.Ordinal)) result.Add(pair.Key.Substring(start.Length));
            return result;
        }

        public static void SplitContext(string context, out string p2, out string p1)
        {
            p1 = ""; p2 = "";
            if (string.IsNullOrEmpty(context)) return;
            string[] a = context.Split(' ');
            p1 = a[a.Length - 1];
            if (a.Length > 1) p2 = a[a.Length - 2];
        }

        void Count(string p2, string p1, string word, int by)
        {
            Counter.Add(triples, p2 + "|" + p1 + "|" + word, by);
            Counter.Add(words, word, by); total += by;
            if (p1 == "") return;
            Counter.Add(pairs, p1 + "|" + word, by); Counter.Add(pairTotals, p1, by);
            if (p2 != "") Counter.Add(tripleTotals, p2 + "|" + p1, by);
        }

        void Reset() { triples.Clear(); words.Clear(); pairs.Clear(); pairTotals.Clear(); tripleTotals.Clear(); total = 0; }

        public void Load()
        {
            try
            {
                if (!File.Exists(path)) return;
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string[] a = line.Split('\t');              // tiga kolom = format v10, empat kolom = dengan jumlah
                    int n = 1;
                    if (a.Length < 3 || !isKnown(a[2]) || (a.Length > 3 && (!int.TryParse(a[3], out n) || n < 1))) continue;
                    string p1 = isKnown(a[1]) ? a[1] : "", p2 = p1 != "" && isKnown(a[0]) ? a[0] : "";
                    Count(p2, p1, a[2], n);
                    if (a.Length == 3) dirty = true;            // tulis ulang ke bentuk ringkas
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Dipanggil berkala dan saat program ditutup. Jumlah entri dibatasi supaya file tidak membesar terus.</summary>
        public void Save()
        {
            if (!dirty) return;
            dirty = false;
            try
            {
                List<KeyValuePair<string, int>> l = new List<KeyValuePair<string, int>>(triples);
                l.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return b.Value.CompareTo(a.Value); });
                if (l.Count > MaxEntries)
                {
                    int keep = MaxEntries * 3 / 4;
                    l.RemoveRange(keep, l.Count - keep);
                    Reset();
                    foreach (KeyValuePair<string, int> t in l) { string[] p = t.Key.Split('|'); Count(p[0], p[1], p[2], t.Value); }
                }
                StringBuilder o = new StringBuilder();
                foreach (KeyValuePair<string, int> t in l) o.Append(t.Key.Replace('|', '\t')).Append('\t').Append(t.Value).Append("\r\n");
                string temp = path + ".tmp";
                File.WriteAllText(temp, o.ToString(), Encoding.UTF8);
                File.Copy(temp, path, true); File.Delete(temp);
            }
            catch (IOException) { dirty = true; }
            catch (UnauthorizedAccessException) { }
        }

        public void Clear()
        {
            Reset(); dirty = false;
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
