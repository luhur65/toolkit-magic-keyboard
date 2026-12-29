using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using KeyboardMelayang.Focus;
using KeyboardMelayang.Input;
using KeyboardMelayang.Settings;
using KeyboardMelayang.Suggest;

namespace KeyboardMelayang.Tests
{
    /// <summary>Tes tanpa pustaka luar, supaya bisa dijalankan dengan compiler bawaan Windows (build.cmd).</summary>
    static class TestRunner
    {
        static int passed, failed;
        static string folder;

        static int Main()
        {
            folder = Path.Combine(Path.GetTempPath(), "KeyboardMelayang-tes-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                Run("Tebakan kata", GuessesWords);
                Run("Konteks kalimat", UsesContext);
                Run("Istilah dan huruf besar", HandlesTerms);
                Run("Kata yang sudah benar", KeepsCorrectWords);
                Run("Angka dan 3D", HandlesNumbers);
                Run("Huruf ganda yang hilang", FindsDoubleLetters);
                Run("Jarak Damerau-Levenshtein", MeasuresDistance);
                Run("Koreksi salah ketik", CorrectsTypos);
                Run("Tebak kata berikutnya", PredictsNextWord);
                Run("Belajar", Learns);
                Run("Kamus pribadi", ReadsPersonalDictionary);
                Run("Penyangga teks", TracksText);
                Run("Mode tahan+huruf", MapsHoldLayer);
                Run("Cek tombol", ChecksKeys);
                Run("Panel pencarian Windows", AvoidsShellPanel);
                Run("Pengaturan", RoundTripsSettings);
            }
            finally { Directory.Delete(folder, true); }
            Console.WriteLine("\n" + passed + " lolos, " + failed + " gagal");
            return failed == 0 ? 0 : 1;
        }

        static void Run(string name, Action test)
        {
            Console.WriteLine(name);
            try { test(); }
            catch (Exception e) { failed++; Console.WriteLine("  GAGAL: " + e); }
        }

        static void Equal(string what, object expected, object actual)
        {
            if (Equals(expected, actual)) { passed++; return; }
            failed++; Console.WriteLine("  GAGAL " + what + ": seharusnya '" + expected + "', ternyata '" + actual + "'");
        }

        static string NewFile() { return Path.Combine(folder, Guid.NewGuid().ToString("N") + ".txt"); }
        static Suggester NewSuggester() { return new Suggester(new PersonalDictionary(NewFile()), NewFile()); }
        static string First(Suggestions s) { return s.Items.Count > 0 ? s.Items[0] : ""; }

        // ---------- saran ----------
        static void GuessesWords()
        {
            Suggester s = NewSuggester();
            foreach (string c in new string[] { "aya saya", "uka suka", "ampai sampai", "eang sedang", "beok besok", "i di", "an dan", "ari dari",
                "kill skill", "earch search", "ownload download", "houl should", "goot Godot", "prite sprite", "atenya satenya", "iiolakan diidolakan" })
                Check(s, "sd", "", c);
            foreach (string c in new string[] { "sy saya", "krn karena" }) Equal(c, true, s.Find(c.Split(' ')[0], "aeiou", false, "").Items.Contains(c.Split(' ')[1]));
        }

        static void Check(Suggester s, string broken, string context, string pair)
        {
            string[] p = pair.Split(' ');
            Suggestions r = s.Find(p[0], broken, false, context);
            Equal((context + " " + p[0]).Trim(), p[1], First(r));
            Equal(p[0] + " langsung Tab", false, r.Weak);
        }

        static void UsesContext()
        {
            Suggester s = NewSuggester();
            Check(s, "sd", "sumber", "aya daya");
            Check(s, "sd", "basis", "ata data");
            Check(s, "sd", "", "ata atas");
            Check(s, "sd", "git", "a add");
            Check(s, "sd", "git", "tatu status");
            Check(s, "sd", "push origin", "mater master");
            Check(s, "sd", "", "mater master");
            Check(s, "sd", "docker compose", "own down");
            Check(s, "sd", "npm run", "ev dev");
            foreach (string c in new string[] { "c cd", "l ls", "uo sudo", "ocker Docker", "mkir mkdir", "p ps" }) Check(s, "sd", Suggester.CommandStart, c);
            Check(s, "sd", "cd", "rc src");
            Equal("c di luar terminal", 0, s.Find("c", "sd", false, "").Items.Count);
            Equal("add lazim sesudah git", true, s.IsCertainAfter("git", "add")); Equal("skill tidak", false, s.IsCertainAfter("git commit", "skill"));
            foreach (string t in new string[] { "", "$ ", "ls && ", "cat a | " }) { TextBuffer b = Typed(t + "c"); b.FindWord(); Equal("awal perintah '" + t + "'", true, b.AtCommandStart); }
            foreach (string t in new string[] { "git ", "cd src/", "echo a " }) { TextBuffer b = Typed(t + "c"); b.FindWord(); Equal("bukan awal '" + t + "'", false, b.AtCommandStart); }
            Equal("terminal VS Code", true, FocusInfo.IsTerminalClass("xterm-helper-textarea")); Equal("editor", false, FocusInfo.IsTerminalClass("tiptap ProseMirror"));
            Equal("a tanpa konteks", 0, s.Find("a", "sd", false, "").Items.Count);
        }

