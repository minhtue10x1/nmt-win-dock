using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace NmtDock
{
    internal class ShellHookMonitor : NativeWindow, IDisposable
    {
        private readonly uint _shellHookMsg;
        private readonly Action _onChanged;
        public readonly HashSet<IntPtr> FlashingWindows = new HashSet<IntPtr>();

        public ShellHookMonitor(Action onChanged)
        {
            _onChanged = onChanged;
            CreateHandle(new CreateParams());
            _shellHookMsg = NativeMethods.RegisterWindowMessage("SHELLHOOK");
            NativeMethods.RegisterShellHookWindow(Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (_shellHookMsg != 0 && (uint)m.Msg == _shellHookMsg)
            {
                int code = m.WParam.ToInt32();
                IntPtr target = m.LParam;
                if (code == NativeMethods.HSHELL_FLASH && target != IntPtr.Zero)
                {
                    if (target != NativeMethods.GetForegroundWindow() && FlashingWindows.Add(target))
                    {
                        if (_onChanged != null) _onChanged();
                    }
                }
                else if ((code == NativeMethods.HSHELL_WINDOWACTIVATED || code == NativeMethods.HSHELL_RUDEAPPACTIVATED) && target != IntPtr.Zero)
                {
                    if (FlashingWindows.Remove(target))
                    {
                        if (_onChanged != null) _onChanged();
                    }
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != IntPtr.Zero)
            {
                NativeMethods.DeregisterShellHookWindow(Handle);
                DestroyHandle();
            }
        }
    }

    internal class DockAppContext : ApplicationContext
    {
        private readonly DockConfig _config;
        private readonly List<DockForm> _docks = new List<DockForm>();
        private readonly List<SystemTrayForm> _trays = new List<SystemTrayForm>();
        private readonly NotifyIcon _trayIcon;
        private readonly ShellHookMonitor _shellHook;
        private readonly System.Windows.Forms.Timer _windowPollTimer;
        private readonly System.Windows.Forms.Timer _cursorPollTimer;
        private readonly System.Windows.Forms.Timer _statusPollTimer;

        private ControlCenterForm _controlCenter;
        private SystemTrayForm _activeCcTray;
        private CalendarForm _calendar;
        private SystemTrayForm _activeCalTray;
        private SettingsForm _settingsForm;

        public DockAppContext()
        {
            _config = DockConfig.Load();

            if (_config.HideNativeTaskbar)
            {
                NativeMethods.SetNativeTaskbarVisible(false);
            }

            _trayIcon = CreateTrayIcon();
            _shellHook = new ShellHookMonitor(RefreshWindows);
            RebuildDocks();

            _cursorPollTimer = new System.Windows.Forms.Timer { Interval = 70 };
            _cursorPollTimer.Tick += (s, e) =>
            {
                if (_config.HideNativeTaskbar) NativeMethods.EnforceHiddenNativeTaskbar();
                var own = CollectOwnHandles();
                for (int i = 0; i < _docks.Count; i++) _docks[i].PollCursorForAutoHide(own);
            };
            _cursorPollTimer.Start();

            _windowPollTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _windowPollTimer.Tick += (s, e) => RefreshWindows();
            _windowPollTimer.Start();

            _statusPollTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _statusPollTimer.Tick += (s, e) =>
            {
                for (int i = 0; i < _trays.Count; i++) _trays[i].RefreshStatus();
            };
            _statusPollTimer.Start();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            SystemEvents.SessionEnding += OnSessionEnding;
            RefreshWindows();
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            NativeMethods.SetNativeTaskbarVisible(true);
        }

        private HashSet<IntPtr> CollectOwnHandles()
        {
            var ownHandles = new HashSet<IntPtr>();
            for (int i = 0; i < _docks.Count; i++)
            {
                if (_docks[i].IsHandleCreated) ownHandles.Add(_docks[i].Handle);
                IntPtr ph = _docks[i].PreviewHandle;
                if (ph != IntPtr.Zero) ownHandles.Add(ph);
            }
            for (int i = 0; i < _trays.Count; i++)
            {
                if (_trays[i].IsHandleCreated) ownHandles.Add(_trays[i].Handle);
            }
            if (_controlCenter != null && _controlCenter.IsHandleCreated) ownHandles.Add(_controlCenter.Handle);
            if (_calendar != null && _calendar.IsHandleCreated) ownHandles.Add(_calendar.Handle);
            if (_settingsForm != null && _settingsForm.IsHandleCreated) ownHandles.Add(_settingsForm.Handle);
            return ownHandles;
        }

        private NotifyIcon CreateTrayIcon()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Dock Settings...", null, (s, e) => OpenSettings());
            menu.Items.Add("Toggle Windows Taskbar", null, (s, e) =>
            {
                _config.HideNativeTaskbar = !_config.HideNativeTaskbar;
                NativeMethods.SetNativeTaskbarVisible(!_config.HideNativeTaskbar);
                _config.Save();
            });
            menu.Items.Add("Reload Screens", null, (s, e) => RebuildDocks());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit NmtDock", null, (s, e) => ExitDock());

            var ni = new NotifyIcon
            {
                Text = "NmtDock — Glass Dock",
                Icon = CreateAppIcon(),
                ContextMenuStrip = menu,
                Visible = true
            };
            ni.DoubleClick += (s, e) => OpenSettings();
            return ni;
        }

        private static Icon CreateAppIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var bg = new SolidBrush(Color.FromArgb(240, 32, 36, 46)))
                    g.FillEllipse(bg, 1, 1, 30, 30);
                using (var pill = new SolidBrush(Color.FromArgb(255, 118, 198, 255)))
                    g.FillRectangle(pill, 6, 18, 20, 6);
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (_docks.Count > 0 && !_docks[0].IsDisposed)
            {
                _docks[0].BeginInvoke((Action)RebuildDocks);
            }
        }

        private void RebuildDocks()
        {
            CloseControlCenter();
            CloseCalendar();

            foreach (var d in _docks)
            {
                if (!d.IsDisposed) { d.Close(); d.Dispose(); }
            }
            _docks.Clear();

            foreach (var t in _trays)
            {
                if (!t.IsDisposed) { t.Close(); t.Dispose(); }
            }
            _trays.Clear();

            Screen[] screens = _config.ShowOnAllMonitors
                ? Screen.AllScreens
                : new[] { Screen.PrimaryScreen };

            foreach (var scr in screens)
            {
                var tray = new SystemTrayForm(
                    scr,
                    _config,
                    OpenSettings,
                    OnConfigChanged,
                    ExitDock,
                    ToggleControlCenter,
                    ToggleCalendar);

                var dock = new DockForm(
                    scr,
                    _config,
                    tray,
                    OpenSettings,
                    OnConfigChanged,
                    ExitDock);

                tray.Show();
                dock.Show();

                _trays.Add(tray);
                _docks.Add(dock);
            }

            RefreshWindows();
        }

        private void OnConfigChanged()
        {
            int expectedScreens = _config.ShowOnAllMonitors ? Screen.AllScreens.Length : 1;
            if (_docks.Count != expectedScreens)
            {
                RebuildDocks();
                return;
            }

            CloseControlCenter();
            CloseCalendar();
            for (int i = 0; i < _docks.Count; i++)
            {
                _docks[i].ApplyConfigVisuals();
            }
            RefreshWindows();
        }

        private void RefreshWindows()
        {
            var ownHandles = CollectOwnHandles();
            var items = WindowTracker.BuildDockItems(_config, ownHandles, _shellHook != null ? _shellHook.FlashingWindows : null);
            for (int i = 0; i < _docks.Count; i++)
            {
                _docks[i].UpdateItems(items);
            }
        }

        private void ToggleControlCenter(SystemTrayForm tray, Point anchor)
        {
            CloseCalendar();

            if (_controlCenter != null && !_controlCenter.IsDisposed && _controlCenter.Visible && _activeCcTray == tray)
            {
                _controlCenter.Hide();
                tray.SetControlCenterOpen(false);
                _activeCcTray = null;
                return;
            }

            CloseControlCenter();

            _activeCcTray = tray;
            _controlCenter = new ControlCenterForm(
                _config,
                OpenSettings,
                OnConfigChanged,
                () =>
                {
                    for (int i = 0; i < _trays.Count; i++) _trays[i].RefreshStatus();
                });

            _controlCenter.VisibleChanged += (s, e) =>
            {
                if (_controlCenter != null && !_controlCenter.Visible && _activeCcTray != null)
                {
                    _activeCcTray.SetControlCenterOpen(false);
                }
            };

            tray.SetControlCenterOpen(true);
            for (int i = 0; i < _docks.Count; i++)
            {
                if (_docks[i].PairedTray == tray) _docks[i].ForceReveal();
            }
            _controlCenter.ShowNear(anchor, tray.TargetScreen);
        }

        private void CloseControlCenter()
        {
            if (_controlCenter != null && !_controlCenter.IsDisposed)
            {
                _controlCenter.Close();
                _controlCenter.Dispose();
            }
            _controlCenter = null;
            if (_activeCcTray != null && !_activeCcTray.IsDisposed)
            {
                _activeCcTray.SetControlCenterOpen(false);
            }
            _activeCcTray = null;
        }

        private void ToggleCalendar(SystemTrayForm tray, Point anchor)
        {
            CloseControlCenter();

            if (_calendar != null && !_calendar.IsDisposed && _calendar.Visible && _activeCalTray == tray)
            {
                _calendar.Hide();
                tray.SetCalendarOpen(false);
                _activeCalTray = null;
                return;
            }

            CloseCalendar();

            _activeCalTray = tray;
            _calendar = new CalendarForm(_config);
            _calendar.VisibleChanged += (s, e) =>
            {
                if (_calendar != null && !_calendar.Visible && _activeCalTray != null)
                {
                    _activeCalTray.SetCalendarOpen(false);
                }
            };

            tray.SetCalendarOpen(true);
            for (int i = 0; i < _docks.Count; i++)
            {
                if (_docks[i].PairedTray == tray) _docks[i].ForceReveal();
            }
            _calendar.ShowNear(anchor, tray.TargetScreen);
        }

        private void CloseCalendar()
        {
            if (_calendar != null && !_calendar.IsDisposed)
            {
                _calendar.Close();
                _calendar.Dispose();
            }
            _calendar = null;
            if (_activeCalTray != null && !_activeCalTray.IsDisposed)
            {
                _activeCalTray.SetCalendarOpen(false);
            }
            _activeCalTray = null;
        }

        private void OpenSettings()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                return;
            }

            string exePath = Assembly.GetExecutingAssembly().Location;
            _settingsForm = new SettingsForm(_config, exePath, OnConfigChanged);
            _settingsForm.Show();
            _settingsForm.Activate();
        }

        private void ExitDock()
        {
            if (_config.HideNativeTaskbar)
            {
                NativeMethods.SetNativeTaskbarVisible(true);
            }

            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.SessionEnding -= OnSessionEnding;
            _cursorPollTimer.Stop();
            _windowPollTimer.Stop();
            _statusPollTimer.Stop();

            CloseControlCenter();
            CloseCalendar();
            foreach (var d in _docks)
            {
                if (!d.IsDisposed) { d.Close(); d.Dispose(); }
            }
            _docks.Clear();

            foreach (var t in _trays)
            {
                if (!t.IsDisposed) { t.Close(); t.Dispose(); }
            }
            _trays.Clear();

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            if (_shellHook != null) _shellHook.Dispose();
            IconHelper.ClearCache();
            ExitThread();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "NmtDock_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew) return;

                // Always restore native Windows taskbar if an unexpected crash or exit happens
                AppDomain.CurrentDomain.UnhandledException += (s, e) => NativeMethods.SetNativeTaskbarVisible(true);
                AppDomain.CurrentDomain.ProcessExit += (s, e) => NativeMethods.SetNativeTaskbarVisible(true);
                Application.ThreadException += (s, e) => NativeMethods.SetNativeTaskbarVisible(true);

                NativeMethods.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new DockAppContext());
            }
        }
    }
}
