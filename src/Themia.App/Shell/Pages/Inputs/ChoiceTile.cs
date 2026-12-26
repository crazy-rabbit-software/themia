using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>A choice drawn as tiles: a style's picture ([S-24352]), a search's quick picks ([S-24520]). The one that holds has the accent rim and the check.</summary>
internal static class ChoiceTile
{
    /// <summary>The tile's button over <paramref name="content"/>: the rim is drawn over its edge, so no tile moves as another is picked.</summary>
    public static Button Of(PageRow option, UIElement content, string said)
    {
        var rim = new Border
        {
            BorderBrush = Family.Brush(ColourRole.Accent),
            BorderThickness = new Thickness(option.Holds ? P.StyleRim : 0),
            CornerRadius = new CornerRadius(P.CardRadius),
            IsHitTestVisible = false,
        };
        var button = RowFrame.Plain(new Button { Content = new Grid { Children = { content, rim } }, Tag = option.Key + "#head" });
        AutomationProperties.SetName(button, said);
        AutomationProperties.SetItemStatus(button, option.Holds ? "selected" : string.Empty);
        button.Click += (_, _) => RowFrame.Do(option.Run);
        return button;
    }

    /// <summary>The check of the one that holds.</summary>
    public static FontIcon Check() => new()
    {
        Glyph = Glyphs.Done,
        FontSize = ShellMetrics.Chevron,
        Foreground = Family.Brush(ColourRole.Accent),
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, Fluent.Space2, 0),
    };

    /// <summary>[S-24520] A quick pick: what it is called by over its name, two lines, each cut at the tile's edge.</summary>
    public static Button Quick(PageRow option)
    {
        var name = Fluent.Text(FamilyType.BodyStrong);
        name.Text = option.Text;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        var about = RowFrame.CaptionText(option.Value ?? string.Empty);
        about.TextWrapping = TextWrapping.NoWrap;
        about.TextTrimming = TextTrimming.CharacterEllipsis;
        var words = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(Fluent.Space3, 0, option.Holds ? Fluent.Space6 : Fluent.Space3, 0),
            Children = { name, about },
        };
        var inside = new Grid { Children = { words } };
        if (option.Holds)
        {
            inside.Children.Add(Check());
        }

        var tile = Of(option, new Border
        {
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(P.CardRadius),
            Child = inside,
        }, $"{option.Text}, {option.Value}");
        tile.Height = I.QuickTile;

        // The card's own fill at rest, a control's under the pointer.
        tile.Resources["ButtonBackground"] = ShellBrush.Of(ShellRole.CardFill);
        tile.Resources["ButtonBackgroundPointerOver"] = ShellBrush.Of(ShellRole.ControlHover);
        ToolTipService.SetToolTip(tile, option.Value);
        return tile;
    }
}
