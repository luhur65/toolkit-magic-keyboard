using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using KeyboardMelayang.Focus;
using KeyboardMelayang.Input;
using KeyboardMelayang.Interop;
using KeyboardMelayang.Suggest;
using Timer = System.Windows.Forms.Timer;

namespace KeyboardMelayang.UI
{
    // Saran kata: mengikuti ketikan, menampilkan tebakan, mengganti kata, dan mengumpulkan kata baru.
    partial class KeyboardForm
    {
        const string KbbiUrl = "https://kbbi.kemendikdasmen.go.id/entri/";
        const int NewWordRepeats = 3, OfferMinutes = 3;

        readonly TextBuffer typed = new TextBuffer();
        Suggestions found = new Suggestions();
        string numberPhrase;                                    // "3D design" kalau sedang ditawarkan
        string nextDismissed = "";                              // sesudah kata ini, tebakan kata berikutnya ditutup
        string dismissed = "";                                  // kata yang sarannya ditutup atau baru diterima
        bool guessQueued, inPassword, inTerminal, correctionRequested;
        DateTime focusCheckedAt = DateTime.MinValue;
        IntPtr typingWindow = IntPtr.Zero;
        int edits, seedEdits, caretRequest;                     // jawaban CaretReader hanya dipakai kalau belum ada ketikan baru
        CaretInfo caret = new CaretInfo();
        readonly Timer caretTimeout = new Timer();              // aplikasi tidak menjawab: pakai perkiraan posisi

        readonly Dictionary<string, int> unknownWords = new Dictionary<string, int>();  // hanya di memori sampai pengguna klik +
        string offeredWord = ""; DateTime offeredAt;

        string BrokenLetters()
        {
            string s = "";
            foreach (string id in marks.Keys) if (id.Length == 1 && id[0] >= 'a' && id[0] <= 'z') s += id;
            return s;
        }

        bool ReadsTyping { get { return settings.Suggest && (settings.Correct || settings.Next || BrokenLetters() != ""); } }
        bool Guessing { get { return keyHook.Active && ReadsTyping; } }

        // Kosakatanya sudah dimuat saat ini dipanggil, jadi thread ini hanya membaca.
        void PrepareCorrectionInBackground()
        {
            if (correctionRequested || !settings.Correct) return;
            correctionRequested = true;
            Thread t = new Thread(delegate()
            {
                try { suggester.PrepareCorrection(); }
                catch (Exception e) { probe.Write("koreksi salah ketik tidak tersedia: " + e.GetType().Name); }
            });
            t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }

        // ---------- mengikuti ketikan ----------
        void ForgetText() { edits++; typed.Clear(); dismissed = ""; HidePopup(); }

        // Kursor pindah: baca kata di posisi barunya supaya saran untuk kata yang terlewat muncul lagi.
        void ReadTextAgain()
        {
            ForgetText();
            if (Guessing) { seedEdits = edits; caretRequest = caretReader.Request(true); }
        }

        void ForgetIfWindowChanged()
        {
            IntPtr window = Native.GetForegroundWindow();
            if (window == typingWindow) return;
            bool samePanel = ShellPanel.Is(window) && ShellPanel.Is(typingWindow);      // mengetik di menu Start langsung pindah ke Pencarian, teksnya ikut
            typingWindow = window; caret = new CaretInfo();
            if (!samePanel) ForgetText();
        }

        // Fokus bisa pindah tanpa klik: halaman berganti sesudah login, atau terminal dibuka dengan pintasan.
        // Jadi jenis kolomnya diperiksa lagi setiap mulai mengetik, dan selama dikira kolom password.
        void RecheckFocus()
        {
            bool starting = typed.Content == "";
            if ((!starting && !inPassword) || clickPending || (DateTime.Now - focusCheckedAt).TotalSeconds < 1) return;
            focusCheckedAt = DateTime.Now;
            probe.Request();
        }

