using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace ScreenRotateCli;

public static class TaskbarDocksBuilder
{
    public static string? ActiveDevice;
    public static List<(byte edge, int idx, Border cell)> BuildAll(Canvas container, Action<byte, int> onSelect)
    {
        var cells = new List<(byte edge, int idx, Border cell)>();
        AddDock(container, cells, 1, 180, 24, true, "#FFE600", onSelect);   // Сверху
        AddDock(container, cells, 3, 180, 500, true, "#39FF14", onSelect);  // Снизу
        AddDock(container, cells, 0, 24, 180, false, "#00F0FF", onSelect);  // Слева
        AddDock(container, cells, 2, 500, 180, false, "#FF9100", onSelect); // Справа
        return cells;
    }

    private static void AddDock(Canvas container, List<(byte, int, Border)> cells, byte edge, double left, double top, bool horiz, string hex, Action<byte, int> onSelect)
    {
        var neon = (Color)ColorConverter.ConvertFromString(hex);
        var dock = new Border
        {
            Width = horiz ? 200 : 36, Height = horiz ? 36 : 200,
            CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2.0),
            BorderBrush = new SolidColorBrush(neon),
            Background = new SolidColorBrush(Color.FromArgb(35, neon.R, neon.G, neon.B)),
            Effect = new DropShadowEffect { Color = neon, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.85 }
        };

        var grid = new Grid();
        for (int i = 0; i < 2; i++)
            if (horiz) grid.ColumnDefinitions.Add(new ColumnDefinition());
            else grid.RowDefinitions.Add(new RowDefinition());

        for (int i = 0; i < 2; i++)
        {
            int align = i; // 0 = Слева/Сверху, 1 = По центру
            var cell = new Border
            {
                Background = Brushes.Transparent, Cursor = Cursors.Hand,
                BorderBrush = new SolidColorBrush(Color.FromArgb(140, neon.R, neon.G, neon.B)),
                BorderThickness = i == 0 ? (horiz ? new Thickness(0, 0, 1.5, 0) : new Thickness(0, 0, 0, 1.5)) : new Thickness(0)
            };
            if (horiz) Grid.SetColumn(cell, i); else Grid.SetRow(cell, i);

            cell.MouseEnter += (_, _) => cell.Background = new SolidColorBrush(Color.FromArgb(95, neon.R, neon.G, neon.B));
            cell.MouseLeave += (_, _) => onSelect(255, 255);
            cell.MouseLeftButtonUp += (_, e) => { e.Handled = true; Win11TaskbarHelper.ApplyTaskbar(edge, align, ActiveDevice); onSelect(edge, align); };

            cells.Add((edge, align, cell));
            grid.Children.Add(cell);
        }

        dock.Child = grid;
        Canvas.SetLeft(dock, left); Canvas.SetTop(dock, top);
        container.Children.Add(dock);
    }
}

