using System.Drawing;

namespace KeyboardMelayang.Focus
{
    /// <summary>Posisi kursor teks, dan kata di sekitarnya kalau diminta.</summary>
    class CaretInfo
    {
        public string How = "tidak ada";
        public Rectangle Caret = Rectangle.Empty;                  // posisi kursor teks di layar
        public Rectangle Field = Rectangle.Empty;                  // kotak kolomnya
        public Rectangle Window = Rectangle.Empty;                 // jendela aplikasinya
        public string Before, After;                               // teks di sekitar kursor, hanya kalau diminta
        public bool Selected;
    }
}
