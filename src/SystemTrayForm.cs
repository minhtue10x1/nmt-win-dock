using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.NetworkInformation;
using System.Windows.Forms;

namespace NmtDock
{
    public class SystemTrayForm : Form
    {
        private readonly Screen _screen;
        private readonly DockConfig _config;
        private readonly Action _onOpenSettings;
        private readonly Action _onConfigChanged;
        private readonly Action _onRequestExit;
        private readonly Action<SystemTrayForm, Point> _onToggleControlCenter;
        private readonly Action<SystemTrayForm, Point> _onToggleCalendar;

        private readonly GlassTooltipForm _tooltip;
        private readonly ContextMenuStrip _menu;
        private readonly SnowField _snow;

        private Rectangle _overflowRect;
        private Rectangle _langRect;
        private Rectangle _trayRect;
        private Rectangle _clockRect;
        private Rectangle _notifRect;
        private int _hoverZone = -1; // -1 none, 0 overflow(^), 1 lang, 2 tray(status), 3 clock, 4 notif
        private bool _contextMenuOpen = false;
        private bool _controlCenterOpen = false;
        private bool _calendarOpen = false;
        private float _revealProgress = 0f;

        private int _cachedVolume = 50;
        private bool _cachedMuted = false;
        private bool _cachedNetworkUp = true;
        private bool _cachedIsEthernet = false;
        private string _cachedWifiName = null;
        private string _cachedBtDevices = null;
        private DateTime _lastConnPoll = DateTime.MinValue;
        private bool _hasBattery = false;
        private int _batteryPercent = 100;
        private bool _batteryCharging = false;
        private string _inputLang = "ENG";
        private string _lastStateSig = "";
        private bool _lastDarkTheme;

        private int _pillWidth = 220;
        private int _pillHeight = 52;
        private const int RightMargin = 10;

        public Screen TargetScreen { get { return _screen; } }
        public bool IsInteractionActive { get { return _contextMenuOpen || _controlCenterOpen || _calendarOpen; } }

        public SystemTrayForm(
            Screen screen,
            DockConfig config,
            Action onOpenSettings,
            Action onConfigChanged,
            Action onRequestExit,
            Action<SystemTrayForm, Point> onToggleControlCenter,
            Action<SystemTrayForm, Point> onToggleCalendar)
        {
            _screen = screen;
            _config = config;
            _onOpenSettings = onOpenSettings;
            _onConfigChanged = onConfigChanged;
            _onRequestExit = onRequestExit;
            _onToggleControlCenter = onToggleControlCenter;
            _onToggleCalendar = onToggleCalendar;
            _lastDarkTheme = _config.DarkTheme;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;

            _tooltip = new GlassTooltipForm();
            _snow = new SnowField(screen.Bounds.Right ^ 0x3B91);
            _menu = new ContextMenuStrip();
            _menu.Closed += (s, e) => { _contextMenuOpen = false; };

            MouseMove += OnTrayMouseMove;
            MouseLeave += OnTrayMouseLeave;
            MouseDown += OnTrayMouseDown;
            MouseWheel += OnTrayMouseWheel;

            _revealProgress = _config.AutoHide ? 0f : 1f;
            RefreshStatus();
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
            Invalidate();
        }

        public void SetRevealProgress(float progress)
        {
            if (Math.Abs(_revealProgress - progress) > 0.001f)
            {
                _revealProgress = progress;
                if (_revealProgress < 0.7f) _tooltip.Hide();
                PositionWindow();
            }
        }

        public void StepSnow()
        {
            if (!_config.SnowEffect || _revealProgress <= 0.05f || !IsHandleCreated) return;
            _snow.Step(ClientSize.Width, ClientSize.Height);
            Invalidate();
        }

        public void SetControlCenterOpen(bool open)
        {
            _controlCenterOpen = open;
            if (open) _tooltip.Hide();
            Invalidate();
        }

        public void SetCalendarOpen(bool open)
        {
            _calendarOpen = open;
            if (open) _tooltip.Hide();
            Invalidate();
        }

        public void ApplyConfigVisuals()
        {
            if (_lastDarkTheme != _config.DarkTheme && IsHandleCreated)
            {
                _lastDarkTheme = _config.DarkTheme;
                NativeMethods.EnableAcrylicGlass(Handle, _config.DarkTheme);
            }
            RecalcLayoutAndPosition();
            Invalidate();
        }