        // true = tombol dipakai untuk memilih saran, jadi tidak diteruskan
        bool TrackTyping(int vk)
        {
            ForgetIfWindowChanged();
            RecheckFocus();
            if (swallowed.Contains(vk)) return true;            // tombolnya masih ditahan
            bool shift = KeyEvents.IsDown(VKey.Shift), ctrl = KeyEvents.IsDown(VKey.Ctrl), alt = KeyEvents.IsDown(VKey.Alt);
            if (HandleSuggestionKey(vk, shift, ctrl, alt)) return true;
            if (ctrl || alt || KeyEvents.IsWinDown)
            {
                // Ctrl+panah, Ctrl+Backspace, Ctrl+Z, Ctrl+V: isi atau posisi berubah, baca ulang
                if (ctrl && !shift && (vk == VKey.Backspace || (vk >= VKey.End && vk <= VKey.Down) || vk == VKey.Z || vk == VKey.V)) ReadTextAgain(); else ForgetText();
                return false;
            }
            if (ApplyKey(vk, shift)) QueueGuess();
            return false;
        }

        bool HandleSuggestionKey(int vk, bool shift, bool ctrl, bool alt)
        {
            bool number = ctrl && vk >= VKey.D0 && vk <= VKey.D9;
            if (guessQueued && (vk == VKey.Tab || vk == VKey.Escape || number)) Guess();        // ditekan sebelum saran sempat tampil
            if (shift || alt) return false;
            if (number && vk == VKey.D0 && CanShowMore) { swallowed.Add(vk); Post(ShowMore); return true; }
            if (found.Items.Count == 0) return false;
            if (number && vk != VKey.D0 && vk - VKey.D1 < found.Items.Count) { swallowed.Add(vk); Post(delegate { Accept(vk - VKey.D1); }); return true; }
            if (ctrl || KeyEvents.IsWinDown) return false;
            if (vk == VKey.Tab && !found.Weak) { swallowed.Add(vk); Post(delegate { Accept(0); }); return true; }
            if (vk != VKey.Escape) return false;
            bool strong = !found.Weak;
            if (found.IsNext) nextDismissed = typed.Word; else dismissed = typed.Word;
            HidePopup();
            return strong;
        }

        // false = tidak perlu menebak sesudah tombol ini
        bool ApplyKey(int vk, bool shift)
        {
            if (VKey.IsLetter(vk)) InsertCharacter(shift != KeyEvents.IsCapsOn ? (char)vk : (char)(vk + 32));
            else if (VKey.IsDigit(vk)) InsertCharacter(!shift || vk > VKey.D9 ? VKey.DigitOf(vk) : vk == VKey.D1 ? '!' : '#');
            else if (vk == VKey.Space) InsertCharacter(' ');
            else if (vk == VKey.Comma || vk == VKey.Period) InsertCharacter(shift ? '#' : vk == VKey.Comma ? ',' : '.');
            else if (VKey.IsSymbol(vk)) InsertCharacter(vk == VKey.Minus ? (shift ? '_' : '-') : vk == VKey.Slash && shift ? '?' : '#');
            else if (vk >= VKey.PageUp && vk <= VKey.Down && shift) { ForgetText(); return false; }                 // sedang memblok teks
            else if (vk == VKey.Backspace || vk == VKey.Delete || (vk >= VKey.PageUp && vk <= VKey.Down))
            {
                bool known = vk == VKey.Backspace ? typed.Backspace() : vk == VKey.Delete ? typed.Delete()
                    : vk == VKey.Left ? typed.MoveLeft() : vk == VKey.Right && typed.MoveRight();
                if (!known) { ReadTextAgain(); return false; }
            }
            else
            {
                if (vk == VKey.Enter) LearnFinishedWord();
                ForgetText();
                if (vk == VKey.Tab || vk == VKey.Enter) probe.Request();        // pindah kolom: cek apakah kolom password
                return false;
            }
            return true;
        }

        // Karakter yang kita kirim sendiri (klik di kotak atau tombol pengganti)
        void TrackCharacter(char c)
        {
            ForgetIfWindowChanged();
            InsertCharacter(char.IsLetterOrDigit(c) || ",._-!?".IndexOf(c) >= 0 ? c : '#');
            QueueGuess();
        }

        void InsertCharacter(char c)
        {
            if (typed.StartsNewWord(c)) LearnFinishedWord();
            typed.Insert(c);
        }

