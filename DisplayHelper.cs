using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ScreenRotateCli;

public static class DisplayHelper
{
    const int ENUM_CURRENT_SETTINGS = -1;
    const int CDS_UPDATEREGISTRY = 0x01;
    const int CDS_NORESET = 0x10000000;
    const int DISP_CHANGE_SUCCESSFUL = 0;

    public const int DMDO_DEFAULT = 0;
    public const int DMDO_90 = 1;
    public const int DMDO_180 = 2;
    public const int DMDO_270 = 3;

    const int DM_DISPLAYORIENTATION = 0x00000080;
    const int DM_PELSWIDTH = 0x00080000;
    const int DM_PELSHEIGHT = 0x00100000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion; public short dmDriverVersion; public short dmSize; public short dmDriverExtra;
        public int dmFields; public int dmPositionX; public int dmPositionY;
        public int dmDisplayOrientation; public int dmDisplayFixedOutput;
        public short dmColor; public short dmDuplex; public short dmYResolution; public short dmTTOption; public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels; public int dmBitsPerPel; public int dmPelsWidth; public int dmPelsHeight;
        public int dmDisplayFlags; public int dmDisplayFrequency; public int dmICMMethod; public int dmICMIntent;
        public int dmMediaType; public int dmDitherType; public int dmReserved1; public int dmReserved2;
        public int dmPanningWidth; public int dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Ansi)] static extern bool EnumDisplaySettings(string? lpszDeviceName, int iModeNum, ref DEVMODE lpDevMode);
    [DllImport("user32.dll", CharSet = CharSet.Ansi)] static extern int ChangeDisplaySettingsEx(string? lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Ansi)] static extern int ChangeDisplaySettingsEx(string? lpszDeviceName, IntPtr lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

    public static List<MonitorInfo> GetMonitors() => MonitorDetector.GetMonitors();

    public static int GetCurrentOrientation(string? deviceName = null)
    {
        string? dev = deviceName ?? GetPrimaryDeviceName();
        if (dev == null) return DMDO_DEFAULT;
        DEVMODE dm = new() { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        return EnumDisplaySettings(dev, ENUM_CURRENT_SETTINGS, ref dm) ? dm.dmDisplayOrientation : DMDO_DEFAULT;
    }

    public static (int x, int y, int w, int h) GetMonitorBounds(string? deviceName = null)
    {
        string? dev = deviceName ?? GetPrimaryDeviceName();
        if (dev == null) return (0, 0, 1920, 1080);
        DEVMODE dm = new() { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        return EnumDisplaySettings(dev, ENUM_CURRENT_SETTINGS, ref dm)
            ? (dm.dmPositionX, dm.dmPositionY, dm.dmPelsWidth, dm.dmPelsHeight)
            : (0, 0, 1920, 1080);
    }

    public static bool SetOrientation(int targetOrientation, string? deviceName = null)
    {
        MonitorDetector.EnsureExtendIfCloned();
        string? dev = deviceName ?? GetPrimaryDeviceName();
        if (dev == null) return false;

        DEVMODE dm = new() { dmSize = (short)Marshal.SizeOf<DEVMODE>() };
        if (!EnumDisplaySettings(dev, ENUM_CURRENT_SETTINGS, ref dm)) return false;
        if (dm.dmDisplayOrientation == targetOrientation) return true;

        bool curPortrait = dm.dmDisplayOrientation == DMDO_90 || dm.dmDisplayOrientation == DMDO_270;
        bool newPortrait = targetOrientation == DMDO_90 || targetOrientation == DMDO_270;
        if (curPortrait != newPortrait) (dm.dmPelsWidth, dm.dmPelsHeight) = (dm.dmPelsHeight, dm.dmPelsWidth);

        dm.dmDisplayOrientation = targetOrientation;
        dm.dmFields = DM_DISPLAYORIENTATION | DM_PELSWIDTH | DM_PELSHEIGHT;

        if (ChangeDisplaySettingsEx(dev, ref dm, IntPtr.Zero, CDS_UPDATEREGISTRY | CDS_NORESET, IntPtr.Zero) != DISP_CHANGE_SUCCESSFUL) return false;
        return ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero) == DISP_CHANGE_SUCCESSFUL;
    }

    static string? GetPrimaryDeviceName()
    {
        var monitors = GetMonitors();
        return monitors.Find(m => m.IsPrimary)?.DeviceName ?? (monitors.Count > 0 ? monitors[0].DeviceName : null);
    }
}
