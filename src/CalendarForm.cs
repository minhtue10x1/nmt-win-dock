using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace NmtDock
{
    public class CalendarForm : Form
    {
        private readonly DockConfig _config;
        private readonly Timer _clockTimer;
        private readonly Timer _snowTimer;
        private readonly SnowField _snow;

        private DateTime _viewMonth;
        private Rectangle _prevBtnRect;
        private Rectangle _nextBtnRect;
        private Rectangle _todayBtnRect;
        private int _hoverBtn = -1; // -1 none, 0 prev, 1 next, 2 today

        private static readonly string[] DayNames = { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };

        public CalendarForm(DockConfig config)
        {
            _config = config;
            _viewMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(292, 326);
            BackColor = Color.Black;

            _prevBtnRect = new Rectangle(216, 72, 28, 26);
            _nextBtnRect = new Rectangle(248, 72, 28, 26);
            _todayBtnRect = new Rectangle(16, 72, 180, 26);

            MouseMove += OnCalMouseMove;
            MouseLeave += (s, e) => { if (_hoverBtn != -1) { _hoverBtn = -1; Cursor = Cursors.Default; Invalidate(); } };
            MouseDown += OnCalMouseDown;
            MouseWheel += OnCalMouseWheel;
            Deactivate += (s, e) => { Hide(); };

            _clockTimer = new Timer { Interval = 1000 };
            _clockTimer.Tick += (s, e) => { if (Visible) Invalidate(); };

            _snow = new SnowField(0x4F29);
            _snowTimer = new Timer { Interval = 45 };
            _snowTimer.Tick += (s, e) =>
            {
                if (!Visible || !_config.SnowEffect) { _snowTimer.Stop(); return; }
                _snow.Step(ClientSize.Width, ClientSize.Height);
                Invalidate();
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.EnableAcrylicGlass(Handle, _config.DarkTheme);
        }

        public void ShowNear(Point anchorRightTop, Screen screen)
        {
            _viewMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            int left = Math.Max(screen.Bounds.Left + 8, Math.Min(screen.Bounds.Right - Width - 8, anchorRightTop.X - Width));
            int top = Math.Max(screen.Bounds.Top + 8, anchorRightTop.Y - Height - 10);
            Location = new Point(left, top);

            _clockTimer.Start();
            if (_config.SnowEffect) _snowTimer.Start();
            Show();
            Activate();
            Invalidate();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (!Visible)
            {
                _clockTimer.Stop();
                _snowTimer.Stop();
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
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, RenderCalendar);
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void RenderCalendar(Graphics g)
        {
            bool dark = _config.DarkTheme;
            Color fg = dark ? Color.FromArgb(248, 250, 255) : Color.FromArgb(20, 24, 34);
            Color subFg = dark ? Color.FromArgb(182, 194, 214) : Color.FromArgb(78, 86, 104);
            Color dimFg = dark ? Color.FromArgb(100, 110, 128) : Color.FromArgb(150, 158, 174);
            Color hoverBg = dark ? Color.FromArgb(46, 255, 255, 255) : Color.FromArgb(55, 0, 0, 0);
            Color accent = Color.FromArgb(255, 68, 152, 255);

            // Frosted winter glass background
            Color bgTop = dark
                ? (_config.SnowEffect ? Color.FromArgb(128, 18, 26, 40) : Color.FromArgb(105, 20, 22, 30))
                : Color.FromArgb(135, 244, 248, 255);
            Color bgBot = dark
                ? (_config.SnowEffect ? Color.FromArgb(108, 12, 18, 30) : Color.FromArgb(88, 14, 16, 22))
                : Color.FromArgb(115, 232, 240, 252);
            using (var grad = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), bgTop, bgBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(grad, 0, 0, Width, Height);
            }

            if (_config.SnowEffect)
            {
                _snow.EnsureSize(Width, Height);
                _snow.Draw(g, dark);
                _snow.DrawBottomSnowBank(g, Width, Height, dark);
            }

            // Top specular rim
            Color rim = _config.SnowEffect
                ? (dark ? Color.FromArgb(88, 210, 235, 255) : Color.FromArgb(180, 255, 255, 255))
                : (dark ? Color.FromArgb(62, 255, 255, 255) : Color.FromArgb(155, 255, 255, 255));
            using (var pen = new Pen(rim, 1f))
            {
                g.DrawLine(pen, 8, 0.5f, Width - 8, 0.5f);
            }

            // 1. Live Clock + Full Date Header
            using (var fClock = new Font("Segoe UI Variable Display", 19f, FontStyle.Bold))
            using (var fDate = new Font("Segoe UI Variable Text", 8.6f, FontStyle.Regular))
            using (var bFg = new SolidBrush(fg))
            using (var bSub = new SolidBrush(subFg))
            {
                g.DrawString(DateTime.Now.ToString("HH:mm:ss"), fClock, bFg, 16, 10);
                g.DrawString(DateTime.Now.ToString("dddd, dd MMMM yyyy"), fDate, bSub, 18, 43);
            }

            // Subtle divider
            using (var pen = new Pen(dark ? Color.FromArgb(32, 255, 255, 255) : Color.FromArgb(32, 0, 0, 0), 1f))
            {
                g.DrawLine(pen, 16, 65, Width - 16, 65);
            }

            // 2. Month/Year Title + Prev/Next Buttons
            if (_hoverBtn == 2)
            {
                using (var p = DockPaintHelper.RoundedRect(_todayBtnRect, 6f))
                using (var b = new SolidBrush(hoverBg))
                    g.FillPath(b, p);
            }
            using (var fMonth = new Font("Segoe UI Variable Text", 9.6f, FontStyle.Bold))
            using (var bFg = new SolidBrush(fg))
            using (var sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(_viewMonth.ToString("MMMM yyyy"), fMonth, bFg, new RectangleF(_todayBtnRect.X + 4, _todayBtnRect.Y, _todayBtnRect.Width - 4, _todayBtnRect.Height), sfL);
            }

            using (var fGlyph = new Font("Segoe Fluent Icons", 9.5f))
            using (var bFg = new SolidBrush(fg))
            using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                if (_hoverBtn == 0)
                {
                    using (var p = DockPaintHelper.RoundedRect(_prevBtnRect, 6f))
                    using (var b = new SolidBrush(hoverBg))
                        g.FillPath(b, p);
                }
                g.DrawString("\uE70E", fGlyph, bFg, _prevBtnRect, sfC);

                if (_hoverBtn == 1)
                {
                    using (var p = DockPaintHelper.RoundedRect(_nextBtnRect, 6f))
                    using (var b = new SolidBrush(hoverBg))
                        g.FillPath(b, p);
                }
                g.DrawString("\uE70D", fGlyph, bFg, _nextBtnRect, sfC);
            }

            // 3. Day-of-week header
            int gridX = 16;
            int gridY = 104;
            int cellW = 37;
            int cellH = 31;

            using (var fDow = new Font("Segoe UI Variable Small", 8f, FontStyle.Bold))
            using (var fDay = new Font("Segoe UI Variable Text", 8.8f, FontStyle.Regular))
            using (var fToday = new Font("Segoe UI Variable Text", 8.8f, FontStyle.Bold))
            using (var bSub = new SolidBrush(subFg))
            using (var bFg = new SolidBrush(fg))
            using (var bDim = new SolidBrush(dimFg))
            using (var bWknd = new SolidBrush(dark ? Color.FromArgb(230, 148, 206, 255) : Color.FromArgb(220, 32, 108, 204)))
            using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int c = 0; c < 7; c++)
                {
                    var r = new RectangleF(gridX + c * cellW, gridY, cellW, 22);
                    g.DrawString(DayNames[c], fDow, c >= 5 ? bWknd : bSub, r, sfC);
                }

                // 4. Calendar days (6 rows x 7 cols, Monday-first)
                DateTime today = DateTime.Today;
                int offset = ((int)_viewMonth.DayOfWeek + 6) % 7; // Monday = 0 .. Sunday = 6
                DateTime startDate = _viewMonth.AddDays(-offset);

                int daysStartY = gridY + 24;
                for (int i = 0; i < 42; i++)
                {
                    DateTime d = startDate.AddDays(i);
                    int row = i / 7;
                    int col = i % 7;
                    var cell = new RectangleF(gridX + col * cellW, daysStartY + row * cellH, cellW, cellH);

                    bool isThisMonth = (d.Month == _viewMonth.Month && d.Year == _viewMonth.Year);
                    bool isToday = (d == today);

                    if (isToday)
                    {
                        var pill = new RectangleF(cell.X + 4, cell.Y + 2, cell.Width - 8, cell.Height - 4);
                        using (var p = DockPaintHelper.RoundedRect(pill, 13f))
                        using (var b = new SolidBrush(accent))
                        {
                            g.FillPath(b, p);
                        }
                        using (var bWhite = new SolidBrush(Color.White))
                        {
                            g.DrawString(d.Day.ToString(), fToday, bWhite, cell, sfC);
                        }
                    }
                    else
                    {
                        Brush tb = !isThisMonth ? bDim : (col >= 5 ? bWknd : bFg);
                        g.DrawString(d.Day.ToString(), fDay, tb, cell, sfC);
                    }
                }
            }
        }

        private int HitTest(Point p)
        {
            if (_prevBtnRect.Contains(p)) return 0;
            if (_nextBtnRect.Contains(p)) return 1;
            if (_todayBtnRect.Contains(p)) return 2;
            return -1;
        }

        private void OnCalMouseMove(object sender, MouseEventArgs e)
        {
            int h = HitTest(e.Location);
            if (h != _hoverBtn)
            {
                _hoverBtn = h;
                Cursor = (h != -1) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void OnCalMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int h = HitTest(e.Location);
            if (h == 0)
            {
                _viewMonth = _viewMonth.AddMonths(-1);
                Invalidate();
            }
            else if (h == 1)
            {
                _viewMonth = _viewMonth.AddMonths(1);
                Invalidate();
            }
            else if (h == 2)
            {
                _viewMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                Invalidate();
            }
        }

        private void OnCalMouseWheel(object sender, MouseEventArgs e)
        {
            _viewMonth = _viewMonth.AddMonths(e.Delta > 0 ? -1 : 1);
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _clockTimer.Dispose();
                _snowTimer.Stop();
                _snowTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
