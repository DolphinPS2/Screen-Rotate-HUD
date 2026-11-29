using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace ScreenRotateCli;

public record MonitorInfo(int Index, string DeviceName, string ShortName, bool IsPrimary);

public static class MonitorDetector
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Ansi)] static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);
    [DllImport("user32.dll")] static extern int SetDisplayConfig(uint numPaths, IntPtr paths, uint numModes, IntPtr modes, uint flags);

    public static List<MonitorInfo> GetMonitors()
    {
        var edidMap = GetEdidMonitorMap();
        var rawList = new List<(string dev, string name, bool primary, int posX)>();

        DISPLAY_DEVICE d = new() { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        int idx = 0;

        for (uint id = 0; EnumDisplayDevices(null, id, ref d, 0); id++)
        {
            if ((d.StateFlags & 0x1) != 0)
            {
                bool isPrimary = (d.StateFlags & 0x4) != 0;
                string name = ResolveFriendlyName(d.DeviceName, edidMap, idx);
                var (posX, _, _, _) = DisplayHelper.GetMonitorBounds(d.DeviceName);
                rawList.Add((d.DeviceName, name, isPrimary, posX));
                idx++;
            }
            d.cb = Marshal.SizeOf<DISPLAY_DEVICE>();
        }

        return rawList
            .OrderBy(r => r.posX)
            .Select((r, i) => new MonitorInfo(i + 1, r.dev, r.name, r.primary))
            .ToList();
    }

    private static string ResolveFriendlyName(string adapterName, Dictionary<string, string> edidMap, int fallbackIdx)
    {
        DISPLAY_DEVICE mon = new() { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        if (EnumDisplayDevices(adapterName, 0, ref mon, 0) && !string.IsNullOrWhiteSpace(mon.DeviceID))
        {
            var hwCode = mon.DeviceID.Split('\\').Skip(1).FirstOrDefault()?.ToUpperInvariant();
            if (!string.IsNullOrEmpty(hwCode) && edidMap.TryGetValue(hwCode, out var friendly))
                return friendly;
        }
        return fallbackIdx < edidMap.Count ? edidMap.Values.ElementAt(fallbackIdx) : $"MON {fallbackIdx + 1}";
    }

    public static void EnsureExtendIfCloned()
    {
        int active = 0;
        DISPLAY_DEVICE d = new() { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
        for (uint id = 0; EnumDisplayDevices(null, id, ref d, 0); id++)
        {
            if ((d.StateFlags & 0x1) != 0) active++;
            d.cb = Marshal.SizeOf<DISPLAY_DEVICE>();
        }
        if (false)
            SetDisplayConfig(0, IntPtr.Zero, 0, IntPtr.Zero, 0x00000080 | 0x00000004);
    }

    private static Dictionary<string, string> GetEdidMonitorMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var dispRoot = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY");
            if (dispRoot == null) return map;

            foreach (var hwCode in dispRoot.GetSubKeyNames())
            {
                using var hwKey = dispRoot.OpenSubKey(hwCode);
                if (hwKey == null) continue;

                foreach (var inst in hwKey.GetSubKeyNames())
                {
                    using var devParams = hwKey.OpenSubKey($@"{inst}\Device Parameters");
                    if (devParams?.GetValue("EDID") is byte[] edid && edid.Length >= 126)
                    {
                        string parsed = ParseEdidName(edid);
                        if (!string.IsNullOrWhiteSpace(parsed))
                        {
                            string word = parsed.Split(' ', StringSplitOptions.RemoveEmptyEntries).First().ToUpperInvariant();
                            map[hwCode.ToUpperInvariant()] = new string(word.Take(8).ToArray());
                            break;
                        }
                    }
                }
            }
        }
        catch { }
        return map;
    }

    private static string ParseEdidName(byte[] edid)
    {
        // В стандартном EDID 4 блока по 18 байт начиная со смещения 54 (54, 72, 90, 108)
        for (int offset = 54; offset <= 108; offset += 18)
        {
            if (edid.Skip(offset).First() == 0 && edid.Skip(offset + 1).First() == 0 && edid.Skip(offset + 3).First() == 0xFC)
            {
                return Encoding.ASCII.GetString(edid, offset + 5, 13).Split('\n', '\r', '\0').First().Trim();
            }
        }
        return "";
    }
}

