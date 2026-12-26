using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.App.Widgets;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-3581] The pictures a menu line shows in its icon column instead of a glyph, drawn from the
/// files beside <c>Themia.exe</c> at the column's size: Themia's mark (decoded logically, so a 16-DIP
/// picture is 32 pixels at 200 % and sharp) and the studio's (its SVG rasterised for the display).
/// [S-20650] A service's logo is drawn from its shapes instead. Each is named for a screen reader.
/// </summary>
internal static class MenuPictures
{
    private const string Scope = "menu";

    /// <summary>The picture for <paramref name="picture"/>, <see cref="Fluent.IconSize"/> square.</summary>
    public static UIElement Create(MenuPicture picture)
    {
        if (BrandLogos.Of(picture) is { } logo)
        {
            return Draw(logo);
        }

        if (ServiceMarks.Of(picture) is { } mark)
        {
            return Bitmap(Path.Combine("services", mark.File), mark.Name);
        }

        var (file, name) = picture switch
        {
            MenuPicture.ThemiaLogo => ("themia-logo.png", Str.Shell_About_ThemiaLogo),
            MenuPicture.Lometics => ("lometics.svg", Str.Shell_About_LometicsLogo),
            _ => throw new ArgumentOutOfRangeException(nameof(picture), picture, null),
        };

        return Bitmap(file, name.Text());
    }

    /// <summary>[S-22968] Services' marks side by side, each named in its tip too.</summary>
    public static FrameworkElement Marks(IReadOnlyList<MenuPicture> pictures)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        foreach (var picture in pictures)
        {
            var mark = Create(picture);
            ToolTipService.SetToolTip(mark, ServiceMarks.Of(picture)?.Name);
            row.Children.Add(mark);
        }

        return row;
    }

    /// <summary>[S-24433] A picture file of the user's, small and whole across its box, at a row's end; its name stands beside it.</summary>
    public static FrameworkElement Small(string path)
    {
        var picture = new Border { Width = P.SmallPicture, Height = P.SmallPictureTall, CornerRadius = new CornerRadius(Fluent.ControlRadius) };
        try
        {
            var bitmap = new BitmapImage { DecodePixelType = DecodePixelType.Logical, DecodePixelWidth = (int)P.SmallPicture, UriSource = new Uri(path) };
            bitmap.ImageFailed += (_, args) => Log.Warn(Scope, $"no small picture of '{Path.GetFileName(path)}': {args.ErrorMessage}");
            picture.Background = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill };
        }
        catch (UriFormatException ex)
        {
            Log.Warn(Scope, $"no small picture of '{Path.GetFileName(path)}': {ex.Message}");
        }

        return picture;
    }

    /// <summary>A file of <c>Assets</c> at the column's size, called <paramref name="name"/>.</summary>
    private static Image Bitmap(string file, string name)
    {
        var uri = new Uri(Path.Combine(AppContext.BaseDirectory, "Assets", file));
        ImageSource source;
        if (file.EndsWith(".svg", StringComparison.Ordinal))
        {
            // Four times the column, so it is drawn down to every display scale up to 400 %.
            var svg = new SvgImageSource(uri) { RasterizePixelWidth = Fluent.IconSize * 4, RasterizePixelHeight = Fluent.IconSize * 4 };
            svg.OpenFailed += (_, args) => Log.Error(Scope, $"the menu picture {file} did not load: {args.Status}");
            source = svg;
        }
        else
        {
            var bitmap = new BitmapImage { DecodePixelType = DecodePixelType.Logical, DecodePixelWidth = (int)Fluent.IconSize, UriSource = uri };
            bitmap.ImageFailed += (_, args) => Log.Error(Scope, $"the menu picture {file} did not load: {args.ErrorMessage}");
            source = bitmap;
        }

        var image = new Image
        {
            Width = Fluent.IconSize,
            Height = Fluent.IconSize,
            Source = source,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        AutomationProperties.SetName(image, name);
        return image;
    }

    /// <summary>[S-20650] A logo's shapes scaled from its square to the icon column's; its fills are its own.</summary>
    private static Viewbox Draw(BrandLogo logo)
    {
        var shapes = string.Concat(logo.Shapes.Select(s => $"<Path Fill=\"{s.Fill}\" Data=\"{s.Path}\"/>"));
        var drawn = (Viewbox)XamlReader.Load(string.Create(CultureInfo.InvariantCulture,
            $"<Viewbox xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\"><Canvas Width=\"{logo.Box}\" Height=\"{logo.Box}\">{shapes}</Canvas></Viewbox>"));
        (drawn.Width, drawn.Height) = (Fluent.IconSize, Fluent.IconSize);
        AutomationProperties.SetName(drawn, logo.Name);
        return drawn;
    }
}