        static void HandlesTerms()
        {
            Suggester s = NewSuggester();
            Equal("AW", "AWS", First(s.Find("aw", "sd", true, "")));
            Equal("HCP", "DHCP", First(s.Find("hcp", "sd", true, "")));
            Equal("myql", "MySQL", First(s.Find("myql", "sd", false, "")));
        }

        static void KeepsCorrectWords()
        {
            Suggester s = NewSuggester();
            Suggestions r = s.Find("kamu", "sd", false, "");
            Equal("kamu", "kamus", First(r)); Equal("kamu hanya Ctrl+1", true, r.Weak);
            Equal("ini hanya Ctrl+1", true, s.Find("ini", "sd", false, "hal").Weak);
            Equal("buku tanpa saran", 0, s.Find("buku", "sd", false, "").Items.Count);
        }

        static void FindsDoubleLetters()
        {
            Suggester s = NewSuggester();
            Suggestions y = s.Find("y", "sd", false, "");
            Equal("y tidak mengganggu", 0, y.Items.Count); Equal("y punya sys", true, y.More.Contains("sys")); Equal("sys paling atas", "sys", y.More[0]);
            Equal("i tetap di", "di", First(s.Find("i", "sd", false, ""))); Equal("i punya sis", true, s.Find("i", "sd", false, "").More.Contains("sis"));
            Equal("c punya CSS", true, s.Find("c", "sd", false, "").More.Contains("CSS")); Equal("n punya DNS", true, s.Find("n", "sd", false, "").More.Contains("DNS"));
            Check(s, "sd", "import", "y sys"); Check(s, "sd", "", "ytem system"); Check(s, "sd", "", "ucce success");
            s.Learning.Add("", "sys");
            Equal("sesudah dipilih sekali", "sys", First(s.Find("y", "sd", false, "")));
            Suggestions all = s.Find("i", "sd", false, ""); int n = all.Items.Count + all.More.Count; all.Expand();
            Equal("daftar lengkap", n, all.Items.Count); Equal("paling banyak 9", true, n <= 9);
        }

        static void MeasuresDistance()
        {
            foreach (string c in new string[] { "saya saya 0", "sayq saya 1", "tidka tidak 1", "sayaa saya 1", "bsa bisa 1", "kitten sitting 3", "a abc 2" })
            {
                string[] p = c.Split(' ');
                Equal(p[0] + " ke " + p[1], int.Parse(p[2]), EditDistance.Damerau(p[0], p[1]));
                Equal(p[1] + " ke " + p[0], int.Parse(p[2]), EditDistance.Damerau(p[1], p[0]));
            }
            Equal("Q dan A bersebelahan", true, EditDistance.AreNeighbors('q', 'a')); Equal("Q dan P tidak", false, EditDistance.AreNeighbors('q', 'p'));
            Equal("tombol sebelah lebih lazim", true, EditDistance.Penalty("sayq", "saya") < EditDistance.Penalty("sayp", "saya"));
            Equal("tertukar lebih lazim daripada kurang", true, EditDistance.Penalty("tidka", "tidak") < EditDistance.Penalty("tdak", "tidak"));
        }

        static void CorrectsTypos()
        {
            Suggester s = NewSuggester();
            Equal("belum siap", 0, s.Correct("sayq", "").Items.Count);
            s.PrepareCorrection();
            foreach (string c in new string[] { "sayq saya", "tidka tidak", "sayaa saya", "dengna dengan", "membli membeli", "programm program", "bandunh bandung" })
            {
                Suggestions r = s.Correct(c.Split(' ')[0], "");
                Equal(c.Split(' ')[0], c.Split(' ')[1], First(r)); Equal("hanya Ctrl+1", true, r.Weak);
            }
            Equal("kata dikenal dibiarkan", 0, s.Correct("saya", "").Items.Count);
            Equal("terlalu pendek", 0, s.Correct("sya", "").Items.Count);
            Equal("nama dibiarkan", 0, s.Correct("zulkifli", "").Items.Count);
            s.Personal.Add("sayq");
            Equal("kamus pribadi dihormati", 0, s.Correct("sayq", "").Items.Count);
        }

