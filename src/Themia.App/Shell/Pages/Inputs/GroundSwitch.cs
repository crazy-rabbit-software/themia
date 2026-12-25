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
/// [S-23470] The widget gallery's switch between Cards and Transparent (owner, 2026-12-25: "you should be able to show the gallery
/// in card mode as it is now or also in transparent mode"): two halves in one rim, each a small picture of what it does (words on a
/// card, words with only the card's place dashed), the one in force raised over the accent's pill, as Windows' segmented control.
/// </summary>
internal sealed partial class GroundSwitch : Grid
{
    private readonly List<(WidgetGround Ground, Button Button)> _halves = [];

    public GroundSwitch(Action<WidgetGround> pick)
    {
        ArgumentNullException.ThrowIfNull(pick);
        CornerRadius = new CornerRadius(FamilyShape.Radius);
        BorderThickness = new Thickness(FamilyShape.Hairline);
        BorderBrush = ThemeBrush.Of("ControlStrokeColorDefaultBrush", Colors.Gray);
        Background = ThemeBrush.Of("SubtleFillColorTertiaryBrush", Colors.Transparent);
        VerticalAlignment = VerticalAlignment.Center;
        var halves = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (ground, words) in new[] { (WidgetGround.Card, Str.WidgetGallery_Cards), (WidgetGround.Transparent, Str.Shell_Fill_Transparent) })
        {
            var button = new Button
            {
                Width = G.GroundHalf,
                Height = ShellMetrics.Bar.Control - (2 * FamilyShape.Hairline),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                CornerRadius = new CornerRadius(FamilyShape.Radius),
                VerticalContentAlignment = VerticalAlignment.Stretch,
            };
            PageTabButton.Subtle(button);
            AutomationProperties.SetName(button, words.Text());
            ToolTipService.SetToolTip(button, words.Text());
            button.Click += (_, _) => pick(ground);
            _halves.Add((ground, button));
            halves.Children.Add(button);
        }

        Children.Add(halves);
    }

    /// <summary>The ground in force: its half raised.</summary>
    public void Show(WidgetGround ground)
    {
        foreach (var (each, button) in _halves)
        {
            var on = each == ground;
            button.Background = ThemeBrush.Of(on ? "ControlFillColorDefaultBrush" : "SubtleFillColorTransparentBrush", Colors.Transparent);
            button.Content = new Grid { Children = { Picture(each, on), Pill(on) } };
            AutomationProperties.SetItemStatus(button, on ? "selected" : string.Empty);
        }
    }

    /// <summary>The accent's pill under the half in force, as under a chosen tab.</summary>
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

    /// <summary>Two lines of words on a card, or where a card would be.</summary>
    private static Grid Picture(WidgetGround ground, bool on)
    {
        var ink = ThemeBrush.Of(on ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush", Colors.Gray);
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

        Rectangle Line(double width) => new() { Width = width, Height = FamilyShape.Hairline, Fill = ink, HorizontalAlignment = HorizontalAlignment.Left };
        var lines = new StackPanel
        {
            Spacing = FamilyShape.Stroke,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { Line(G.GroundLineLong), Line(G.GroundLineShort) },
        };
        return new Grid { Width = G.GroundPictureWidth, Height = G.GroundPictureHeight, Children = { card, lines } };
    }
}
