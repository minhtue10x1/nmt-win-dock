using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;

namespace NmtDock
{
    public class WindowInfo
    {
        public IntPtr Handle { get; set; }
        public string Title { get; set; }
        public string ExePath { get; set; }
        public uint ProcessId { get; set; }
    }

    public class DockAppItem
    {
        public string Name { get; set; }
        public string ExePath { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public bool IsPinned { get; set; }
        public bool IsActive { get; set; }
        public List<WindowInfo> Windows { get; set; }
        public Bitmap Icon { get; set; }

        public bool IsRunning { get { return Windows != null && Windows.Count > 0; } }

        public DockAppItem()
        {
            Windows = new List<WindowInfo>();
        }
    }

    internal static class WindowTracker
    {
        private static readonly HashSet<string> IgnoredClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "Windows.UI.Core.CoreWindow",
            "ForegroundStaging",
            "ApplicationManager_DesktopShellWindow",
            "MultitaskingViewFrame",
            "TaskListThumbnailWnd",
            "EdgeUiInputTopWndClass",
            "NativeHWNDHost"
        };

        private static readonly Dictionary<uint, string> _pidPathCache = new Dictionary<uint, string>();

        public static List<DockAppItem> BuildDockItems(DockConfig config, HashSet<IntPtr> ownHandles)
        {
            IntPtr foreground = NativeMethods.GetForegroundWindow();
            var runningWindows = EnumerateAppWindows(ownHandles);

            var items = new List<DockAppItem>();
            var byPath = new Dictionary<string, DockAppItem>(StringComparer.OrdinalIgnoreCase);

            // 1. Add pinned apps first
            foreach (var pin in config.PinnedApps)
            {
                if (string.IsNullOrEmpty(pin.Path)) continue;
                var item = new DockAppItem
                {
                    Name = string.IsNullOrEmpty(pin.Name) ? Path.GetFileNameWithoutExtension(pin.Path) : pin.Name,
                    ExePath = pin.Path,
                    Arguments = pin.Arguments ?? "",
                    WorkingDirectory = pin.WorkingDirectory ?? "",
                    IsPinned = true
                };
                item.Icon = IconHelper.GetIconForPath(pin.Path, IntPtr.Zero);
                items.Add(item);
                if (!byPath.ContainsKey(pin.Path)) byPath[pin.Path] = item;
            }

            // 2. Merge running windows into pinned apps or create new running items
            foreach (var win in runningWindows)
            {
                string key = !string.IsNullOrEmpty(win.ExePath) ? win.ExePath : ("hwnd:" + win.Handle.ToInt64());
                // Special case: UWP apps share ApplicationFrameHost.exe — group by handle/title instead so each UWP app is distinct
                if (!string.IsNullOrEmpty(win.ExePath) &&
                    win.ExePath.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
                {
                    key = "uwp:" + win.Handle.ToInt64();
                }

                DockAppItem item;
                if (!byPath.TryGetValue(key, out item))
                {
                    string displayName = !string.IsNullOrEmpty(win.ExePath) && !key.StartsWith("uwp:")
                        ? Path.GetFileNameWithoutExtension(win.ExePath)
                        : win.Title;

                    item = new DockAppItem
                    {
                        Name = displayName,
                        ExePath = key.StartsWith("uwp:") ? "" : win.ExePath,
                        IsPinned = false,
                        Icon = IconHelper.GetIconForPath(key.StartsWith("uwp:") ? "" : win.ExePath, win.Handle)
                    };
                    items.Add(item);
                    byPath[key] = item;
                }

                item.Windows.Add(win);
                if (win.Handle == foreground)
                {
                    item.IsActive = true;
                }
            }

            return items;
        }

        private static List<WindowInfo> EnumerateAppWindows(HashSet<IntPtr> ownHandles)
        {
            var result = new List<WindowInfo>();
            var activePids = new HashSet<uint>();
            var sbTitle = new StringBuilder(256);
            var sbClass = new StringBuilder(128);

            NativeMethods.EnumWindows((hWnd, lParam) =>
            {
                if (ownHandles != null && ownHandles.Contains(hWnd)) return true;
                if (!NativeMethods.IsWindowVisible(hWnd)) return true;

                int exStyle = NativeMethods.GetWindowLong(hWnd, NativeMethods.GWL_EXSTYLE);
                if ((exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0) return true;

                IntPtr owner = NativeMethods.GetWindow(hWnd, NativeMethods.GW_OWNER);
                if (owner != IntPtr.Zero && (exStyle & NativeMethods.WS_EX_APPWINDOW) == 0) return true;

                // Skip cloaked windows (Windows 10/11 hidden UWP or other virtual desktop windows)
                int cloaked = 0;
                if (NativeMethods.DwmGetWindowAttribute(hWnd, NativeMethods.DWMWA_CLOAKED, out cloaked, sizeof(int)) == 0 && cloaked != 0)
                    return true;

                int titleLen = NativeMethods.GetWindowTextLength(hWnd);
                if (titleLen == 0) return true;

                sbClass.Clear();
                NativeMethods.GetClassName(hWnd, sbClass, sbClass.Capacity);
                string cls = sbClass.ToString();
                if (IgnoredClasses.Contains(cls)) return true;

                sbTitle.Clear();
                NativeMethods.GetWindowText(hWnd, sbTitle, sbTitle.Capacity);
                string title = sbTitle.ToString();
                if (string.IsNullOrWhiteSpace(title)) return true;

                uint pid;
                NativeMethods.GetWindowThreadProcessId(hWnd, out pid);
                activePids.Add(pid);

                string exePath = GetProcessPathCached(pid);
                result.Add(new WindowInfo
                {
                    Handle = hWnd,
                    Title = title,
                    ExePath = exePath,
                    ProcessId = pid
                });

                return true;
            }, IntPtr.Zero);

            // Prune dead PIDs from cache periodically
            if (_pidPathCache.Count > 150)
            {
                var toRemove = new List<uint>();
                foreach (var pid in _pidPathCache.Keys)
                {
                    if (!activePids.Contains(pid)) toRemove.Add(pid);
                }
                foreach (var pid in toRemove) _pidPathCache.Remove(pid);
            }

            return result;
        }

        private static string GetProcessPathCached(uint pid)
        {
            string cached;
            if (_pidPathCache.TryGetValue(pid, out cached)) return cached;

            string path = "";
            IntPtr hProc = NativeMethods.OpenProcess(NativeMethods.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    var sb = new StringBuilder(512);
                    int size = sb.Capacity;
                    if (NativeMethods.QueryFullProcessImageName(hProc, 0, sb, ref size))
                    {
                        path = sb.ToString();
                    }
                }
                finally
                {
                    NativeMethods.CloseHandle(hProc);
                }
            }
            _pidPathCache[pid] = path;
            return path;
        }

        public static void ActivateOrToggleItem(DockAppItem item, bool forceNewInstance)
        {
            if (forceNewInstance || !item.IsRunning)
            {
                LaunchApp(item.ExePath, item.Arguments, item.WorkingDirectory);
                return;
            }

            if (item.Windows.Count == 1)
            {
                IntPtr hWnd = item.Windows[0].Handle;
                if (item.IsActive && !NativeMethods.IsIconic(hWnd))
                {
                    NativeMethods.ShowWindowAsync(hWnd, NativeMethods.SW_MINIMIZE);
                }
                else
                {
                    FocusWindow(hWnd);
                }
            }
            else
            {
                // Cycle through windows of this app
                IntPtr fg = NativeMethods.GetForegroundWindow();
                int idx = -1;
                for (int i = 0; i < item.Windows.Count; i++)
                {
                    if (item.Windows[i].Handle == fg) { idx = i; break; }
                }
                int next = (idx + 1) % item.Windows.Count;
                FocusWindow(item.Windows[next].Handle);
            }
        }

        public static void FocusWindow(IntPtr hWnd)
        {
            if (!NativeMethods.IsWindow(hWnd)) return;
            if (NativeMethods.IsIconic(hWnd))
            {
                NativeMethods.ShowWindow(hWnd, NativeMethods.SW_RESTORE);
            }
            NativeMethods.BringWindowToTop(hWnd);
            NativeMethods.SetForegroundWindow(hWnd);
        }

        public static void LaunchApp(string exePath, string args, string workingDir = null)
        {
            if (string.IsNullOrEmpty(exePath)) return;
            try
            {
                string dir = workingDir;
                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                {
                    dir = Path.GetDirectoryName(exePath);
                }

                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = args ?? "",
                    WorkingDirectory = (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir)) ? dir : "",
                    UseShellExecute = true
                };
                Process.Start(psi);
            }
            catch { }
        }

        public static void CloseWindow(IntPtr hWnd)
        {
            if (NativeMethods.IsWindow(hWnd))
            {
                // SC_CLOSE matches Windows Taskbar right-click -> Close window behavior
                NativeMethods.PostMessage(hWnd, NativeMethods.WM_SYSCOMMAND, NativeMethods.SC_CLOSE, IntPtr.Zero);
            }
        }

        public static void ForceQuitItem(DockAppItem item)
        {
            if (item == null || item.Windows == null) return;
            var pids = new HashSet<uint>();
            for (int i = 0; i < item.Windows.Count; i++)
            {
                if (item.Windows[i].ProcessId != 0) pids.Add(item.Windows[i].ProcessId);
            }
            foreach (uint pid in pids)
            {
                try
                {
                    using (var proc = Process.GetProcessById((int)pid))
                    {
                        if (!proc.HasExited) proc.Kill();
                    }
                }
                catch { }
            }
        }
    }
}
