using System;
using System.IO;

namespace KeyboardMelayang
{
    /// <summary>Nama, versi, dan lokasi file milik pengguna.</summary>
    static class AppInfo
    {
        public const string Name = "Keyboard Melayang";
        public const string Version = "14.6.0";

        // Nama file sengaja sama dengan versi satu-file, supaya pengaturan dan kamus lama tetap terpakai.
        public static readonly string SettingsFile = UserFile("KeyboardMelayang.txt");
        public static readonly string PersonalFile = UserFile("KeyboardMelayang-kamus.txt");
        public static readonly string LearningFile = UserFile("KeyboardMelayang-belajar.txt");
        public static readonly string LogFile = UserFile("KeyboardMelayang-log.txt");

        static string UserFile(string name)
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name);
        }
    }
}
