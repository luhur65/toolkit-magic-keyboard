using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using KeyboardMelayang.Input;
using KeyboardMelayang.Interop;

namespace KeyboardMelayang.UI
{
    // Klik dan geser di kotak keyboard.
    partial class KeyboardForm
    {
        enum MouseTarget { None, Keyboard, Popup }

        const int WM_MOUSEMOVE = 0x200, WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONDOWN = 0x204, WM_RBUTTONUP = 0x205;
        const int FirstRepeatDelay = 420, GripSize = 14;

        readonly LowLevelHook mouseHook;
        MouseTarget mouseDownOn;
        bool moveQueued, moving, sizing;
        Point grabPoint; Rectangle grabBounds;
        Key hoveredKey; BarButton hoveredButton;

        // Klik di kotak keyboard atau saran ditangkap di sini, sebelum Windows memprosesnya.
        // Karena Windows tidak pernah melihat klik itu, fokus tidak mungkin berpindah dari aplikasi pengguna.
        bool OnMouseHook(int message, IntPtr data)
        {
            try { return HandleMouse(message, data); }
            catch (Exception) { mouseDownOn = MouseTarget.None; return false; }
        }

        bool HandleMouse(int message, IntPtr data)
        {
            if (message == WM_MOUSEMOVE)
            {
                if (mouseDownOn == MouseTarget.Keyboard && !moveQueued)
                {
                    moveQueued = true;
                    Post(delegate { moveQueued = false; if (mouseDownOn == MouseTarget.Keyboard) OnMouseMove(EventAt(Cursor.Position)); });
                }
                return false;
            }
            if (message != WM_LBUTTONDOWN && message != WM_LBUTTONUP && message != WM_RBUTTONDOWN && message != WM_RBUTTONUP) return false;
            Native.MSLL m = (Native.MSLL)Marshal.PtrToStructure(data, typeof(Native.MSLL));
            Point at = new Point(m.x, m.y);
            if (message == WM_LBUTTONUP)
            {
                if (mouseDownOn == MouseTarget.None) return false;
                if (mouseDownOn == MouseTarget.Keyboard) Post(delegate { OnMouseUp(EventAt(at)); });
                mouseDownOn = MouseTarget.None;
                return true;
            }
            MouseTarget target = TargetAt(at);
            if (target == MouseTarget.None) return false;
            if (message == WM_LBUTTONDOWN)
            {
                mouseDownOn = target;
                if (target == MouseTarget.Keyboard) Post(delegate { OnMouseDown(EventAt(at)); });
                else Post(delegate { popup.ClickAt(popup.PointToClient(at)); });
            }
            return true;                                        // klik kanan di kotak juga ditelan
        }

        bool IsOverOurWindows(Point p) { return (Visible && Bounds.Contains(p)) || (popup.Visible && popup.Bounds.Contains(p)); }

        MouseTarget TargetAt(Point p)
        {
            if (!IsOverOurWindows(p)) return MouseTarget.None;
            Native.POINT q = new Native.POINT(); q.x = p.X; q.y = p.Y;
            IntPtr window = Native.WindowFromPoint(q);          // pastikan tidak tertutup jendela lain
            return window == Handle ? MouseTarget.Keyboard : popup.Visible && window == popup.Handle ? MouseTarget.Popup : MouseTarget.None;
        }

        MouseEventArgs EventAt(Point screen) { Point p = PointToClient(screen); return new MouseEventArgs(MouseButtons.Left, 1, p.X, p.Y, 0); }

        Key KeyAt(Point p) { foreach (Key k in keys) if (!k.Bounds.IsEmpty && k.Bounds.Contains(p)) return k; return null; }
        BarButton ButtonAt(Point p) { foreach (BarButton b in buttons) if (b.Bounds.Contains(p)) return b; return null; }
        bool IsOnGrip(Point p) { return p.X > ClientSize.Width - GripSize && p.Y > ClientSize.Height - GripSize; }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            grabPoint = Cursor.Position; grabBounds = Bounds;
            if (IsOnGrip(e.Location)) { sizing = true; return; }
            BarButton b = ButtonAt(e.Location);
            if (b != null) { Run(b.Action); return; }
            Key k = KeyAt(e.Location);
            if (k == null) { moving = true; return; }
            if (setup) { SelectInSetup(k); return; }
            if (k.Modifier) { sticky[k.Vk] = (StickyState)(((int)sticky[k.Vk] + 1) % 3); Invalidate(); return; }
            pressed = k;
            Send(k);
            if (k.Vk != VKey.Caps) { repeatTimer.Interval = FirstRepeatDelay; repeatTimer.Start(); }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point c = Cursor.Position;
            if (moving) { Location = new Point(grabBounds.X + c.X - grabPoint.X, grabBounds.Y + c.Y - grabPoint.Y); return; }
            if (sizing)
            {
                Size = new Size(Math.Max(settings.Mini ? 220 : 480, grabBounds.Width + c.X - grabPoint.X), Math.Max(settings.Mini ? 70 : 190, grabBounds.Height + c.Y - grabPoint.Y));
                return;
            }
            Cursor = IsOnGrip(e.Location) ? Cursors.SizeNWSE : Cursors.Default;
            Key k = KeyAt(e.Location); BarButton b = ButtonAt(e.Location);
            if (k != hoveredKey || b != hoveredButton) { hoveredKey = k; hoveredButton = b; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e) { FinishMouse(); }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture) FinishMouse();
            base.OnMouseCaptureChanged(e);
        }

        void FinishMouse()
        {
            repeatTimer.Stop(); pressed = null;
            if (moving || sizing)
            {
                bool moved = moving && Bounds != grabBounds, resized = sizing;
                moving = sizing = false;
                if (moved) SnapToCorner(); else if (resized) DockToCorner();
                SaveSettings();
            }
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e) { hoveredKey = null; hoveredButton = null; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!ready) return;
            if (settings.Mini) settings.MiniSize = Size; else settings.FullSize = Size;
        }
    }
}