        // ---------- belajar dan kata baru ----------
        void LearnFinishedWord()
        {
            string word, context;
            if (!suggester.Learning.Enabled || inPassword || !Guessing || !typed.TakeFinishedWord(out word, out context)) return;
            if (!TextBuffer.IsPlainWord(word)) return;          // campuran angka: bukan kosakata
            string broken = BrokenLetters();
            Post(delegate
            {
                bool known = suggester.IsKnown(word);
                if (known && word.IndexOfAny(broken.ToCharArray()) >= 0) { suggester.Learning.Add(context, word); return; }
                // Menebak kata berikutnya perlu tahu urutan semua kata, bukan hanya yang mengandung huruf rusak.
                if (known && settings.Next) { suggester.Learning.Add(context, word); return; }
                if (known && !suggester.IsCommon(word)) return;
                bool hasAlternative = suggester.Find(word, broken, false, context).Items.Count > 0;
                if (known && hasAlternative) suggester.Learning.Add(context, word);     // sering tertukar: "kamu" / "kamus"
                if (!known && !hasAlternative) NoticeUnknown(word);
            });
        }

        void NoticeUnknown(string word)
        {
            if (word.Length < 4 || unknownWords.Count > 2000) return;
            Counter.Add(unknownWords, word, 1);
            if (unknownWords[word] != NewWordRepeats) return;   // ditawarkan sekali saja
            Offer(word); Say("Kata baru '" + word + "': klik + untuk simpan", 6);
        }

        // Kata yang ditawarkan untuk disimpan: habis dicek di KBBI, atau kata baru yang sering diketik.
        string OfferedWord { get { if ((DateTime.Now - offeredAt).TotalMinutes > OfferMinutes) offeredWord = ""; return offeredWord; } }
        void Offer(string word) { offeredWord = word; offeredAt = DateTime.Now; }

        string OfferedOrCurrentWord()
        {
            if (OfferedWord != "") return offeredWord;
            if (!Guessing) return "";
            typed.FindWord();
            return typed.Word;
        }

        // Tombol +: simpan kata ke kamus pribadi
        void AddWord()
        {
            if (!Guessing) { Say("Nyalakan Saran dulu."); return; }
            string word = OfferedOrCurrentWord();
            if (word.Length < 2) { Say("Taruh kursor di sebuah kata dulu."); return; }
            try
            {
                Say("'" + word + "' " + (personal.Add(word) ? "masuk kamus pribadi (" + personal.Count + " kata)." : "sudah ada di kamus."));
                dismissed = typed.Word; HidePopup();
            }
            catch (Exception) { Say("Kamus tidak bisa ditulis."); }
            offeredWord = "";
        }

        // Tombol KBBI: buka entri kata itu di situs resmi untuk dicek ejaannya. Hanya jalan kalau diklik.
        void CheckKbbi()
        {
            string word = OfferedOrCurrentWord();
            if (word.Length < 2) { Say("Taruh kursor di sebuah kata dulu."); return; }
            Offer(word);
            try { Process.Start(KbbiUrl + word.ToLowerInvariant()); Say("Kalau ejaannya benar, klik + untuk simpan '" + word + "'", 10); }
            catch (Exception) { Say("Browser tidak bisa dibuka."); }
        }

        void OpenPersonalDictionary()
        {
            try { personal.EnsureFile(); Process.Start("notepad.exe", "\"" + personal.FilePath + "\""); }
            catch (Exception) { Say("Kamus tidak bisa dibuka."); }
        }

        // ---------- menebak dan menampilkan ----------
        void QueueGuess()
        {
            edits++; found = new Suggestions();
            if (!guessQueued) { guessQueued = true; Post(ShowGuess); }
        }

        void Guess()
        {
            found = new Suggestions(); numberPhrase = null;
            typed.FindWord();
            string word = typed.Word;
            if (word != dismissed) dismissed = "";
            if (word != nextDismissed) nextDismissed = "";
            if (word == "" || inPassword || !Guessing) return;
            if (dismissed == "") GuessWord(word);               // memperbaiki kata yang baru diketik selalu didahulukan
            if (found.Items.Count == 0 && nextDismissed == "" && settings.Next && !inTerminal && typed.AwaitsNextWord) GuessNextWord();
        }

        // "terima " -> "kasih"
        void GuessNextWord()
        {
            Suggestions next = suggester.Next(typed.NextContext);
            if (next.Items.Count == 0) return;                  // found.More tetap bisa diminta
            found = next;
            if (KeyEvents.IsCapsOn) for (int i = 0; i < next.Items.Count; i++) next.Items[i] = next.Items[i].ToUpperInvariant();
        }