        public void RefreshStatus()
        {
            _cachedVolume = AudioHelper.GetMasterVolumePercent();
            _cachedMuted = AudioHelper.GetMute();
            _inputLang = NativeMethods.GetForegroundInputLanguageCode();

            try
            {
                _cachedNetworkUp = NetworkInterface.GetIsNetworkAvailable();
                _cachedIsEthernet = false;
                if (_cachedNetworkUp)
                {
                    foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                    {
                        if (nic.OperationalStatus == OperationalStatus.Up &&
                            nic.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                        {
                            _cachedIsEthernet = true;
                            break;
                        }
                    }
                }
            }
            catch { _cachedNetworkUp = true; }

            // Poll Wi-Fi SSID and connected Bluetooth devices every 5 seconds (ultra-low overhead)
            bool hadBt = !string.IsNullOrEmpty(_cachedBtDevices);
            if ((DateTime.UtcNow - _lastConnPoll).TotalSeconds >= 5)
            {
                _lastConnPoll = DateTime.UtcNow;
                _cachedWifiName = ConnectivityHelper.GetConnectedWifiName();
                _cachedBtDevices = ConnectivityHelper.GetConnectedBluetoothDevices();
            }
            bool hasBt = !string.IsNullOrEmpty(_cachedBtDevices);

            PowerStatus ps = SystemInformation.PowerStatus;
            bool hadBattery = _hasBattery;
            _hasBattery = ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery;
            if (_hasBattery)
            {
                _batteryPercent = Math.Max(0, Math.Min(100, (int)Math.Round(ps.BatteryLifePercent * 100f)));
                _batteryCharging = ps.PowerLineStatus == PowerLineStatus.Online;
            }

            string sig = DateTime.Now.ToString(_config.ShowClockSeconds ? "HH:mm:ss" : "HH:mm")
                + "|" + _inputLang + "|" + _batteryPercent + "|" + _batteryCharging
                + "|" + _cachedVolume + "|" + _cachedMuted + "|" + _cachedNetworkUp + "|" + _cachedIsEthernet
                + "|" + (_cachedWifiName ?? "") + "|" + (_cachedBtDevices ?? "");

            if (sig != _lastStateSig || hadBattery != _hasBattery || hadBt != hasBt)
            {
                _lastStateSig = sig;
                if (hadBattery != _hasBattery || hadBt != hasBt) RecalcLayoutAndPosition();
                if (_revealProgress > 0.05f && IsHandleCreated) Invalidate();
            }
        }

        private void RecalcLayoutAndPosition()
        {
            int padX = 8;
            int overflowW = 24;
            int langW = 34;
            int btW = !string.IsNullOrEmpty(_cachedBtDevices) ? 20 : 0;
            int iconsBlockW = (_hasBattery ? 116 : 54) + btW;
            int clockW = _config.ShowClockSeconds ? 78 : 70;
            int notifW = 26;

            _pillWidth = padX + overflowW + 2 + langW + 2 + iconsBlockW + clockW + 4 + notifW + padX;
            _pillHeight = Math.Max(48, _config.IconSize + 18);

            int x = padX;
            _overflowRect = new Rectangle(x, 7, overflowW, _pillHeight - 14);
            x += overflowW + 2;
            _langRect = new Rectangle(x, 7, langW, _pillHeight - 14);
            x += langW + 2;
            _trayRect = new Rectangle(x, 6, iconsBlockW + 2, _pillHeight - 12);
            x += _trayRect.Width + 2;
            _clockRect = new Rectangle(x, 6, clockW + 2, _pillHeight - 12);
            x += _clockRect.Width + 2;
            _notifRect = new Rectangle(x, 7, notifW, _pillHeight - 14);

            _pillWidth = _notifRect.Right + padX;
            PositionWindow();
        }

        private void PositionWindow()
        {
            if (IsDisposed || !IsHandleCreated) return;

            int shownTop = _screen.Bounds.Bottom - _pillHeight - _config.BottomMargin;
            int peek = (_config.AutoHide && _config.ShowHomeBarHint) ? 3 : 0;
            int hiddenTop = _screen.Bounds.Bottom - peek;

            int currentTop = (int)Math.Round(hiddenTop + (shownTop - hiddenTop) * _revealProgress);
            int currentLeft = _screen.Bounds.Right - _pillWidth - RightMargin;

            if (Bounds.X != currentLeft || Bounds.Y != currentTop || Bounds.Width != _pillWidth || Bounds.Height != _pillHeight)
            {
                SetBounds(currentLeft, currentTop, _pillWidth, _pillHeight);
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
                    DockPaintHelper.PaintWithAlphaDIB(hdc, ClientSize.Width, ClientSize.Height, RenderTray);
                }
                finally
                {
                    NativeMethods.EndPaint(Handle, ref ps);
                }
                return;
            }
            base.WndProc(ref m);
        }

