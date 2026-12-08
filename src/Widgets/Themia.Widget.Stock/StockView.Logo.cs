using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Themia.Core.Diagnostics;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Storage.Streams;

namespace Themia.App.Widgets;

/// <summary>
/// [S-17708] The price's lead as the company's logo: the picture round in the lead's box at its side, as a person's
/// monogram stands there; the markets glyph in its place until the picture is in, and for good when it does not come.
/// </summary>
internal sealed partial class StockView
{
    private const string LogoScope = "stocks";

    /// <summary>The item list's own lead for a lead with a key (the logo's address); null: the slot's glyph.</summary>
    private FrameworkElement? LogoLead(ItemLead lead, double side)
    {
        if (_host.IsPreview || lead.Key is not { Length: > 0 } key || !Uri.TryCreate(key, UriKind.Absolute, out var logo))
        {
            return null;
        }

        var glyph = Family.Glyph(lead.Glyph, GlyphIn(side), lead.Role);
        glyph.HorizontalAlignment = HorizontalAlignment.Center;
        glyph.VerticalAlignment = VerticalAlignment.Center;
        var picture = new Ellipse { Width = side, Height = side, Visibility = Visibility.Collapsed };
        var holder = new Grid { Width = side, Height = side, Children = { glyph, picture } };
        _ = ShowLogoAsync(logo, side, glyph, picture);
        return holder;
    }

    /// <summary>The glyph's size in a slot of <paramref name="side"/>: the density's whose slot it is.</summary>
    private static double GlyphIn(double side)
        => side >= ItemLayout.LeadSide(ItemDensity.Regular) ? ItemLayout.LeadGlyph(ItemDensity.Regular)
            : side >= ItemLayout.LeadSide(ItemDensity.Dense) ? ItemLayout.LeadGlyph(ItemDensity.Dense)
            : ItemLayout.LeadGlyph(ItemDensity.Compact);

    private async Task ShowLogoAsync(Uri logo, double side, FontIcon glyph, Ellipse picture)
    {
        try
        {
            if (await _host.Quotes.LogoAsync(logo).ConfigureAwait(true) is not { } bytes)
            {
                return;
            }

            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());
            stream.Seek(0);

            // Decoded at twice the slot, so the logo is sharp at 200 % scale.
            var bitmap = new BitmapImage { DecodePixelWidth = (int)Math.Ceiling(side * 2) };
            await bitmap.SetSourceAsync(stream);
            picture.Fill = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill };
            picture.Visibility = Visibility.Visible;
            glyph.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        {
            // Bytes that passed the magic-number check and still would not decode: no logo, the glyph stays.
            Log.Info(LogoScope, $"a logo would not decode: {ex.Message}");
        }
    }
}
