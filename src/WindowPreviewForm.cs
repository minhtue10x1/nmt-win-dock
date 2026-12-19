using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NmtDock
{
    public class WindowPreviewForm : Form
    {
        private class PreviewCard
        {
            public WindowInfo Window;
            public Rectangle CardRect;
            public Rectangle ThumbRect;
            public Rectangle CloseRect;
            public IntPtr ThumbHandle;
        }

        private readonly List<PreviewCard> _cards = new List<PreviewCard>();
        private bool _darkTheme = true;
        private int _hoverCard = -1;
        private bool _hoverClose = false;

        private const int CardW = 204;
        private const int CardH = 142;
        private const int HeaderH = 26;
        private const int Gap = 10;
        private const int Pad = 10;

        public WindowPreviewForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(CardW + Pad * 2, CardH + Pad * 2);
            BackColor = Color.Black;

            MouseMove += OnPrevMouseMove;
            MouseLeave += (s, e) => { _hoverCard = -1; _hoverClose = false; Cursor = Cursors.Default; Invalidate(); };
            MouseDown += OnPrevMouseDown;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.EnableAcrylicGlass(Handle, _darkTheme);
        }

        public void ShowPreviews(List<WindowInfo> windows, int anchorCenterX, int dockTopY, Screen screen, bool darkTheme)
        {
            ClearThumbnails();
            if (windows == null || windows.Count == 0)
            {
                Hide();
                return;
            }

            bool themeChanged = (_darkTheme != darkTheme);
            _darkTheme = darkTheme;

            int maxCards = Math.Max(1, Math.Min(windows.Count, (screen.Bounds.Width - 40) / (CardW + Gap)));
            int totalW = Pad * 2 + maxCards * CardW + (maxCards - 1) * Gap;
            int totalH = Pad * 2 + CardH;

            int left = Math.Max(screen.Bounds.Left + 8, Math.Min(screen.Bounds.Right - totalW - 8, anchorCenterX - totalW / 2));
            int top = Math.Max(screen.Bounds.Top + 8, dockTopY - totalH - 10);

            SetBounds(left, top, totalW, totalH);
            if (!IsHandleCreated) CreateHandle();
            if (themeChanged) NativeMethods.EnableAcrylicGlass(Handle, _darkTheme);

            for (int i = 0; i < maxCards; i++)
            {
                var w = windows[i];
                int cx = Pad + i * (CardW + Gap);
                int cy = Pad;
                var card = new PreviewCard
                {
                    Window = w,
                    CardRect = new Rectangle(cx, cy, CardW, CardH),
                    ThumbRect = new Rectangle(cx + 6, cy + HeaderH + 2, CardW - 12, CardH - HeaderH - 8),
                    CloseRect = new Rectangle(cx + CardW - 24, cy + 4, 20, 20),
                    ThumbHandle = IntPtr.Zero
                };

                IntPtr thumbId;
                if (NativeMethods.IsWindow(w.Handle) &&
                    NativeMethods.DwmRegisterThumbnail(Handle, w.Handle, out thumbId) == 0 &&
                    thumbId != IntPtr.Zero)
                {
                    card.ThumbHandle = thumbId;
                    UpdateThumbnailRect(card);
                }

                _cards.Add(card);
            }

            _hoverCard = -1;
            _hoverClose = false;
            if (!Visible) Show();
            Invalidate();
        }

        private static void UpdateThumbnailRect(PreviewCard card)
        {
            if (card.ThumbHandle == IntPtr.Zero) return;

            Rectangle dest = card.ThumbRect;
            NativeMethods.PSIZE srcSize;
            if (NativeMethods.DwmQueryThumbnailSourceSize(card.ThumbHandle, out srcSize) == 0 && srcSize.x > 0 && srcSize.y > 0)
            {
                float ratio = Math.Min((float)dest.Width / srcSize.x, (float)dest.Height / srcSize.y);
                int dw = Math.Max(16, (int)(srcSize.x * ratio));
                int dh = Math.Max(16, (int)(srcSize.y * ratio));
                int dx = dest.X + (dest.Width - dw) / 2;
                int dy = dest.Y + (dest.Height - dh) / 2;
                dest = new Rectangle(dx, dy, dw, dh);
            }

            var props = new NativeMethods.DWM_THUMBNAIL_PROPERTIES
            {
                dwFlags = NativeMethods.DWM_TNP_RECTDESTINATION | NativeMethods.DWM_TNP_VISIBLE | NativeMethods.DWM_TNP_OPACITY | NativeMethods.DWM_TNP_SOURCECLIENTAREAONLY,
                rcDestination = new NativeMethods.RECT { Left = dest.Left, Top = dest.Top, Right = dest.Right, Bottom = dest.Bottom },
                opacity = 255,
                fVisible = true,
                fSourceClientAreaOnly = false
            };
            NativeMethods.DwmUpdateThumbnailProperties(card.ThumbHandle, ref props);
        }

        public void HidePreviews()
        {
            ClearThumbnails();
            if (Visible) Hide();
        }

        private void ClearThumbnails()
        {
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].ThumbHandle != IntPtr.Zero)
                {
                    NativeMethods.DwmUnregisterThumbnail(_cards[i].ThumbHandle);
                    _cards[i].ThumbHandle = IntPtr.Zero;
                }
            }
            _cards.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_ERASEBKGND)
            {
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == NativeMethods.WM_PAINT)
            {
                NativeMethods.PAINTSTRUCT ps;
                IntPtr hdc = NativeMethods.BeginPaint(Handle, out ps);
                try
                {
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, RenderPreviews);
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void RenderPreviews(Graphics g)
        {
            bool dark = _darkTheme;
            using (var bg = new SolidBrush(dark ? Color.FromArgb(76, 18, 20, 28) : Color.FromArgb(95, 246, 248, 255)))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }
            Color fg = dark ? Color.FromArgb(248, 250, 255) : Color.FromArgb(20, 24, 34);
            Color cardBg = dark ? Color.FromArgb(24, 255, 255, 255) : Color.FromArgb(46, 255, 255, 255);
            Color cardHover = dark ? Color.FromArgb(48, 255, 255, 255) : Color.FromArgb(85, 255, 255, 255);

            using (var pen = new Pen(dark ? Color.FromArgb(56, 255, 255, 255) : Color.FromArgb(150, 255, 255, 255), 1f))
            {
                g.DrawLine(pen, 8, 0.5f, Width - 8, 0.5f);
            }

            using (var fTitle = new Font("Segoe UI Variable Text", 8.2f, FontStyle.Regular))
            using (var fClose = new Font("Segoe Fluent Icons", 8.2f, FontStyle.Regular))
            using (var sfTitle = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < _cards.Count; i++)
                {
                    var c = _cards[i];
                    bool isHover = (_hoverCard == i);

                    using (var p = DockPaintHelper.RoundedRect(c.CardRect, 8f))
                    using (var b = new SolidBrush(isHover ? cardHover : cardBg))
                    {
                        g.FillPath(b, p);
                    }

                    // Window title
                    var titleRect = new RectangleF(c.CardRect.X + 8, c.CardRect.Y + 2, c.CardRect.Width - 36, HeaderH - 2);
                    using (var bFg = new SolidBrush(fg))
                    {
                        g.DrawString(c.Window.Title, fTitle, bFg, titleRect, sfTitle);
                    }

                    // Close button (X)
                    if (isHover)
                    {
                        Color closeBg = _hoverClose ? Color.FromArgb(220, 218, 56, 56) : Color.FromArgb(40, 255, 255, 255);
                        using (var cp = DockPaintHelper.RoundedRect(c.CloseRect, 5f))
                        using (var cb = new SolidBrush(closeBg))
                        {
                            g.FillPath(cb, cp);
                        }
                        using (var bClose = new SolidBrush(_hoverClose ? Color.White : fg))
                        {
                            g.DrawString("\uE711", fClose, bClose, c.CloseRect, sfCenter);
                        }
                    }
                }
            }
        }

        private void OnPrevMouseMove(object sender, MouseEventArgs e)
        {
            int hc = -1;
            bool hclose = false;
            for (int i = 0; i < _cards.Count; i++)
            {
                if (_cards[i].CardRect.Contains(e.Location))
                {
                    hc = i;
                    hclose = _cards[i].CloseRect.Contains(e.Location);
                    break;
                }
            }

            if (hc != _hoverCard || hclose != _hoverClose)
            {
                _hoverCard = hc;
                _hoverClose = hclose;
                Cursor = (hc != -1) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void OnPrevMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _cards.Count; i++)
            {
                var c = _cards[i];
                if (c.CardRect.Contains(e.Location))
                {
                    if (c.CloseRect.Contains(e.Location))
                    {
                        WindowTracker.CloseWindow(c.Window.Handle);
                        HidePreviews();
                    }
                    else
                    {
                        WindowTracker.FocusWindow(c.Window.Handle);
                        HidePreviews();
                    }
                    return;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearThumbnails();
            base.Dispose(disposing);
        }
    }
}
