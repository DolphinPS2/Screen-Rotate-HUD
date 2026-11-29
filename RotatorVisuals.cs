using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ScreenRotateCli;

public class RotatorVisuals
{
    public readonly SolidColorBrush NeonBrush;
    public readonly SolidColorBrush LeftArrowBrush;
    public readonly SolidColorBrush RightArrowBrush;
    public readonly SolidColorBrush LabelBrush;
    public readonly GradientStop GradCenter;
    public readonly GradientStop GradEdge;
    public readonly DropShadowEffect GlowEffect;
    public readonly DropShadowEffect LeftArrowGlow;
    public readonly DropShadowEffect RightArrowGlow;
    public readonly DropShadowEffect LabelGlow;
    public readonly RotateTransform IconRotate;
    public readonly RotateTransform HudCounterRotate;
    public readonly Canvas IconCanvas;
    public readonly Canvas ArrowsCanvas;
    public readonly Border AngleBadge;
    public readonly TextBlock AngleLabel;
    public readonly Path LeftHalf;
    public readonly Path RightHalf;
    private double _visualAngle;

    public RotatorVisuals(Grid root)
    {
        var cMain = (Color)ColorConverter.ConvertFromString("#39FF14");
        NeonBrush = new SolidColorBrush(cMain);
        LeftArrowBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0088FF"));
        RightArrowBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE600"));
        LabelBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE600"));
        GradCenter = new GradientStop(Color.FromArgb(45, 57, 255, 20), 0.0);
        GradEdge = new GradientStop(Color.FromArgb(15, 0, 200, 83), 1.0);

        GlowEffect = new DropShadowEffect { Color = cMain, BlurRadius = 28, ShadowDepth = 0, Opacity = 0.95 };
        LeftArrowGlow = new DropShadowEffect { Color = LeftArrowBrush.Color, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.95 };
        RightArrowGlow = new DropShadowEffect { Color = RightArrowBrush.Color, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.95 };
        LabelGlow = new DropShadowEffect { Color = LabelBrush.Color, BlurRadius = 12, ShadowDepth = 0, Opacity = 0.95 };

        root.Children.Add(new Ellipse
        {
            Width = 264, Height = 264,
            Stroke = new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)),
            StrokeThickness = 1.5, IsHitTestVisible = false
        });

        var glassFill = new RadialGradientBrush();
        glassFill.GradientStops.Add(GradCenter);
        glassFill.GradientStops.Add(GradEdge);

        root.Children.Add(new Ellipse
        {
            Width = 250, Height = 250, Fill = glassFill,
            Stroke = NeonBrush, StrokeThickness = 3.5, Effect = GlowEffect, IsHitTestVisible = false
        });

        root.Children.Add(new Ellipse
        {
            Width = 204, Height = 204, Stroke = NeonBrush,
            StrokeThickness = 1.5, Opacity = 0.75, IsHitTestVisible = false
        });

        LeftHalf = new Path { Fill = Brushes.Transparent, Cursor = Cursors.Hand, Data = Geometry.Parse("M 150,25 A 125,125 0 0 0 150,275 Z") };
        RightHalf = new Path { Fill = Brushes.Transparent, Cursor = Cursors.Hand, Data = Geometry.Parse("M 150,25 A 125,125 0 0 1 150,275 Z") };
        root.Children.Add(LeftHalf);
        root.Children.Add(RightHalf);

        HudCounterRotate = new RotateTransform(0, 150, 150);
        ArrowsCanvas = new Canvas { Width = 300, Height = 300, IsHitTestVisible = false, RenderTransform = HudCounterRotate };
        ArrowsCanvas.Children.Add(new Path
        {
            Stroke = LeftArrowBrush, StrokeThickness = 6.5,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Data = Geometry.Parse("M 86.1,105.3 A 78,78 0 0 0 86.1,194.7 M 73,187 L 86.1,194.7 L 91,180"),
            Effect = LeftArrowGlow
        });
        ArrowsCanvas.Children.Add(new Path
        {
            Stroke = RightArrowBrush, StrokeThickness = 6.5,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Data = Geometry.Parse("M 213.9,105.3 A 78,78 0 0 1 213.9,194.7 M 209,180 L 213.9,194.7 L 227,187"),
            Effect = RightArrowGlow
        });
        root.Children.Add(ArrowsCanvas);

        IconRotate = new RotateTransform(0, 50, 50);
        IconCanvas = new Canvas { Width = 100, Height = 100, IsHitTestVisible = false, RenderTransform = IconRotate };
        IconCanvas.Children.Add(new Path
        {
            Stroke = NeonBrush, StrokeThickness = 7,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round,
            Data = Geometry.Parse("M 30,26 A 36,36 0 1 0 70,26"), Effect = GlowEffect
        });
        IconCanvas.Children.Add(new Path
        {
            Stroke = NeonBrush, StrokeThickness = 7,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            Data = Geometry.Parse("M 50,46 L 50,10 M 37,23 L 50,10 L 63,23"), Effect = GlowEffect
        });
        root.Children.Add(IconCanvas);

        AngleLabel = new TextBlock
        {
            Text = "0° ↑", Foreground = LabelBrush,
            FontFamily = new FontFamily("Segoe UI Black"), FontSize = 13,
            Effect = LabelGlow
        };

        AngleBadge = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(190, 8, 12, 22)),
            BorderBrush = LabelBrush,
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2, 8, 2),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 166),
            IsHitTestVisible = false,
            Child = AngleLabel
        };
        root.Children.Add(AngleBadge);
    }

    private static (string hexMain, string hexSub, string hexContrast, string label) GetTheme(int orientation) => orientation switch
    {
        1 => ("#0088FF", "#00F0FF", "#FFE600", "90° ←"),
        2 => ("#FF007F", "#D500F9", "#00F0FF", "180° ↓"),
        3 => ("#FFE600", "#FF9100", "#0088FF", "270° →"),
        _ => ("#39FF14", "#00C853", "#FFE600", "0° ↑")
    };

    public void UpdateState(int orientation, bool animate, int deltaStep = 0)
    {
        var (hexMain, hexSub, hexContrast, label) = GetTheme(orientation);
        int nextLeft = (orientation + 1) % 4;
        int nextRight = orientation == 0 ? 3 : orientation - 1;

        var cMain = (Color)ColorConverter.ConvertFromString(hexMain);
        var cSub = (Color)ColorConverter.ConvertFromString(hexSub);
        var cContrast = (Color)ColorConverter.ConvertFromString(hexContrast);
        var cLeft = (Color)ColorConverter.ConvertFromString(GetTheme(nextLeft).hexMain);
        var cRight = (Color)ColorConverter.ConvertFromString(GetTheme(nextRight).hexMain);
        var cFillCenter = Color.FromArgb(52, cMain.R, cMain.G, cMain.B);
        var cFillEdge = Color.FromArgb(18, cSub.R, cSub.G, cSub.B);
        AngleLabel.Text = label;

        HudCounterRotate.Angle = orientation switch { 1 => 90, 2 => 180, 3 => -90, _ => 0 };

        double targetAngle = 0;
        double diff = (targetAngle - _visualAngle) % 360;
        if (diff > 180) diff -= 360;
        if (diff < -180) diff += 360;
        _visualAngle += diff;

        if (animate)
        {
            var dur = TimeSpan.FromMilliseconds(240);
            NeonBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(cMain, dur));
            LabelBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(cContrast, dur));
            LeftArrowBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(cLeft, dur));
            RightArrowBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(cRight, dur));
            GradCenter.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(cFillCenter, dur));
            GradEdge.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(cFillEdge, dur));
            GlowEffect.BeginAnimation(DropShadowEffect.ColorProperty, new ColorAnimation(cMain, dur));
            LabelGlow.BeginAnimation(DropShadowEffect.ColorProperty, new ColorAnimation(cContrast, dur));
            LeftArrowGlow.BeginAnimation(DropShadowEffect.ColorProperty, new ColorAnimation(cLeft, dur));
            RightArrowGlow.BeginAnimation(DropShadowEffect.ColorProperty, new ColorAnimation(cRight, dur));
            IconRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(_visualAngle, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
        else
        {
            NeonBrush.Color = cMain; LabelBrush.Color = cContrast;
            LeftArrowBrush.Color = cLeft; RightArrowBrush.Color = cRight;
            GradCenter.Color = cFillCenter; GradEdge.Color = cFillEdge;
            GlowEffect.Color = cMain; LabelGlow.Color = cContrast;
            LeftArrowGlow.Color = cLeft; RightArrowGlow.Color = cRight;
            IconRotate.BeginAnimation(RotateTransform.AngleProperty, null); IconRotate.Angle = _visualAngle;
        }
    }
}




