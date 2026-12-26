using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using G = Themia.Sdk.Kit.ShellMetrics.WidgetGallery;

namespace Themia.App.Shell;

/// <summary>
/// [S-23470] [S-24040] The galleries' switch of small pictures in their head: its parts in one rim, each a picture of what it does with
/// its name as tooltip, the one in force raised over the accent's pill, as Windows' segmented control. The widget gallery's shows its
/// widgets on cards or transparent (<see cref="Grounds"/>), the icon gallery's its icons in each icon layout (<see cref="IconLayouts"/>).
/// </summary>
internal sealed partial class PictureSwitch : Grid
{
    private readonly List<(Func<Brush, UIElement> Picture, Button Button)> _parts = [];

    private PictureSwitch(IReadOnlyList<(Str Words, Func<Brush, UIElement> Picture)> parts, Action<int> pick)
    {
        CornerRadius = new CornerRadius(FamilyShape.Radius);
        BorderThickness = new Thickness(FamilyShape.Hairline);
        BorderBrush = ThemeBrush.Of("ControlStrokeColorDefaultBrush", Colors.Gray);
        Background = ThemeBrush.Of("SubtleFillColorTertiaryBrush", Colors.Transparent);
        VerticalAlignment = VerticalAlignment.Center;
        var line = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (words, picture) in parts)
        {
            var at = _parts.Count;
            var button = new Button
            {
                Width = G.SwitchPart,
                Height = ShellMetrics.Bar.Control - (2 * FamilyShape.Hairline),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(FamilyShape.Radius),
                VerticalContentAlignment = VerticalAlignment.Stretch,
            };
            PageTabButton.Subtle(button);
            AutomationProperties.SetName(button, words.Text());
            ToolTipService.SetToolTip(button, words.Text());
            button.Click += (_, _) => pick(at);
            _parts.Add((picture, button));
            line.Children.Add(button);
        }

        Children.Add(line);
    }

    /// <summary>[S-23470] Cards or Transparent: words on a card, words with only the card's place dashed.</summary>
    public static PictureSwitch Grounds(Action<WidgetGround> pick)
        => Of([(WidgetGround.Card, Str.WidgetGallery_Cards), (WidgetGround.Transparent, Str.Shell_Fill_Transparent)], Words, pick);

    /// <summary>[S-24040] The desktop's icon layouts, in the words of its View menu ([S-13970]).</summary>
    public static PictureSwitch IconLayouts(Action<DesktopIconLayout> pick)
        => Of(
            [
                (DesktopIconLayout.Below, Str.Desktop_Icons_TextBelow),
                (DesktopIconLayout.Beside, Str.Desktop_Icons_TextBeside),
                (DesktopIconLayout.IconOnly, Str.Desktop_Icons_IconOnly),
            ],
            Icon,
            pick);

    /// <summary>How wide it stands, DIPs.</summary>
    public double Across => (_parts.Count * G.SwitchPart) + (2 * FamilyShape.Hairline);

    /// <summary>The part in force, by its place: raised.</summary>
    public void Show(int at)
    {
        for (var i = 0; i < _parts.Count; i++)
        {
            var on = i == at;
            var (picture, button) = _parts[i];
            button.Background = ThemeBrush.Of(on ? "ControlFillColorDefaultBrush" : "SubtleFillColorTransparentBrush", Colors.Transparent);
            var ink = ThemeBrush.Of(on ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush", Colors.Gray);
            button.Content = new Grid { Children = { picture(ink), Pill(on) } };
            AutomationProperties.SetItemStatus(button, on ? "selected" : string.Empty);
        }
    }

    /// <summary>A switch over the values of an enum, each at its own number's place.</summary>
    private static PictureSwitch Of<T>(IReadOnlyList<(T Value, Str Words)> parts, Func<T, Brush, UIElement> picture, Action<T> pick)
        where T : struct, Enum
        => new([.. parts.Select(p => (p.Words, (Func<Brush, UIElement>)(ink => picture(p.Value, ink))))], at => pick(parts[at].Value));

    /// <summary>The accent's pill under the part in force, as under a chosen tab.</summary>
    private static Rectangle Pill(bool on) => new()
    {
        Width = ShellMetrics.Bar.PillWidth,
        Height = ShellMetrics.Bar.PillHeight,
        RadiusX = ShellMetrics.Bar.PillRadius,
        RadiusY = ShellMetrics.Bar.PillRadius,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Bottom,
        Fill = Family.Brush(ColourRole.Accent),
        Visibility = on ? Visibility.Visible : Visibility.Collapsed,
    };

    private static Rectangle Line(double width, Brush ink)
        => new() { Width = width, Height = FamilyShape.Hairline, Fill = ink, HorizontalAlignment = HorizontalAlignment.Left };

    private static StackPanel Lines(Brush ink) => new()
    {
        Spacing = FamilyShape.Stroke,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Children = { Line(G.SwitchLineLong, ink), Line(G.SwitchLineShort, ink) },
    };

    /// <summary>Two lines of words on a card, or where a card would be.</summary>
    private static Grid Words(WidgetGround ground, Brush ink)
    {
        var card = new Rectangle
        {
            Stroke = ink,
            StrokeThickness = FamilyShape.Hairline,
            RadiusX = FamilyShape.Stroke,
            RadiusY = FamilyShape.Stroke,
        };
        if (ground == WidgetGround.Transparent)
        {
            card.StrokeDashArray = [FamilyShape.Stroke, FamilyShape.Stroke];
        }

        return new Grid { Width = G.SwitchPictureWidth, Height = G.SwitchPictureHeight, Children = { card, Lines(ink) } };
    }

    /// <summary>A desktop icon: a square with its line of words under it, its lines beside it, or alone.</summary>
    private static StackPanel Icon(DesktopIconLayout layout, Brush ink)
    {
        var side = layout == DesktopIconLayout.IconOnly ? G.SwitchIconAlone : G.SwitchIcon;
        var picture = new StackPanel
        {
            Orientation = layout == DesktopIconLayout.Beside ? Orientation.Horizontal : Orientation.Vertical,
            Spacing = FamilyShape.Stroke,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new Rectangle
                {
                    Width = side,
                    Height = side,
                    Stroke = ink,
                    StrokeThickness = FamilyShape.Hairline,
                    RadiusX = FamilyShape.Hairline,
                    RadiusY = FamilyShape.Hairline,
                    HorizontalAlignment = HorizontalAlignment.Center,
                },
            },
        };
        switch (layout)
        {
            case DesktopIconLayout.Below:
                var name = Line(G.SwitchPictureWidth - G.SwitchLineShort, ink);
                name.HorizontalAlignment = HorizontalAlignment.Center;
                picture.Children.Add(name);
                break;
            case DesktopIconLayout.Beside:
                picture.Children.Add(Lines(ink));
                break;
        }

        return picture;
    }
}
