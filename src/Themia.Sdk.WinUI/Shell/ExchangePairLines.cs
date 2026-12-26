using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-5148] A pair's lines on its page ([S-3719], any <see cref="IExchangePair"/>): the base and the currency priced in it, each a search
/// over the published currencies ([S-3722], [S-24511]) in which a whole pair may be typed too ([S-24513]).
/// </summary>
public static class ExchangePairLines
{
    /// <summary>A widget's two lines, the settings a group of widgets shares.</summary>
    public static IReadOnlyList<SettingsLine> Lines(WidgetMenuLines menu, IExchangePair config, string glyph)
        => [.. Of(menu, config, glyph).Select(line => WidgetMenuLines.Shared(SharedSettings.ExchangePair, line))];

    /// <summary>The base, then the currency priced in it.</summary>
    public static IReadOnlyList<SettingsLine> Of(WidgetMenuLines menu, IExchangePair pair, string glyph)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(pair);

        var basis = ExchangePairs.EffectiveBase(pair);
        void Both(string one, string other) => (pair.BaseCurrency, pair.QuoteCurrency) = (one, other);
        var region = Str.Online_Rates_Settings_Base_Region.Format(("code", RegionCurrency.Current));
        var quoteDefault = Str.Online_Rates_Settings_Quote_Default.Format(("code", ExchangeRules.DefaultQuote(basis)));
        return
        [
            Search(menu, glyph, Str.Online_Rates_Settings_Base_Label.Text(), region, pair.BaseCurrency, code => ExchangePairs.SetBase(pair, code), Both),
            Search(menu, glyph, Str.Online_Rates_Settings_Quote_Label.Text(), quoteDefault, pair.QuoteCurrency == basis ? string.Empty : pair.QuoteCurrency, code => ExchangePairs.SetQuote(pair, code), Both),
        ];
    }

    /// <summary>[S-5148] [S-23961] One currency by itself, a setting's: what an empty code means where nothing is typed, else the currencies found.</summary>
    public static SettingsLine Currency(WidgetMenuLines menu, string glyph, string text, string unset, string current, Action<string> set)
        => Search(menu, glyph, text, unset, current, set, null);

    /// <summary>
    /// The search of one currency. Nothing typed: what an empty code means (the region's currency, the default quote, naming it), then every
    /// currency. Typed: the currencies found alone, best first, so Enter takes what was typed; [S-24513] where <paramref name="both"/> takes one, a pair
    /// typed is a pair to pick. The one that holds has the dot and picking it stores nothing.
    /// </summary>
    private static SettingsLine Search(WidgetMenuLines menu, string glyph, string text, string unset, string current, Action<string> set, Action<string, string>? both)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(current);
        SettingsLine Pick(string code, string words) => WidgetMenuLines.Found(words, string.Equals(code, current, StringComparison.Ordinal), () =>
        {
            if (!string.Equals(code, current, StringComparison.Ordinal))
            {
                set(code);
                menu.Save();
            }
        });

        SettingsLine PickBoth(string basis, string quote) => WidgetMenuLines.Found($"{Currencies.Name(basis)}, {Currencies.Name(quote)} — {basis}/{quote}", holds: false, () =>
        {
            both!(basis, quote);
            menu.Save();
        });

        Task<SettingsSearchAnswer> Find(string typed, CancellationToken cancel)
        {
            var paired = typed.Contains('/', StringComparison.Ordinal);
            IReadOnlyList<string> found = paired ? [] : Currencies.Find(typed);
            List<SettingsLine> lines = [.. found.Select(code => Pick(code, $"{Currencies.Name(code)} — {code}"))];
            if (string.IsNullOrWhiteSpace(typed))
            {
                lines.Insert(0, Pick(string.Empty, unset));
            }
            else if (lines.Count == 0 && both is not null)
            {
                lines.AddRange(Currencies.Pairs(typed).Select(p => PickBoth(p.Base, p.Quote)));
            }

            return Task.FromResult(new SettingsSearchAnswer(lines));
        }

        return WidgetMenuLines.Search(glyph, text, current.Length > 0 ? current : unset, Str.Online_Rates_Menu_Find.Text(), Find, []);
    }
}
