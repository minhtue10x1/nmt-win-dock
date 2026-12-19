using System;
using System.Runtime.InteropServices;

namespace NmtDock
{
    internal static class AudioHelper
    {
        private static readonly Guid CLSID_MMDeviceEnumerator = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E");
        private static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        private enum EDataFlow { eRender = 0, eCapture = 1, eAll = 2 }
        private enum ERole { eConsole = 0, eMultimedia = 1, eCommunications = 2 }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int NotImpl1();
            [PreserveSig]
            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppDevice);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out uint pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, Guid pguidEventContext);
            int SetMasterVolumeLevelScalar(float fLevel, Guid pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            int GetMasterVolumeLevelScalar(out float pfLevel);
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, Guid pguidEventContext);
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, Guid pguidEventContext);
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, Guid pguidEventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
        }

        private static IAudioEndpointVolume GetEndpointVolume()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            try
            {
                Type type = Type.GetTypeFromCLSID(CLSID_MMDeviceEnumerator);
                enumerator = (IMMDeviceEnumerator)Activator.CreateInstance(type);
                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);
                if (hr != 0 || device == null) return null;

                Guid iid = IID_IAudioEndpointVolume;
                object obj;
                hr = device.Activate(ref iid, 23, IntPtr.Zero, out obj);
                if (hr != 0 || obj == null) return null;
                return (IAudioEndpointVolume)obj;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (device != null) Marshal.ReleaseComObject(device);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        public static int GetMasterVolumePercent()
        {
            IAudioEndpointVolume vol = null;
            try
            {
                vol = GetEndpointVolume();
                if (vol == null) return 50;
                float level;
                vol.GetMasterVolumeLevelScalar(out level);
                return Math.Max(0, Math.Min(100, (int)Math.Round(level * 100f)));
            }
            catch
            {
                return 50;
            }
            finally
            {
                if (vol != null) Marshal.ReleaseComObject(vol);
            }
        }

        public static void SetMasterVolumePercent(int percent)
        {
            IAudioEndpointVolume vol = null;
            try
            {
                vol = GetEndpointVolume();
                if (vol == null) return;
                float clamped = Math.Max(0f, Math.Min(1f, percent / 100f));
                vol.SetMasterVolumeLevelScalar(clamped, Guid.Empty);
                if (percent > 0) vol.SetMute(false, Guid.Empty);
            }
            catch { }
            finally
            {
                if (vol != null) Marshal.ReleaseComObject(vol);
            }
        }

        public static bool GetMute()
        {
            IAudioEndpointVolume vol = null;
            try
            {
                vol = GetEndpointVolume();
                if (vol == null) return false;
                bool muted;
                vol.GetMute(out muted);
                return muted;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (vol != null) Marshal.ReleaseComObject(vol);
            }
        }

        public static void ToggleMute()
        {
            IAudioEndpointVolume vol = null;
            try
            {
                vol = GetEndpointVolume();
                if (vol == null) return;
                bool muted;
                vol.GetMute(out muted);
                vol.SetMute(!muted, Guid.Empty);
            }
            catch { }
            finally
            {
                if (vol != null) Marshal.ReleaseComObject(vol);
            }
        }
    }
}