        void GuessWord(string word)
        {
            bool allCaps = word.Length > 1 && word == word.ToUpperInvariant();
            string context = inTerminal && typed.AtCommandStart ? Suggester.CommandStart : typed.Context;
            found = suggester.Find(word.ToLowerInvariant(), BrokenLetters(), allCaps, context);
            // Di terminal, Tab dipakai untuk melengkapi nama file. Hanya perintah yang jelas yang boleh memakainya; sisanya Ctrl+1.
            if (inTerminal && found.Items.Count > 0 && !suggester.IsCertainAfter(context, found.Items[0])) found.Weak = true;
            if (found.Items.Count == 0 && CanCorrect(word)) found = suggester.Correct(word.ToLowerInvariant(), context);
            bool lowerCase = inTerminal && word == word.ToLowerInvariant();         // perintah: "docker", bukan "Docker"
            foreach (List<string> list in new List<string>[] { found.Items, found.More })
                for (int i = 0; i < list.Count; i++) list[i] = lowerCase ? list[i].ToLowerInvariant() : MatchCase(list[i], word, allCaps);
            // Satu huruf yang sudah diikuti spasi ("y ") hampir pasti sisa sebuah kata: tawarkan kemungkinan yang jarang juga.
            if (word.Length == 1 && typed.Tail == " " && found.Items.Count == 0) { ShowFirstRare(); }
            OfferNumberPhrase(word);
        }

        // "3 design" -> "3D design", juga kalau katanya sendiri kehilangan huruf: "3 eign".
        void OfferNumberPhrase(string word)
        {
            bool ambiguous;
            string number = typed.NumberBefore, broken = BrokenLetters();
            numberPhrase = suggester.DimensionPhrase(number, word, broken, out ambiguous);
            for (int i = 0; i < found.Items.Count && numberPhrase == null; i++) numberPhrase = suggester.DimensionPhrase(number, found.Items[i], broken, out ambiguous);
            if (numberPhrase == null) return;
            if (!ambiguous) { found.Items.Insert(0, numberPhrase); found.Weak = false; }
            else { found.Weak |= found.Items.Count == 0; found.Items.Add(numberPhrase); }       // jangan menggeser saran utama
            if (found.Items.Count > 3) found.Items.RemoveAt(ambiguous ? 2 : 3);
        }

        // Koreksi salah ketik baru ditawarkan setelah katanya selesai, supaya tidak muncul di tengah mengetik.
        // Tidak di terminal (nama file), dan tidak lagi untuk kata yang berkali-kali dibiarkan.
        bool CanCorrect(string word)
        {
            return settings.Correct && !inTerminal && typed.WordIsFinished && Counter.Get(unknownWords, word.ToLowerInvariant()) < NewWordRepeats;
        }

        void ShowFirstRare()
        {
            int n = Math.Min(3, found.More.Count);
            found.Items.AddRange(found.More.GetRange(0, n)); found.More.RemoveRange(0, n); found.Weak = true;
        }

        // Kata sangat pendek boleh meminta daftar walau belum ada saran yang tampil, misalnya "y" untuk "sys".
        bool CanShowMore { get { return found.More.Count > 0 && (found.Items.Count > 0 || typed.Word.Length <= 2); } }

        void ShowMore()
        {
            if (!CanShowMore) return;
            if (found.Items.Count == 0) found.Weak = true;
            found.Expand();
            ShowPopup();
        }

        static string MatchCase(string suggestion, string word, bool allCaps)
        {
            if (suggestion != suggestion.ToLowerInvariant()) return suggestion;     // "MySQL" atau nama dibiarkan apa adanya
            return allCaps ? suggestion.ToUpperInvariant() : char.IsUpper(word[0]) ? char.ToUpper(suggestion[0]) + suggestion.Substring(1) : suggestion;
        }

        void ShowGuess()
        {
            guessQueued = false;
            Guess();
            if (found.Items.Count > 0) { ShowPopup(); return; }
            if (popup.Visible) popup.Hide();                    // found.More disimpan: masih bisa diminta dengan Ctrl+0
        }

        void ShowPopup()
        {
            if (popup.Visible) FitPopup();                      // langsung perbarui, posisi tepatnya menyusul
            caretRequest = caretReader.Request(false);
            caretTimeout.Stop(); caretTimeout.Start();
        }

