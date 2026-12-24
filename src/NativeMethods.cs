using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace NmtDock
{
    internal static class NativeMethods
    {
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_NOACTIVATE = 0x08000000;
        public const int WS_EX_APPWINDOW = 0x00040000;

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;
        public const int WS_CAPTION = 0x00C00000;
        public const int WS_THICKFRAME = 0x00040000;

        public const int QUNS_BUSY = 2;
        public const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;
        public const int QUNS_PRESENTATION_MODE = 4;

        public const int SW_HIDE = 0;
        public const int SW_SHOW = 5;
        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;

        public const uint WM_PAINT = 0x000F;
        public const uint WM_ERASEBKGND = 0x0014;
        public const uint WM_GETICON = 0x007F;
        public const uint WM_CLOSE = 0x0010;
        public const uint WM_SYSCOMMAND = 0x0112;
        public static readonly IntPtr SC_CLOSE = new IntPtr(0xF060);
        public const int ICON_SMALL = 0;
        public const int ICON_BIG = 1;
        public const int ICON_SMALL2 = 2;

        public const int GCLP_HICON = -14;
        public const int GCLP_HICONSM = -34;

        public const int DWMWA_CLOAKED = 14;
        public const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWA_BORDER_COLOR = 34;
        public const int DWMWCP_ROUND = 2;

        public const uint SHGFI_ICON = 0x000000100;
        public const uint SHGFI_LARGEICON = 0x000000000;
        public const uint SHGFI_SYSICONINDEX = 0x000004000;
        public const int SHIL_EXTRALARGE = 0x2; // 48x48
        public const int SHIL_JUMBO = 0x4;      // 256x256
        public const int ILD_TRANSPARENT = 0x00000001;

        public const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        public const uint GW_OWNER = 4;
        public const uint SMTO_ABORTIFHUNG = 0x0002;
        public const int SRCCOPY = 0x00CC0020;
        public const int BI_RGB = 0;
        public const uint DIB_RGB_COLORS = 0;

        public const byte VK_LWIN = 0x5B;
        public const byte VK_SPACE = 0x20;
        public const byte VK_RETURN = 0x0D;
        public const byte VK_B = 0x42;
        public const byte VK_D = 0x44;
        public const byte VK_A = 0x41;
        public const byte VK_N = 0x4E;
        public const uint KEYEVENTF_KEYUP = 0x0002;

        public const int DWM_TNP_RECTDESTINATION = 0x00000001;
        public const int DWM_TNP_VISIBLE = 0x00000008;
        public const int DWM_TNP_OPACITY = 0x00000004;
        public const int DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PSIZE
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DWM_THUMBNAIL_PROPERTIES
        {
            public int dwFlags;
            public RECT rcDestination;
            public RECT rcSource;
            public byte opacity;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fVisible;
            [MarshalAs(UnmanagedType.Bool)]
            public bool fSourceClientAreaOnly;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public bool fErase;
            public RECT rcPaint;
            public bool fRestore;
            public bool fIncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] rgbReserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFO
        {
            public BITMAPINFOHEADER bmiHeader;
            public uint bmiColors;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public uint GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [ComImport]
        [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        public interface IImageList
        {
            int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            int SetOverlayImage(int iImage, int iOverlay);
            int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            int Draw(IntPtr pimldp);
            int Remove(int i);
            [PreserveSig]
            int GetIcon(int i, int flags, out IntPtr picon);
        }

        [DllImport("user32.dll")]
        public static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("dwmapi.dll")]
        public static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr hwndDestination, IntPtr hwndSource, out IntPtr phThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr hThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr hThumbnailId, ref DWM_THUMBNAIL_PROPERTIES ptnProperties);

        [DllImport("dwmapi.dll")]
        public static extern int DwmQueryThumbnailSourceSize(IntPtr hThumbnail, out PSIZE pSize);

        public const uint LWA_ALPHA = 0x00000002;
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const int HSHELL_WINDOWACTIVATED = 4;
        public const int HSHELL_RUDEAPPACTIVATED = 0x8004;
        public const int HSHELL_FLASH = 0x8006;

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterShellHookWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DeregisterShellHookWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr BeginPaint(IntPtr hwnd, out PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        public static extern bool EndPaint(IntPtr hWnd, [In] ref PAINTSTRUCT lpPaint);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateDIBSection(IntPtr hdc, [In] ref BITMAPINFO pbmi, uint iUsage, out IntPtr ppvBits, IntPtr hSection, uint dwOffset);

        [DllImport("gdi32.dll")]
        public static extern bool BitBlt(IntPtr hdc, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        public static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
        private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetClassLong")]
        private static extern IntPtr GetClassLong32(IntPtr hWnd, int nIndex);

        public static IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex)
        {
            return IntPtr.Size == 8 ? GetClassLongPtr64(hWnd, nIndex) : GetClassLong32(hWnd, nIndex);
        }

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

        [DllImport("user32.dll")]
        public static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll")]
        public static extern bool LockWorkStation();

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        public static void EnableAcrylicGlass(IntPtr hWnd, bool darkTheme)
        {
            // Extend DWM glass across entire client area
            var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
            DwmExtendFrameIntoClientArea(hWnd, ref margins);

            // Windows 11 native antialiased rounded corners + soft elevation shadow
            int cornerPref = DWMWCP_ROUND;
            DwmSetWindowAttribute(hWnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

            // Dark/Light DWM border tint
            int darkMode = darkTheme ? 1 : 0;
            DwmSetWindowAttribute(hWnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

            // Subtle translucent glass border (COLORREF 0x00BBGGRR)
            int borderColor = darkTheme ? 0x0078726E : 0x00F4F2F0;
            DwmSetWindowAttribute(hWnd, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

            // Real-time GPU frosted glass blur behind window.
            // Note: ACCENT_ENABLE_BLURBEHIND (3) stays live even when the dock is inactive (WS_EX_NOACTIVATE),
            // whereas ACCENT_ENABLE_ACRYLICBLURBEHIND (4) falls back to a solid opaque color on inactive windows in Win11.
            var accent = new AccentPolicy
            {
                AccentState = 3, // ACCENT_ENABLE_BLURBEHIND
                AccentFlags = 0,
                GradientColor = 0,
                AnimationId = 0
            };

            int size = Marshal.SizeOf(accent);
            IntPtr ptr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, ptr, false);
                var data = new WindowCompositionAttributeData
                {
                    Attribute = 19, // WCA_ACCENT_POLICY
                    Data = ptr,
                    SizeOfData = size
                };
                SetWindowCompositionAttribute(hWnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(ptr);
            }
        }

        public static void SendWinShortcut(byte vk)
        {
            keybd_event(VK_LWIN, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            keybd_event(VK_LWIN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        private static IntPtr FindVisibleOverflowWindow()
        {
            IntPtr ov = FindWindow("TopLevelWindowForOverflowXamlIsland", null);
            if (ov != IntPtr.Zero && IsWindowVisible(ov)) return ov;
            ov = FindWindow("NotifyIconOverflowWindow", null);
            if (ov != IntPtr.Zero && IsWindowVisible(ov)) return ov;
            return IntPtr.Zero;
        }

        private static bool TryInvokeHiddenTrayButton(IntPtr hTray)
        {
            var root = AutomationElement.FromHandle(hTray);
            if (root == null) return false;

            var cond = new PropertyCondition(AutomationElement.AutomationIdProperty, "SystemTrayIcon");
            var items = root.FindAll(TreeScope.Descendants, cond);
            for (int i = 0; i < items.Count; i++)
            {
                var el = items[i];
                string name = el.Current.Name ?? "";
                if (name.IndexOf("Hidden", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("Chevron", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    name.IndexOf("ẩn", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    object patObj;
                    if (el.TryGetCurrentPattern(InvokePattern.Pattern, out patObj))
                    {
                        ((InvokePattern)patObj).Invoke();
                        return true;
                    }
                }
            }
            return false;
        }

        private static void RepositionOverflowToMonitor(IntPtr overflow, System.Drawing.Point anchorCenterTop, System.Windows.Forms.Screen targetScreen)
        {
            RECT r;
            if (!GetWindowRect(overflow, out r)) return;
            int w = Math.Max(80, r.Right - r.Left);
            int h = Math.Max(48, r.Bottom - r.Top);

            var sb = targetScreen.Bounds;
            int left = Math.Max(sb.Left + 8, Math.Min(sb.Right - w - 8, anchorCenterTop.X - w / 2));
            int top = Math.Max(sb.Top + 8, anchorCenterTop.Y - h - 10);

            SetWindowPos(overflow, HWND_TOPMOST, left, top, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);
        }

        private static volatile bool _openingOverflow = false;

        public static void EnforceHiddenNativeTaskbar()
        {
            if (_openingOverflow) return;
            IntPtr primary = FindWindow("Shell_TrayWnd", null);
            if (primary != IntPtr.Zero && IsWindowVisible(primary))
            {
                ShowWindow(primary, SW_HIDE);
            }
            IntPtr secondary = IntPtr.Zero;
            while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
            {
                if (IsWindowVisible(secondary)) ShowWindow(secondary, SW_HIDE);
            }
        }

        public static void OpenWindowsHiddenTrayAsync(System.Drawing.Point anchorCenterTop, System.Windows.Forms.Screen targetScreen, bool nativeTaskbarHidden)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                _openingOverflow = true;
                try
                {
                    IntPtr hTray = FindWindow("Shell_TrayWnd", null);
                    if (hTray == IntPtr.Zero) return;

                    // If already open, clicking again closes it
                    IntPtr existing = FindVisibleOverflowWindow();
                    if (existing != IntPtr.Zero)
                    {
                        TryInvokeHiddenTrayButton(hTray);
                        return;
                    }

                    // 1. If native taskbar is hidden, keep it at 0% opacity (completely invisible!) while waking it
                    if (nativeTaskbarHidden)
                    {
                        int ex = GetWindowLong(hTray, GWL_EXSTYLE);
                        if ((ex & WS_EX_LAYERED) == 0) SetWindowLong(hTray, GWL_EXSTYLE, ex | WS_EX_LAYERED);
                        SetLayeredWindowAttributes(hTray, 0, 0, LWA_ALPHA);
                        ShowWindow(hTray, SW_SHOW);
                        Thread.Sleep(50);
                    }

                    if (!TryInvokeHiddenTrayButton(hTray))
                    {
                        SendWinShortcut(VK_B);
                        Thread.Sleep(70);
                        keybd_event(VK_RETURN, 0, 0, UIntPtr.Zero);
                        keybd_event(VK_RETURN, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                    }

                    IntPtr overflow = IntPtr.Zero;
                    for (int i = 0; i < 18; i++)
                    {
                        Thread.Sleep(25);
                        overflow = FindVisibleOverflowWindow();
                        if (overflow != IntPtr.Zero) break;
                    }

                    // 2. Snap the Windows Hidden Icons flyout right above the ^ button on the clicked monitor!
                    if (overflow != IntPtr.Zero)
                    {
                        RepositionOverflowToMonitor(overflow, anchorCenterTop, targetScreen);
                        Thread.Sleep(60);
                        if (IsWindowVisible(overflow))
                        {
                            RepositionOverflowToMonitor(overflow, anchorCenterTop, targetScreen);
                        }
                    }

                    // 3. Keep Shell_TrayWnd invisible while overflow is open, then re-hide once dismissed
                    if (nativeTaskbarHidden)
                    {
                        if (overflow != IntPtr.Zero)
                        {
                            int waited = 0;
                            while (IsWindowVisible(overflow) && waited < 30000)
                            {
                                Thread.Sleep(150);
                                waited += 150;
                            }
                        }
                        ShowWindow(hTray, SW_HIDE);
                    }
                }
                catch { }
                finally
                {
                    _openingOverflow = false;
                }
            });
        }

        public const uint ABM_GETSTATE = 0x00000004;
        public const uint ABM_SETSTATE = 0x0000000A;
        public const int ABS_AUTOHIDE = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        public struct APPBARDATA
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uCallbackMessage;
            public uint uEdge;
            public RECT rc;
            public IntPtr lParam;
        }

        [DllImport("shell32.dll")]
        public static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

        private static bool _savedOriginalTaskbarState = false;
        private static int _originalTaskbarState = 0;

        public static void SetNativeTaskbarVisible(bool visible)
        {
            IntPtr primary = FindWindow("Shell_TrayWnd", null);

            if (!visible)
            {
                // Save original taskbar auto-hide state and enable auto-hide so Windows reclaims the 48px bottom work-area
                if (primary != IntPtr.Zero)
                {
                    var abd = new APPBARDATA { cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA)), hWnd = primary };
                    if (!_savedOriginalTaskbarState)
                    {
                        _originalTaskbarState = SHAppBarMessage(ABM_GETSTATE, ref abd).ToInt32();
                        _savedOriginalTaskbarState = true;
                    }
                    abd.lParam = new IntPtr(ABS_AUTOHIDE);
                    SHAppBarMessage(ABM_SETSTATE, ref abd);
                }

                if (primary != IntPtr.Zero)
                {
                    int ex = GetWindowLong(primary, GWL_EXSTYLE);
                    SetWindowLong(primary, GWL_EXSTYLE, ex | WS_EX_LAYERED);
                    SetLayeredWindowAttributes(primary, 0, 0, LWA_ALPHA);
                    ShowWindow(primary, SW_HIDE);
                }
                IntPtr secondary = IntPtr.Zero;
                while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                {
                    int ex = GetWindowLong(secondary, GWL_EXSTYLE);
                    SetWindowLong(secondary, GWL_EXSTYLE, ex | WS_EX_LAYERED);
                    SetLayeredWindowAttributes(secondary, 0, 0, LWA_ALPHA);
                    ShowWindow(secondary, SW_HIDE);
                }
            }
            else
            {
                if (primary != IntPtr.Zero)
                {
                    int ex = GetWindowLong(primary, GWL_EXSTYLE);
                    if ((ex & WS_EX_LAYERED) != 0)
                    {
                        SetLayeredWindowAttributes(primary, 0, 255, LWA_ALPHA);
                        SetWindowLong(primary, GWL_EXSTYLE, ex & ~WS_EX_LAYERED);
                    }
                    ShowWindow(primary, SW_SHOW);
                }
                IntPtr secondary = IntPtr.Zero;
                while ((secondary = FindWindowEx(IntPtr.Zero, secondary, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero)
                {
                    int ex = GetWindowLong(secondary, GWL_EXSTYLE);
                    if ((ex & WS_EX_LAYERED) != 0)
                    {
                        SetLayeredWindowAttributes(secondary, 0, 255, LWA_ALPHA);
                        SetWindowLong(secondary, GWL_EXSTYLE, ex & ~WS_EX_LAYERED);
                    }
                    ShowWindow(secondary, SW_SHOW);
                }

                if (primary != IntPtr.Zero && _savedOriginalTaskbarState)
                {
                    var abd = new APPBARDATA
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA)),
                        hWnd = primary,
                        lParam = new IntPtr(_originalTaskbarState)
                    };
                    SHAppBarMessage(ABM_SETSTATE, ref abd);
                    _savedOriginalTaskbarState = false;
                }
            }
        }

        [DllImport("shell32.dll")]
        public static extern int SHQueryUserNotificationState(out int pquns);

        public static bool IsMonitorInFullscreen(System.Windows.Forms.Screen screen, System.Collections.Generic.HashSet<IntPtr> ownHandles)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            if (ownHandles != null && ownHandles.Contains(fg)) return false;

            var sbClass = new StringBuilder(64);
            GetClassName(fg, sbClass, sbClass.Capacity);
            string cls = sbClass.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd")
                return false;

            RECT r;
            if (!GetWindowRect(fg, out r)) return false;

            var sb = screen.Bounds;
            bool coversMonitor = r.Left <= sb.Left + 2 &&
                                 r.Top <= sb.Top + 2 &&
                                 r.Right >= sb.Right - 2 &&
                                 r.Bottom >= sb.Bottom - 2;
            if (!coversMonitor) return false;

            // 1. Official Windows check for exclusive fullscreen games, fullscreen video (YouTube/VLC), or presentations
            int quns;
            if (SHQueryUserNotificationState(out quns) == 0 &&
                (quns == QUNS_BUSY || quns == QUNS_RUNNING_D3D_FULL_SCREEN || quns == QUNS_PRESENTATION_MODE))
            {
                return true;
            }

            // 2. Borderless fullscreen (no caption AND no resizable thick frame) — normal maximized apps keep WS_CAPTION/WS_THICKFRAME
            int style = GetWindowLong(fg, GWL_STYLE);
            bool hasCaption = (style & WS_CAPTION) == WS_CAPTION;
            bool hasThickFrame = (style & WS_THICKFRAME) != 0;
            return !hasCaption && !hasThickFrame;
        }

        public static string GetForegroundInputLanguageCode()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                uint pid;
                uint tid = fg != IntPtr.Zero ? GetWindowThreadProcessId(fg, out pid) : 0;
                IntPtr hkl = GetKeyboardLayout(tid);
                int langId = hkl.ToInt32() & 0xFFFF;
                var ci = new System.Globalization.CultureInfo(langId);
                string two = ci.TwoLetterISOLanguageName.ToUpperInvariant();
                if (two == "EN") return "ENG";
                if (two == "VI") return "VIE";
                string iso = ci.ThreeLetterWindowsLanguageName;
                if (!string.IsNullOrEmpty(iso)) return iso.ToUpperInvariant();
                return two;
            }
            catch
            {
                return "ENG";
            }
        }
    }
}
