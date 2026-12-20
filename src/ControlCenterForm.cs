using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.NetworkInformation;
using System.Windows.Forms;

namespace NmtDock
{
    public class ControlCenterForm : Form
    {
        private readonly DockConfig _config;
        private readonly Action _onOpenSettings;
        private readonly Action _onConfigChanged;
        private readonly Action _onVolumeChanged;
        private readonly Timer _refreshTimer;
        private readonly Timer _snowTimer;
        private readonly SnowField _snow;

        private int _vol = 50;
        private bool _muted = false;
        private bool _netUp = true;
        private bool _isEth = false;
        private string _wifiName = null;
        private string _btDevices = null;
        private bool _hasBattery = false;
        private int _batPct = 100;
        private bool _batCharging = false;

        private Rectangle _wifiCardRect;
        private Rectangle _btCardRect;
        private Rectangle _muteBtnRect;
        private Rectangle _sliderRect;
        private readonly Rectangle[] _tileRects = new Rectangle[6];
        private readonly Rectangle[] _powerRects = new Rectangle[3]; // 0=Sleep, 1=Restart, 2=Shutdown
        private int _hoverTile = -1; // -1 none, -2 mute, -3 slider, -4 wifi, -5 bt, 0..5 tiles, 10..12 power
        private bool _draggingSlider = false;

        public ControlCenterForm(
            DockConfig config,
            Action onOpenSettings,
            Action onConfigChanged,
            Action onVolumeChanged)
        {
            _config = config;
            _onOpenSettings = onOpenSettings;
            _onConfigChanged = onConfigChanged;
            _onVolumeChanged = onVolumeChanged;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(312, 378);
            BackColor = Color.Black;

            BuildLayoutRects();

            MouseMove += OnCcMouseMove;
            MouseLeave += (s, e) => { if (!_draggingSlider && _hoverTile != -1) { _hoverTile = -1; Cursor = Cursors.Default; Invalidate(); } };
            MouseDown += OnCcMouseDown;
            MouseUp += (s, e) => { _draggingSlider = false; };
            Deactivate += (s, e) => { Hide(); };

            _refreshTimer = new Timer { Interval = 1000 };
            _refreshTimer.Tick += (s, e) => { if (Visible) { RefreshState(); Invalidate(); } };

            _snow = new SnowField(0x7C23);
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

        private void BuildLayoutRects()
        {
            _wifiCardRect = new Rectangle(16, 72, 136, 46);
            _btCardRect = new Rectangle(160, 72, 136, 46);

            _muteBtnRect = new Rectangle(24, 140, 32, 32);
            _sliderRect = new Rectangle(64, 144, 222, 24);

            int tw = 136;
            int th = 38;
            int x1 = 16;
            int x2 = 160;
            int y0 = 192;
            for (int r = 0; r < 3; r++)
            {
                _tileRects[r * 2] = new Rectangle(x1, y0 + r * 44, tw, th);
                _tileRects[r * 2 + 1] = new Rectangle(x2, y0 + r * 44, tw, th);
            }

            // Bottom Power Row (Sleep | Restart | Shut down)
            int py = y0 + 3 * 44 + 4;
            int pw = 88;
            int pgap = 8;
            for (int i = 0; i < 3; i++)
            {
                _powerRects[i] = new Rectangle(16 + i * (pw + pgap), py, pw, 34);
            }
        }

        public void ShowNear(Point anchorRightTop, Screen screen)
        {
            RefreshState();

            int left = Math.Max(screen.Bounds.Left + 8, Math.Min(screen.Bounds.Right - Width - 8, anchorRightTop.X - Width));
            int top = Math.Max(screen.Bounds.Top + 8, anchorRightTop.Y - Height - 10);
            Location = new Point(left, top);

            _refreshTimer.Start();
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
                _refreshTimer.Stop();
                _snowTimer.Stop();
            }
        }

