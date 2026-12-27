using System;

namespace KeyboardMelayang.Input
{
    /// <summary>Kode tombol Windows yang dipakai di program ini, beserta namanya.</summary>
    static class VKey
    {
        public const int Backspace = 0x08, Tab = 0x09, Enter = 0x0D, Escape = 0x1B, Space = 0x20;
        public const int Shift = 0x10, Ctrl = 0x11, Alt = 0x12, Caps = 0x14, Win = 0x5B, RightWin = 0x5C;
        public const int LeftShift = 0xA0, RightShift = 0xA1, LeftCtrl = 0xA2, RightCtrl = 0xA3, LeftAlt = 0xA4, RightAlt = 0xA5;
        public const int End = 0x23, Left = 0x25, Right = 0x27, Down = 0x28, Delete = 0x2E, PageUp = 0x21;
        public const int D0 = 0x30, D1 = 0x31, D3 = 0x33, D9 = 0x39, A = 0x41, V = 0x56, Z = 0x5A;
        public const int F1 = 0x70, F11 = 0x7A, F12 = 0x7B;
        public const int Comma = 0xBC, Minus = 0xBD, Period = 0xBE, Slash = 0xBF;

        public static bool IsLetter(int vk) { return vk >= A && vk <= Z; }
        public static bool IsDigit(int vk) { return (vk >= D0 && vk <= D9) || (vk >= 0x60 && vk <= 0x69); }
        public static char DigitOf(int vk) { return (char)('0' + (vk <= D9 ? vk - D0 : vk - 0x60)); }
        public static bool IsSymbol(int vk) { return (vk >= 0xBA && vk <= 0xE2) || (vk >= 0x6A && vk <= 0x6F); }
        public static bool IsMedia(int vk) { return vk >= 0xA6 && vk <= 0xB7; }
        public static bool IsWin(int vk) { return vk == Win || vk == RightWin; }
        public static bool IsAltSide(int vk) { return vk == LeftAlt || vk == RightAlt; }
        public static bool IsModifier(int vk) { return (vk >= Shift && vk <= Alt) || vk == Caps || (vk >= LeftShift && vk <= RightAlt) || IsWin(vk); }

        /// <summary>Shift kiri dan kanan dianggap sama, begitu juga Ctrl.</summary>
        public static int WithoutSide(int vk)
        {
            return vk == LeftShift || vk == RightShift ? Shift : vk == LeftCtrl || vk == RightCtrl ? Ctrl : vk;
        }

        /// <summary>
        /// Tombol yang masuk akal dijadikan pengganti: bukan huruf, angka, Enter, Spasi, Backspace, panah, atau Shift/Ctrl/Alt.
        /// </summary>
        public static bool CanSubstitute(int vk)
        {
            return (vk >= F1 && vk <= 0x87) || (vk >= 0x60 && vk <= 0x6F) || IsMedia(vk) || (vk >= PageUp && vk <= 0x24)
                || vk == 0x2D || vk == 0x13 || vk == 0x91 || vk == 0x90 || vk == 0x2C || vk == 0x5D || vk == 0xC0 || vk == 0xDC;
        }

        public static string NameOf(int vk)
        {
            if (vk >= F1 && vk <= 0x87) return "F" + (vk - F1 + 1);
            if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60);
            switch (vk)
            {
                case 0x2D: return "Ins"; case 0x13: return "Pause"; case 0x91: return "ScrLk"; case 0x90: return "NumLk"; case 0x2C: return "PrtSc";
                case 0x5D: return "Menu"; case 0xC0: return "`"; case 0xDC: return "\\"; case 0x24: return "Home"; case 0x23: return "End";
                case 0x21: return "PgUp"; case 0x22: return "PgDn"; case 0x6A: return "Num*"; case 0x6B: return "Num+"; case 0x6D: return "Num-"; case 0x6F: return "Num/";
            }
            return "k" + vk.ToString("X2");
        }
    }
}
