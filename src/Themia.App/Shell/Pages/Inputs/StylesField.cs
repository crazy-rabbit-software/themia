using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>[S-24352] The styles, bare on the Appearance page: their head (what they are, All 15 at its end) over the tiles, the one that holds rimmed and checked.</summary>
internal static class StylesField
{
    public static FrameworkElement Row(PageRow row, bool all, Action toggle)
    {
        ArgumentNullException.ThrowIfNull(row);
        var tiles = row.Rows ?? [];
        var held = tiles.ToList().FindIndex(t => t.Holds);
        var grid = new Grid { ColumnSpacing = P.StyleGap, RowSpacing = P.StyleGap };
        for (var i = 0; i < P.TileColumns; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
        }

        var shown = StyleTiles.Shown(tiles.Count, held, all);
        for (var i = 0; i < shown.Count; i++)
        {
            if (i % P.TileColumns == 0)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            var tile = Tile(tiles[shown[i]]);
            Grid.SetColumn(tile, i % P.TileColumns);
            Grid.SetRow(tile, i / P.TileColumns);
            grid.Children.Add(tile);
        }

        return new StackPanel { Children = { Head(row, tiles.Count, all, toggle), grid } };
    }

    private static Grid Head(PageRow row, int count, bool all, Action toggle)
    {
        var name = Fluent.Text(FamilyType.BodyStrong);
        name.Text = row.Text;
        name.VerticalAlignment = VerticalAlignment.Center;
        var about = RowFrame.CaptionText(row.Caption ?? string.Empty);
        about.TextWrapping = TextWrapping.NoWrap;
        about.TextTrimming = TextTrimming.CharacterEllipsis;
        about.VerticalAlignment = VerticalAlignment.Center;
        about.Margin = new Thickness(Fluent.Space2, 0, Fluent.Space2, 0);
        var more = new HyperlinkButton
        {
            Content = all ? Str.SettingsPages_Appearance_FewerStyles.Text() : Str.SettingsPages_Appearance_AllStyles.Format(("count", LocaleFormat.Integer(count))),
            Padding = new Thickness(Fluent.Space2, 0, Fluent.Space2, 0),
            Margin = new Thickness(0, 0, -Fluent.Space2, 0),
            MinHeight = 0,
            Height = P.TileName,
            Tag = row.Key + "#all",
        };
        more.Click += (_, _) => RowFrame.Do(toggle);
        Grid.SetColumn(about, 1);
        Grid.SetColumn(more, 2);
        return new Grid
        {
            Margin = new Thickness(0, 0, 0, Fluent.Space1),
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
            },
            Children = { name, about, more },
        };
    }

    private static Button Tile(PageRow style)
    {
        var name = RowFrame.CaptionText(style.Text);
        name.TextWrapping = TextWrapping.NoWrap;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.Foreground = Family.Brush(ColourRole.TextPrimary);
        name.VerticalAlignment = VerticalAlignment.Center;
        name.Margin = new Thickness(Fluent.Space2, 0, Fluent.Space6, 0);
        var line = new Grid { Height = P.TileName, Children = { name } };
        if (style.Holds)
        {
            line.Children.Add(new FontIcon
            {
                Glyph = Glyphs.Done,
                FontSize = ShellMetrics.Chevron,
                Foreground = Family.Brush(ColourRole.Accent),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, Fluent.Space2, 0),
            });
        }

        var card = new Border
        {
            Background = ShellBrush.Of(ShellRole.CardFill),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(P.CardRadius),
            Child = new StackPanel { Children = { style.Picker!(), line } },
        };

        // The rim of the one that holds is drawn over the tile's edge: no tile moves as another is picked.
        var rim = new Border
        {
            BorderBrush = Family.Brush(ColourRole.Accent),
            BorderThickness = new Thickness(style.Holds ? P.StyleRim : 0),
            CornerRadius = new CornerRadius(P.CardRadius),
            IsHitTestVisible = false,
        };
        var button = RowFrame.Plain(new Button { Content = new Grid { Children = { card, rim } }, Tag = style.Key + "#head" });
        AutomationProperties.SetName(button, style.Text);
        AutomationProperties.SetItemStatus(button, style.Holds ? "selected" : string.Empty);
        button.Click += (_, _) => RowFrame.Do(style.Run);
        return button;
    }
}
