using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Storage.Streams;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21108] The title bar's name: the symbol with the company's logo before it, or the pair.
/// </summary>
internal sealed partial class StockView
{
    private const string LogoScope = "stocks";

    private Uri? _logo;

    /// <summary>[S-21108] The title bar's name while the user gave it none, then its shorter wording: the symbol, or the pair and its codes.</summary>
    private IReadOnlyList<string> Titles() => _config.Shows == StockShows.ExchangeRate
        ? [StockFactRules.Pair(Core.Localization.Strings.Current, _config.EffectiveBase, _config.EffectiveQuote), $"{_config.EffectiveBase}/{_config.EffectiveQuote}"]
        : [Symbol()];

    /// <summary>[S-17708] The company's logo, round at 16 before the symbol, once it is in; none while it is not, and none for good where it does not come.</summary>
    private async Task ShowLogoAsync(Uri? logo)
    {
        if (logo == _logo)
        {
            return;
        }

        _logo = logo;
        _frame.Lead = null;
        if (logo is null)
        {
            return;
        }

        try
        {
            if (await _host.Quotes.LogoAsync(logo).ConfigureAwait(true) is not { } bytes)
            {
                return;
            }

            using var stream = new InMemoryRandomAccessStream();
            await stream.WriteAsync(bytes.AsBuffer());
            stream.Seek(0);

            // Decoded at twice its size, so it is sharp at 200 % scale.
            var bitmap = new BitmapImage { DecodePixelWidth = (int)(FamilyShape.Icon * 2) };
            await bitmap.SetSourceAsync(stream);
            if (_logo != logo)
            {
                return; // another symbol was chosen meanwhile
            }

            _frame.Lead = new Ellipse
            {
                Width = FamilyShape.Icon,
                Height = FamilyShape.Icon,
                Fill = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill },
            };
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        {
            // Bytes that passed the magic-number check and still would not decode: no logo.
            Log.Info(LogoScope, $"a logo would not decode: {ex.Message}");
        }
    }
}