        private void RenderTray(Graphics g)
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            bool dark = _config.DarkTheme;

            // Glass specular top rim
            using (var pen = new Pen(dark ? Color.FromArgb(62, 255, 255, 255) : Color.FromArgb(165, 255, 255, 255), 1f))
            {
                g.DrawLine(pen, 8, 0.5f, w - 8, 0.5f);
            }

            // Darker frosted glass tint on System Info pill so clock/battery/icons stay super crisp and readable
            Color sheenTop = dark ? Color.FromArgb(160, 18, 20, 28) : Color.FromArgb(190, 244, 246, 252);
            Color sheenBot = dark ? Color.FromArgb(142, 12, 14, 20) : Color.FromArgb(172, 232, 236, 246);
            using (var glaze = new LinearGradientBrush(new Rectangle(0, 0, w, h), sheenTop, sheenBot, LinearGradientMode.Vertical))
            {
                g.FillRectangle(glaze, 0, 0, w, h);
            }

            if (_config.SnowEffect)
            {
                _snow.EnsureSize(w, h);
                _snow.Draw(g, dark);
                _snow.DrawBottomSnowBank(g, w, h, dark);
            }

            Color fg = dark ? Color.FromArgb(250, 252, 255) : Color.FromArgb(20, 24, 34);
            Color subFg = dark ? Color.FromArgb(208, 214, 226) : Color.FromArgb(64, 72, 88);
            Color hoverTile = dark ? Color.FromArgb(40, 255, 255, 255) : Color.FromArgb(40, 0, 0, 0);

            // 0. Hidden Tray Overflow Chevron (^) — opens native Windows 11 Hidden Icons flyout
            if (_hoverZone == 0)
            {
                using (var op = DockPaintHelper.RoundedRect(_overflowRect, 7f))
                using (var ob = new SolidBrush(hoverTile))
                {
                    g.FillPath(ob, op);
                }
            }
            using (var fChev = new Font("Segoe Fluent Icons", 9.2f, FontStyle.Regular))
            using (var bChev = new SolidBrush(subFg))
            using (var sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("\uE70E", fChev, bChev, _overflowRect, sfC);
            }

            // 1. Input language badge (ENG / VIE)
            if (_hoverZone == 1)
            {
                using (var lp = DockPaintHelper.RoundedRect(_langRect, 7f))
                using (var lb = new SolidBrush(hoverTile))
                {
                    g.FillPath(lb, lp);
                }
            }
            using (var fLang = new Font("Segoe UI Variable Text", 8.2f, FontStyle.Bold))
            using (var bLang = new SolidBrush(fg))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(_inputLang, fLang, bLang, _langRect, sf);
            }

            // 2. Main tray area (Network + Volume + Battery + Clock/Date)
            if (_hoverZone == 2 || _controlCenterOpen)
            {
                using (var tp = DockPaintHelper.RoundedRect(_trayRect, 8f))
                using (var tb = new SolidBrush(hoverTile))
                {
                    g.FillPath(tb, tp);
                }
            }

            int curX = _trayRect.Left + 5;
            using (var fGlyph = new Font("Segoe Fluent Icons", 11f, FontStyle.Regular))
            using (var fSmall = new Font("Segoe UI Variable Small", 7.8f, FontStyle.Regular))
            using (var bFg = new SolidBrush(fg))
            using (var bSub = new SolidBrush(subFg))
            using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                // Network
                string netGlyph = !_cachedNetworkUp ? "\uF384" : (_cachedIsEthernet && string.IsNullOrEmpty(_cachedWifiName) ? "\uE839" : "\uE701");
                Color netColor = _cachedNetworkUp ? fg : Color.FromArgb(255, 245, 110, 110);
                using (var bNet = new SolidBrush(netColor))
                {
                    g.DrawString(netGlyph, fGlyph, bNet, new RectangleF(curX, _trayRect.Top, 22, _trayRect.Height), sfCenter);
                }
                curX += 24;