        void HidePopup() { found = new Suggestions(); caretTimeout.Stop(); if (popup.Visible) popup.Hide(); }

        void FitPopup()
        {
            Rectangle panel = ShellPanel.Current();
            Size s = popup.SetItems(found.Items, found.Weak, found.More.Count > 0, !panel.IsEmpty);
            popup.Bounds = new Rectangle(PopupLocation(s, panel), s);
        }

        void PlacePopup()
        {
            caretTimeout.Stop();
            if (found.Items.Count == 0) return;
            FitPopup();
            if (!popup.Visible) popup.Show();
            Native.KeepOnTop(popup.Handle);
        }

        void OnCaretRead(int request, bool withText, CaretInfo info)
        {
            if (request != caretRequest) return;
            caret = info;
            if (!withText) { PlacePopup(); return; }
            if (info.Before == null || seedEdits != edits || inPassword || !Guessing) return;
            typed.Seed(info.Before, info.After, info.Selected);
            Guess();
            if (found.Items.Count == 0) HidePopup(); else PlacePopup();
        }

        // Selalu di dekat teks: kursor teks, lalu kolomnya, lalu tempat klik terakhir. Tidak pernah menutupi kotak keyboard.
        Point PopupLocation(Size s, Rectangle panel)
        {
            Rectangle line;
            if (!caret.Caret.IsEmpty) line = caret.Caret;
            else if (!caret.Field.IsEmpty && caret.Field.Height < 90)
                line = new Rectangle(caret.Field.Contains(lastClick) ? lastClick.X : caret.Field.X + 8, caret.Field.Y, 1, caret.Field.Height);
            else if (caret.Window.IsEmpty || caret.Window.Contains(lastClick)) line = new Rectangle(lastClick.X, lastClick.Y - 12, 1, 24);
            else line = new Rectangle(caret.Window.X + caret.Window.Width / 3, caret.Window.Bottom - 90, 1, 24);      // belum pernah diklik: bagian bawah jendelanya
            Rectangle area = Screen.FromRectangle(line).WorkingArea;
            if (!panel.IsEmpty) return ShellPanel.Beside(s, line, panel, area, Visible ? Bounds : Rectangle.Empty);
            Point p = new Point(Math.Max(area.Left, Math.Min(line.X, area.Right - s.Width)), line.Bottom + 6);
            bool blocked = p.Y + s.Height > area.Bottom || (Visible && new Rectangle(p, s).IntersectsWith(Bounds));
            if (blocked) p.Y = line.Top - s.Height - 6;
            return new Point(p.X, Math.Max(area.Top, p.Y));
        }

        // ---------- menerima saran ----------
        void Accept(int index)
        {
            if (index >= found.Items.Count || typed.Word == "") return;
            string word = found.Items[index];
            Replacement r;
            if (found.IsNext) { LearnFinishedWord(); r = typed.AppendWord(word); }
            else
            {
                if (word == numberPhrase) typed.IncludeNumberBefore();
                r = typed.ReplaceWord(word);
            }
            // Di ujung ketikan, katanya dicatat nanti saat selesai (LearnFinishedWord). Perbaikan kata lama dicatat sekarang.
            if (!r.AtTypingEnd) suggester.Learning.Add(r.Context, word);
            typed.FindWord();
            edits++; dismissed = typed.Word; HidePopup();       // jangan langsung menebak lagi kata yang sama

            List<Native.INPUT> l = new List<Native.INPUT>();
            foreach (int side in new int[] { VKey.LeftCtrl, VKey.RightCtrl })       // Ctrl+angka: lepas Ctrl dulu supaya Backspace tidak menghapus sekata penuh
                if (KeyEvents.IsDown(side)) l.Add(KeyEvents.Own(side, 0x1D, Native.KEYUP | (side == VKey.RightCtrl ? Native.EXTENDED : 0)));
            for (int i = 0; i < r.MoveRight; i++) KeyEvents.AddTap(l, VKey.Right, 0x4D, true);
            for (int i = 0; i < r.Backspaces; i++) KeyEvents.AddTap(l, VKey.Backspace, 14, false);
            foreach (char c in r.Insert) KeyEvents.AddCharacter(l, c);
            uint sent = KeyEvents.Send(l);
            if (sent != (uint)l.Count) probe.Write("SendInput tidak lengkap: " + sent + "/" + l.Count);
        }
    }
}