        private void RefreshState()
        {
            _vol = AudioHelper.GetMasterVolumePercent();
            _muted = AudioHelper.GetMute();

            try
            {
                _netUp = NetworkInterface.GetIsNetworkAvailable();
                _isEth = false;
                if (_netUp)
                {
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (nic.OperationalStatus == OperationalStatus.Up &&
                            nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                        {
                            _isEth = true;
                            break;
                        }
                    }
                }
            }
            catch { _netUp = true; }

            _wifiName = ConnectivityHelper.GetConnectedWifiName();
            _btDevices = ConnectivityHelper.GetConnectedBluetoothDevices();

            PowerStatus ps = SystemInformation.PowerStatus;
            _hasBattery = ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery;
            if (_hasBattery)
            {
                _batPct = Math.Max(0, Math.Min(100, (int)Math.Round(ps.BatteryLifePercent * 100f)));
                _batCharging = ps.PowerLineStatus == PowerLineStatus.Online;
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
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, RenderPanel);
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void RenderPanel(Graphics g)
        {
            bool dark = _config.DarkTheme;
            Color fg = dark ? Color.FromArgb(248, 250, 255) : Color.FromArgb(22, 26, 36);
            Color subFg = dark ? Color.FromArgb(182, 192, 210) : Color.FromArgb(80, 88, 106);
            Color cardBg = dark ? Color.FromArgb(32, 255, 255, 255) : Color.FromArgb(55, 255, 255, 255);
            Color cardHover = dark ? Color.FromArgb(54, 255, 255, 255) : Color.FromArgb(95, 255, 255, 255);
            Color accent = Color.FromArgb(255, 68, 152, 255);

            // Translucent winter-tinted frosted glass over live DWM blur
            Color bgTop = dark
                ? (_config.SnowEffect ? Color.FromArgb(118, 18, 26, 40) : Color.FromArgb(88, 22, 25, 34))
                : Color.FromArgb(118, 244, 248, 255);
            Color bgBot = dark
                ? (_config.SnowEffect ? Color.FromArgb(98, 12, 18, 30) : Color.FromArgb(72, 14, 16, 22))
                : Color.FromArgb(96, 232, 240, 252);
            using (var bgGrad = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), bgTop, bgBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(bgGrad, 0, 0, Width, Height);
            }

            // Gentle winter snow particles + soft bottom snowdrift inside Control Center
            if (_config.SnowEffect)
            {
                _snow.EnsureSize(Width, Height);
                _snow.Draw(g, dark);
                _snow.DrawBottomSnowBank(g, Width, Height, dark);
            }

            // Top icy specular highlight
            Color topRim = _config.SnowEffect
                ? (dark ? Color.FromArgb(88, 210, 235, 255) : Color.FromArgb(180, 255, 255, 255))
                : (dark ? Color.FromArgb(62, 255, 255, 255) : Color.FromArgb(155, 255, 255, 255));
            using (var pen = new Pen(topRim, 1f))
            {
                g.DrawLine(pen, 8, 0.5f, Width - 8, 0.5f);
            }

            // 1. Header: Large crisp Clock + Date (plus subtle winter snowflake accent)
            using (var fClock = new Font("Segoe UI Variable Display", 20f, FontStyle.Bold))
            using (var fDate = new Font("Segoe UI Variable Text", 8.8f, FontStyle.Regular))
            using (var bFg = new SolidBrush(fg))
            using (var bSub = new SolidBrush(subFg))
            {
                g.DrawString(DateTime.Now.ToString("HH:mm:ss"), fClock, bFg, 16, 12);
                g.DrawString(DateTime.Now.ToString("dddd, dd MMMM yyyy"), fDate, bSub, 18, 46);
            }

            if (_config.SnowEffect)
            {
                using (var fFlake = new Font("Segoe UI Symbol", 13f, FontStyle.Regular))
                using (var bFlake = new SolidBrush(dark ? Color.FromArgb(120, 195, 230, 255) : Color.FromArgb(130, 90, 155, 225)))
                using (var sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString("❄", fFlake, bFlake, new RectangleF(Width - 52, 12, 36, 26), sfR);
                }
            }

            // Battery / Power badge in top-right header
            using (var fPwr = new Font("Segoe UI Variable Small", 8f, FontStyle.Regular))
            using (var bPwr = new SolidBrush(subFg))
            using (var sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                string pwrText = _hasBattery
                    ? (_batPct + "%" + (_batCharging ? " ⚡" : ""))
                    : "AC Power";
                g.DrawString(pwrText, fPwr, bPwr, new RectangleF(Width - 110, 44, 94, 18), sfR);
            }

            // 2. Connectivity Cards (Wi-Fi + Bluetooth with exact connected names!)
            using (var fGlyph = new Font("Segoe Fluent Icons", 11.5f))
            using (var fTitle = new Font("Segoe UI Variable Text", 8.2f, FontStyle.Bold))
            using (var fSub = new Font("Segoe UI Variable Small", 7.8f, FontStyle.Regular))
            using (var sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                // Left Card: Wi-Fi / Ethernet
                bool wifiConnected = _netUp && (!string.IsNullOrEmpty(_wifiName) || _isEth);
                Color wifiBg = _hoverTile == -4 ? cardHover : cardBg;
                using (var p = DockPaintHelper.RoundedRect(_wifiCardRect, 11f))
                using (var b = new SolidBrush(wifiBg))
                {
                    g.FillPath(b, p);
                }
                string netGlyph = !_netUp ? "\uF384" : (_isEth && string.IsNullOrEmpty(_wifiName) ? "\uE839" : "\uE701");
                string netTitle = _isEth && string.IsNullOrEmpty(_wifiName) ? "Ethernet" : "Wi-Fi";
                string netSub = !_netUp ? "Offline" : (!string.IsNullOrEmpty(_wifiName) ? _wifiName : "Connected");
                Color wifiIconColor = wifiConnected ? Color.FromArgb(255, 110, 192, 255) : subFg;

                using (var bIcon = new SolidBrush(wifiIconColor))
                using (var bFg = new SolidBrush(fg))
                using (var bSub = new SolidBrush(subFg))
                {
                    g.DrawString(netGlyph, fGlyph, bIcon, new RectangleF(_wifiCardRect.Left + 9, _wifiCardRect.Top, 22, _wifiCardRect.Height), sfL);
                    g.DrawString(netTitle, fTitle, bFg, new RectangleF(_wifiCardRect.Left + 34, _wifiCardRect.Top + 6, _wifiCardRect.Width - 40, 16), sfL);
                    g.DrawString(netSub, fSub, bSub, new RectangleF(_wifiCardRect.Left + 34, _wifiCardRect.Top + 23, _wifiCardRect.Width - 40, 16), sfL);
                }

                // Right Card: Bluetooth
                bool btConnected = !string.IsNullOrEmpty(_btDevices);
                Color btBg = _hoverTile == -5 ? cardHover : cardBg;
                using (var p = DockPaintHelper.RoundedRect(_btCardRect, 11f))
                using (var b = new SolidBrush(btBg))
                {
                    g.FillPath(b, p);
                }
                Color btIconColor = btConnected ? Color.FromArgb(255, 110, 192, 255) : subFg;
                string btSub = btConnected ? _btDevices : "Not connected";

                using (var bIcon = new SolidBrush(btIconColor))
                using (var bFg = new SolidBrush(fg))
                using (var bSub = new SolidBrush(subFg))
                {
                    g.DrawString("\uE702", fGlyph, bIcon, new RectangleF(_btCardRect.Left + 9, _btCardRect.Top, 22, _btCardRect.Height), sfL);
                    g.DrawString("Bluetooth", fTitle, bFg, new RectangleF(_btCardRect.Left + 34, _btCardRect.Top + 6, _btCardRect.Width - 40, 16), sfL);
                    g.DrawString(btSub, fSub, bSub, new RectangleF(_btCardRect.Left + 34, _btCardRect.Top + 23, _btCardRect.Width - 40, 16), sfL);
                }
            }

            // 3. macOS Pill Volume Card
            var volCard = new Rectangle(16, 126, Width - 32, 56);
            using (var p = DockPaintHelper.RoundedRect(volCard, 12f))
            using (var b = new SolidBrush(cardBg))
            {
                g.FillPath(b, p);
            }

            // Mute circle button
            using (var mp = DockPaintHelper.RoundedRect(_muteBtnRect, 16f))
            using (var mb = new SolidBrush(_hoverTile == -2 ? cardHover : Color.FromArgb(dark ? 28 : 42, dark ? 255 : 0, dark ? 255 : 0, dark ? 255 : 0)))
            {
                g.FillPath(mb, mp);
            }
            string volGlyph = (_muted || _vol == 0) ? "\uE74F" : (_vol < 50 ? "\uE993" : "\uE995");
            using (var fGlyph = new Font("Segoe Fluent Icons", 11f))
            using (var bFg = new SolidBrush(_muted ? Color.FromArgb(255, 245, 110, 110) : fg))
            using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(volGlyph, fGlyph, bFg, _muteBtnRect, sfC);
            }

