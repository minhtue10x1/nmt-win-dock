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
    [DllImport("shell32.dll")]
    public static extern IntPtr SHAppBarMessage(uint dwMessage, ref APPBARDATA pData);
    public static void Restore() {
        IntPtr p = FindWindow("Shell_TrayWnd", null);
        if (p != IntPtr.Zero) {
            ShowWindow(p, 5);
            var abd = new APPBARDATA { cbSize = (uint)Marshal.SizeOf(typeof(APPBARDATA)), hWnd = p, lParam = IntPtr.Zero };
            SHAppBarMessage(0x0000000A, ref abd);
        }
        IntPtr s = IntPtr.Zero;
        while ((s = FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) {
            ShowWindow(s, 5);
        }
    }
}
"@
[TaskbarRestore]::Restore()
Write-Host "Windows Taskbar and WorkArea restored!"
