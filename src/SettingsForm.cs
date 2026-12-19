using System;
using System.Drawing;
using System.Windows.Forms;

namespace NmtDock
{
    public class SettingsForm : Form
    {
        private readonly DockConfig _config;
        private readonly Action _onApplied;
        private readonly string _exePath;

        private readonly NumericUpDown _numIconSize;
        private readonly NumericUpDown _numBottomMargin;
        private readonly NumericUpDown _numHideDelay;
        private readonly CheckBox _chkAutoHide;
        private readonly CheckBox _chkAllMonitors;
        private readonly CheckBox _chkDarkTheme;
        private readonly CheckBox _chkHomeBar;
        private readonly CheckBox _chkHideNativeTaskbar;
        private readonly CheckBox _chkClockSeconds;
        private readonly CheckBox _chkDisableFullscreen;
        private readonly CheckBox _chkSnowEffect;
        private readonly CheckBox _chkStartWithWin;

        public SettingsForm(DockConfig config, string exePath, Action onApplied)
        {
            _config = config;
            _exePath = exePath;
            _onApplied = onApplied;

            Text = "NmtDock Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(360, 448);
            BackColor = Color.FromArgb(28, 31, 40);
            ForeColor = Color.FromArgb(240, 243, 250);
            Font = new Font("Segoe UI", 9f);

            int y = 16;

            _numIconSize = AddNumberRow("Icon Size (px):", 28, 56, _config.IconSize, ref y);
            _numBottomMargin = AddNumberRow("Bottom Margin (px):", 2, 28, _config.BottomMargin, ref y);
            _numHideDelay = AddNumberRow("Auto-Hide Delay (ms):", 150, 2000, _config.HideDelayMs, ref y, 50);

            y += 6;
            _chkAutoHide = AddCheckRow("Auto-hide dock (hover bottom to show)", _config.AutoHide, ref y);
            _chkHomeBar = AddCheckRow("Show subtle iOS home-bar hint when hidden", _config.ShowHomeBarHint, ref y);
            _chkAllMonitors = AddCheckRow("Show dock on all monitors (multi-screen)", _config.ShowOnAllMonitors, ref y);
            _chkDarkTheme = AddCheckRow("Dark iOS Glass theme (uncheck for Light)", _config.DarkTheme, ref y);
            _chkClockSeconds = AddCheckRow("Show seconds on dock clock", _config.ShowClockSeconds, ref y);
            _chkDisableFullscreen = AddCheckRow("Pause hover reveal during fullscreen apps/games", _config.DisableOnFullscreen, ref y);
            _chkSnowEffect = AddCheckRow("Falling snow effect on glass dock", _config.SnowEffect, ref y);
            _chkHideNativeTaskbar = AddCheckRow("Hide default Windows taskbar while running", _config.HideNativeTaskbar, ref y);
            _chkStartWithWin = AddCheckRow("Start NmtDock automatically with Windows", _config.StartWithWindows, ref y);

            var lblHint = new Label
            {
                Text = "Tip: Drag pinned icons left/right to reorder. Drag .exe/.lnk onto dock to pin. Scroll on tray to adjust volume.",
                Location = new Point(16, y + 6),
                Size = new Size(328, 34),
                ForeColor = Color.FromArgb(155, 165, 185),
                Font = new Font("Segoe UI", 8f)
            };
            Controls.Add(lblHint);

            var btnImport = new Button
            {
                Text = "Import Win Pins",
                Location = new Point(16, ClientSize.Height - 44),
                Size = new Size(126, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 56, 70),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnImport.FlatAppearance.BorderSize = 0;
            btnImport.Click += (s, e) =>
            {
                int count = _config.ImportFromWindowsTaskbar(true);
                _config.Save();
                if (_onApplied != null) _onApplied();
                MessageBox.Show("Imported " + count + " pinned apps from Windows Taskbar.", "NmtDock", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            var btnSave = new Button
            {
                Text = "Save & Apply",
                Location = new Point(156, ClientSize.Height - 44),
                Size = new Size(100, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(46, 126, 232),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += (s, e) => { SaveAndApply(); Close(); };

            var btnCancel = new Button
            {
                Text = "Close",
                Location = new Point(264, ClientSize.Height - 44),
                Size = new Size(80, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 56, 70),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Click += (s, e) => Close();

            Controls.Add(btnImport);
            Controls.Add(btnSave);
            Controls.Add(btnCancel);
        }

        private NumericUpDown AddNumberRow(string label, int min, int max, int val, ref int y, int step = 1)
        {
            var lbl = new Label
            {
                Text = label,
                Location = new Point(16, y + 3),
                Size = new Size(210, 22),
                ForeColor = ForeColor
            };
            var num = new NumericUpDown
            {
                Location = new Point(240, y),
                Size = new Size(100, 24),
                Minimum = min,
                Maximum = max,
                Increment = step,
                Value = Math.Max(min, Math.Min(max, val)),
                BackColor = Color.FromArgb(42, 46, 58),
                ForeColor = Color.White
            };
            Controls.Add(lbl);
            Controls.Add(num);
            y += 32;
            return num;
        }

        private CheckBox AddCheckRow(string text, bool isChecked, ref int y)
        {
            var chk = new CheckBox
            {
                Text = text,
                Checked = isChecked,
                Location = new Point(18, y),
                Size = new Size(326, 24),
                ForeColor = ForeColor
            };
            Controls.Add(chk);
            y += 28;
            return chk;
        }

        private void SaveAndApply()
        {
            _config.IconSize = (int)_numIconSize.Value;
            _config.BottomMargin = (int)_numBottomMargin.Value;
            _config.HideDelayMs = (int)_numHideDelay.Value;
            _config.AutoHide = _chkAutoHide.Checked;
            _config.ShowHomeBarHint = _chkHomeBar.Checked;
            _config.ShowOnAllMonitors = _chkAllMonitors.Checked;
            _config.DarkTheme = _chkDarkTheme.Checked;
            _config.ShowClockSeconds = _chkClockSeconds.Checked;
            _config.DisableOnFullscreen = _chkDisableFullscreen.Checked;
            _config.SnowEffect = _chkSnowEffect.Checked;
            _config.HideNativeTaskbar = _chkHideNativeTaskbar.Checked;
            _config.StartWithWindows = _chkStartWithWin.Checked;

            _config.Save();
            DockConfig.ApplyStartupRegistry(_config.StartWithWindows, _exePath);
            NativeMethods.SetNativeTaskbarVisible(!_config.HideNativeTaskbar);

            if (_onApplied != null) _onApplied();
        }
    }
}
