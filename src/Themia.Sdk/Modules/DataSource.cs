using Themia.App.Shell;
using Themia.Core.Localization;

namespace Themia.Sdk;

/// <summary>
/// [S-23849] An outside service whose data widgets show, as settings > General > About credits it: its own name, what it is used for and its
/// site; <see cref="Licence"/> where its terms ask for that to be named and linked too.
/// </summary>
/// <param name="Name">Its name as it writes it, the same in every language.</param>
/// <param name="Used">What Themia has from it, in a few words.</param>
/// <param name="Glyph">The icon of what it is used for; the service's own mark is not ours to ship.</param>
/// <param name="Site">What its button opens in the browser.</param>
public sealed record DataSource(string Name, Str Used, string Glyph, Uri Site)
{
    /// <summary>The licence its data comes under, by its short name, and its text; null where none has to be linked.</summary>
    public (string Name, Uri Text)? Licence { get; init; }

    /// <summary>The sentence its terms ask for word for word, <c>{0}</c> the year; null where naming it is enough.</summary>
    public string? Credit { get; init; }
}

/// <summary>
/// [S-23849] Every outside service there is, each named and linked in this one place; a kind's are its descriptor's
/// (<see cref="WidgetDescriptor.Sources"/>), and About lists them all, once.
/// </summary>
public static class DataSources
{
    /// <summary>Its terms ask for the credit, a link to it and one to the licence.</summary>
    public static DataSource OpenMeteo { get; } = new("Open-Meteo", Str.Shell_About_SourceWeather, Glyphs.Weather, new("https://open-meteo.com/"))
    {
        Licence = ("CC BY 4.0", new("https://creativecommons.org/licenses/by/4.0/")),
    };

    /// <summary>The Copernicus Atmosphere Monitoring Service, named whole in its sentence: the air's readings are its; Open-Meteo hands them out and asks for both to be named.</summary>
    public static DataSource Copernicus { get; } = new("Copernicus (CAMS)", Str.Shell_About_SourceAir, Glyphs.Wind, new("https://atmosphere.copernicus.eu/"))
    {
        Credit = "Generated using Copernicus Atmosphere Monitoring Service information {0}", // not-ui: the licence's own sentence
    };

    public static DataSource EuropeanCentralBank { get; } = new("European Central Bank", Str.Shell_About_SourceRates, Glyphs.CurrencyExchange, new("https://www.ecb.europa.eu/stats/policy_and_exchange_rates/euro_reference_exchange_rates/html/index.en.html"));

    public static DataSource YahooFinance { get; } = new("Yahoo Finance", Str.Shell_About_SourceStocks, Glyphs.Stocks, new("https://finance.yahoo.com/"));

    public static DataSource CoinGecko { get; } = new("CoinGecko", Str.Shell_About_SourceCoins, Glyphs.Stocks, new("https://www.coingecko.com/"));

    public static DataSource Bing { get; } = new("Bing", Str.Shell_About_SourcePhoto, Glyphs.Photo, new("https://www.bing.com/"));

    /// <summary>What tells this PC its address on the internet.</summary>
    public static DataSource Ipify { get; } = new("ipify", Str.Shell_About_SourceAddress, Glyphs.Globe, new("https://www.ipify.org/"));

    /// <summary>Every one of them, in the order About lists them.</summary>
    public static IReadOnlyList<DataSource> All { get; } = [OpenMeteo, Copernicus, EuropeanCentralBank, YahooFinance, CoinGecko, Bing, Ipify];

    /// <summary>What every widget of the weather shows.</summary>
    public static IReadOnlyList<DataSource> Weather { get; } = [OpenMeteo];

    /// <summary>What every widget of the air shows.</summary>
    public static IReadOnlyList<DataSource> Air { get; } = [Copernicus, OpenMeteo];
}