            // Sleek macOS horizontal pill slider
            var trackRect = new RectangleF(_sliderRect.X, _sliderRect.Y + 4, _sliderRect.Width, 16);
            using (var tp = DockPaintHelper.RoundedRect(trackRect, 8f))
            using (var tb = new SolidBrush(dark ? Color.FromArgb(46, 255, 255, 255) : Color.FromArgb(40, 0, 0, 0)))
            {
                g.FillPath(tb, tp);
            }
            float fillW = Math.Max(16f, trackRect.Width * (_muted ? 0f : _vol / 100f));
            if (!_muted && _vol > 0)
            {
                var fillRect = new RectangleF(trackRect.X, trackRect.Y, fillW, trackRect.Height);
                using (var fp = DockPaintHelper.RoundedRect(fillRect, 8f))
                using (var fb = _config.SnowEffect
                    ? (Brush)new LinearGradientBrush(fillRect, Color.FromArgb(235, 168, 220, 255), Color.FromArgb(245, 245, 252, 255), LinearGradientMode.Horizontal)
                    : new SolidBrush(dark ? Color.FromArgb(235, 245, 248, 255) : accent))
                {
                    g.FillPath(fb, fp);
                }
            }
            using (var fPct = new Font("Segoe UI Variable Small", 7.8f, FontStyle.Bold))
            using (var bPct = new SolidBrush(subFg))
            using (var sfR = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
            {
                string volLabel = _muted ? "Muted" : (_vol + "%");
                g.DrawString(volLabel, fPct, bPct, new RectangleF(volCard.Left, volCard.Top + 2, volCard.Width - 12, 16), sfR);
            }

            // 4. Quick Action Glass Tiles (2x3)
            var tiles = new[]
            {
                new { Glyph = "\uE713", Label = "Win Quick", Highlight = false },
                new { Glyph = "\uE7F4", Label = "Show Desktop", Highlight = false },
                new { Glyph = "\uE9D9", Label = "Task Manager", Highlight = false },
                new { Glyph = "\uE72E", Label = "Lock PC", Highlight = false },
                new { Glyph = "\uE75B", Label = _config.HideNativeTaskbar ? "Show Taskbar" : "Hide Taskbar", Highlight = _config.HideNativeTaskbar },
                new { Glyph = "\uE713", Label = "Dock Settings", Highlight = true }
            };

            using (var fGlyph = new Font("Segoe Fluent Icons", 10.5f))
            using (var fLbl = new Font("Segoe UI Variable Text", 8.5f))
            using (var sfL = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < 6; i++)
                {
                    var r = _tileRects[i];
                    Color bg = tiles[i].Highlight
                        ? (_hoverTile == i ? Color.FromArgb(240, 86, 166, 255) : Color.FromArgb(215, 52, 134, 240))
                        : (_hoverTile == i ? cardHover : cardBg);
                    Color txtColor = tiles[i].Highlight ? Color.White : fg;

                    using (var p = DockPaintHelper.RoundedRect(r, 10f))
                    using (var b = new SolidBrush(bg))
                    {
                        g.FillPath(b, p);
                    }
                    using (var bTxt = new SolidBrush(txtColor))
                    {
                        g.DrawString(tiles[i].Glyph, fGlyph, bTxt, new RectangleF(r.Left + 10, r.Top, 20, r.Height), sfL);
                        g.DrawString(tiles[i].Label, fLbl, bTxt, new RectangleF(r.Left + 32, r.Top, r.Width - 36, r.Height), sfL);
                    }
                }

                // 5. Power Row (Sleep | Restart | Shut down)
                var powerBtns = new[]
                {
                    new { Glyph = "\uE708", Label = "Sleep", HoverBg = cardHover },
                    new { Glyph = "\uE777", Label = "Restart", HoverBg = Color.FromArgb(190, 224, 140, 36) },
                    new { Glyph = "\uE7E8", Label = "Shut down", HoverBg = Color.FromArgb(210, 214, 58, 58) }
                };
                for (int i = 0; i < 3; i++)
                {
                    var r = _powerRects[i];
                    bool isH = (_hoverTile == 10 + i);
                    Color bg = isH ? powerBtns[i].HoverBg : cardBg;
                    Color txtColor = (isH && i > 0) ? Color.White : fg;

                    using (var p = DockPaintHelper.RoundedRect(r, 9f))
                    using (var b = new SolidBrush(bg))
                    {
                        g.FillPath(b, p);
                    }
                    using (var bTxt = new SolidBrush(txtColor))
                    {
                        g.DrawString(powerBtns[i].Glyph, fGlyph, bTxt, new RectangleF(r.Left + 7, r.Top, 18, r.Height), sfL);
                        g.DrawString(powerBtns[i].Label, fLbl, bTxt, new RectangleF(r.Left + 25, r.Top, r.Width - 27, r.Height), sfL);
                    }
                }
            }
        }

