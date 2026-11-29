using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace ScreenRotateCli;

public static class MouseHelper
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_MOUSEMOVE = 0x0200;
    private const int WM_QUIT = 0x0012;
    private const uint LLMHF_INJECTED = 0x00000001;

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x; public int y; }
    [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam; public IntPtr lParam; public uint time; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)] struct MSLLHOOKSTRUCT { public POINT pt; public uint mouseData; public uint flags; public uint time; public IntPtr dwExtraInfo; }
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int X, int Y);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] static extern sbyte GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("kernel32.dll")] static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    private record CachedScreen(string Device, int X, int Y, int W, int H, int Orientation);
    private static volatile List<CachedScreen> _screens = new();
    private static Thread? _hookThread;
    private static uint _hookThreadId;
    private static IntPtr _hookId = IntPtr.Zero;
    private static LowLevelMouseProc? _proc;

    private static string _lastDev = "";
    private static int _anchorX, _anchorY;
    private static bool _hasAnchor;
    private static long _freezeUntil;

    public static void RefreshCache()
    {
        var list = new List<CachedScreen>();
        foreach (var m in DisplayHelper.GetMonitors())
        {
            var (x, y, w, h) = DisplayHelper.GetMonitorBounds(m.DeviceName);
            list.Add(new CachedScreen(m.DeviceName, x, y, w, h, DisplayHelper.GetCurrentOrientation(m.DeviceName)));
        }
        _screens = list;
    }

    public static void Attach(Window window)
    {
        RefreshCache();
        if (_hookThread != null) return;

        _hookThread = new Thread(() =>
        {
            _hookThreadId = GetCurrentThreadId();
            _proc = HookCallback;
            using var curProcess = Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule;
            _hookId = SetWindowsHookEx(WH_MOUSE_LL, _proc, GetModuleHandle(curModule?.ModuleName), 0);

            while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0) { }

            if (_hookId != IntPtr.Zero) { UnhookWindowsHookEx(_hookId); _hookId = IntPtr.Zero; }
        })
        {
            IsBackground = true,
            Priority = ThreadPriority.AboveNormal,
            Name = "MouseAxisCompensationThread"
        };
        _hookThread.Start();
    }

    public static void Detach()
    {
        if (_hookThreadId != 0) PostThreadMessage(_hookThreadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        _hookThread = null;
        _hookThreadId = 0;
        _hasAnchor = false;
    }

    public static void FreezeFor(int ms) { _freezeUntil = Environment.TickCount64 + ms; _hasAnchor = false; RefreshCache(); }
    public static void ResetAnchor() { _hasAnchor = false; RefreshCache(); }

    public static (int dx, int dy) GetOffsetFromMonitorCenter(string? deviceName)
    {
        if (!GetCursorPos(out var p)) return (0, 0);
        var (mx, my, mw, mh) = DisplayHelper.GetMonitorBounds(deviceName);
        return (p.x - (mx + mw / 2), p.y - (my + mh / 2));
    }

    public static void RestoreOffsetFromMonitorCenter(string? deviceName, (int dx, int dy) offset)
    {
        RefreshCache();
        var (mx, my, mw, mh) = DisplayHelper.GetMonitorBounds(deviceName);
        int x = Math.Clamp(mx + mw / 2 + offset.dx, mx + 20, mx + mw - 20);
        int y = Math.Clamp(my + mh / 2 + offset.dy, my + 20, my + mh - 20);
        _freezeUntil = Environment.TickCount64 + 160;
        _anchorX = x; _anchorY = y; _hasAnchor = true;
        SetCursorPos(x, y);
    }

    private static bool IsBypassPressed() =>
        (GetAsyncKeyState(0x10) & 0x8000) != 0 ||
        (GetAsyncKeyState(0x11) & 0x8000) != 0 ||
        (GetAsyncKeyState(0x12) & 0x8000) != 0 ||
        (GetAsyncKeyState(0x5B) & 0x8000) != 0;

    private static CachedScreen? FindScreen(int px, int py)
    {
        foreach (var s in _screens)
            if (px >= s.X && px < s.X + s.W && py >= s.Y && py < s.Y + s.H)
                return s;
        return null;
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
        {
            var info = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
            if ((info.flags & LLMHF_INJECTED) != 0)
                return CallNextHookEx(_hookId, nCode, wParam, lParam);

            if (Environment.TickCount64 < _freezeUntil || IsBypassPressed())
            {
                _anchorX = info.pt.x; _anchorY = info.pt.y; _hasAnchor = true;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            if (!_hasAnchor)
            {
                var initScr = FindScreen(info.pt.x, info.pt.y);
                _lastDev = initScr?.Device ?? "";
                _anchorX = info.pt.x; _anchorY = info.pt.y; _hasAnchor = true;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            // Всегда определяем активный монитор по реальному якорю _anchorX/_anchorY, а не по улетевшему info.pt!
            var scr = FindScreen(_anchorX, _anchorY);
            if (scr == null)
            {
                _anchorX = info.pt.x; _anchorY = info.pt.y;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            if (scr.Orientation == 0)
            {
                _lastDev = scr.Device;
                _anchorX = info.pt.x; _anchorY = info.pt.y;
                return CallNextHookEx(_hookId, nCode, wParam, lParam);
            }

            int winDx = info.pt.x - _anchorX;
            int winDy = info.pt.y - _anchorY;

            // Если info.pt скакнул за пределы разумного шага — игнорируем выброс, не сбрасывая _anchor на другой монитор!
            if (Math.Abs(winDx) > 300 || Math.Abs(winDy) > 300)
                return (IntPtr)1;

            var (handDx, handDy) = scr.Orientation switch
            {
                1 => (-winDy, winDx),
                2 => (-winDx, -winDy),
                3 => (winDy, -winDx),
                _ => (winDx, winDy)
            };

            int rawNewX = _anchorX + handDx;
            int rawNewY = _anchorY + handDy;

            var nextScr = FindScreen(rawNewX, rawNewY);
            if (nextScr != null)
            {
                _anchorX = rawNewX;
                _anchorY = rawNewY;
                _lastDev = nextScr.Device;
                SetCursorPos(rawNewX, rawNewY);
                return (IntPtr)1;
            }

            int clampedX = Math.Clamp(rawNewX, scr.X, scr.X + scr.W - 1);
            int clampedY = Math.Clamp(rawNewY, scr.Y, scr.Y + scr.H - 1);
            _anchorX = clampedX;
            _anchorY = clampedY;
            SetCursorPos(clampedX, clampedY);
            return (IntPtr)1;
        }
        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }
}
