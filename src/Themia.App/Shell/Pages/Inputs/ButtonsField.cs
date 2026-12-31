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
/// corners as pictures; the one that holds raised. [S-24881] Words too long to stand beside the name stand under it, and one over the
/// other where even that is too narrow: never cut, never behind a click.
/// </summary>
internal static partial class ButtonsField
{
    /// <summary>The row: its name, its options at its end.</summary>
    public static FrameworkElement Row(PageRow row)
    {
        var options = row.Rows ?? [];
        var pictures = options.Any(o => o.Corner is not null);
        Panel line = pictures ? new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space1 } : new OptionsLine();
        foreach (var option in options)
        {
            line.Children.Add(One(row, option));
        }

        return pictures ? RowFrame.Lay(row, line, row.Caption) : new BesideOrUnder(row.Level, RowFrame.Lay(row, null, row.Caption), new Border
        {
            Child = line,
            Background = ShellBrush.Of(ShellRole.CardSecondary),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(FamilyShape.Radius),
        });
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

    /// <summary>[S-24881] A row's words with its options at their end, or under them where the name would be cut.</summary>
    private sealed partial class BesideOrUnder : Panel
    {
        private readonly int _level;
        private readonly Grid _words;
        private readonly FrameworkElement _name;
        private readonly FrameworkElement _options;
        private bool _under;

        public BesideOrUnder(int level, Grid words, FrameworkElement options)
        {
            (_level, _words, _options) = (level, words, options);
            _name = (FrameworkElement)words.Children[^1];
            Children.Add(words);
            Children.Add(options);
        }

        protected override Size MeasureOverride(Size available)
        {
            // The name's own width, whatever its caption needs (that wraps).
            var name = (_name as Panel)?.Children[0] ?? _name;
            name.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _options.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var wide = double.IsInfinity(available.Width) ? P.WordsAt(_level) + name.DesiredSize.Width + _options.DesiredSize.Width + P.EndInset : available.Width;
            _under = P.WordsAt(_level) + name.DesiredSize.Width + Fluent.Space3 + _options.DesiredSize.Width + P.EndInset > wide;
            if (_under)
            {
                _options.Measure(new Size(Math.Max(0, wide - P.WordsAt(_level) - P.EndInset), double.PositiveInfinity));
                _words.Measure(new Size(wide, double.PositiveInfinity));
                return new Size(wide, _words.DesiredSize.Height + _options.DesiredSize.Height + Fluent.Space3);
            }

            _words.Measure(new Size(Math.Max(0, wide - _options.DesiredSize.Width), double.PositiveInfinity));
            return new Size(wide, Math.Max(_words.DesiredSize.Height, _options.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size final)
        {
            var options = _options.DesiredSize;
            if (_under)
            {
                _words.Arrange(new Rect(0, 0, final.Width, _words.DesiredSize.Height));
                _options.Arrange(new Rect(P.WordsAt(_level), _words.DesiredSize.Height, options.Width, options.Height));
            }
            else
            {
                _words.Arrange(new Rect(0, 0, Math.Max(0, final.Width - options.Width), final.Height));
                _options.Arrange(new Rect(Math.Max(0, final.Width - P.EndInset - options.Width), (final.Height - options.Height) / 2, options.Width, options.Height));
            }

            return final;
        }
    }

    /// <summary>[S-24881] The options side by side, or one over the other, as wide as the widest, where they do not fit.</summary>
    private sealed partial class OptionsLine : Panel
    {
        private bool _stacked;

        protected override Size MeasureOverride(Size available)
        {
            foreach (var option in Children)
            {
                option.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            }

            var line = Children.Sum(o => o.DesiredSize.Width);
            _stacked = line > available.Width;
            return _stacked
                ? new Size(Math.Min(available.Width, Children.Max(o => o.DesiredSize.Width)), Children.Sum(o => o.DesiredSize.Height))
                : new Size(line, Children.Max(o => o.DesiredSize.Height));
        }

        protected override Size ArrangeOverride(Size final)
        {
            double at = 0;
            foreach (var option in Children)
            {
                var size = option.DesiredSize;
                option.Arrange(_stacked ? new Rect(0, at, final.Width, size.Height) : new Rect(at, 0, size.Width, final.Height));
                at += _stacked ? size.Height : size.Width;
            }

            return final;
        }
    }
}
