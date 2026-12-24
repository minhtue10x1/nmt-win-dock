using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace NmtDock
{
    public class PinnedApp
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
    }

    public class DockConfig
    {
        public int IconSize { get; set; }
        public int BottomMargin { get; set; }
        public bool AutoHide { get; set; }
        public int HideDelayMs { get; set; }
        public bool ShowOnAllMonitors { get; set; }
        public bool DarkTheme { get; set; }
        public bool ShowHomeBarHint { get; set; }
        public bool HideNativeTaskbar { get; set; }
        public bool StartWithWindows { get; set; }
        public bool ShowClockSeconds { get; set; }
        public bool DisableOnFullscreen { get; set; }
        public bool SnowEffect { get; set; }
        public List<PinnedApp> PinnedApps { get; set; }

        public DockConfig()
        {
            IconSize = 38;
            BottomMargin = 14;
            AutoHide = true;
            HideDelayMs = 450;
            ShowOnAllMonitors = true;
            DarkTheme = true;
            ShowHomeBarHint = true;
            HideNativeTaskbar = false;
            StartWithWindows = false;
            ShowClockSeconds = false;
            DisableOnFullscreen = true;
            SnowEffect = true;
            PinnedApps = new List<PinnedApp>();
        }

        private static string ConfigDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NmtDock"); }
        }

        private static string ConfigPath
        {
            get { return Path.Combine(ConfigDir, "config.json"); }
        }

        public static DockConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    string json = File.ReadAllText(ConfigPath);
                    var serializer = new JavaScriptSerializer();
                    var cfg = serializer.Deserialize<DockConfig>(json);
                    if (cfg != null)
                    {
                        if (cfg.PinnedApps == null) cfg.PinnedApps = new List<PinnedApp>();
                        cfg.IconSize = Math.Max(28, Math.Min(56, cfg.IconSize));
                        cfg.BottomMargin = Math.Max(2, Math.Min(32, cfg.BottomMargin));
                        cfg.HideDelayMs = Math.Max(150, Math.Min(3000, cfg.HideDelayMs));
                        return cfg;
                    }
                }
            }
            catch { }

            var def = new DockConfig();
            def.PopulateDefaultPins();
            def.Save();
            return def;
        }

        public void Save()
        {
            try
            {
                if (!Directory.Exists(ConfigDir)) Directory.CreateDirectory(ConfigDir);
                var serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(this);
                File.WriteAllText(ConfigPath, json);
            }
            catch { }
        }

        public void PopulateDefaultPins()
        {
            PinnedApps.Clear();
            if (ImportFromWindowsTaskbar(true) > 0) return;

            TryAddPin("File Explorer", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"));

            string chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
            string chrome86 = @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe";
            string edge = @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe";
            string edge64 = @"C:\Program Files\Microsoft\Edge\Application\msedge.exe";

            if (File.Exists(chrome)) TryAddPin("Chrome", chrome);
            else if (File.Exists(chrome86)) TryAddPin("Chrome", chrome86);
            else if (File.Exists(edge)) TryAddPin("Edge", edge);
            else if (File.Exists(edge64)) TryAddPin("Edge", edge64);

            string wt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\wt.exe");
            string cmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
            if (File.Exists(wt)) TryAddPin("Terminal", wt);
            else if (File.Exists(cmd)) TryAddPin("Command Prompt", cmd);

            string notepad = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
            TryAddPin("Notepad", notepad);
        }

        public int ImportFromWindowsTaskbar(bool replaceExisting)
        {
            string tbDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
            if (!Directory.Exists(tbDir)) return 0;

            var imported = new List<PinnedApp>();
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = null;
            try
            {
                if (shellType != null) shell = Activator.CreateInstance(shellType);
                string[] links = Directory.GetFiles(tbDir, "*.lnk");
                Array.Sort(links, StringComparer.OrdinalIgnoreCase);

                foreach (string lnk in links)
                {
                    string name = Path.GetFileNameWithoutExtension(lnk);
                    string target = "";
                    string args = "";
                    string workDir = "";

                    if (shell != null)
                    {
                        object sc = null;
                        try
                        {
                            sc = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                            if (sc != null)
                            {
                                target = (sc.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.GetProperty, null, sc, null) as string) ?? "";
                                args = (sc.GetType().InvokeMember("Arguments", System.Reflection.BindingFlags.GetProperty, null, sc, null) as string) ?? "";
                                workDir = (sc.GetType().InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.GetProperty, null, sc, null) as string) ?? "";
                            }
                        }
                        catch { }
                        finally
                        {
                            if (sc != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(sc);
                        }
                    }

                    if (string.IsNullOrEmpty(target) && name.Equals("File Explorer", StringComparison.OrdinalIgnoreCase))
                    {
                        target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
                    }

                    if (!string.IsNullOrEmpty(target) && File.Exists(target))
                    {
                        if (string.IsNullOrWhiteSpace(workDir) || !Directory.Exists(workDir))
                        {
                            workDir = Path.GetDirectoryName(target) ?? "";
                        }
                        if (!imported.Exists(p => string.Equals(p.Path, target, StringComparison.OrdinalIgnoreCase)))
                        {
                            imported.Add(new PinnedApp { Name = name, Path = target, Arguments = args, WorkingDirectory = workDir });
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (shell != null) System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }

            if (imported.Count == 0) return 0;

            if (replaceExisting)
            {
                PinnedApps.Clear();
                PinnedApps.AddRange(imported);
                return imported.Count;
            }

            int added = 0;
            foreach (var app in imported)
            {
                if (!PinnedApps.Exists(p => string.Equals(p.Path, app.Path, StringComparison.OrdinalIgnoreCase)))
                {
                    PinnedApps.Add(app);
                    added++;
                }
            }
            return added;
        }

        private void TryAddPin(string name, string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                PinnedApps.Add(new PinnedApp { Name = name, Path = path, Arguments = "" });
            }
        }

        public static void ApplyStartupRegistry(bool enable, string exePath)
        {
            const string runKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
            const string appName = "NmtDock";
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(runKey, true))
                {
                    if (key == null) return;
                    if (enable) key.SetValue(appName, "\"" + exePath + "\"");
                    else if (key.GetValue(appName) != null) key.DeleteValue(appName, false);
                }
            }
            catch { }
        }
    }
}