        static void HandlesNumbers()
        {
            Suggester s = NewSuggester();
            Equal("asset 3", "3D", First(s.Find("3", "sd", false, "untuk asset")));
            Equal("asset untuk 3", "3D", First(s.Find("3", "sd", false, "asset untuk")));
            Equal("beli 3 tanpa saran", 0, s.Find("3", "sd", false, "saya beli").Items.Count);
            Equal("D tidak rusak", 0, s.Find("3", "s", false, "untuk asset").Items.Count);
            Equal("ha256", "SHA256", First(s.Find("ha256", "sd", false, "")));
            Equal("asset 3 langsung Tab", false, s.Find("3", "sd", false, "untuk asset").Weak);
            Equal("gambar 3 hanya Ctrl+1", true, s.Find("3", "sd", false, "lihat gambar").Weak);
            bool weak;
            Equal("3 design", "3D design", s.DimensionPhrase("3", "design", "sd", out weak)); Equal("3 design pasti", false, weak);
            Equal("3 gambar", "3D gambar", s.DimensionPhrase("3", "gambar", "sd", out weak)); Equal("3 gambar mungkin", true, weak);
            Equal("3 orang", null, s.DimensionPhrase("3", "orang", "sd", out weak));

            TextBuffer b = Typed("cari 3 design "); b.FindWord();
            Equal("angka sebelumnya", "3", b.NumberBefore);
            b.IncludeNumberBefore(); b.ReplaceWord("3D design");
            Equal("diganti sekaligus", "cari 3D design ", b.Content);
            b = Typed("harga 13 design"); b.FindWord(); Equal("13 bukan 3", null, b.NumberBefore);
            b = Typed("versi 1.3 design"); b.FindWord(); Equal("1.3 bukan 3", null, b.NumberBefore);
        }

        static void PredictsNextWord()
        {
            string file = NewFile();
            Suggester s = new Suggester(new PersonalDictionary(NewFile()), file);
            foreach (string c in new string[] { "terima kasih", "tanggung jawab", "rumah sakit", "amerika serikat", "sumber daya" })
                Equal(c, c.Split(' ')[1], First(s.Next(c.Split(' ')[0])));
            Suggestions r = s.Next("terima");
            Equal("tidak lewat Tab", true, r.Weak); Equal("ditandai kata berikutnya", true, r.IsNext); Equal("paling banyak tiga", true, r.Items.Count <= 3);
            Equal("tidak yakin", 0, s.Next("dan").Items.Count); Equal("tanpa konteks", 0, s.Next("").Items.Count); Equal("kata asing", 0, s.Next("zzqx").Items.Count);

            for (int i = 0; i < 2; i++) s.Learning.Add("makan", "bubur");
            Equal("dua kali belum kebiasaan", false, s.Next("makan").Items.Contains("bubur"));
            for (int i = 0; i < 3; i++) s.Learning.Add("makan", "bubur");
            Equal("kebiasaan", "bubur", First(s.Next("makan")));
            for (int i = 0; i < 5; i++) s.Learning.Add("makan", "porno");
            Equal("kata tersembunyi", false, s.Next("makan").Items.Contains("porno"));
            s.Learning.Save();
            Equal("diingat", "bubur", First(new Suggester(s.Personal, file).Next("makan")));
            s.Personal.Add("Sudirman");
            for (int i = 0; i < 5; i++) s.Learning.Add("jalan", "sudirman");
            Equal("penulisan kamus pribadi", "Sudirman", First(s.Next("jalan")));

            TextBuffer b = Typed("ucapkan terima"); b.FindWord(); Equal("belum spasi", false, b.AwaitsNextWord);
            b = Typed("ucapkan terima "); b.FindWord(); Equal("sesudah spasi", true, b.AwaitsNextWord); Equal("konteks berikutnya", "ucapkan terima", b.NextContext);
            Replacement p = b.AppendWord("kasih");
            Equal("yang diketik", "kasih", p.Insert); Equal("tidak menghapus", 0, p.Backspaces + p.MoveRight); Equal("hasilnya", "ucapkan terima kasih", b.Content);
            b = Typed("selesai. "); b.FindWord(); Equal("sesudah titik", false, b.AwaitsNextWord);
            b = new TextBuffer(); b.Seed("ucapkan terima ", "", false); b.FindWord(); Equal("hanya diklik", false, b.AwaitsNextWord);
        }

