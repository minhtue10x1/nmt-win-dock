using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace NmtDock
{
    internal static class ConnectivityHelper
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WLAN_INTERFACE_INFO
        {
            public Guid InterfaceGuid;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string strInterfaceDescription;
            public int isState;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            public uint dwSize;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnAuthenticated;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnUnknown;
            [MarshalAs(UnmanagedType.Bool)] public bool fReturnConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fIssueInquiry;
            public byte cTimeoutMultiplier;
            public IntPtr hRadio;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct BLUETOOTH_DEVICE_INFO
        {
            public uint dwSize;
            public ulong Address;
            public uint ulClassofDevice;
            [MarshalAs(UnmanagedType.Bool)] public bool fConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fAuthenticated;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public byte[] stLastSeen;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)] public byte[] stLastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)] public string szName;
        }

        [DllImport("wlanapi.dll")]
        private static extern uint WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negVersion, out IntPtr clientHandle);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanCloseHandle(IntPtr clientHandle, IntPtr reserved);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanEnumInterfaces(IntPtr clientHandle, IntPtr reserved, out IntPtr ppInterfaceList);

        [DllImport("wlanapi.dll")]
        private static extern uint WlanQueryInterface(IntPtr clientHandle, ref Guid interfaceGuid, int opCode, IntPtr reserved, out uint dataSize, out IntPtr ppData, IntPtr opcodeValueType);

        [DllImport("wlanapi.dll")]
        private static extern void WlanFreeMemory(IntPtr pMemory);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        private static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        private static extern bool BluetoothFindNextDevice(IntPtr hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("BluetoothAPIs.dll", SetLastError = true)]
        private static extern bool BluetoothFindDeviceClose(IntPtr hFind);

        public static string GetConnectedWifiName()
        {
            try
            {
                uint neg;
                IntPtr h;
                if (WlanOpenHandle(2, IntPtr.Zero, out neg, out h) != 0) return null;
                try
                {
                    IntPtr listPtr;
                    if (WlanEnumInterfaces(h, IntPtr.Zero, out listPtr) != 0 || listPtr == IntPtr.Zero) return null;
                    try
                    {
                        int count = Marshal.ReadInt32(listPtr);
                        IntPtr cur = new IntPtr(listPtr.ToInt64() + 8);
                        int infoSize = Marshal.SizeOf(typeof(WLAN_INTERFACE_INFO));
                        for (int i = 0; i < count; i++)
                        {
                            var info = (WLAN_INTERFACE_INFO)Marshal.PtrToStructure(cur, typeof(WLAN_INTERFACE_INFO));
                            if (info.isState == 1) // wlan_interface_state_connected
                            {
                                uint sz;
                                IntPtr dataPtr;
                                if (WlanQueryInterface(h, ref info.InterfaceGuid, 7, IntPtr.Zero, out sz, out dataPtr, IntPtr.Zero) == 0 && dataPtr != IntPtr.Zero)
                                {
                                    try
                                    {
                                        string profile = Marshal.PtrToStringUni(new IntPtr(dataPtr.ToInt64() + 8));
                                        if (!string.IsNullOrWhiteSpace(profile)) return profile.Trim();
                                    }
                                    finally { WlanFreeMemory(dataPtr); }
                                }
                            }
                            cur = new IntPtr(cur.ToInt64() + infoSize);
                        }
                    }
                    finally { WlanFreeMemory(listPtr); }
                }
                finally { WlanCloseHandle(h, IntPtr.Zero); }
            }
            catch { }
            return null;
        }

        public static string GetConnectedBluetoothDevices()
        {
            try
            {
                var sp = new BLUETOOTH_DEVICE_SEARCH_PARAMS
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_SEARCH_PARAMS)),
                    fReturnAuthenticated = true,
                    fReturnRemembered = false,
                    fReturnUnknown = false,
                    fReturnConnected = true,
                    fIssueInquiry = false
                };
                var info = new BLUETOOTH_DEVICE_INFO
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO))
                };

                var names = new List<string>();
                IntPtr h = BluetoothFindFirstDevice(ref sp, ref info);
                if (h != IntPtr.Zero)
                {
                    try
                    {
                        do
                        {
                            if (info.fConnected && !string.IsNullOrWhiteSpace(info.szName))
                            {
                                string n = info.szName.Trim();
                                if (!names.Contains(n)) names.Add(n);
                            }
                        } while (BluetoothFindNextDevice(h, ref info));
                    }
                    finally { BluetoothFindDeviceClose(h); }
                }
                return names.Count > 0 ? string.Join(", ", names) : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