                // Connected Bluetooth icon (appears when a Bluetooth device is connected)
                if (!string.IsNullOrEmpty(_cachedBtDevices))
                {
                    using (var bBt = new SolidBrush(Color.FromArgb(255, 126, 202, 255)))
                    {
                        g.DrawString("\uE702", fGlyph, bBt, new RectangleF(curX, _trayRect.Top, 18, _trayRect.Height), sfCenter);
                    }
                    curX += 20;
                }

                // Volume
                string volGlyph;
                if (_cachedMuted || _cachedVolume == 0) volGlyph = "\uE74F";
                else if (_cachedVolume < 33) volGlyph = "\uE993";
                else if (_cachedVolume < 66) volGlyph = "\uE994";
                else volGlyph = "\uE995";
                g.DrawString(volGlyph, fGlyph, bFg, new RectangleF(curX, _trayRect.Top, 22, _trayRect.Height), sfCenter);
                curX += 24;

                // Battery (on laptops)
                if (_hasBattery)
                {
                    int step = Math.Max(0, Math.Min(10, (int)Math.Round(_batteryPercent / 10.0)));
                    string batGlyph = char.ConvertFromUtf32((_batteryCharging ? 0xEBAB : 0xEBA0) + step);
                    g.DrawString(batGlyph, fGlyph, bFg, new RectangleF(curX, _trayRect.Top, 22, _trayRect.Height), sfCenter);
                    curX += 22;
                    using (var sfNoWrap = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(_batteryPercent + "%", fSmall, bSub, new RectangleF(curX, _trayRect.Top, 38, _trayRect.Height), sfNoWrap);
                    }
                    curX += 38;
                }

                // 3. 2-line Windows 11 Clock + Full Date (clickable to open Calendar)
                if (_hoverZone == 3 || _calendarOpen)
                {
                    using (var cp = DockPaintHelper.RoundedRect(_clockRect, 8f))
                    using (var cb = new SolidBrush(hoverTile))
                    {
                        g.FillPath(cb, cp);
                    }
                }

                string timeStr = DateTime.Now.ToString(_config.ShowClockSeconds ? "HH:mm:ss" : "HH:mm");
                string dateStr = DateTime.Now.ToString("dd/MM/yyyy");
                var clockInner = new RectangleF(_clockRect.X + 2, _clockRect.Top + 2, _clockRect.Width - 6, _clockRect.Height - 4);

                using (var fTime = new Font("Segoe UI Variable Text", 9.5f, FontStyle.Bold))
                using (var sfRight = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(timeStr, fTime, bFg, new RectangleF(clockInner.X, clockInner.Y, clockInner.Width, clockInner.Height * 0.54f), sfRight);
                    g.DrawString(dateStr, fSmall, bSub, new RectangleF(clockInner.X, clockInner.Y + clockInner.Height * 0.50f, clockInner.Width, clockInner.Height * 0.50f), sfRight);
                }

