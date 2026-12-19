Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class TaskbarRestore {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    public struct APPBARDATA {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public IntPtr lParam;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindowEx(IntPtr hParent, IntPtr hAfter, string lpClass, string lpTitle);
    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll")]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    [DllImport("user32.dll")]
    public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
    [DllImport("shell32.dll")]
    public static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);

    private static void RestoreHwnd(IntPtr h) {
        if (h == IntPtr.Zero) return;
        int ex = GetWindowLong(h, -20);
        if ((ex & 0x00080000) != 0) {
            SetLayeredWindowAttributes(h, 0, 255, 2);
            SetWindowLong(h, -20, ex & ~0x00080000);
        }
        ShowWindow(h, 5);
    }

    public static void Restore() {
        IntPtr p = FindWindow("Shell_TrayWnd", null);
        if (p != IntPtr.Zero) {
            RestoreHwnd(p);
            var abd = new APPBARDATA { cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA)), hWnd = p, lParam = IntPtr.Zero };
            SHAppBarMessage(0x0000000A, ref abd);
        }
        IntPtr s = IntPtr.Zero;
        while ((s = FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) {
            RestoreHwnd(s);
        }
    }
}
"@
[TaskbarRestore]::Restore()
Write-Host "Windows Taskbar and WorkArea restored!"
