using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KeyboardMelayang.Suggest
{
    class PersonalEntry
    {
        public string Key;              // yang diketik, huruf kecil
        public string Output;           // yang ditampilkan
        public bool Abbreviation;       // "tks = terima kasih"
    }

    /// <summary>Kamus pribadi: file teks biasa, satu kata per baris atau "singkatan = kepanjangan".</summary>
    class PersonalDictionary
    {
        const string Header = "# Kamus pribadi Keyboard Melayang\r\n# Tulis satu kata per baris, misalnya:\r\n#   Sudirman\r\n"
            + "# Atau singkatan = kepanjangan, misalnya:\r\n#   tks = terima kasih\r\n# Baris yang diawali # diabaikan. Simpan (Ctrl+S), langsung berlaku.\r\n\r\n";

        public readonly string FilePath;
        public readonly List<PersonalEntry> Entries = new List<PersonalEntry>();
        DateTime loadedAt = DateTime.MinValue;

        public PersonalDictionary(string path) { FilePath = path; }

        public int Count { get { return Entries.Count; } }

        /// <summary>Baca ulang kalau filenya berubah.</summary>
        public void Refresh()
        {
            try
            {
                DateTime changed = File.Exists(FilePath) ? File.GetLastWriteTimeUtc(FilePath) : DateTime.MinValue;
                if (changed == loadedAt) return;
                List<PersonalEntry> read = new List<PersonalEntry>();
                if (changed != DateTime.MinValue)
                    foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        PersonalEntry e = Parse(line);
                        if (e != null) read.Add(e);
                    }
                Entries.Clear(); Entries.AddRange(read); loadedAt = changed;
            }
            catch (IOException) { }                     // sedang disimpan Notepad: coba lagi nanti
            catch (UnauthorizedAccessException) { }
        }

        public static PersonalEntry Parse(string raw)
        {
            string line = raw.Trim();
            if (line == "" || line[0] == '#') return null;
            int eq = line.IndexOf('=');
            PersonalEntry e = new PersonalEntry();
            e.Abbreviation = eq >= 0;
            e.Key = (eq < 0 ? line : line.Substring(0, eq)).Trim().ToLowerInvariant();
            e.Output = (eq < 0 ? line : line.Substring(eq + 1)).Trim();
            return e.Output != "" && TextBuffer.IsToken(e.Key) ? e : null;
        }

        public bool Contains(string word)
        {
            foreach (PersonalEntry e in Entries) if (!e.Abbreviation && e.Key == word) return true;
            return false;
        }

        public void EnsureFile()
        {
            if (!File.Exists(FilePath)) File.WriteAllText(FilePath, Header, Encoding.UTF8);
        }

        /// <summary>true = baru ditambahkan, false = sudah ada.</summary>
        public bool Add(string word)
        {
            EnsureFile(); Refresh();
            if (Contains(word.ToLowerInvariant())) return false;
            string all = File.ReadAllText(FilePath, Encoding.UTF8);
            File.AppendAllText(FilePath, (all == "" || all.EndsWith("\n") ? "" : "\r\n") + word + "\r\n", Encoding.UTF8);
            loadedAt = DateTime.MinValue; Refresh();
            return true;
        }
    }
}