                // 4. Notification Center Bell (Win+N)
                if (_hoverZone == 4)
                {
                    using (var np = DockPaintHelper.RoundedRect(_notifRect, 7f))
                    using (var nb = new SolidBrush(hoverTile))
                    {
                        g.FillPath(nb, np);
                    }
                }
                g.DrawString("\uEA8F", fGlyph, bSub, _notifRect, sfCenter);
            }
        }

        private void OnTrayMouseMove(object sender, MouseEventArgs e)
        {
            if (_revealProgress < 0.7f) return;
            int zone = -1;
            if (_overflowRect.Contains(e.Location)) zone = 0;
            else if (_langRect.Contains(e.Location)) zone = 1;
            else if (_trayRect.Contains(e.Location)) zone = 2;
            else if (_clockRect.Contains(e.Location)) zone = 3;
            else if (_notifRect.Contains(e.Location)) zone = 4;

            if (zone != _hoverZone)
            {
                _hoverZone = zone;
                Cursor = zone != -1 ? Cursors.Hand : Cursors.Default;
                UpdateTooltip();
                Invalidate();
            }
        }

        private void UpdateTooltip()
        {
            if (_hoverZone == -1 || _controlCenterOpen || _calendarOpen || _contextMenuOpen || _revealProgress < 0.85f)
            {
                _tooltip.Hide();
                return;
            }

            if (_hoverZone == 0)
            {
                _tooltip.ShowTip("Show Hidden Icons (UniKey, Zalo...)", Left + _overflowRect.Left + _overflowRect.Width / 2, Top, _screen, _config.DarkTheme);
            }
            else if (_hoverZone == 1)
            {
                _tooltip.ShowTip("Input: " + _inputLang + " (Click to switch)", Left + _langRect.Left + _langRect.Width / 2, Top, _screen, _config.DarkTheme);
            }
            else if (_hoverZone == 3)
            {
                _tooltip.ShowTip(DateTime.Now.ToString("dddd, dd MMMM yyyy") + " (Click for Calendar)", Left + _clockRect.Left + _clockRect.Width / 2, Top, _screen, _config.DarkTheme);
            }
            else if (_hoverZone == 4)
            {
                _tooltip.ShowTip("Notifications (Win+N)", Left + _notifRect.Left + _notifRect.Width / 2, Top, _screen, _config.DarkTheme);
            }
            else
            {
                string vol = _cachedMuted ? "Muted" : (_cachedVolume + "%");
                string net = !_cachedNetworkUp
                    ? "Offline"
                    : (!string.IsNullOrEmpty(_cachedWifiName) ? ("Wi-Fi: " + _cachedWifiName) : (_cachedIsEthernet ? "Ethernet" : "Wi-Fi"));
                string bt = !string.IsNullOrEmpty(_cachedBtDevices) ? ("  •  BT: " + _cachedBtDevices) : "";
                string tip = net + bt + "  •  Vol " + vol + (_hasBattery ? ("  •  Bat " + _batteryPercent + "%") : "");
                _tooltip.ShowTip(tip, Left + _trayRect.Left + _trayRect.Width / 2, Top, _screen, _config.DarkTheme);
            }
        }

        private void OnTrayMouseLeave(object sender, EventArgs e)
        {
            if (_hoverZone != -1)
            {
                _hoverZone = -1;
                Cursor = Cursors.Default;
                _tooltip.Hide();
                Invalidate();
            }
        }

        private void OnTrayMouseWheel(object sender, MouseEventArgs e)
        {
            int delta = e.Delta > 0 ? 4 : -4;
            int next = Math.Max(0, Math.Min(100, _cachedVolume + delta));
            AudioHelper.SetMasterVolumePercent(next);
            _cachedVolume = next;
            _cachedMuted = (next == 0);
            UpdateTooltip();
            Invalidate();
        }

        private void OnTrayMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_overflowRect.Contains(e.Location))
                {
                    _tooltip.Hide();
                    var anchor = new Point(Left + _overflowRect.Left + _overflowRect.Width / 2, Top);
                    NativeMethods.OpenWindowsHiddenTrayAsync(anchor, _screen, _config.HideNativeTaskbar);
                }
                else if (_langRect.Contains(e.Location))
                {
                    NativeMethods.SendWinShortcut(NativeMethods.VK_SPACE);
                }
                else if (_clockRect.Contains(e.Location))
                {
                    _tooltip.Hide();
                    if (_onToggleCalendar != null)
                    {
                        _onToggleCalendar(this, new Point(Right, Top));
                    }
                }
                else if (_notifRect.Contains(e.Location))
                {
                    _tooltip.Hide();
                    NativeMethods.SendWinShortcut(NativeMethods.VK_N);
                }
                else
                {
                    _tooltip.Hide();
                    if (_onToggleControlCenter != null)
                    {
                        _onToggleControlCenter(this, new Point(Right, Top));
                    }
                }
            }
            else if (e.Button == MouseButtons.Middle)
            {
                AudioHelper.ToggleMute();
                RefreshStatus();
                UpdateTooltip();
                Invalidate();
            }
            else if (e.Button == MouseButtons.Right)
            {
                _tooltip.Hide();
                ShowContextMenu(e.Location);
            }
        }

        private void ShowContextMenu(Point loc)
        {
            _menu.Items.Clear();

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

            _menu.Items.Add("Dock Settings...", null, (s, e) => { if (_onOpenSettings != null) _onOpenSettings(); });
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add("Exit NmtDock", null, (s, e) => { if (_onRequestExit != null) _onRequestExit(); });

            _contextMenuOpen = true;
            _menu.Show(this, loc);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _menu.Dispose();
                _tooltip.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
