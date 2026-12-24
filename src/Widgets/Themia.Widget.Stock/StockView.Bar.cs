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
/// [S-21108] What the title bar says: the symbol with the company's logo before it and its name after it, or the pair; at the end
/// the market's state or the rate's day, or how old the answer is while its refresh fails.
/// </summary>
internal sealed partial class StockView
{
    private const string LogoScope = "stocks";

    /// <summary>An old answer's glyph, at the bar's end after its age.</summary>
    private readonly FontIcon _old = OldGlyph();
    private Uri? _logo;

    /// <summary>The bar's name while the user gave it none.</summary>
    private string BarName() => _facts?.Bar ?? (_config.Shows == StockShows.ExchangeRate
        ? StockFactRules.Pair(Core.Localization.Strings.Current, _config.EffectiveBase, _config.EffectiveQuote)
        : Symbol());

    /// <summary>The bar for the facts and the card's width.</summary>
    private void DrawBar()
    {
        if (_facts is not { } facts)
        {
            return;
        }

        _frame.Retitle();
        var own = _config.Head.Title.Length > 0;

        // [S-21129] Without shares the body says the company, at every size.
        _frame.Head.More = own || facts.Detail.Length == 0 ? string.Empty : facts.Name;
        var stale = facts.Stale.Length > 0;
        _frame.Head.PhraseFigure = !stale && facts.StateBrief.Length > 0 ? ItemFact.Of(facts.StateBrief) : HeadPhrase.NoFigure;
        _frame.Head.Phrase = ItemFact.Of(stale ? facts.Stale : facts.State);
        _old.Visibility = stale ? Visibility.Visible : Visibility.Collapsed;
        _frame.Head.Overview($"{facts.Figure} {facts.Unit}".TrimEnd(), ColourRole.TextSecondary);
        _frame.Head.InvalidateMeasure();
    }

    private static FontIcon OldGlyph()
    {
        var glyph = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);
        glyph.Visibility = Visibility.Collapsed;
        return glyph;
    }

    /// <summary>[S-17708] The company's logo, round at 16 before the symbol, once it is in; none while it is not, and none for good where it does not come.</summary>
    private async Task ShowLogoAsync(Uri? logo)
    {
        if (logo == _logo)
        {
            return;
        }

        _logo = logo;
        _frame.Head.Lead = null;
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

            _frame.Head.Lead = new Ellipse
            {
                Width = FamilyShape.Icon,
                Height = FamilyShape.Icon,
                Fill = new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill },
            };
            DrawBar();
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or InvalidOperationException)
        {
            // Bytes that passed the magic-number check and still would not decode: no logo.
            Log.Info(LogoScope, $"a logo would not decode: {ex.Message}");
        }
    }
}
