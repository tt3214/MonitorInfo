using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using MonitorInfo.Core;

namespace MonitorInfo.Sys
{
    /// <summary>
    /// Reads the connected displays with Win32 (EnumDisplayMonitors, EnumDisplaySettings), the registry (EDID) and
    /// WMI (connection type). Read-only, no administrator rights, no network traffic.
    /// </summary>
    public static class Gatherer
    {
        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, IntPtr rect, IntPtr data);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public int l, t, r, b, wl, wt, wr, wb;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public uint dmFields;
            public int dmPositionX, dmPositionY;
            public uint dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public ushort dmLogPixels;
            public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public uint StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE dm);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool EnumDisplayDevices(string device, uint index, ref DISPLAY_DEVICE dd, uint flags);
        [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr hMonitor, int type, out uint dpiX, out uint dpiY);

        public static Snapshot Gather()
        {
            var s = new Snapshot();
            var handles = new List<IntPtr>();
            try
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (h, dc, r, d) => { handles.Add(h); return true; }, IntPtr.Zero);
            }
            catch (Exception ex) when (IsExpected(ex)) { s.Failed.Add("Displays"); return s; }

            var edids = new Dictionary<string, EdidEntry>(StringComparer.OrdinalIgnoreCase);
            try { edids = ReadEdids(); } catch (Exception ex) when (IsExpected(ex)) { s.Failed.Add("Monitor details (EDID)"); }
            var connections = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            try { connections = ReadConnections(); } catch (Exception ex) when (IsExpected(ex)) { s.Failed.Add("Connection types"); }

            foreach (var h in handles)
            {
                var info = new MONITORINFOEX { cbSize = Marshal.SizeOf(typeof(MONITORINFOEX)) };
                if (!GetMonitorInfo(h, ref info)) continue;
                var m = new MonitorItem { DeviceName = info.szDevice, Primary = (info.dwFlags & 1) != 0 };

                var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf(typeof(DEVMODE)) };
                if (EnumDisplaySettings(info.szDevice, -1, ref dm))
                {
                    m.Width = (int)dm.dmPelsWidth; m.Height = (int)dm.dmPelsHeight;
                    m.RefreshHz = (int)dm.dmDisplayFrequency;
                    m.X = dm.dmPositionX; m.Y = dm.dmPositionY;
                    m.OrientationDegrees = (int)dm.dmDisplayOrientation * 90;
                }
                else { m.X = info.l; m.Y = info.t; }

                try
                {
                    if (GetDpiForMonitor(h, 0, out var dx, out var dy) == 0 && dx > 0) m.ScalePercent = (int)Math.Round(dx * 100.0 / 96);
                }
                catch (DllNotFoundException) { }
                catch (EntryPointNotFoundException) { }

                var dd = new DISPLAY_DEVICE { cb = Marshal.SizeOf(typeof(DISPLAY_DEVICE)) };
                if (EnumDisplayDevices(info.szDevice, 0, ref dd, 0) && !string.IsNullOrEmpty(dd.DeviceID))
                {
                    var parts = dd.DeviceID.Split('\\'); // MONITOR\DEL40F1\{guid}\0001
                    if (parts.Length >= 4 && edids.TryGetValue(parts[1] + "\\" + parts[2] + "\\" + parts[3], out var entry))
                    {
                        m.Edid = Edid.Decode(entry.Bytes);
                        if (m.Edid != null) m.MakerName = Edid.MakerName(m.Edid.ManufacturerId);
                        if (connections.TryGetValue(entry.InstancePath, out var code)) m.ConnectionCode = code;
                    }
                }
                s.Monitors.Add(m);
            }
            s.Monitors = s.Monitors.OrderBy(x => x.DeviceName, StringComparer.OrdinalIgnoreCase).ToList();
            return s;
        }

        private sealed class EdidEntry { public byte[] Bytes; public string InstancePath; }

        /// <summary>Key: "model\{class guid}\000n" (the monitor's Driver value). Value: its EDID and DISPLAY\model\instance path.</summary>
        private static Dictionary<string, EdidEntry> ReadEdids()
        {
            var result = new Dictionary<string, EdidEntry>(StringComparer.OrdinalIgnoreCase);
            using (var display = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY"))
            {
                if (display == null) return result;
                foreach (var model in display.GetSubKeyNames())
                    using (var mk = display.OpenSubKey(model))
                        foreach (var inst in mk?.GetSubKeyNames() ?? new string[0])
                            using (var ik = mk.OpenSubKey(inst))
                            {
                                var driver = ik?.GetValue("Driver") as string;
                                using (var dp = ik?.OpenSubKey("Device Parameters"))
                                {
                                    var bytes = dp?.GetValue("EDID") as byte[];
                                    if (driver == null || bytes == null) continue;
                                    result[model + "\\" + driver] = new EdidEntry { Bytes = bytes, InstancePath = "DISPLAY\\" + model + "\\" + inst };
                                }
                            }
            }
            return result;
        }

        private static Dictionary<string, long> ReadConnections()
        {
            var result = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            var timeout = TimeSpan.FromSeconds(15);
            var ms = new ManagementScope(@"root\wmi", new ConnectionOptions { Timeout = timeout });
            ms.Connect();
            using (var searcher = new ManagementObjectSearcher(ms, new ObjectQuery("SELECT InstanceName, VideoOutputTechnology FROM WmiMonitorConnectionParams"), new EnumerationOptions { Timeout = timeout }))
            using (var rows = searcher.Get())
                foreach (ManagementBaseObject o in rows)
                    using (o)
                    {
                        var name = o["InstanceName"] as string;
                        if (name == null || o["VideoOutputTechnology"] == null) continue;
                        var i = name.LastIndexOf('_');
                        if (i > 0) name = name.Substring(0, i);
                        result[name] = Convert.ToInt64(o["VideoOutputTechnology"]);
                    }
            return result;
        }

        private static bool IsExpected(Exception ex) =>
            ex is ManagementException || ex is COMException || ex is UnauthorizedAccessException || ex is InvalidOperationException ||
            ex is System.Security.SecurityException || ex is System.IO.IOException || ex is ArgumentException || ex is FormatException ||
            ex is OverflowException || ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is NullReferenceException ||
            ex is InvalidCastException;
    }
}
