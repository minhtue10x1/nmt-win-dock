using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace NmtDock
{
    internal static class IconHelper
    {
        private static readonly Guid IID_IImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
        private static readonly Dictionary<string, Bitmap> _cache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static Bitmap _fallbackIcon;

        public static Bitmap GetIconForPath(string exePath, IntPtr hWnd)
        {
            string key = !string.IsNullOrEmpty(exePath) ? exePath : ("hwnd:" + hWnd.ToInt64());
            Bitmap cached;
            if (_cache.TryGetValue(key, out cached) && cached != null)
                return cached;

            Bitmap bmp = null;

            // 1. Extract crisp 48x48 Extra-Large shell icon (Windows 11 HiDPI quality)
            if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
            {
                bmp = ExtractExtraLargeFileIcon(exePath);
            }

            // 2. Fallback to window icon (UWP / ApplicationFrameHost)
            if (bmp == null && hWnd != IntPtr.Zero)
            {
                bmp = ExtractWindowIcon(hWnd);
            }

            if (bmp != null)
            {
                if (_cache.Count > 120) ClearCache();
                _cache[key] = bmp;
                return bmp;
            }

            return GetFallbackIcon();
        }

        private static Bitmap ExtractExtraLargeFileIcon(string path)
        {
            try
            {
                var shfi = new NativeMethods.SHFILEINFO();
                IntPtr res = NativeMethods.SHGetFileInfo(
                    path,
                    0,
                    ref shfi,
                    (uint)Marshal.SizeOf(shfi),
                    NativeMethods.SHGFI_SYSICONINDEX);

                if (res != IntPtr.Zero)
                {
                    Guid iid = IID_IImageList;
                    NativeMethods.IImageList imgList;
                    int hr = NativeMethods.SHGetImageList(NativeMethods.SHIL_EXTRALARGE, ref iid, out imgList);
                    if (hr == 0 && imgList != null)
                    {
                        try
                        {
                            IntPtr hIcon;
                            if (imgList.GetIcon(shfi.iIcon, NativeMethods.ILD_TRANSPARENT, out hIcon) == 0 && hIcon != IntPtr.Zero)
                            {
                                try
                                {
                                    using (Icon ico = Icon.FromHandle(hIcon))
                                    {
                                        return CloneToArgbBitmap(ico, 64);
                                    }
                                }
                                finally
                                {
                                    NativeMethods.DestroyIcon(hIcon);
                                }
                            }
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(imgList);
                        }
                    }
                }
            }
            catch { }

            try
            {
                using (Icon ico = Icon.ExtractAssociatedIcon(path))
                {
                    if (ico != null) return CloneToArgbBitmap(ico, 64);
                }
            }
            catch { }

            return null;
        }

        private static Bitmap ExtractWindowIcon(IntPtr hWnd)
        {
            try
            {
                IntPtr res;
                NativeMethods.SendMessageTimeout(hWnd, NativeMethods.WM_GETICON, new IntPtr(NativeMethods.ICON_BIG), IntPtr.Zero, NativeMethods.SMTO_ABORTIFHUNG, 60, out res);
                IntPtr hIcon = res;
                if (hIcon == IntPtr.Zero)
                {
                    NativeMethods.SendMessageTimeout(hWnd, NativeMethods.WM_GETICON, new IntPtr(NativeMethods.ICON_SMALL2), IntPtr.Zero, NativeMethods.SMTO_ABORTIFHUNG, 60, out res);
                    hIcon = res;
                }
                if (hIcon == IntPtr.Zero) hIcon = NativeMethods.GetClassLongPtr(hWnd, NativeMethods.GCLP_HICON);
                if (hIcon == IntPtr.Zero) hIcon = NativeMethods.GetClassLongPtr(hWnd, NativeMethods.GCLP_HICONSM);

                if (hIcon != IntPtr.Zero)
                {
                    using (Icon ico = Icon.FromHandle(hIcon))
                    {
                        return CloneToArgbBitmap(ico, 64);
                    }
                }
            }
            catch { }
            return null;
        }

        private static Bitmap CloneToArgbBitmap(Icon ico, int size)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                g.DrawIcon(ico, new Rectangle(0, 0, size, size));
            }
            return bmp;
        }

        private static Bitmap GetFallbackIcon()
        {
            if (_fallbackIcon != null) return _fallbackIcon;
            var bmp = new Bitmap(64, 64, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new LinearGradientBrush(new Rectangle(6, 6, 52, 52),
                    Color.FromArgb(240, 88, 166, 255), Color.FromArgb(240, 48, 108, 220), 45f))
                {
                    g.FillEllipse(brush, 6, 6, 52, 52);
                }
                using (var pen = new Pen(Color.White, 3f))
                {
                    g.DrawRectangle(pen, 20, 22, 24, 20);
                    g.DrawLine(pen, 20, 28, 44, 28);
                }
            }
            _fallbackIcon = bmp;
            return _fallbackIcon;
        }

        public static void ClearCache()
        {
            foreach (var kv in _cache)
            {
                if (kv.Value != null) kv.Value.Dispose();
            }
            _cache.Clear();
        }
    }
}
