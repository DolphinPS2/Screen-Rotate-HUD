using System.Linq;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ScreenRotateCli;

public class MonitorRingVisuals
{
    private readonly Dictionary<string, Path> _sectors = new();
    private readonly Dictionary<string, TextBlock> _labels = new();
    private readonly Dictionary<string, Border> _badges = new();
    private readonly Dictionary<string, DropShadowEffect> _glows = new();
    private readonly List<MonitorInfo> _monitors;
    public readonly Canvas RingCanvas;
    private readonly RotateTransform _counterRotate;
    private string _activeDevice = "";
    private string _hoveredDevice = "";
    private int _orientation;

    private static readonly string[] NeonPalette = { "#FFE600", "#39FF14", "#00F0FF", "#FF9100" };

    public MonitorRingVisuals(Grid root, List<MonitorInfo> monitors)
    {
        _monitors = monitors;
        _counterRotate = new RotateTransform(0, 280, 280);
        RingCanvas = new Canvas { Width = 560, Height = 560, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransform = _counterRotate, IsHitTestVisible = false };

        int count = Math.Max(1, monitors.Count);
        double step = 360.0 / count;
        double gap = count == 1 ? 0 : 8.0;

        for (int i = 0; i < monitors.Count; i++)
        {
            var mon = monitors[i];
            double startDeg = count == 2 ? (i == 0 ? 90 + gap / 2 : -90 + gap / 2) : (-90 + i * step + gap / 2);
            double endDeg = count == 2 ? (i == 0 ? 270 - gap / 2 : 90 - gap / 2) : (-90 + (i + 1) * step - gap / 2);
            AddSector(RingCanvas, mon, startDeg, endDeg);
        }

        root.Children.Add(RingCanvas);
    }

    private void AddSector(Canvas canvas, MonitorInfo mon, double startDeg, double endDeg)
    {
        var neon = (Color)ColorConverter.ConvertFromString("#00F0FF");
        var glow = new DropShadowEffect { Color = neon, BlurRadius = 24, ShadowDepth = 0, Opacity = 0.95 };
        _glows[mon.DeviceName] = glow;

        var path = new Path
        {
            Data = CreateArcSector(280, 280, 142, 186, startDeg, endDeg),
            Fill = new SolidColorBrush(Color.FromArgb(40, neon.R, neon.G, neon.B)),
            Stroke = new SolidColorBrush(neon),
            StrokeThickness = 2.5,
            Effect = glow
        };

        double midRad = ((startDeg + endDeg) / 2.0) * Math.PI / 180.0;
        var lbl = new TextBlock
        {
            Text = mon.ShortName,
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Segoe UI Black"),
            FontSize = 13,
            TextAlignment = TextAlignment.Center
        };

        var badge = new Border
        {
            Width = 72, Height = 24,
            CornerRadius = new CornerRadius(10),
            Background = new SolidColorBrush(Color.FromArgb(200, 8, 12, 22)),
            BorderBrush = new SolidColorBrush(neon),
            BorderThickness = new Thickness(1.4),
            Child = lbl
        };
        Canvas.SetLeft(badge, 280 + 164.0 * Math.Cos(midRad) - 36);
        Canvas.SetTop(badge, 280 + 164.0 * Math.Sin(midRad) - 12);

        _sectors[mon.DeviceName] = path;
        _labels[mon.DeviceName] = lbl;
        _badges[mon.DeviceName] = badge;
        canvas.Children.Add(path);
        canvas.Children.Add(badge);
    }

    public void UpdateHover(double dx, double dy, int orientation)
    {
        double dist = Math.Sqrt(dx * dx + dy * dy);
        string nextHover = "";
        if (dist >= 132 && dist <= 205 && _monitors.Count >= 2)
        {
            bool rightSide = orientation switch { 1 => dy >= 0, 2 => dx < 0, 3 => dy < 0, _ => dx >= 0 };
            nextHover = (rightSide ? _monitors[1] : _monitors[0]).DeviceName;
        }
        if (nextHover != _hoveredDevice)
        {
            _hoveredDevice = nextHover;
            RefreshAll();
        }
    }

    public void SetActiveMonitor(string deviceName)
    {
        _activeDevice = deviceName;
        RefreshAll();
    }

    public void SyncOrientation(int orientation)
    {
        _orientation = orientation;
        _counterRotate.Angle = orientation switch { 1 => 90, 2 => 180, 3 => -90, _ => 0 };
        RefreshAll();
    }

    private void RefreshAll()
    {
        for (int i = 0; i < _monitors.Count; i++)
            UpdateVisual(_monitors[i].DeviceName, i);
    }

    private void UpdateVisual(string dev, int index)
    {
        bool isActive = dev == _activeDevice;
        bool isHover = dev == _hoveredDevice;
        var path = _sectors[dev];
        var lbl = _labels[dev];
        var badge = _badges[dev];
        var glow = _glows[dev];

        int colorIdx = (index * 3 + _orientation) % NeonPalette.Length;
        var neon = (Color)ColorConverter.ConvertFromString(NeonPalette[colorIdx]);

        byte fillAlpha = isActive ? (byte)95 : (isHover ? (byte)70 : (byte)32);
        path.Fill = new SolidColorBrush(Color.FromArgb(fillAlpha, neon.R, neon.G, neon.B));
        path.Stroke = new SolidColorBrush(neon);
        path.StrokeThickness = isActive ? 3.5 : (isHover ? 2.8 : 2.0);

        badge.BorderBrush = new SolidColorBrush(neon);
        lbl.Foreground = new SolidColorBrush(isActive || isHover ? Colors.White : neon);

        glow.Color = neon;
        glow.BlurRadius = isActive ? 26 : 16;
        glow.Opacity = isActive ? 1.0 : (isHover ? 0.85 : 0.65);
    }

    private static Geometry CreateArcSector(double cx, double cy, double rIn, double rOut, double startDeg, double endDeg)
    {
        double a1 = startDeg * Math.PI / 180.0;
        double a2 = endDeg * Math.PI / 180.0;
        double sweep = endDeg - startDeg;
        if (sweep >= 359.9)
        {
            var g = new GeometryGroup { FillRule = FillRule.EvenOdd };
            g.Children.Add(new EllipseGeometry(new Point(cx, cy), rOut, rOut));
            g.Children.Add(new EllipseGeometry(new Point(cx, cy), rIn, rIn));
            return g;
        }
        bool large = sweep > 180;
        Point p1 = new(cx + rOut * Math.Cos(a1), cy + rOut * Math.Sin(a1));
        Point p2 = new(cx + rOut * Math.Cos(a2), cy + rOut * Math.Sin(a2));
        Point p3 = new(cx + rIn * Math.Cos(a2), cy + rIn * Math.Sin(a2));
        Point p4 = new(cx + rIn * Math.Cos(a1), cy + rIn * Math.Sin(a1));

        var fig = new PathFigure { StartPoint = p1, IsClosed = true };
        fig.Segments.Add(new ArcSegment(p2, new Size(rOut, rOut), 0, large, SweepDirection.Clockwise, true));
        fig.Segments.Add(new LineSegment(p3, true));
        fig.Segments.Add(new ArcSegment(p4, new Size(rIn, rIn), 0, large, SweepDirection.Counterclockwise, true));
        return new PathGeometry(new[] { fig });
    }
}

