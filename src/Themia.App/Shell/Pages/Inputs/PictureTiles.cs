using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-22971] [S-23465] Things picked by their pictures (<see cref="SettingsTiles"/>), two across: each a button, a small desktop
/// with its real widgets (<see cref="ViewPictures"/>, its glyph until they are drawn) over its name.
/// </summary>
internal sealed partial class PictureTiles : Grid
{
    private const int Across = 2;

    /// <summary>A desktop's height for its width.</summary>
    private const double Tall = 9.0 / 16;

    private readonly List<(string Id, Action<ImageSource> Ready)> _pictures = [];
    private readonly ViewPictures _drawn;

    public PictureTiles(IReadOnlyList<SettingsTile> tiles, Backdrop? desk)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        (ColumnSpacing, RowSpacing) = (Fluent.Space2, Fluent.Space2);
        for (var i = 0; i < Across; i++)
        {
            ColumnDefinitions.Add(new ColumnDefinition());
        }

        // The views stand here while they are drawn: laid out, never seen.
        var stage = new Canvas { IsHitTestVisible = false, Clip = new RectangleGeometry() };
        Children.Add(stage);
        _drawn = new ViewPictures(stage, desk);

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

        SizeChanged += (_, _) => Draw();

        // [S-24105] The flyout hangs the page anew as it opens: off the tree and on it again, the tiles the same ones. Only tiles that are
        // gone stop their pictures, and tiles that come back go on with them.
        Loaded += (_, _) => Draw();
        Unloaded += (_, _) =>
        {
            if (!IsLoaded)
            {
                _drawn.Stop();
            }
        };
    }

#if DEBUG
    /// <summary>Debug checks: how many tiles show their picture, of those that have one.</summary>
    internal (int Drawn, int All) DebugDrawn => (_shown.Count, _pictures.Count);

    private readonly HashSet<string> _shown = [];
#endif

    /// <summary>The pictures, asked for once the tiles have their width.</summary>
    private void Draw()
    {
        if (IsLoaded && ActualWidth >= 1)
        {
            _ = _drawn.ShowAsync(_pictures, (ActualWidth - ((Across - 1) * ColumnSpacing)) / Across);
        }
    }

    private Button One(SettingsTile tile)
    {
        var picture = new Border
        {
            Background = ShellBrush.Of(ShellRole.CardSecondary),
            BorderBrush = ShellBrush.Of(ShellRole.CardStroke),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(ShellMetrics.Page.CardRadius),
            Child = new FontIcon { Glyph = tile.Glyph, FontSize = Fluent.IconSize, Foreground = Family.Brush(ColourRole.TextSecondary) },
        };
        picture.SizeChanged += (_, e) => picture.Height = Math.Round(e.NewSize.Width * Tall);
        if (tile.Picture is { } id)
        {
            _pictures.Add((id, image =>
            {
                picture.Child = null;
                picture.Background = new ImageBrush { ImageSource = image, Stretch = Stretch.UniformToFill };
#if DEBUG
                _ = _shown.Add(id);
#endif
            }));
        }

        var name = Fluent.Text(FamilyType.Body, "TextFillColorPrimaryBrush");
        name.Text = tile.Text;
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        name.HorizontalAlignment = HorizontalAlignment.Center;
        var button = new Button
        {
            Content = new StackPanel { Spacing = Fluent.Space1, Children = { picture, name } },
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
}
