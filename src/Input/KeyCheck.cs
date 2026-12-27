using System;
using System.Collections.Generic;

namespace KeyboardMelayang.Input
{
    /// <summary>Cek tombol: pengguna menekan setiap tombol dua kali, yang tidak merespons dianggap rusak.</summary>
    class KeyCheck
    {
        public const int RequiredHits = 2;
        const int IdleSeconds = 90, ManyMissing = 12;

        public bool Active { get; private set; }
        readonly List<Key> keys;
        readonly Dictionary<int, int> hits = new Dictionary<int, int>();
        readonly HashSet<int> held = new HashSet<int>();
        DateTime lastHit;
        bool warned;

        public KeyCheck(List<Key> keys) { this.keys = keys; }

        public void Start() { Active = true; warned = false; hits.Clear(); held.Clear(); lastHit = DateTime.Now; }
        public void Stop() { Active = false; }
        public bool IsIdle { get { return Active && (DateTime.Now - lastHit).TotalSeconds > IdleSeconds; } }

        /// <summary>Tombol F, navigasi, Alt, Win, dan Esc tidak ikut dicek.</summary>
        public static bool Applies(Key k) { return !k.IsFunction && !k.Extended && k.Vk != VKey.Alt && k.Vk != VKey.Win && k.Vk != VKey.Escape; }

        public int HitsOf(Key k) { int n; return hits.TryGetValue(k.Vk, out n) ? n : 0; }

        public List<Key> Missing()
        {
            List<Key> l = new List<Key>();
            foreach (Key k in keys) if (Applies(k) && HitsOf(k) < RequiredHits) l.Add(k);
            return l;
        }

        /// <summary>Terlalu banyak yang belum ditekan? Minta kepastian sekali dulu.</summary>
        public bool NeedsConfirmation()
        {
            if (warned || Missing().Count <= ManyMissing) return false;
            warned = true;
            return true;
        }

        public void Press(int vk)
        {
            lastHit = DateTime.Now;
            if (!held.Add(vk)) return;                          // pengulangan otomatis karena ditahan
            int k = VKey.WithoutSide(vk), n;
            hits.TryGetValue(k, out n); hits[k] = n + 1;
            warned = false;
        }

        public void Release(int vk) { held.Remove(vk); }
    }
}
