using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScreenRotateCli;

public sealed class TrayHelper : IDisposable
{
    private const int WM_TRAYICON = 0x8001;
    private const int WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONUP = 0x0205;
    private const int NIM_ADD = 0x00000000;
    private const int NIM_DELETE = 0x00000002;
    private const int NIF_MESSAGE = 0x00000001;
    private const int NIF_ICON = 0x00000002;
    private const int NIF_TIP = 0x00000004;
    private const uint TPM_RETURNCMD = 0x0100;
    private const uint TPM_RIGHTBUTTON = 0x0002;
    private const uint MF_STRING = 0x0000;
    private const uint MF_SEPARATOR = 0x0800;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public int uFlags;
        public int uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X; public int Y; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(int dwMessage, ref NOTIFYICONDATA lpData);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconFromResourceEx(byte[] pbIconBits, uint cbIconBits, bool fIcon, uint dwVersion, int cxDesired, int cyDesired, uint uFlags);

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr hIcon);
    [DllImport("user32.dll")] private static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, UIntPtr uIDNewItem, string? lpNewItem);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenuEx(IntPtr hmenu, uint fuFlags, int x, int y, IntPtr hwnd, IntPtr lptpm);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(IntPtr hMenu);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT lpPoint);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);

    private readonly Window _window;
    private readonly Action _onToggle;
    private readonly Action<int> _onRotateExact;
    private readonly Action _onResetAll;
    private readonly Action _onExit;
    private HwndSource? _source;
    private IntPtr _hIcon = IntPtr.Zero;
    private bool _added;

    public TrayHelper(Window window, Action onToggle, Action<int> onRotateExact, Action onResetAll, Action onExit)
    {
        _window = window;
        _onToggle = onToggle;
        _onRotateExact = onRotateExact;
        _onResetAll = onResetAll;
        _onExit = onExit;

        if (_window.IsLoaded) Init();
        else _window.SourceInitialized += (_, _) => Init();
    }

    private void Init()
    {
        if (_added) return;
        _source = PresentationSource.FromVisual(_window) as HwndSource;
        if (_source == null) return;
        _source.AddHook(WndProc);

        _hIcon = LoadEmbeddedTrayIcon();
        var nid = new NOTIFYICONDATA
        {
            cbSize = Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = _source.Handle,
            uID = 1,
            uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
            uCallbackMessage = WM_TRAYICON,
            hIcon = _hIcon,
            szTip = "НеоКруг — Поворот экрана"
        };
        _added = Shell_NotifyIcon(NIM_ADD, ref nid);
    }

    private static IntPtr LoadEmbeddedTrayIcon()
    {
        try
        {
            var sri = Application.GetResourceStream(new Uri("pack://application:,,,/app.ico"));
            if (sri == null) return IntPtr.Zero;
            using var ms = new MemoryStream();
            sri.Stream.CopyTo(ms);
            byte[] ico = ms.ToArray();
            int count = BitConverter.ToUInt16(ico, 4);
            int bestIdx = 0;
            for (int i = 0; i < count; i++)
            {
                int w = ico[6 + i * 16];
                if (w == 32 || w == 24) { bestIdx = i; break; }
            }
            int entry = 6 + bestIdx * 16;
            int size = BitConverter.ToInt32(ico, entry + 8);
            int offset = BitConverter.ToInt32(ico, entry + 12);
            byte[] slice = new byte[size];
            Array.Copy(ico, offset, slice, 0, size);
            return CreateIconFromResourceEx(slice, (uint)size, true, 0x00030000, 32, 32, 0);
        }
        catch { return IntPtr.Zero; }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_TRAYICON)
        {
            int evt = lParam.ToInt32() & 0xFFFF;
            if (evt == WM_LBUTTONUP)
            {
                _onToggle();
                handled = true;
            }
            else if (evt == WM_RBUTTONUP)
            {
                ShowContextMenu(hwnd);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void ShowContextMenu(IntPtr hwnd)
    {
        IntPtr menu = CreatePopupMenu();
        AppendMenu(menu, MF_STRING, (UIntPtr)1, "Показать / Скрыть НеоКруг");
        AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
        AppendMenu(menu, MF_STRING, (UIntPtr)2, "Повернуть на 0° (Стандарт)");
        AppendMenu(menu, MF_STRING, (UIntPtr)3, "Повернуть на 90°");
        AppendMenu(menu, MF_STRING, (UIntPtr)4, "Повернуть на 180°");
        AppendMenu(menu, MF_STRING, (UIntPtr)5, "Повернуть на 270°");
        AppendMenu(menu, MF_SEPARATOR, UIntPtr.Zero, null);
        AppendMenu(menu, MF_STRING, (UIntPtr)6, "Сбросить все экраны в 0°");
        AppendMenu(menu, MF_STRING, (UIntPtr)7, "Выход");

        GetCursorPos(out var pt);
        SetForegroundWindow(hwnd);
        uint cmd = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, pt.X, pt.Y, hwnd, IntPtr.Zero);
        DestroyMenu(menu);

        switch (cmd)
        {
            case 1: _onToggle(); break;
            case 2: _onRotateExact(0); break;
            case 3: _onRotateExact(1); break;
            case 4: _onRotateExact(2); break;
            case 5: _onRotateExact(3); break;
            case 6: _onResetAll(); break;
            case 7: _onExit(); break;
        }
    }

    public void Dispose()
    {
        if (_added && _source != null)
        {
            var nid = new NOTIFYICONDATA { cbSize = Marshal.SizeOf<NOTIFYICONDATA>(), hWnd = _source.Handle, uID = 1 };
            Shell_NotifyIcon(NIM_DELETE, ref nid);
            _added = false;
        }
        if (_hIcon != IntPtr.Zero) { DestroyIcon(_hIcon); _hIcon = IntPtr.Zero; }
    }
}
