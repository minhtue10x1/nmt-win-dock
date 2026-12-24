using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NmtDock
{
    internal class GlassTooltipForm : Form
    {
        private string _text = "";
        private bool _darkTheme = true;

        public GlassTooltipForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(80, 28);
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

        public void ShowTip(string text, int centerX, int bottomY, Screen screen, bool darkTheme)
        {
            bool themeChanged = (_darkTheme != darkTheme);
            _darkTheme = darkTheme;
            _text = text ?? "";

            int w;
            using (var bmp = new Bitmap(1, 1))
            using (var g = Graphics.FromImage(bmp))
            using (var f = new Font("Segoe UI Variable Text", 8.5f, FontStyle.Regular))
            {
                SizeF sz = g.MeasureString(_text, f);
                w = Math.Max(44, (int)Math.Ceiling(sz.Width) + 22);
            }

            int h = 28;
            int left = Math.Max(screen.Bounds.Left + 8, Math.Min(screen.Bounds.Right - w - 8, centerX - w / 2));
            int top = Math.Max(screen.Bounds.Top + 8, bottomY - h - 8);

            if (Bounds.X != left || Bounds.Y != top || Bounds.Width != w || Bounds.Height != h)
            {
                SetBounds(left, top, w, h);
            }

            if (themeChanged && IsHandleCreated)
            {
                NativeMethods.EnableAcrylicGlass(Handle, _darkTheme);
            }

            if (!Visible) Show();
            Invalidate();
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
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, g =>
                    {
                        using (var bg = new SolidBrush(_darkTheme ? Color.FromArgb(72, 20, 22, 30) : Color.FromArgb(95, 248, 250, 255)))
                        {
                            g.FillRectangle(bg, 0, 0, ClientSize.Width, ClientSize.Height);
                        }
                        Color fg = _darkTheme ? Color.FromArgb(248, 250, 255) : Color.FromArgb(20, 24, 34);
                        using (var font = new Font("Segoe UI Variable Text", 8.5f, FontStyle.Regular))
                        using (var brush = new SolidBrush(fg))
                        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        {
                            g.DrawString(_text, font, brush, new RectangleF(0, 0, ClientSize.Width, ClientSize.Height), sf);
                        }
                    });
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }
    }

    internal static class DockPaintHelper
    {
        public static void PaintWithAlphaDIB(IntPtr hdc, int width, int height, Action<Graphics> drawAction)
        {
            if (width <= 0 || height <= 0) return;

            IntPtr memDc = NativeMethods.CreateCompatibleDC(hdc);
            if (memDc == IntPtr.Zero) return;

            var bmi = new NativeMethods.BITMAPINFO();
            bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(NativeMethods.BITMAPINFOHEADER));
            bmi.bmiHeader.biWidth = width;
            bmi.bmiHeader.biHeight = -height;
            bmi.bmiHeader.biPlanes = 1;
            bmi.bmiHeader.biBitCount = 32;
            bmi.bmiHeader.biCompression = NativeMethods.BI_RGB;

            IntPtr bits;
            IntPtr hDib = NativeMethods.CreateDIBSection(memDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out bits, IntPtr.Zero, 0);
            if (hDib == IntPtr.Zero)
            {
                NativeMethods.DeleteDC(memDc);
                return;
            }

            IntPtr oldBmp = NativeMethods.SelectObject(memDc, hDib);
            try
            {
                using (var bmp = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, bits))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.FromArgb(0, 0, 0, 0));

                    drawAction(g);
                }

                NativeMethods.BitBlt(hdc, 0, 0, width, height, memDc, 0, 0, NativeMethods.SRCCOPY);
            }
            finally
            {
                NativeMethods.SelectObject(memDc, oldBmp);
                NativeMethods.DeleteObject(hDib);
                NativeMethods.DeleteDC(memDc);
            }
        }

        public static GraphicsPath RoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            if (d <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    internal class SnowField
    {
        private struct Flake
        {
            public float X;
            public float Y;
            public float Radius;
            public float SpeedY;
            public float Phase;
            public float PhaseSpeed;
            public float SwayAmp;
            public int Alpha;
        }

        private Flake[] _flakes;
        private int _width;
        private int _height;
        private readonly Random _rng;

        public SnowField(int seed)
        {
            _rng = new Random(seed);
            _flakes = new Flake[0];
        }

        public void EnsureSize(int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            int targetCount = Math.Max(10, Math.Min(38, width / 16));
            if (_flakes.Length == targetCount && Math.Abs(_width - width) < 20 && Math.Abs(_height - height) < 10)
                return;

            _width = width;
            _height = height;
            _flakes = new Flake[targetCount];
            for (int i = 0; i < targetCount; i++)
            {
                _flakes[i] = CreateFlake(true);
            }
        }

        private Flake CreateFlake(bool randomY)
        {
            float r = 0.85f + (float)_rng.NextDouble() * 1.55f;
            return new Flake
            {
                X = (float)_rng.NextDouble() * Math.Max(1, _width),
                Y = randomY ? (float)_rng.NextDouble() * Math.Max(1, _height) : -r * 2f,
                Radius = r,
                SpeedY = 0.28f + (float)_rng.NextDouble() * 0.52f,
                Phase = (float)(_rng.NextDouble() * Math.PI * 2.0),
                PhaseSpeed = 0.04f + (float)_rng.NextDouble() * 0.05f,
                SwayAmp = 0.16f + (float)_rng.NextDouble() * 0.28f,
                Alpha = 90 + _rng.Next(110)
            };
        }

        public void Step(int width, int height)
        {
            EnsureSize(width, height);
            for (int i = 0; i < _flakes.Length; i++)
            {
                var f = _flakes[i];
                f.Phase += f.PhaseSpeed;
                f.Y += f.SpeedY;
                f.X += (float)Math.Sin(f.Phase) * f.SwayAmp;

                if (f.Y > height + f.Radius * 2f)
                {
                    f = CreateFlake(false);
                }
                else
                {
                    if (f.X < -4f) f.X = width + 3f;
                    else if (f.X > width + 4f) f.X = -3f;
                }
                _flakes[i] = f;
            }
        }

        public void DrawBottomSnowBank(Graphics g, int width, int height, bool darkTheme)
        {
            if (width < 24 || height < 16) return;

            // Gentle, natural low snowdrift settled along the bottom edge of the glass pill
            using (var path = new GraphicsPath())
            {
                float step = 52f; // wider, calmer waves so it never looks overly bumpy
                int segs = Math.Max(3, (int)Math.Ceiling((width - 12f) / step));
                float segW = (width - 12f) / segs;

                path.AddLine(0, height, 0, height - 1.5f);

                float curX = 6f;
                float curY = height - 2.6f;
                path.AddLine(0, height - 1.5f, curX, curY);

                for (int i = 0; i < segs; i++)
                {
                    float nextX = 6f + (i + 1) * segW;
                    float midX = (curX + nextX) * 0.5f;

                    // Gentle natural thickness: ~2.4px to ~4.8px max (calm, realistic snow bank)
                    float crestH = 3.2f + (float)((Math.Sin(i * 1.45 + 0.5) + 1.0) * 0.75 + (Math.Cos(i * 2.3) + 1.0) * 0.25);
                    float dipH = 2.4f + (float)((Math.Sin(i * 1.9 + 1.4) + 1.0) * 0.45);
                    if (i == segs - 1) dipH = 2.5f;

                    float crestY = height - crestH;
                    float dipY = height - dipH;

                    path.AddBezier(
                        curX, curY,
                        curX + segW * 0.28f, crestY,
                        midX - segW * 0.18f, crestY,
                        midX, crestY + 0.2f);
                    path.AddBezier(
                        midX, crestY + 0.2f,
                        midX + segW * 0.22f, crestY,
                        nextX - segW * 0.28f, dipY,
                        nextX, dipY);

                    curX = nextX;
                    curY = dipY;
                }

                path.AddLine(curX, curY, width, height - 1.5f);
                path.AddLine(width, height - 1.5f, width, height);
                path.CloseFigure();

                // Soft frosted snow gradient (translucent frost at top edge -> bright crisp snow at bottom)
                Color snowTop = Color.FromArgb(darkTheme ? 125 : 170, 224, 240, 255);
                Color snowBot = Color.FromArgb(darkTheme ? 225 : 242, 252, 254, 255);
                using (var grad = new LinearGradientBrush(new RectangleF(0, height - 7f, width, 7f), snowTop, snowBot, LinearGradientMode.Vertical))
                {
                    g.FillPath(grad, path);
                }

                // Delicate soft bottom snow rim highlight
                using (var rimPen = new Pen(Color.FromArgb(darkTheme ? 190 : 230, 255, 255, 255), 1f))
                {
                    g.DrawLine(rimPen, 6, height - 0.5f, width - 6, height - 0.5f);
                }
            }
        }

        public void Draw(Graphics g, bool darkTheme)
        {
            for (int i = 0; i < _flakes.Length; i++)
            {
                var f = _flakes[i];
                int a = darkTheme ? f.Alpha : Math.Min(230, f.Alpha + 25);
                Color core = darkTheme
                    ? Color.FromArgb(a, 245, 250, 255)
                    : Color.FromArgb(a, 255, 255, 255);

                if (f.Radius > 1.55f)
                {
                    float gr = f.Radius * 2.0f;
                    using (var gb = new SolidBrush(Color.FromArgb(a / 4, 225, 242, 255)))
                    {
                        g.FillEllipse(gb, f.X - gr, f.Y - gr, gr * 2f, gr * 2f);
                    }
                }

                using (var b = new SolidBrush(core))
                {
                    g.FillEllipse(b, f.X - f.Radius, f.Y - f.Radius, f.Radius * 2f, f.Radius * 2f);
                }
            }
        }
    }

    public class DockForm : Form
    {
        private readonly Screen _screen;
        private readonly DockConfig _config;
        private readonly SystemTrayForm _pairedTray;
        private readonly Action _onOpenSettings;
        private readonly Action _onConfigChanged;
        private readonly Action _onRequestExit;

        private List<DockAppItem> _items = new List<DockAppItem>();
        private readonly List<Rectangle> _itemRects = new List<Rectangle>();

        private int _hoverIndex = -1;
        private float _revealProgress = 0f;
        private bool _targetVisible = false;
        private DateTime _mouseLeftAt = DateTime.MinValue;
        private bool _contextMenuOpen = false;

        private readonly Timer _animTimer;
        private readonly Timer _snowTimer;
        private readonly Timer _previewTimer;
        private readonly ContextMenuStrip _menu;
        private readonly GlassTooltipForm _tooltip;
        private readonly WindowPreviewForm _preview;
        private readonly SnowField _snow;

        private int _dragPinIndex = -1;
        private Point _dragStartPoint;
        private bool _isDraggingPin = false;
        private int _pendingPreviewIndex = -1;

        private string _lastItemsSignature = "";
        private bool _lastDarkTheme;

        private int _dockWidth = 220;
        private int _dockHeight = 56;
        private int _effectiveIconSize = 38;

        public Screen TargetScreen { get { return _screen; } }
        public SystemTrayForm PairedTray { get { return _pairedTray; } }

        public DockForm(
            Screen screen,
            DockConfig config,
            SystemTrayForm pairedTray,
            Action onOpenSettings,
            Action onConfigChanged,
            Action onRequestExit)
        {
            _screen = screen;
            _config = config;
            _pairedTray = pairedTray;
            _onOpenSettings = onOpenSettings;
            _onConfigChanged = onConfigChanged;
            _onRequestExit = onRequestExit;
            _lastDarkTheme = _config.DarkTheme;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AllowDrop = true;
            BackColor = Color.Black;

            _menu = new ContextMenuStrip();
            _menu.Closed += (s, e) => { _contextMenuOpen = false; };

            _tooltip = new GlassTooltipForm();
            _preview = new WindowPreviewForm();
            _snow = new SnowField(screen.Bounds.Left ^ 0x5A17);

            _animTimer = new Timer { Interval = 16 };
            _animTimer.Tick += OnAnimTick;

            _snowTimer = new Timer { Interval = 42 };
            _snowTimer.Tick += OnSnowTick;

            _previewTimer = new Timer { Interval = 240 };
            _previewTimer.Tick += OnPreviewTimerTick;

            MouseMove += OnDockMouseMove;
            MouseLeave += OnDockMouseLeave;
            MouseDown += OnDockMouseDown;
            MouseUp += OnDockMouseUp;
            DragEnter += OnDockDragEnter;
            DragDrop += OnDockDragDrop;

            _targetVisible = !_config.AutoHide;
            _revealProgress = _targetVisible ? 1f : 0f;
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
            NativeMethods.EnableAcrylicGlass(Handle, _config.DarkTheme);
            RecalcLayoutAndPosition();
            UpdateSnowTimerState();
            Invalidate();
        }

        private void UpdateSnowTimerState()
        {
            bool shouldRun = _config.SnowEffect && _revealProgress > 0.05f && !IsDisposed;
            if (shouldRun && !_snowTimer.Enabled) _snowTimer.Start();
            else if (!shouldRun && _snowTimer.Enabled) _snowTimer.Stop();
        }

        private void OnSnowTick(object sender, EventArgs e)
        {
            if (!_config.SnowEffect || _revealProgress <= 0.05f)
            {
                _snowTimer.Stop();
                return;
            }
            _snow.Step(ClientSize.Width, ClientSize.Height);
            Invalidate();
            if (_pairedTray != null && !_pairedTray.IsDisposed)
            {
                _pairedTray.StepSnow();
            }
        }

        public void UpdateItems(List<DockAppItem> items)
        {
            _items = items ?? new List<DockAppItem>();

            string sig = BuildSignature(_items);
            if (sig != _lastItemsSignature)
            {
                _lastItemsSignature = sig;
                RecalcLayoutAndPosition();
                Invalidate();
            }
        }

        public void ApplyConfigVisuals()
        {
            if (!_config.AutoHide)
            {
                _targetVisible = true;
                EnsureAnimating();
            }
            if (_lastDarkTheme != _config.DarkTheme && IsHandleCreated)
            {
                _lastDarkTheme = _config.DarkTheme;
                NativeMethods.EnableAcrylicGlass(Handle, _config.DarkTheme);
            }
            RecalcLayoutAndPosition();
            UpdateSnowTimerState();
            Invalidate();
            if (_pairedTray != null && !_pairedTray.IsDisposed)
            {
                _pairedTray.ApplyConfigVisuals();
                _pairedTray.SetRevealProgress(_revealProgress);
            }
        }

        public void ForceReveal()
        {
            _mouseLeftAt = DateTime.MinValue;
            if (!_targetVisible)
            {
                _targetVisible = true;
                EnsureAnimating();
            }
        }

        public IntPtr PreviewHandle { get { return (_preview != null && _preview.IsHandleCreated) ? _preview.Handle : IntPtr.Zero; } }

        public void PollCursorForAutoHide(HashSet<IntPtr> ownHandles)
        {
            if (!_config.AutoHide)
            {
                if (!_targetVisible)
                {
                    _targetVisible = true;
                    EnsureAnimating();
                }
                return;
            }

            NativeMethods.POINT pt;
            if (!NativeMethods.GetCursorPos(out pt)) return;

            Rectangle sb = _screen.Bounds;
            bool inThisMonitorX = pt.X >= sb.Left && pt.X < sb.Right;
            bool atBottomTrigger = inThisMonitorX && pt.Y >= sb.Bottom - 5 && pt.Y <= sb.Bottom;
            bool insideDock = _revealProgress > 0.1f && Bounds.Contains(pt.X, pt.Y);
            bool insideTray = _pairedTray != null && !_pairedTray.IsDisposed &&
                              _revealProgress > 0.1f && _pairedTray.Bounds.Contains(pt.X, pt.Y);
            bool insidePreview = _preview != null && _preview.Visible &&
                                 new Rectangle(_preview.Left - 8, _preview.Top - 8, _preview.Width + 16, _preview.Height + 24).Contains(pt.X, pt.Y);
            bool trayBusy = _pairedTray != null && !_pairedTray.IsDisposed && _pairedTray.IsInteractionActive;

            // Hide preview if cursor left both dock and preview
            if (_preview != null && _preview.Visible && !insideDock && !insidePreview)
            {
                _preview.HidePreviews();
            }

            // Suppress bottom-edge trigger when a fullscreen game/video is active on this monitor
            if (atBottomTrigger && _revealProgress <= 0.1f && _config.DisableOnFullscreen &&
                NativeMethods.IsMonitorInFullscreen(_screen, ownHandles))
            {
                return;
            }

            if (atBottomTrigger || insideDock || insideTray || insidePreview || _contextMenuOpen || trayBusy || _isDraggingPin)
            {
                _mouseLeftAt = DateTime.MinValue;
                if (!_targetVisible)
                {
                    _targetVisible = true;
                    EnsureAnimating();
                }
            }
            else if (_targetVisible)
            {
                if (_mouseLeftAt == DateTime.MinValue)
                {
                    _mouseLeftAt = DateTime.UtcNow;
                }
                else if ((DateTime.UtcNow - _mouseLeftAt).TotalMilliseconds >= _config.HideDelayMs)
                {
                    _targetVisible = false;
                    _hoverIndex = -1;
                    _tooltip.Hide();
                    _preview.HidePreviews();
                    EnsureAnimating();
                }
            }
        }

        private void EnsureAnimating()
        {
            if (!_animTimer.Enabled) _animTimer.Start();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            bool stillMoving = false;

            float target = _targetVisible ? 1f : 0f;
            float speed = _targetVisible ? 0.24f : 0.19f;
            float diff = target - _revealProgress;
            if (Math.Abs(diff) < 0.012f)
            {
                _revealProgress = target;
            }
            else
            {
                _revealProgress += diff * speed;
                stillMoving = true;
            }

            PositionDockWindow();
            UpdateSnowTimerState();
            if (_pairedTray != null && !_pairedTray.IsDisposed)
            {
                _pairedTray.SetRevealProgress(_revealProgress);
            }
            Invalidate();

            if (!stillMoving)
            {
                _animTimer.Stop();
            }
        }

        private string BuildSignature(List<DockAppItem> items)
        {
            var sb = new System.Text.StringBuilder(items.Count * 28);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                sb.Append(it.Name).Append('|')
                  .Append(it.IsPinned ? '1' : '0')
                  .Append(it.IsRunning ? '1' : '0')
                  .Append(it.IsActive ? '1' : '0')
                  .Append(it.IsFlashing ? '1' : '0')
                  .Append(it.UnreadCount).Append('|')
                  .Append(it.ProgressPercent).Append('|')
                  .Append(it.Windows.Count).Append(';');
            }
            return sb.ToString();
        }

        private void RecalcLayoutAndPosition()
        {
            int iconSize = _config.IconSize;
            int iconSpacing = Math.Max(14, (int)(iconSize * 0.38f));
            int padX = 16;
            int padY = 8;

            int appsCount = _items.Count;
            int appsWidth = appsCount > 0 ? (appsCount * iconSize + (appsCount - 1) * iconSpacing) : iconSize;
            int totalW = padX * 2 + appsWidth;

            // Leave clean room on the right so the center dock never overlaps the right System Info pill
            int trayReserve = (_pairedTray != null && !_pairedTray.IsDisposed) ? (_pairedTray.Width + 28) * 2 : 300;
            int maxW = Math.Max(200, _screen.Bounds.Width - Math.Min(_screen.Bounds.Width / 2, trayReserve));
            if (totalW > maxW && appsCount > 0)
            {
                int avail = Math.Max(100, maxW - padX * 2);
                iconSize = Math.Max(24, (avail - (appsCount - 1) * 8) / appsCount);
                iconSpacing = 8;
                appsWidth = appsCount * iconSize + (appsCount - 1) * iconSpacing;
                totalW = padX * 2 + appsWidth;
            }

            _effectiveIconSize = iconSize;
            _dockWidth = totalW;
            _dockHeight = Math.Max(48, iconSize + padY * 2 + 2);

            _itemRects.Clear();
            int x = padX;
            int iconY = (_dockHeight - iconSize) / 2 + 1;
            for (int i = 0; i < appsCount; i++)
            {
                _itemRects.Add(new Rectangle(x, iconY, iconSize, iconSize));
                x += iconSize + iconSpacing;
            }

            PositionDockWindow();
        }

        private void PositionDockWindow()
        {
            if (IsDisposed || !IsHandleCreated) return;

            int shownTop = _screen.Bounds.Bottom - _dockHeight - _config.BottomMargin;
            int peek = (_config.AutoHide && _config.ShowHomeBarHint) ? 3 : 0;
            int hiddenTop = _screen.Bounds.Bottom - peek;

            int currentTop = (int)Math.Round(hiddenTop + (shownTop - hiddenTop) * _revealProgress);
            int currentLeft = _screen.Bounds.Left + (_screen.Bounds.Width - _dockWidth) / 2;

            if (Bounds.X != currentLeft || Bounds.Y != currentTop || Bounds.Width != _dockWidth || Bounds.Height != _dockHeight)
            {
                SetBounds(currentLeft, currentTop, _dockWidth, _dockHeight);
            }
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
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, RenderDock);
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void RenderDock(Graphics g)
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            bool dark = _config.DarkTheme;

            // Crisp macOS Liquid Glass top specular rim
            using (var sheenPen = new Pen(dark ? Color.FromArgb(62, 255, 255, 255) : Color.FromArgb(165, 255, 255, 255), 1f))
            {
                g.DrawLine(sheenPen, 8, 0.5f, w - 8, 0.5f);
            }

            // Translucent Liquid Glass tint over live DWM blur (clearly shows blurred content behind)
            Color glazeTop = dark ? Color.FromArgb(46, 26, 30, 40) : Color.FromArgb(72, 248, 250, 255);
            Color glazeBot = dark ? Color.FromArgb(32, 16, 18, 24) : Color.FromArgb(50, 236, 242, 250);
            using (var glaze = new LinearGradientBrush(new Rectangle(0, 0, w, h), glazeTop, glazeBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(glaze, 0, 0, w, h);
            }

            // Gentle falling snow particles + natural low snowdrift settled on the bottom edge
            if (_config.SnowEffect)
            {
                _snow.EnsureSize(w, h);
                _snow.Draw(g, dark);
                _snow.DrawBottomSnowBank(g, w, h, dark);
            }

            // App icons + crisp zero-jitter pop on hover + running indicators
            for (int i = 0; i < _items.Count && i < _itemRects.Count; i++)
            {
                var item = _items[i];
                var rect = _itemRects[i];
                bool hovered = (_hoverIndex == i && _revealProgress > 0.8f);

                if (item.IsFlashing)
                {
                    // Warm orange-coral attention glow behind icon (Windows taskbar flash alert)
                    using (var tp = DockPaintHelper.RoundedRect(new RectangleF(rect.X - 5, rect.Y - 4, rect.Width + 10, rect.Height + 9), 9f))
                    using (var tb = new SolidBrush(Color.FromArgb(hovered ? 125 : 92, 255, 112, 46)))
                    {
                        g.FillPath(tb, tp);
                    }
                }
                else if (item.IsActive || hovered)
                {
                    int alpha = hovered ? 42 : 26;
                    Color tileC = dark
                        ? Color.FromArgb(alpha, 255, 255, 255)
                        : Color.FromArgb(alpha, 0, 0, 0);
                    using (var tp = DockPaintHelper.RoundedRect(new RectangleF(rect.X - 5, rect.Y - 4, rect.Width + 10, rect.Height + 9), 9f))
                    using (var tb = new SolidBrush(tileC))
                    {
                        g.FillPath(tb, tp);
                    }
                }

                // Crisp integer-aligned subtle pop (2px larger, 2px lift — zero wobble/shimmer)
                Rectangle drawRect = hovered
                    ? new Rectangle(rect.X - 1, rect.Y - 2, rect.Width + 2, rect.Height + 2)
                    : rect;

                if (item.Icon != null)
                {
                    g.DrawImage(item.Icon, drawRect);
                }

                // Taskbar Progress Bar overlay (green bar along bottom of icon)
                if (item.ProgressPercent >= 0)
                {
                    float barX = rect.X - 1f;
                    float barW = rect.Width + 2f;
                    float barH = 3.5f;
                    float barY = rect.Bottom + 0.5f;
                    using (var trackPath = DockPaintHelper.RoundedRect(new RectangleF(barX, barY, barW, barH), 1.8f))
                    using (var trackBrush = new SolidBrush(Color.FromArgb(145, 15, 20, 28)))
                    {
                        g.FillPath(trackBrush, trackPath);
                    }
                    float fillW = Math.Max(4f, barW * (item.ProgressPercent / 100f));
                    using (var fillPath = DockPaintHelper.RoundedRect(new RectangleF(barX, barY, fillW, barH), 1.8f))
                    using (var fillBrush = new SolidBrush(Color.FromArgb(255, 52, 211, 100)))
                    {
                        g.FillPath(fillBrush, fillPath);
                    }
                }

                // Unread message badge pill (top-right corner of icon, e.g. Zalo/Discord/Messenger)
                if (item.UnreadCount > 0)
                {
                    string badgeText = item.UnreadCount > 99 ? "99+" : item.UnreadCount.ToString();
                    float bw = badgeText.Length > 2 ? 22f : (badgeText.Length > 1 ? 17f : 14f);
                    float bh = 14f;
                    var badgeRect = new RectangleF(drawRect.Right - bw + 4f, drawRect.Top - 2f, bw, bh);
                    using (var bp = DockPaintHelper.RoundedRect(badgeRect, 7f))
                    using (var bb = new SolidBrush(Color.FromArgb(245, 238, 64, 58)))
                    using (var bTxt = new SolidBrush(Color.White))
                    using (var fBadge = new Font("Segoe UI Variable Small", 6.8f, FontStyle.Bold))
                    using (var sfB = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.FillPath(bb, bp);
                        g.DrawString(badgeText, fBadge, bTxt, badgeRect, sfB);
                    }
                }

                if (item.IsRunning)
                {
                    float dotW = (item.IsActive || item.IsFlashing) ? 16f : 5f;
                    float dotH = 3f;
                    float dotX = rect.X + (rect.Width - dotW) / 2f;
                    float dotY = 3.0f;
                    Color dotColor = item.IsFlashing
                        ? Color.FromArgb(255, 255, 96, 48)
                        : (item.IsActive
                            ? (dark ? Color.FromArgb(255, 255, 176, 66) : Color.FromArgb(255, 232, 122, 24))
                            : (dark ? Color.FromArgb(210, 255, 206, 130) : Color.FromArgb(195, 210, 120, 42)));

                    using (var dp = DockPaintHelper.RoundedRect(new RectangleF(dotX, dotY, dotW, dotH), 1.5f))
                    using (var db = new SolidBrush(dotColor))
                    {
                        g.FillPath(db, dp);
                    }
                }
            }
        }

        private int HitTest(Point p)
        {
            for (int i = 0; i < _itemRects.Count; i++)
            {
                var r = _itemRects[i];
                var expanded = new Rectangle(r.X - 3, 0, r.Width + 6, Height);
                if (expanded.Contains(p)) return i;
            }
            return -1;
        }

        private void OnDockMouseMove(object sender, MouseEventArgs e)
        {
            if (_revealProgress < 0.7f) return;

            // Handle drag-to-reorder for pinned icons
            if (_dragPinIndex >= 0 && e.Button == MouseButtons.Left)
            {
                if (!_isDraggingPin && Math.Abs(e.X - _dragStartPoint.X) > 6)
                {
                    _isDraggingPin = true;
                    _tooltip.Hide();
                    _preview.HidePreviews();
                    _previewTimer.Stop();
                }

                if (_isDraggingPin)
                {
                    int targetIdx = HitTest(e.Location);
                    if (targetIdx >= 0 && targetIdx < _config.PinnedApps.Count && targetIdx != _dragPinIndex)
                    {
                        var moved = _config.PinnedApps[_dragPinIndex];
                        _config.PinnedApps.RemoveAt(_dragPinIndex);
                        _config.PinnedApps.Insert(targetIdx, moved);
                        _dragPinIndex = targetIdx;
                        _hoverIndex = targetIdx;
                        if (_onConfigChanged != null) _onConfigChanged();
                    }
                    return;
                }
            }

            int hit = HitTest(e.Location);
            if (hit != _hoverIndex)
            {
                _hoverIndex = hit;
                Cursor = (hit != -1) ? Cursors.Hand : Cursors.Default;
                UpdateTooltipAndPreview();
                Invalidate();
            }
        }

        private void UpdateTooltipAndPreview()
        {
            _previewTimer.Stop();
            _pendingPreviewIndex = -1;

            if (_hoverIndex < 0 || _hoverIndex >= _items.Count || _hoverIndex >= _itemRects.Count || _contextMenuOpen || _isDraggingPin || _revealProgress < 0.85f)
            {
                _tooltip.Hide();
                return;
            }

            var it = _items[_hoverIndex];
            if (it.IsRunning && it.Windows.Count > 0)
            {
                _tooltip.Hide();
                _pendingPreviewIndex = _hoverIndex;
                if (_preview.Visible)
                {
                    // Switch preview immediately if already showing one
                    ShowPreviewForIndex(_hoverIndex);
                }
                else
                {
                    _previewTimer.Start();
                }
            }
            else
            {
                _preview.HidePreviews();
                int centerX = Left + _itemRects[_hoverIndex].Left + _itemRects[_hoverIndex].Width / 2;
                _tooltip.ShowTip(it.Name, centerX, Top, _screen, _config.DarkTheme);
            }
        }

        private void OnPreviewTimerTick(object sender, EventArgs e)
        {
            _previewTimer.Stop();
            if (_pendingPreviewIndex >= 0 && _pendingPreviewIndex == _hoverIndex && !_isDraggingPin && !_contextMenuOpen)
            {
                ShowPreviewForIndex(_pendingPreviewIndex);
            }
        }

        private void ShowPreviewForIndex(int idx)
        {
            if (idx < 0 || idx >= _items.Count || idx >= _itemRects.Count) return;
            var it = _items[idx];
            if (!it.IsRunning || it.Windows.Count == 0) return;
            int centerX = Left + _itemRects[idx].Left + _itemRects[idx].Width / 2;
            _preview.ShowPreviews(it.Windows, centerX, Top, _screen, _config.DarkTheme);
        }

        private void OnDockMouseLeave(object sender, EventArgs e)
        {
            _previewTimer.Stop();
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Cursor = Cursors.Default;
                _tooltip.Hide();
                Invalidate();
            }
        }

        private void OnDockMouseDown(object sender, MouseEventArgs e)
        {
            int hit = HitTest(e.Location);

            if (e.Button == MouseButtons.Left)
            {
                if (hit >= 0 && hit < _items.Count)
                {
                    if (_items[hit].IsPinned && hit < _config.PinnedApps.Count)
                    {
                        _dragPinIndex = hit;
                        _dragStartPoint = e.Location;
                        _isDraggingPin = false;
                    }
                    else
                    {
                        _preview.HidePreviews();
                        bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
                        WindowTracker.ActivateOrToggleItem(_items[hit], shift);
                    }
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                if (hit >= 0 && hit < _items.Count)
                {
                    _preview.HidePreviews();
                    WindowTracker.ActivateOrToggleItem(_items[hit], true);
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                _tooltip.Hide();
                _preview.HidePreviews();
                ShowContextMenu(hit, e.Location);
            }
        }

        private void OnDockMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            if (_dragPinIndex >= 0)
            {
                bool wasDragging = _isDraggingPin;
                int idx = _dragPinIndex;
                _dragPinIndex = -1;
                _isDraggingPin = false;

                if (wasDragging)
                {
                    _config.Save();
                }
                else if (idx >= 0 && idx < _items.Count)
                {
                    _preview.HidePreviews();
                    bool shift = (ModifierKeys & Keys.Shift) == Keys.Shift;
                    WindowTracker.ActivateOrToggleItem(_items[idx], shift);
                }
            }
        }

        private void ShowContextMenu(int hit, Point loc)
        {
            _menu.Items.Clear();

            if (hit >= 0 && hit < _items.Count)
            {
                var item = _items[hit];

                if (item.Windows.Count > 1)
                {
                    foreach (var w in item.Windows)
                    {
                        var winCopy = w;
                        string label = winCopy.Title.Length > 42 ? winCopy.Title.Substring(0, 42) + "..." : winCopy.Title;
                        _menu.Items.Add(label, null, (s, e) => WindowTracker.FocusWindow(winCopy.Handle));
                    }
                    _menu.Items.Add(new ToolStripSeparator());
                }

                if (!string.IsNullOrEmpty(item.ExePath))
                {
                    _menu.Items.Add(item.IsRunning ? "Open New Window" : "Open " + item.Name, null,
                        (s, e) => WindowTracker.LaunchApp(item.ExePath, item.Arguments, item.WorkingDirectory));

                    if (item.IsPinned)
                    {
                        _menu.Items.Add("Unpin from Dock", null, (s, e) =>
                        {
                            _config.PinnedApps.RemoveAll(p => string.Equals(p.Path, item.ExePath, StringComparison.OrdinalIgnoreCase));
                            _config.Save();
                            if (_onConfigChanged != null) _onConfigChanged();
                        });
                    }
                    else
                    {
                        _menu.Items.Add("Pin to Dock", null, (s, e) =>
                        {
                            _config.PinnedApps.Add(new PinnedApp
                            {
                                Name = item.Name,
                                Path = item.ExePath,
                                Arguments = "",
                                WorkingDirectory = Path.GetDirectoryName(item.ExePath) ?? ""
                            });
                            _config.Save();
                            if (_onConfigChanged != null) _onConfigChanged();
                        });
                    }
                }

                if (item.IsRunning)
                {
                    var closeItem = new ToolStripMenuItem(item.Windows.Count > 1 ? "Close All Windows" : "Close Window");
                    closeItem.Click += (s, e) =>
                    {
                        foreach (var w in item.Windows) WindowTracker.CloseWindow(w.Handle);
                    };
                    _menu.Items.Add(closeItem);

                    var endTaskItem = new ToolStripMenuItem("End Task (Force Quit)");
                    endTaskItem.ForeColor = Color.FromArgb(200, 40, 40);
                    endTaskItem.Click += (s, e) =>
                    {
                        WindowTracker.ForceQuitItem(item);
                    };
                    _menu.Items.Add(endTaskItem);
                }

                _menu.Items.Add(new ToolStripSeparator());
            }

            var autoHideItem = new ToolStripMenuItem("Auto-Hide Dock") { Checked = _config.AutoHide };
            autoHideItem.Click += (s, e) =>
            {
                _config.AutoHide = !_config.AutoHide;
                _config.Save();
                if (_onConfigChanged != null) _onConfigChanged();
            };
            _menu.Items.Add(autoHideItem);

            var nativeTbItem = new ToolStripMenuItem("Hide Windows Taskbar") { Checked = _config.HideNativeTaskbar };
            nativeTbItem.Click += (s, e) =>
            {
                _config.HideNativeTaskbar = !_config.HideNativeTaskbar;
                NativeMethods.SetNativeTaskbarVisible(!_config.HideNativeTaskbar);
                _config.Save();
                if (_onConfigChanged != null) _onConfigChanged();
            };
            _menu.Items.Add(nativeTbItem);

            var snowItem = new ToolStripMenuItem("Snow Effect") { Checked = _config.SnowEffect };
            snowItem.Click += (s, e) =>
            {
                _config.SnowEffect = !_config.SnowEffect;
                _config.Save();
                if (_onConfigChanged != null) _onConfigChanged();
            };
            _menu.Items.Add(snowItem);

            _menu.Items.Add("Import Windows Taskbar Pins", null, (s, e) =>
            {
                if (_config.ImportFromWindowsTaskbar(true) > 0)
                {
                    _config.Save();
                    if (_onConfigChanged != null) _onConfigChanged();
                }
            });
            _menu.Items.Add("Dock Settings...", null, (s, e) => { if (_onOpenSettings != null) _onOpenSettings(); });
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("Exit NmtDock", null, (s, e) => { if (_onRequestExit != null) _onRequestExit(); });

            _contextMenuOpen = true;
            Point screenPt = PointToScreen(new Point(loc.X, 0));
            _menu.Show(screenPt, ToolStripDropDownDirection.AboveRight);
            NativeMethods.SetForegroundWindow(_menu.Handle);
        }

        private void OnDockDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void OnDockDragDrop(object sender, DragEventArgs e)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null) return;

            bool changed = false;
            foreach (string f in files)
            {
                if (string.IsNullOrEmpty(f) || !File.Exists(f)) continue;
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext != ".exe" && ext != ".lnk") continue;

                bool exists = _config.PinnedApps.Exists(p => string.Equals(p.Path, f, StringComparison.OrdinalIgnoreCase));
                if (!exists)
                {
                    _config.PinnedApps.Add(new PinnedApp
                    {
                        Name = Path.GetFileNameWithoutExtension(f),
                        Path = f,
                        Arguments = ""
                    });
                    changed = true;
                }
            }

            if (changed)
            {
                _config.Save();
                if (_onConfigChanged != null) _onConfigChanged();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Stop();
                _animTimer.Dispose();
                _snowTimer.Stop();
                _snowTimer.Dispose();
                _previewTimer.Stop();
                _previewTimer.Dispose();
                _menu.Dispose();
                _tooltip.Dispose();
                _preview.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
