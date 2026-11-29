using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ScreenRotateCli;

public class ExitConfirmOverlay
{
    public readonly Canvas Container;
    public bool IsVisible { get; private set; }
    private readonly Action _onConfirmExit;
    private readonly Action<bool> _onVisibilityChanged;
    private readonly List<(byte edge, int idx, Border cell)> _cells;

    public ExitConfirmOverlay(Grid root, Action onConfirmExit, Action<bool> onVisibilityChanged)
    {
        _onConfirmExit = onConfirmExit;
        _onVisibilityChanged = onVisibilityChanged;
        Container = new Canvas { Width = 560, Height = 560, Visibility = Visibility.Collapsed };

        var cRed = (Color)ColorConverter.ConvertFromString("#FF1744");
        var cBlue = (Color)ColorConverter.ConvertFromString("#00B0FF");

        var redArc = MakeArc("M 276,94 A 186,186 0 0 0 276,466 L 276,422 A 142,142 0 0 1 276,138 Z", cRed, () => _onConfirmExit());
        var blueArc = MakeArc("M 284,94 A 186,186 0 0 1 284,466 L 284,422 A 142,142 0 0 0 284,138 Z", cBlue, () => SetVisible(false));
        Container.Children.Add(redArc);
        Container.Children.Add(blueArc);

        _cells = TaskbarDocksBuilder.BuildAll(Container, (e, a) => RefreshSelection(e == 255 ? null : e, a == 255 ? null : a));
        root.Children.Add(Container);
    }

    private static Path MakeArc(string geom, Color c, Action onClick)
    {
        var p = new Path
        {
            Data = Geometry.Parse(geom), Stroke = new SolidColorBrush(c), StrokeThickness = 3.0,
            Fill = new SolidColorBrush(Color.FromArgb(115, c.R, c.G, c.B)),
            Cursor = Cursors.Hand, Opacity = 0.88,
            Effect = new DropShadowEffect { Color = c, BlurRadius = 26, ShadowDepth = 0, Opacity = 0.95 }
        };
        p.MouseEnter += (_, _) => p.Opacity = 1.0;
        p.MouseLeave += (_, _) => p.Opacity = 0.88;
        p.MouseLeftButtonUp += (_, e) => { e.Handled = true; onClick(); };
        return p;
    }

    private void RefreshSelection(byte? edgeOv = null, int? alignOv = null)
    {
        byte activeEdge = edgeOv ?? Win11TaskbarHelper.GetTaskbarEdgeByte();
        int activeAlign = alignOv ?? Win11TaskbarHelper.GetTaskbarAlignment();
        foreach (var (edge, idx, cell) in _cells)
        {
            bool match = edge == activeEdge && activeAlign == idx;
            cell.Background = match ? new SolidColorBrush(Color.FromArgb(130, 255, 255, 255)) : Brushes.Transparent;
        }
    }

    public void SyncOrientation(int orientation) { }

    public void SetVisible(bool show)
    {
        IsVisible = show;
        if (show) RefreshSelection();
        Container.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        _onVisibilityChanged(show);
    }
}

