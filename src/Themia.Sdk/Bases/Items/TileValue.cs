using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>
/// [S-18649] A kind whose items can stand as tiles (a single item's Tile base, a list's Grid) states its tiles' widest value
/// once (owner, 2026-12-10, WR-51: "One size per kind"): the widest text its formatter can give, the number and its unit, from
/// which every tile of the kind draws its value at one size (<see cref="TileLayout.ValueStep"/>), whatever the value is now.
/// Null where its items carry no reading (a text, a time, a button at the end): their end keeps its one Body size.
/// Every <see cref="IItemBase"/> and <see cref="Items.IItemList"/> is one, so no tile kind can leave it out.
/// </summary>
public interface ITileValue
{
    /// <summary>[S-18649] The widest value the kind's tiles can show in <paramref name="locale"/>; null for none.</summary>
    ReadoutText? TileWidest(Locale locale);
}

/// <summary>
/// [S-18649] The widest value of each formatter family a tile kind draws, as data from the formatter itself: a percentage's
/// "100 %", a size's "1023 MB", a rate's "1023 MB/s", a temperature's "-129 °F". Pure.
/// </summary>
public static class TileValues
{
    /// <summary>[S-18649] A whole percentage at its widest: 100 ("100%", "100 %", Turkish "%100").</summary>
    public static ReadoutText Percent(Locale locale) => ReadoutRules.Split(Formatting.Percent(locale, 1));

    /// <summary>[S-18649] A size at its widest: four figures under the next unit (1023), in whichever unit is widest.</summary>
    public static ReadoutText Size(Locale locale) => Widest(Magnitudes.Select(b => ReadoutRules.Split(Formatting.Bytes(locale, b))));

    /// <summary>[S-18649] A per-second rate at its widest: <see cref="Size"/> per second.</summary>
    public static ReadoutText Rate(Locale locale) => Widest(Magnitudes.Select(b => ReadoutRules.Split(Formatting.Rate(locale, b))));

    /// <summary>
    /// [S-18649] A temperature at its widest in either unit: the coldest the weather has given (-89 °C, -129 °F), three figures
    /// and a sign.
    /// </summary>
    public static ReadoutText Temperature(Locale locale)
    {
        _ = locale;
        return Widest([Parts(WeatherReport.TemperatureParts(-129, TemperatureUnit.Fahrenheit)), Parts(WeatherReport.TemperatureParts(-89, TemperatureUnit.Celsius))]);
    }

    /// <summary>
    /// [S-18649] [S-18681] A market price at its widest worth stating: five figures and two decimals ("99,999.99"); a price
    /// has no top, so a wider one is cut. No unit: a tile draws the price without its currency (WR-56, owner, 2026-12-10:
    /// "Price without currency"), which its tooltip keeps.
    /// </summary>
    public static ReadoutText Price(Locale locale) => new(MarketQuote.Price(locale, 99_999.99, 2));

    /// <summary>[S-18649] The widest of <paramref name="texts"/> on the tile's value line at its own size.</summary>
    public static ReadoutText Widest(IEnumerable<ReadoutText> texts)
        => texts.MaxBy(t => TileLayout.LineWidth(TileLayout.ValueSteps[0], t));

    /// <summary>The largest figure of each byte unit before the next: 1023 B, 1023 KB, ... 1023 TB.</summary>
    private static IEnumerable<double> Magnitudes => Enumerable.Range(0, 5).Select(u => 1023 * Math.Pow(1024, u));

    private static ReadoutText Parts((string Number, string Unit) parts) => new(parts.Number, parts.Unit);
}
