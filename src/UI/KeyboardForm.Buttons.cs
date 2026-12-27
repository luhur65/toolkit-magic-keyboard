using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace KeyboardMelayang.UI
{
    enum BarAction { Close, Hide, Fade, Corner, Auto, Mini, AddWord, Suggest, Kbbi, Dictionary, Setup, WipeLearning, Learning, Correct, Next, HoldLayer, StartCheck, FinishCheck, CancelCheck }

    class BarButton { public BarAction Action; public string Text; public bool On; public RectangleF Bounds; }

    // Tombol-tombol di bar atas kotak.
    partial class KeyboardForm
    {
        static readonly string[] CornerSymbols = { "\u25E2", "\u25E3", "\u25E4", "\u25E5" };
        const int WipeConfirmSeconds = 4;

        readonly List<BarButton> buttons = new List<BarButton>();       // dari kanan ke kiri
        DateTime wipeAskedAt = DateTime.MinValue;

        void BuildButtons()
        {
            buttons.Clear();
            AddButton(BarAction.Close, "\u2715", false);
            AddButton(BarAction.Hide, "\u2013", false);
            if (check.Active) { AddButton(BarAction.CancelCheck, "Batal", false); AddButton(BarAction.FinishCheck, "Selesai cek", true); return; }
            if (!settings.Mini && !setup) AddButton(BarAction.Fade, "\u25D0", false);
            if (!setup) AddButton(BarAction.Corner, CornerSymbols[Math.Max(0, settings.Corner)], false);
            if (setup)
            {
                AddButton(BarAction.Setup, "Selesai", true);
                AddButton(BarAction.WipeLearning, "Hapus data", false);
                AddButton(BarAction.Learning, "Belajar", suggester.Learning.Enabled);
                AddButton(BarAction.Correct, "Koreksi", settings.Correct);
                AddButton(BarAction.Next, "Tebak", settings.Next);
                AddButton(BarAction.HoldLayer, hold.Name + "+huruf", hold.Enabled);
                AddButton(BarAction.StartCheck, "Cek tombol", false);
                return;
            }
            AddButton(BarAction.Auto, settings.Auto ? "Auto" : "Tetap", settings.Auto);
            AddButton(BarAction.Mini, settings.Mini ? "Penuh" : "Mini", false);
            AddButton(BarAction.AddWord, "+", OfferedWord != "");
            AddButton(BarAction.Suggest, "Saran", settings.Suggest);
            if (settings.Mini) return;
            AddButton(BarAction.Kbbi, "KBBI", false);
            AddButton(BarAction.Dictionary, "Kamus", false);
            AddButton(BarAction.Setup, "Atur", false);
        }

        void AddButton(BarAction action, string text, bool on)
        {
            BarButton b = new BarButton(); b.Action = action; b.Text = text; b.On = on;
            buttons.Add(b);
        }

        void Run(BarAction action)
        {
            switch (action)
            {
                case BarAction.Close: Close(); return;
                case BarAction.Hide: HideByButton(); return;
                case BarAction.AddWord: AddWord(); return;
                case BarAction.Kbbi: CheckKbbi(); return;
                case BarAction.Dictionary: OpenPersonalDictionary(); return;
                case BarAction.FinishCheck: FinishCheck(); return;
                case BarAction.WipeLearning: WipeLearning(); return;
                case BarAction.StartCheck: StartCheck(); break;
                case BarAction.CancelCheck: check.Stop(); break;
                case BarAction.Fade: Opacity = Opacity > 0.95 ? 0.8 : Opacity > 0.7 ? 0.55 : 1.0; break;
                case BarAction.Corner: settings.Corner = (settings.Corner + 1) % 4; DockToCorner(); break;
                case BarAction.Mini: if (!ToggleMini()) return; break;
                case BarAction.Suggest:
                    settings.Suggest = !settings.Suggest; RefreshKeyHook();
                    Say(settings.Suggest ? "Saran kata aktif. Tab = terima." : "Saran mati: kata tidak dibaca.");
                    break;
                case BarAction.Auto:
                    settings.Auto = !settings.Auto;
                    Say(settings.Auto ? "Auto: muncul saat klik kolom teks." : "Tetap: kotak selalu tampil.");
                    break;
                case BarAction.Setup:
                    bool open = !setup;
                    LeaveSetup(); setup = open; welcome = false; message = "";
                    RefreshKeyHook();
                    break;
                case BarAction.HoldLayer:
                    hold.Next(); hold.Rebuild(keys); RefreshKeyHook();
                    Say(!hold.Enabled ? "Mode tahan+huruf mati." : "Tahan " + hold.Name + ", lalu tekan tombol bertanda kuning di bawah.");
                    break;
                case BarAction.Correct:
                    settings.Correct = !settings.Correct; RefreshKeyHook();
                    Say(settings.Correct ? "Koreksi salah ketik: aktif. Muncul setelah spasi, terima dengan Ctrl+1." : "Koreksi salah ketik: mati.");
                    break;
                case BarAction.Next:
                    settings.Next = !settings.Next; RefreshKeyHook();
                    Say(settings.Next ? "Tebak kata berikutnya: aktif. Muncul setelah spasi, terima dengan Ctrl+1." : "Tebak kata berikutnya: mati.");
                    break;
                case BarAction.Learning:
                    suggester.Learning.Enabled = !suggester.Learning.Enabled;
                    Say(suggester.Learning.Enabled ? "Belajar dari ketikan: aktif (hanya kata kamus, disimpan di komputer ini)." : "Belajar dari ketikan: mati.");
                    break;
            }
            SaveSettings();
            Invalidate();
        }

        void HideByButton()
        {
            ToggleVisible();
            if (!settings.Auto) tray.ShowBalloonTip(4000, AppInfo.Name, "Disembunyikan. Klik ikon ini atau tekan Ctrl+Alt+K untuk memunculkannya.", ToolTipIcon.Info);
        }

        void WipeLearning()
        {
            if ((DateTime.Now - wipeAskedAt).TotalSeconds > WipeConfirmSeconds) { wipeAskedAt = DateTime.Now; Say("Klik sekali lagi untuk menghapus semua hasil belajar."); return; }
            wipeAskedAt = DateTime.MinValue;
            try { suggester.Learning.Clear(); Say("Hasil belajar sudah dihapus."); }
            catch (Exception) { Say("File belajar tidak bisa dihapus."); }
        }

        bool ToggleMini()
        {
            if (!settings.Mini && marks.Count == 0) { setup = true; RefreshKeyHook(); Say("Tandai dulu tombol yang rusak, lalu klik Mini."); return false; }
            int bottom = Bottom, center = Left + Width / 2;
            LeaveSetup(); hoveredButton = null; hoveredKey = null;
            settings.Mini = !settings.Mini;
            if (settings.Mini) FitMini();
            Size s = settings.Mini ? settings.MiniSize : settings.FullSize;
            Bounds = new Rectangle(center - s.Width / 2, bottom - s.Height, s.Width, s.Height);
            DockToCorner(); KeepOnScreen();
            return true;
        }
    }
}
