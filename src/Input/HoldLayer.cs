using System;
using System.Collections.Generic;

namespace KeyboardMelayang.Input
{
    enum HoldKey { Off = 0, CapsLock = 1, RightAlt = 2 }

    /// <summary>
    /// Mode tahan+huruf: tahan Alt kanan (atau CapsLock), lalu tekan tombol sehat di dekat tombol yang rusak.
    /// Berguna kalau tombol rusaknya terlalu banyak untuk dihafal lewat F1-F12.
    /// </summary>
    class HoldLayer
    {
        public HoldKey Mode;
        public bool ChosenByUser;               // kalau belum, mode ini boleh menyala sendiri
        public bool Down, Used;                 // sedang ditahan, dan sudah dipakai mengetik selama ditahan
        public DateTime PressedAt;

        readonly Dictionary<string, int> marks;
        readonly Dictionary<int, Key> targets = new Dictionary<int, Key>();         // tombol sehat -> tombol rusak
        readonly Dictionary<string, Key> hosts = new Dictionary<string, Key>();     // tombol rusak -> tombol sehat

        public HoldLayer(Dictionary<string, int> marks) { this.marks = marks; }

        public bool Enabled { get { return Mode != HoldKey.Off; } }
        public bool Ready { get { return Enabled && targets.Count > 0; } }
        bool ByCaps { get { return Mode == HoldKey.CapsLock && !marks.ContainsKey("Caps"); } }      // CapsLock rusak: selalu Alt kanan
        public int Vk { get { return ByCaps ? VKey.Caps : VKey.RightAlt; } }
        public string ShortName { get { return ByCaps ? "Caps" : "AltKa"; } }
        public string Name { get { return ByCaps ? "CapsLock" : "Alt kanan"; } }

        /// <summary>Ctrl semu yang ikut terkirim bersama Alt kanan di sebagian layout (AltGr).</summary>
        public bool IsFakeCtrl(int vk, uint scan) { return Ready && !ByCaps && vk == VKey.LeftCtrl && scan == 0x21D; }

        /// <summary>Alt kanan -> CapsLock -> mati -> Alt kanan ...</summary>
        public void Next()
        {
            Mode = Mode == HoldKey.Off ? HoldKey.RightAlt : Mode == HoldKey.RightAlt && !marks.ContainsKey("Caps") ? HoldKey.CapsLock : HoldKey.Off;
            ChosenByUser = true;
        }

        public bool TryGetTarget(int vk, out Key broken) { return targets.TryGetValue(vk, out broken); }
        public Key HostOf(Key broken) { Key k; return hosts.TryGetValue(broken.Id, out k) ? k : null; }

        /// <summary>Pasangkan tiap tombol rusak dengan tombol sehat terdekat (utamakan baris di atasnya).</summary>
        public void Rebuild(List<Key> keys)
        {
            targets.Clear(); hosts.Clear();
            foreach (Key broken in keys)
            {
                if (!marks.ContainsKey(broken.Id)) continue;
                Key nearest = null; double min = double.MaxValue;
                foreach (Key k in keys)
                {
                    if (k.Label.Length != 1 || k.Extended || marks.ContainsKey(k.Id) || targets.ContainsKey(k.Vk)) continue;
                    double dx = k.X + k.Width / 2 - broken.X - broken.Width / 2, dy = k.Y - broken.Y;
                    double distance = Math.Sqrt(dx * dx + dy * dy) - (dy == -1 ? 0.2 : 0);
                    if (distance < min) { min = distance; nearest = k; }
                }
                if (nearest == null) continue;
                targets[nearest.Vk] = broken; hosts[broken.Id] = nearest;
            }
        }
    }
}
