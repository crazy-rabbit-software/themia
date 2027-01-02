using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Icons;
using Themia.Core.Model;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-24351] [S-24846] Every colour's row: its default (and a fill's Transparent, slashed) and the colours most people want as dots at its end, the one
/// that holds ringed, and a plus for every other.
/// </summary>
internal static class DotsField
{
    /// <summary>The dots of <paramref name="row"/> and the plus after them (the row's own click opens the picker).</summary>
    public static StackPanel Of(PageRow row, MenuColour colour)
    {
        ArgumentNullException.ThrowIfNull(colour);
        var line = new StackPanel { Orientation = Orientation.Horizontal, Opacity = row.Disabled ? P.GreyedOpacity : 1 };
        if (colour.Options.DefaultLabel is { } byDefault)
        {
            line.Children.Add(One(row, string.Empty, byDefault, colour.DefaultHolds, colour.ChooseDefault, dot => Paint(dot, FillChoice.Default(), string.Empty)));
        }

        if (colour.AllowTransparent)
        {
            line.Children.Add(One(row, "transparent", colour.Options.ClearLabel ?? Str.Shell_Fill_Transparent.Text(), colour.TransparentHolds, colour.ChooseTransparent, dot =>
            {
                dot.BorderBrush = Family.Brush(ColourRole.TextTertiary);
                dot.BorderThickness = new Thickness(FamilyShape.Hairline);
                const double inset = P.Dot / 4;
                dot.Child = new Line
                {
                    X1 = P.Dot - inset,
                    Y1 = inset - FamilyShape.Hairline,
                    X2 = inset - FamilyShape.Hairline,
                    Y2 = P.Dot - inset,
                    Stroke = Family.Brush(ColourRole.Critical),
                    StrokeThickness = FamilyShape.Hairline,
                    IsHitTestVisible = false,
                };
            }));
        }

        foreach (var dot in colour.Dots)
        {
            var holds = !colour.Mixed && string.Equals(colour.Chosen, dot.Hex, StringComparison.OrdinalIgnoreCase);

            // Several colours of somebody's own are told apart by what they are.
            var name = ColorPresets.Find(colour.Options.Presets, dot.Hex) is null && ColorPresets.Find(ColorPresets.Surfaces, dot.Hex) is null ? $"{dot.Name} {dot.Hex}" : dot.Name;
            line.Children.Add(One(row, dot.Hex, name, holds, () => colour.Choose(dot.Hex), fill => Paint(fill, null, dot.Hex)));
        }

        line.Children.Add(Plus());
        return line;

        // A colour as light or as dark as the page has a hairline round it, or it could not be seen.
        void Paint(Border dot, FillChoice? fill, string hex)
        {
            if (fill is not null && colour.IsFill)
            {
                ColorChoice.PaintFill(dot, fill, colour.Dark, colour.Options);
            }
            else
            {
                ColorChoice.PaintSwatch(dot, hex, colour.Options);
            }

            dot.BorderBrush = ShellBrush.Of(ShellRole.ControlStrokeHover);
            dot.BorderThickness = new Thickness(FamilyShape.Hairline);
        }
    }

    /// <summary>[S-24844] An icon's: its default (a view's initials, else the picker's cross) and the icons most people want.</summary>
    public static StackPanel Of(PageRow row, PagePick icons)
    {
        ArgumentNullException.ThrowIfNull(icons);
        var line = new StackPanel { Orientation = Orientation.Horizontal, Opacity = row.Disabled ? P.GreyedOpacity : 1 };
        var byDefault = icons.DefaultName ?? Str.Common_Default.Text();
        UIElement none = Glyph(Glyphs.Dismiss);
        if (icons.DefaultText is { Length: > 0 } letters)
        {
            byDefault = $"{byDefault} ({letters})";
            none = Fluent.Text(FamilyType.Caption, letters);
        }

        line.Children.Add(One(row, string.Empty, byDefault, icons.Held is null, () => icons.Choose(null), none));
        foreach (var glyph in FluentIcons.Quick(icons.Held))
        {
            var name = FluentIcons.ByGlyph(glyph) is { } icon ? FluentIcons.NameFor(icon, Strings.Current) : row.Text;
            line.Children.Add(One(row, glyph, name, icons.Held == glyph, () => icons.Choose(glyph), Glyph(glyph)));
        }

        line.Children.Add(Plus());
        return line;

        static FontIcon Glyph(string glyph) => new() { Glyph = glyph, FontSize = Fluent.IconSize, Foreground = Family.Brush(ColourRole.TextPrimary) };
    }

    /// <summary>The way to all the others; the row's own click opens them.</summary>
    private static Border Plus() => new Border
    {
        Width = P.Dot,
        Height = P.Dot,
        Margin = new Thickness(P.DotRingInset, 0, 0, 0),
        CornerRadius = new CornerRadius(P.DotRound),
        BorderThickness = new Thickness(FamilyShape.Hairline),
        BorderBrush = Family.Brush(ColourRole.TextTertiary),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new FontIcon { Glyph = Glyphs.Add, FontSize = ShellMetrics.Chevron },
    };

    private static Button One(PageRow row, string key, string name, bool holds, Action choose, Action<Border> paint)
    {
        var fill = new Border { Width = P.Dot, Height = P.Dot };
        paint(fill);
        fill.CornerRadius = new CornerRadius(P.DotRound);
        return One(row, key, name, holds, choose, fill);
    }

    private static Button One(PageRow row, string key, string name, bool holds, Action choose, UIElement shows)
    {
        if (shows is FrameworkElement part)
        {
            part.HorizontalAlignment = HorizontalAlignment.Center;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        var ring = new Ellipse
        {
            Stroke = holds ? Family.Brush(ColourRole.TextPrimary) : null,
            StrokeThickness = FamilyShape.Stroke,
        };
        var button = RowFrame.Plain(new Button
        {
            Content = new Grid { Children = { shows, ring } },
            Width = P.DotRing,
            Height = P.DotRing,
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#dot" + key,
        });
        button.HorizontalAlignment = HorizontalAlignment.Center;
        button.CornerRadius = new CornerRadius(P.DotRingRound);
        ToolTipService.SetToolTip(button, name);
        AutomationProperties.SetName(button, row.Text + ", " + name);
        AutomationProperties.SetItemStatus(button, holds ? "selected" : string.Empty);
        button.Click += (_, _) => RowFrame.Do(choose);
        return button;
    }
}
