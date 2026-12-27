using System;

namespace KeyboardMelayang.Focus
{
    /// <summary>Jenis kolom yang sedang fokus.</summary>
    class FocusInfo
    {
        public bool IsText, IsPassword, IsTerminal;

        /// <summary>Terminal di VS Code (xterm), Windows Terminal, cmd dan PowerShell, serta Git Bash (mintty).</summary>
        public static bool IsTerminalClass(string className)
        {
            foreach (string part in new string[] { "xterm", "TermControl", "ConsoleWindowClass", "mintty" })
                if (className.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
