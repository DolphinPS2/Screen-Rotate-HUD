using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace ScreenRotateCli;

public static class Win11TaskbarHelper
{
    private const string StuckRectsPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StuckRects3";
    private const string AdvancedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, string lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

    public static byte GetTaskbarEdgeByte()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AdvancedPath, false);
            if (key?.GetValue("TaskbarLocation") is int loc) return (byte)loc;
        }
        catch { }
        return 3;
    }

    public static int GetTaskbarAlignment()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AdvancedPath, false);
            if (key?.GetValue("TaskbarAl") is int val) return val;
        }
        catch { }
        return 1;
    }

    public static void ApplyTaskbar(byte edgeByte, int alignment, string? targetDevice = null)
    {
        Task.Run(() =>
        {
            try
            {
                using (var adv = Registry.CurrentUser.OpenSubKey(AdvancedPath, true))
                {
                    if (adv != null)
                    {
                        adv.SetValue("TaskbarLocation", (int)edgeByte, RegistryValueKind.DWord);
                        SendMessageTimeout((IntPtr)0xFFFF, 0x001A, IntPtr.Zero, "TraySettings", 0x0002, 300, out _);
                        Thread.Sleep(120);
                        adv.SetValue("TaskbarAl", alignment, RegistryValueKind.DWord);
                    }
                }

                using (var key = Registry.CurrentUser.OpenSubKey(StuckRectsPath, true))
                {
                    if (key?.GetValue("Settings") is byte[] data && data.Length > 12)
                    {
                        Array.Copy(new[] { edgeByte }, 0, data, 12, 1);
                        key.SetValue("Settings", data, RegistryValueKind.Binary);
                    }
                }

                SendMessageTimeout((IntPtr)0xFFFF, 0x001A, IntPtr.Zero, "TraySettings", 0x0002, 500, out _);
                SendMessageTimeout((IntPtr)0xFFFF, 0x001A, IntPtr.Zero, "Policy", 0x0002, 500, out _);
            }
            catch { }
        });
    }
}
