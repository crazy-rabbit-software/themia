using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>[S-22971] Things picked by their pictures (<see cref="SettingsTiles"/>): each a button, a small desktop with a card per widget over its name.</summary>
internal sealed partial class PictureTiles : Grid
{
    private const int Across = 4;

    /// <summary>A desktop's height for its width.</summary>
    private const double Tall = 9.0 / 16;

    public PictureTiles(IReadOnlyList<SettingsTile> tiles)
    {
        (ColumnSpacing, RowSpacing) = (Fluent.Space2, Fluent.Space2);
        for (var i = 0; i < Across; i++)
        {
            ColumnDefinitions.Add(new ColumnDefinition());
        }

        for (var i = 0; i < tiles.Count; i++)
        {
            if (i % Across == 0)
            {
                RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            var one = One(tiles[i]);
            SetColumn(one, i % Across);
            SetRow(one, i / Across);
            Children.Add(one);
        }
    }

    private static Button One(SettingsTile tile)
    {
        var name = Fluent.Text(FamilyType.Caption, "TextFillColorPrimaryBrush");
        name.Text = tile.Text;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.HorizontalAlignment = HorizontalAlignment.Center;
        var button = new Button
        {
            Content = new StackPanel { Spacing = Fluent.Space1, Children = { new Picture(tile), name } },
            Padding = new Thickness(Fluent.Space1),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Tag = tile.Key,
        };
        Fluent.ApplyStyle(button, "SubtleButtonStyle");
        AutomationProperties.SetName(button, tile.Text);
        AutomationProperties.SetHelpText(button, tile.About);
        ToolTipService.SetToolTip(button, tile.About);
        button.Click += (_, _) => RowFrame.Do(tile.Run);
        return button;
    }

    /// <summary>The small desktop, drawn for the width it is given.</summary>
    private sealed partial class Picture : Grid
    {
        private readonly Canvas _desk = new();
        private readonly SettingsTile _tile;

        public Picture(SettingsTile tile)
        {
            _tile = tile;
            Background = ShellBrush.Of(ShellRole.CardSecondary);
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke);
            BorderThickness = new Thickness(FamilyShape.Hairline);
            CornerRadius = new CornerRadius(ShellMetrics.Page.CardRadius);
            Children.Add(_desk);
            SizeChanged += (_, e) => Draw(Math.Floor(e.NewSize.Width));
        }

        private void Draw(double width)
        {
            var height = Math.Round(width * Tall);
            if (width < 1 || Height.Equals(height))
            {
                return;
            }

            Height = height;
            _desk.Children.Clear();
            var (across, down) = (width - (2 * FamilyShape.Hairline), height - (2 * FamilyShape.Hairline));
            if (_tile.Boxes.Count == 0)
            {
                Put(Icon(_tile.Glyph, Fluent.IconSize), 0, 0, across, down);
                return;
            }

            foreach (var box in _tile.Boxes)
            {
                // Whole pixels, a hair apart, so a column of widgets reads as its widgets.
                var (left, top) = (Math.Round(box.X * across), Math.Round(box.Y * down));
                var (right, foot) = (Math.Round((box.X + box.Width) * across), Math.Round((box.Y + box.Height) * down));
                var (w, h) = (Math.Max(1, right - left - 1), Math.Max(1, foot - top - 1));
                Put(new Border
                {
                    Background = Family.Brush(ColourRole.Accent),
                    CornerRadius = new CornerRadius(ShellMetrics.Inline.SwatchRadius),
                }, left, top, w, h);
            }
        }

        private static FontIcon Icon(string glyph, double size) => new()
        {
            Glyph = glyph,
            FontSize = size,
            Foreground = Family.Brush(ColourRole.TextSecondary),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        private void Put(FrameworkElement part, double x, double y, double width, double height)
        {
            var held = new Grid { Width = width, Height = height, Children = { part } };
            Canvas.SetLeft(held, x);
            Canvas.SetTop(held, y);
            _desk.Children.Add(held);
        }
    }
}
