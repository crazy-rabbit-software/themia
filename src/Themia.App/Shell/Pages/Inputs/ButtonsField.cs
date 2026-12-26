using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-24351] A short choice of one with all it offers in its row: words side by side in one rim (Follow Windows, Light, Dark), or
/// corners as pictures; the one that holds raised.
/// </summary>
internal static class ButtonsField
{
    /// <summary>The row: its name, its options at its end.</summary>
    public static FrameworkElement Row(PageRow row)
    {
        var options = row.Rows ?? [];
        var pictures = options.Any(o => o.Corner is not null);
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = pictures ? Fluent.Space1 : 0 };
        foreach (var option in options)
        {
            line.Children.Add(One(row, option));
        }

        return RowFrame.Lay(row, pictures ? line : new Border
        {
            Child = line,
            Background = ShellBrush.Of(ShellRole.CardSecondary),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
        }, row.Caption);
    }

    /// <summary>A corner <paramref name="radius"/> round: its two sides and the arc between them.</summary>
    public static FrameworkElement Corner(double radius, bool greyed = false)
    {
        const double side = P.CornerPicture;
        var round = Math.Min(radius * side / P.Dot, side);
        var figure = new PathFigure { StartPoint = new Point(0, side) };
        figure.Segments.Add(new LineSegment { Point = new Point(0, round) });
        figure.Segments.Add(new ArcSegment { Point = new Point(round, 0), Size = new Size(round, round), SweepDirection = SweepDirection.Clockwise });
        figure.Segments.Add(new LineSegment { Point = new Point(side, 0) });
        return new Path
        {
            Data = new PathGeometry { Figures = { figure } },
            Stroke = Family.Brush(greyed ? ColourRole.TextTertiary : ColourRole.TextPrimary),
            StrokeThickness = FamilyShape.Stroke,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static Button One(PageRow row, PageRow option)
    {
        var ink = option.Holds ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush";
        FrameworkElement content;
        if (option.Corner is { } radius)
        {
            content = Corner(radius, row.Disabled);
        }
        else
        {
            var words = Fluent.Text(FamilyType.Body, row.Disabled ? "TextFillColorDisabledBrush" : ink);
            words.Text = option.Text;
            words.VerticalAlignment = VerticalAlignment.Center;
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2, HorizontalAlignment = HorizontalAlignment.Center };
            if (option.Icon?.Invoke() is { } icon)
            {
                line.Children.Add(RowFrame.IconSlot(icon, row.Disabled));
            }

            line.Children.Add(words);
            content = line;
        }

        var pill = new Rectangle
        {
            Height = FamilyShape.Stroke,
            VerticalAlignment = VerticalAlignment.Bottom,
            Fill = Family.Brush(ColourRole.Accent),
            Visibility = option.Holds && option.Corner is not null ? Visibility.Visible : Visibility.Collapsed,
        };
        var button = new Button
        {
            Content = new Border
            {
                Child = new Grid { Children = { content, pill } },
                Padding = option.Corner is null ? new Thickness(P.TabPad, 0, P.TabPad, 0) : default,
                Width = option.Corner is null ? double.NaN : P.CornerWide,
                CornerRadius = new CornerRadius(FamilyShape.Radius),
                Background = option.Holds ? ShellBrush.Of(ShellRole.ControlHover) : null,
                BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
                BorderThickness = new Thickness(option.Holds ? FamilyShape.Hairline : 0),
            },
            Height = P.Control,
            Padding = new Thickness(0),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch,
            IsEnabled = !row.Disabled,
            Tag = option.Key + "#head",
        };
        PageTabButton.Subtle(button);
        AutomationProperties.SetName(button, row.Text + ", " + option.Text);
        AutomationProperties.SetItemStatus(button, option.Holds ? "selected" : string.Empty);
        if (option.Corner is not null)
        {
            ToolTipService.SetToolTip(button, option.Text);
        }

        button.Click += (_, _) => RowFrame.Do(option.Run);
        return button;
    }
}