        static void Learns()
        {
            PersonalDictionary personal = new PersonalDictionary(NewFile());
            string file = NewFile();
            Suggester s = new Suggester(personal, file);
            for (int i = 0; i < 3; i++) s.Learning.Add("saya buka", "kamus");
            Equal("sesudah belajar", false, s.Find("kamu", "sd", false, "saya buka").Weak);
            Equal("konteks lain tidak ikut", true, s.Find("kamu", "sd", false, "aku cinta").Weak);
            s.Learning.Add("", "zzrahasia");
            s.Learning.Save();
            string saved = File.ReadAllText(file);
            Equal("tersimpan", true, saved.Contains("saya\tbuka\tkamus\t3"));
            Equal("kata tak dikenal tidak disimpan", false, saved.Contains("zzrahasia"));
            Equal("terbaca lagi", false, new Suggester(personal, file).Find("kamu", "sd", false, "saya buka").Weak);

            File.WriteAllText(file, "saya\tbuka\tkamus\r\nsaya\tbuka\tkamus\r\n");     // format v10
            s = new Suggester(personal, file); s.Load(); s.Learning.Save();
            Equal("format lama diringkas", true, File.ReadAllText(file).Contains("saya\tbuka\tkamus\t2"));
            s.Learning.Clear();
            Equal("dihapus", false, File.Exists(file));
        }

        static void ReadsPersonalDictionary()
        {
            PersonalDictionary p = new PersonalDictionary(NewFile());
            Equal("kata baru", true, p.Add("Sudirman")); Equal("kata kembar", false, p.Add("sudirman"));
            File.AppendAllText(p.FilePath, "# komentar\r\ntks = terima kasih\r\na-b!\r\n");
            File.SetLastWriteTimeUtc(p.FilePath, DateTime.UtcNow.AddSeconds(5));
            p.Refresh();
            Equal("jumlah", 2, p.Count);
            Suggester s = new Suggester(p, NewFile());
            Equal("nama", "Sudirman", First(s.Find("uirman", "sd", false, "")));
            Equal("singkatan", "terima kasih", First(s.Find("tk", "sd", false, "")));
        }

        // ---------- teks ----------
        static TextBuffer Typed(string text) { TextBuffer b = new TextBuffer(); foreach (char c in text) b.Insert(c); return b; }

        static void TracksText()
        {
            TextBuffer b = Typed("aku uka "); b.FindWord();
            Equal("kata", "uka", b.Word); Equal("spasi", " ", b.Tail); Equal("konteks", "aku", b.Context);
            Replacement r = b.ReplaceWord("suka");
            Equal("hapus mundur", 4, r.Backspaces); Equal("ketik", "suka ", r.Insert); Equal("isi", "aku suka ", b.Content);

            b = Typed("aya mau"); for (int i = 0; i < 4; i++) b.MoveLeft(); b.FindWord();
            Equal("kembali ke kata lama", "aya", b.Word);
            r = b.ReplaceWord("saya");
            Equal("kata lain tidak berubah", "saya mau", b.Content); Equal("bukan di ujung", false, r.AtTypingEnd);

            b = Typed("apa? aya"); b.FindWord(); Equal("tidak melintasi kalimat", "", b.Context);
            b = Typed("abc1aya"); b.FindWord(); Equal("campur angka tanpa saran", 0, NewSuggester().Find(b.Word, "sd", false, "").Items.Count);
            b = new TextBuffer(); b.Seed("baris satu\nkemarin a", "ya pergi", false); b.FindWord();
            Equal("dibaca dari aplikasi", "aya", b.Word); Equal("satu baris saja", "kemarin aya pergi", b.Content);

            string word, context;
            b = Typed("aku suka ");
            Equal("kata selesai", true, b.TakeFinishedWord(out word, out context)); Equal("katanya", "suka", word); Equal("konteksnya", "aku", context);
            Equal("sekali saja", false, b.TakeFinishedWord(out word, out context));
        }