        private int HitTest(Point p)
        {
            if (_wifiCardRect.Contains(p)) return -4;
            if (_btCardRect.Contains(p)) return -5;
            if (_muteBtnRect.Contains(p)) return -2;
            if (_sliderRect.Contains(p)) return -3;
            for (int i = 0; i < _tileRects.Length; i++)
            {
                if (_tileRects[i].Contains(p)) return i;
            }
            for (int i = 0; i < _powerRects.Length; i++)
            {
                if (_powerRects[i].Contains(p)) return 10 + i;
            }
            return -1;
        }

        private void UpdateVolumeFromX(int x)
        {
            float ratio = (float)(x - _sliderRect.Left) / Math.Max(1, _sliderRect.Width);
            int pct = Math.Max(0, Math.Min(100, (int)Math.Round(ratio * 100f)));
            AudioHelper.SetMasterVolumePercent(pct);
            _vol = pct;
            _muted = (pct == 0);
            Invalidate();
            if (_onVolumeChanged != null) _onVolumeChanged();
        }

        private void OnCcMouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingSlider)
            {
                UpdateVolumeFromX(e.X);
                return;
            }
            int hit = HitTest(e.Location);
            if (hit != _hoverTile)
            {
                _hoverTile = hit;
                Cursor = (hit != -1) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void OnCcMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int hit = HitTest(e.Location);
            if (hit == -4)
            {
                Hide();
                try { Process.Start("ms-settings:network-wifi"); } catch { }
            }
            else if (hit == -5)
            {
                Hide();
                try { Process.Start("ms-settings:bluetooth"); } catch { }
            }
            else if (hit == -2)
            {
                AudioHelper.ToggleMute();
                RefreshState();
                Invalidate();
                if (_onVolumeChanged != null) _onVolumeChanged();
            }
            else if (hit == -3)
            {
                _draggingSlider = true;
                UpdateVolumeFromX(e.X);
            }
            else if (hit == 0) { Hide(); NativeMethods.SendWinShortcut(NativeMethods.VK_A); }
            else if (hit == 1) { Hide(); NativeMethods.SendWinShortcut(NativeMethods.VK_D); }
            else if (hit == 2) { Hide(); try { Process.Start("taskmgr.exe"); } catch { } }
            else if (hit == 3) { Hide(); NativeMethods.LockWorkStation(); }
            else if (hit == 4)
            {
                _config.HideNativeTaskbar = !_config.HideNativeTaskbar;
                NativeMethods.SetNativeTaskbarVisible(!_config.HideNativeTaskbar);
                _config.Save();
                Invalidate();
                if (_onConfigChanged != null) _onConfigChanged();
            }
            else if (hit == 5)
            {
                Hide();
                if (_onOpenSettings != null) _onOpenSettings();
            }
            else if (hit == 10)
            {
                Hide();
                try { Application.SetSuspendState(PowerState.Suspend, false, false); } catch { }
            }
            else if (hit == 11)
            {
                Hide();
                if (MessageBox.Show("Restart your PC now?", "NmtDock Power", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    NativeMethods.SetNativeTaskbarVisible(true);
                    try { Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                }
            }
            else if (hit == 12)
            {
                Hide();
                if (MessageBox.Show("Shut down your PC now?", "NmtDock Power", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    NativeMethods.SetNativeTaskbarVisible(true);
                    try { Process.Start(new ProcessStartInfo("shutdown.exe", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false }); } catch { }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _refreshTimer.Dispose();
                _snowTimer.Stop();
                _snowTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
