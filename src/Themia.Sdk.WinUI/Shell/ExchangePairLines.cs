using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Config;

/// <summary>
/// [S-5148] A pair's lines on its page ([S-3719], any <see cref="IExchangePair"/>): the base and the currency priced in it,
/// each a search over the published codes ([S-3722]).
/// </summary>
public static class ExchangePairLines
{
    public static IReadOnlyList<SettingsLine> Lines(WidgetMenuLines menu, IExchangePair config, string glyph)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        var region = Str.Online_Rates_Settings_Base_Region.Format(("code", RegionCurrency.Current));
        var quoteDefault = Str.Online_Rates_Settings_Quote_Default.Format(("code", ExchangeRules.DefaultQuote(ExchangePairs.EffectiveBase(config))));
        return
        [
            WidgetMenuLines.Shared(SharedSettings.ExchangePair, Currency(menu, glyph, Str.Online_Rates_Settings_Base_Label.Text(), region, config.BaseCurrency, code => config.BaseCurrency = code)),
            WidgetMenuLines.Shared(SharedSettings.ExchangePair, Currency(menu, glyph, Str.Online_Rates_Settings_Quote_Label.Text(), quoteDefault, config.QuoteCurrency, code => config.QuoteCurrency = code)),
        ];
    }

    /// <summary>
    /// [S-5148] One currency, a side of the pair or any other setting's: what an empty code means (the region's currency, the default
    /// quote, naming it) first whatever is typed, then the published codes that start with what is
    /// typed; the one that holds has the dot and picking it stores nothing.
    /// </summary>
    public static SettingsLine Currency(WidgetMenuLines menu, string glyph, string text, string unset, string current, Action<string> set)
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

        Task<SettingsSearchAnswer> Find(string typed, CancellationToken cancel)
        {
            var query = typed.Trim();
            List<SettingsLine> lines = [Pick(string.Empty, unset)];
            lines.AddRange(ExchangeRules.Published
                .Where(code => code.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                .Select(code => Pick(code, code)));
            return Task.FromResult(new SettingsSearchAnswer(lines));
        }

        return WidgetMenuLines.Search(glyph, text, current.Length > 0 ? current : unset,
            Str.Online_Rates_Menu_Find.Text(), Find, []);
    }
}
