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

    private readonly StackPanel _end = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
    private readonly FontIcon _old = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);
    private readonly TextBlock _state = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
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

        if (_end.Children.Count == 0)
        {
            _state.VerticalAlignment = VerticalAlignment.Center;
            Family.Figures(_state);
            _end.Children.Add(_old);
            _end.Children.Add(_state);
        }

        _frame.Retitle();
        var own = _config.Head.Title.Length > 0;
        _frame.Head.More = own ? string.Empty : facts.Name;
        var stale = facts.Stale.Length > 0;
        var words = stale ? facts.Stale : facts.State;
        var room = _area.IsMeasured ? _area.Width - (2 * FamilySpace.Inset) : double.PositiveInfinity;
        var taken = _face.Ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong)
            + (_frame.Head.Lead is null ? 0 : FamilyShape.Icon + FamilySpace.GlyphGap)
            + (stale ? FamilyShape.Icon + FamilySpace.S1 : 0);

        // The end's words stand whole or not at all: the name is never cut for them.
        var says = words.Length > 0 && taken + FamilySpace.ColumnGap + _face.Ruler.Wide(words, FamilyType.Caption) + (_config.Head.RollUp ? FamilyShape.LineButton : 0) <= room;
        _state.Text = says ? words : string.Empty;
        _state.Visibility = says ? Visibility.Visible : Visibility.Collapsed;
        _old.Visibility = stale ? Visibility.Visible : Visibility.Collapsed;
        _end.Visibility = says || stale ? Visibility.Visible : Visibility.Collapsed;
        _frame.Head.Overview($"{facts.Figure} {facts.Unit}".TrimEnd(), ColourRole.TextSecondary);
        _frame.Head.InvalidateMeasure();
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
