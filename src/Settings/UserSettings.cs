using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using KeyboardMelayang.Input;

namespace KeyboardMelayang.Settings
{
    /// <summary>
    /// Pengaturan pengguna, satu per baris: "nama TAB nilai TAB nilai".
    /// Formatnya sama dengan versi satu-file, jadi pengaturan lama langsung terbaca.
    /// </summary>
    class UserSettings
    {
        public Point Location;
        public Size FullSize, MiniSize;
        public bool Mini, Auto = true, Suggest = true, Learning = true, Correct = true, Next = true;
        public int OpacityPercent = 100;
        public int Corner;                                      // 0 kanan bawah, 1 kiri bawah, 2 kiri atas, 3 kanan atas, -1 bebas
        public HoldKey Hold; public bool HoldChosenByUser;
        public readonly Dictionary<string, int> Marks = new Dictionary<string, int>();     // id tombol rusak -> kode penggantinya (0 = belum ada)

        /// <summary>false kalau file belum ada, artinya program baru pertama kali dibuka.</summary>
        public bool Load(string path, Predicate<string> isKeyId)
        {
            try
            {
                if (!File.Exists(path)) return false;
                foreach (string line in File.ReadAllLines(path)) ReadLine(line, isKeyId);
                if (Marks.Count == 0) Mini = false;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return true;
        }

        public void ReadLine(string line, Predicate<string> isKeyId)
        {
            string[] p = line.Split('\t');
            int a, b;
            if (p.Length != 3 || !int.TryParse(p[2], out b)) return;
            if (p[0] == "mark") { if (isKeyId(p[1])) Marks[p[1]] = Clamp(b, 0, 254); return; }
            if (!int.TryParse(p[1], out a)) return;
            switch (p[0])
            {
                case "pos": Location = new Point(a, b); break;
                case "full": FullSize = new Size(Math.Max(480, a), Math.Max(190, b)); break;
                case "mini": MiniSize = new Size(Math.Max(220, a), Math.Max(70, b)); break;
                case "mode": Mini = a == 1; OpacityPercent = Clamp(b, 55, 100); break;
                case "auto2": Auto = a == 1; break;
                case "corner": Corner = Clamp(a, -1, 3); break;
                case "saran": Suggest = a == 1; break;
                case "koreksi": Correct = a == 1; break;
                case "tebak": Next = a == 1; break;
                case "belajar": Learning = a == 1; break;
                case "layer":
                    HoldChosenByUser = b == 1;
                    Hold = a == 1 && !HoldChosenByUser ? HoldKey.RightAlt : (HoldKey)Clamp(a, 0, 2);
                    break;
            }
        }

        public void Save(string path)
        {
            List<string> o = new List<string>();
            o.Add("pos\t" + Location.X + "\t" + Location.Y);
            o.Add("full\t" + FullSize.Width + "\t" + FullSize.Height);
            o.Add("mini\t" + MiniSize.Width + "\t" + MiniSize.Height);
            o.Add("mode\t" + Flag(Mini) + "\t" + OpacityPercent);
            o.Add("auto2\t" + Flag(Auto) + "\t0");
            o.Add("corner\t" + Corner + "\t0");
            o.Add("layer\t" + (int)Hold + "\t" + Flag(HoldChosenByUser));
            o.Add("belajar\t" + Flag(Learning) + "\t0");
            o.Add("koreksi\t" + Flag(Correct) + "\t0");
            o.Add("tebak\t" + Flag(Next) + "\t0");
            o.Add("saran\t" + Flag(Suggest) + "\t0");
            foreach (KeyValuePair<string, int> m in Marks) o.Add("mark\t" + m.Key + "\t" + m.Value);
            try { File.WriteAllLines(path, o.ToArray()); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        static int Flag(bool b) { return b ? 1 : 0; }
        static int Clamp(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
    }
}