        // ---------- tombol ----------
        static void MapsHoldLayer()
        {
            List<Key> keys = KeyLayout.Build();
            Dictionary<string, int> marks = new Dictionary<string, int>(); marks["s"] = 0x77; marks["d"] = 0x78;
            HoldLayer h = new HoldLayer(marks); h.Mode = HoldKey.RightAlt; h.Rebuild(keys);
            Key k;
            Equal("W ada", true, h.TryGetTarget('W', out k)); Equal("W = S", "s", k.Id);
            Equal("E ada", true, h.TryGetTarget('E', out k)); Equal("E = D", "d", k.Id);
            Equal("Alt kanan", VKey.RightAlt, h.Vk);
            h.Mode = HoldKey.CapsLock; Equal("CapsLock", VKey.Caps, h.Vk);
            marks["Caps"] = 0; Equal("CapsLock rusak", VKey.RightAlt, h.Vk);
        }

        static void ChecksKeys()
        {
            List<Key> keys = KeyLayout.Build();
            KeyCheck c = new KeyCheck(keys); c.Start();
            foreach (Key k in keys)
            {
                if (!KeyCheck.Applies(k) || k.Id == "s") continue;
                int vk = k.Vk == VKey.Shift ? VKey.RightShift : k.Vk;       // Shift kanan juga dihitung
                c.Press(vk); c.Press(vk); c.Release(vk);                    // ditahan = tetap satu kali
                Equal(k.Id + " ditahan", 1, c.HitsOf(k));
                c.Press(vk); c.Release(vk);
            }
            Equal("yang rusak", 1, c.Missing().Count); Equal("namanya", "s", c.Missing()[0].Id);
            Equal("tidak perlu kepastian", false, c.NeedsConfirmation());
        }

        static void AvoidsShellPanel()
        {
            Size s = new Size(110, 104); Rectangle none = Rectangle.Empty;
            Rectangle area = new Rectangle(0, 0, 1366, 728), left = Rectangle.FromLTRB(48, 88, 808, 768), line = new Rectangle(122, 740, 1, 20);
            Equal("Windows 10: di samping kanan", new Point(814, 624), ShellPanel.Beside(s, line, left, area, none));
            Rectangle box = new Rectangle(638, 432, 720, 288);
            Point p = ShellPanel.Beside(s, line, left, area, box);
            Equal("tidak menutupi kotak keyboard", false, box.IntersectsWith(new Rectangle(p, s))); Equal("tetap di luar panel", false, left.IntersectsWith(new Rectangle(p, s)));

            Rectangle wide = new Rectangle(0, 0, 1920, 1032), middle = Rectangle.FromLTRB(560, 280, 1360, 1020), top = new Rectangle(660, 310, 1, 20);
            Equal("Windows 11: tepat di atas panel", new Point(660, 170), ShellPanel.Beside(s, top, middle, wide, none));
            Rectangle small = new Rectangle(0, 0, 1024, 720);
            p = ShellPanel.Beside(s, new Rectangle(224, 80, 1, 20), Rectangle.FromLTRB(150, 26, 1000, 720), small, none);
            Equal("layar sempit: sisi kiri", new Point(34, 80), p);
            p = ShellPanel.Beside(s, line, small, small, none);
            Equal("tidak muat: tetap di layar", true, small.Contains(new Rectangle(p, s)));
        }

        static void RoundTripsSettings()
        {
            Predicate<string> anyId = delegate(string id) { return id != "palsu"; };
            UserSettings a = new UserSettings(), b = new UserSettings();
            a.Location = new Point(10, 20); a.FullSize = new Size(720, 288); a.MiniSize = new Size(324, 93); a.Mini = true; a.Auto = false;
            a.Corner = 2; a.OpacityPercent = 80; a.Hold = HoldKey.CapsLock; a.HoldChosenByUser = true; a.Learning = false; a.Correct = false; a.Next = false; a.Marks["s"] = 0x77;
            string file = NewFile();
            Equal("belum ada file", false, b.Load(file, anyId));
            a.Save(file);
            Equal("terbaca", true, b.Load(file, anyId));
            Equal("posisi", a.Location, b.Location); Equal("mini", true, b.Mini); Equal("auto", false, b.Auto); Equal("sudut", 2, b.Corner);
            Equal("transparansi", 80, b.OpacityPercent); Equal("tahan", HoldKey.CapsLock, b.Hold); Equal("belajar", false, b.Learning); Equal("koreksi", false, b.Correct); Equal("tebak", false, b.Next); Equal("tanda", 0x77, b.Marks["s"]);
            b.ReadLine("mark\tpalsu\t1", anyId); b.ReadLine("rusak", anyId); b.ReadLine("corner\tabc\t0", anyId);
            Equal("baris rusak diabaikan", 1, b.Marks.Count); Equal("sudut tetap", 2, b.Corner);
        }
    }
}
