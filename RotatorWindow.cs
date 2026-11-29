using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ScreenRotateCli;

public class RotatorWindow : Window
{
    private readonly RotatorVisuals _visuals;
    private readonly MonitorRingVisuals _monitorRing;
    private readonly ExitConfirmOverlay _exitOverlay;
    private readonly List<MonitorInfo> _monitors;
    private string _selectedDevice;
    private int _currentOrientation;
    private long _blockInputUntil;
    private TrayHelper? _tray;

    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X; public int Y; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, uint dwFlags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    public RotatorWindow()
    {
        Title = "НеоКруг — Поворот экрана"; Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/app.ico"));
        Width = 560; Height = 560;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;

        _monitors = DisplayHelper.GetMonitors();
        var primary = _monitors.Find(m => m.IsPrimary) ?? _monitors.First();
        _selectedDevice = primary.DeviceName;
        TaskbarDocksBuilder.ActiveDevice = _selectedDevice;

        var root = new Grid { Width = 560, Height = 560, Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)) };
        _monitorRing = new MonitorRingVisuals(root, _monitors);
        _visuals = new RotatorVisuals(root);
        _exitOverlay = new ExitConfirmOverlay(root, Close, show =>
        {
            _monitorRing.RingCanvas.Visibility = show ? Visibility.Collapsed : Visibility.Visible;
        });

        Content = root;

        MouseMove += (_, e) =>
        {
            if (_exitOverlay.IsVisible) return;
            var pos = e.GetPosition(root);
            _monitorRing.UpdateHover(pos.X - 280, pos.Y - 280, _currentOrientation);
        };

        MouseLeave += (_, _) => { MouseHelper.ResetAnchor(); _monitorRing.UpdateHover(0, 0, _currentOrientation); };

        MouseLeftButtonUp += (_, e) =>
        {
            if (Environment.TickCount64 < _blockInputUntil) return;
            var pos = e.GetPosition(root);
            double dx = pos.X - 280;
            double dy = pos.Y - 280;
            double dist = Math.Sqrt(dx * dx + dy * dy);

            bool physicalRightSide = _currentOrientation switch
            {
                1 => dy >= 0,
                2 => dx < 0,
                3 => dy < 0,
                _ => dx >= 0
            };

            if (_exitOverlay.IsVisible)
            {
                if (dist >= 132 && dist <= 205)
                {
                    if (!physicalRightSide) Close();
                    else _exitOverlay.SetVisible(false);
                }
                return;
            }

            if (dist <= 128) RotateStep(clockwise: physicalRightSide);
            else if (dist >= 132 && dist <= 205 && _monitors.Count >= 2)
                SelectMonitor(physicalRightSide ? _monitors.Last() : _monitors.First());
        };

        root.MouseRightButtonUp += (_, e) =>
        {
            if (Environment.TickCount64 < _blockInputUntil) return;
            _exitOverlay.SetVisible(!_exitOverlay.IsVisible);
            e.Handled = true;
        };

        PreviewKeyDown += OnKeyPressed;

        Loaded += (_, _) =>
        {
            Activate(); Focus();
            _exitOverlay.SetVisible(false);
            _monitorRing.SetActiveMonitor(_selectedDevice);
            _currentOrientation = DisplayHelper.GetCurrentOrientation(_selectedDevice);
            _visuals.UpdateState(_currentOrientation, false);
            _monitorRing.SyncOrientation(_currentOrientation);
            CenterOnSelectedMonitor();
            MouseHelper.Attach(this);
            _tray = new TrayHelper(
                this,
                () => { if (Visibility == Visibility.Visible) Hide(); else { Show(); Activate(); Focus(); CenterOnSelectedMonitor(); } },
                ori => { if (Visibility != Visibility.Visible) Show(); TrySetOrientation(ori, 0); },
                () => { foreach (var m in _monitors) DisplayHelper.SetOrientation(0, m.DeviceName); _currentOrientation = DisplayHelper.GetCurrentOrientation(_selectedDevice); _visuals.UpdateState(_currentOrientation, true); _monitorRing.SyncOrientation(_currentOrientation); CenterOnSelectedMonitor(); },
                () => Close()
            );
        };

        Closed += (_, _) => { _tray?.Dispose(); MouseHelper.Detach(); };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => Dispatcher.Invoke(() => { CenterOnSelectedMonitor(); MouseHelper.FreezeFor(200); });
    }

    private void SelectMonitor(MonitorInfo mon)
    {
        if (mon.DeviceName == _selectedDevice) return;
        _blockInputUntil = Environment.TickCount64 + 350;
        _exitOverlay.SetVisible(false);
        _selectedDevice = mon.DeviceName;
        TaskbarDocksBuilder.ActiveDevice = _selectedDevice;
        _monitorRing.SetActiveMonitor(_selectedDevice);
        _currentOrientation = DisplayHelper.GetCurrentOrientation(_selectedDevice);
        _visuals.UpdateState(_currentOrientation, true);
        _monitorRing.SyncOrientation(_currentOrientation);
        MouseHelper.FreezeFor(220);
        CenterOnSelectedMonitor();
    }

    private void OnKeyPressed(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Close(); e.Handled = true; return; }
        if (e.Key == Key.F12)
        {
            foreach (var m in _monitors) DisplayHelper.SetOrientation(0, m.DeviceName);
            Close(); e.Handled = true; return;
        }

        if (_exitOverlay.IsVisible)
        {
            if (e.Key == Key.Enter) Close();
            else if (e.Key == Key.Space) _exitOverlay.SetVisible(false);
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Left: RotateStep(false); e.Handled = true; break;
            case Key.Right:
            case Key.Space:
            case Key.Enter: RotateStep(true); e.Handled = true; break;
            case Key.Up: TrySetOrientation(0, 0); e.Handled = true; break;
            case Key.Down: TrySetOrientation(_currentOrientation == 2 ? 0 : 2, 180); e.Handled = true; break;
            case Key.Tab:
                if (_monitors.Count >= 2)
                {
                    var next = _monitors.FirstOrDefault(m => m.DeviceName != _selectedDevice) ?? _monitors.First();
                    SelectMonitor(next);
                }
                e.Handled = true;
                break;
        }
    }

    private void RotateStep(bool clockwise)
    {
        int candidate = _currentOrientation;
        for (int attempt = 1; attempt <= 4; attempt++)
        {
            candidate = clockwise ? (candidate == 0 ? 3 : candidate - 1) : (candidate + 1) % 4;
            int step = (clockwise ? 90 : -90) * attempt;
            if (TrySetOrientation(candidate, step)) return;
        }
    }

    private bool TrySetOrientation(int orientation, int deltaStep)
    {
        _blockInputUntil = Environment.TickCount64 + 300;
        var savedOffset = MouseHelper.GetOffsetFromMonitorCenter(_selectedDevice);
        if (DisplayHelper.SetOrientation(orientation, _selectedDevice))
        {
            _currentOrientation = orientation;
            _visuals.UpdateState(orientation, true, deltaStep);
            _monitorRing.SyncOrientation(orientation);
            CenterOnSelectedMonitor();
            MouseHelper.RestoreOffsetFromMonitorCenter(_selectedDevice, savedOffset);
            return true;
        }
        return false;
    }

    private void CenterOnSelectedMonitor()
    {
        var (mx, my, mw, mh) = DisplayHelper.GetMonitorBounds(_selectedDevice);
        var hMon = MonitorFromPoint(new POINT { X = mx + mw / 2, Y = my + mh / 2 }, 2);
        double scaleX = 1.0, scaleY = 1.0;
        if (hMon != IntPtr.Zero && GetDpiForMonitor(hMon, 0, out uint dx, out uint dy) == 0)
        {
            scaleX = dx / 96.0;
            scaleY = dy / 96.0;
        }
        Left = (mx + mw / 2.0) / scaleX - Width / 2.0;
        Top = (my + mh / 2.0) / scaleY - Height / 2.0;
    }
}



