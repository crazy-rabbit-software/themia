namespace Themia.Sdk;

/// <summary>
/// [S-23400] An outside service whose data a widget shows, as its settings credit it: its own name and its site; <see cref="Licence"/> where
/// its terms ask for that to be named and linked too.
/// </summary>
/// <param name="Name">Its name as it writes it, the same in every language.</param>
/// <param name="Site">What a click on it opens in the browser.</param>
public sealed record DataSource(string Name, Uri Site)
{
    /// <summary>The licence its data comes under, by its short name, and its text; null where none has to be linked.</summary>
    public (string Name, Uri Text)? Licence { get; init; }
}

/// <summary>[S-23400] Every outside service there is, each named and linked in this one place; a kind's are its descriptor's (<see cref="WidgetDescriptor.Sources"/>).</summary>
public static class DataSources
{
    /// <summary>Its terms ask for the credit, a link to it and one to the licence, wherever its data is shown.</summary>
    public static DataSource OpenMeteo { get; } = new("Open-Meteo", new("https://open-meteo.com/"))
    {
        Licence = ("CC BY 4.0", new("https://creativecommons.org/licenses/by/4.0/")),
    };

    /// <summary>The air's readings are its; Open-Meteo hands them out and asks for both to be named.</summary>
    public static DataSource Copernicus { get; } = new("Copernicus Atmosphere Monitoring Service (CAMS)", new("https://atmosphere.copernicus.eu/"));

    public static DataSource EuropeanCentralBank { get; } = new("European Central Bank", new("https://www.ecb.europa.eu/stats/policy_and_exchange_rates/euro_reference_exchange_rates/html/index.en.html"));

    public static DataSource YahooFinance { get; } = new("Yahoo Finance", new("https://finance.yahoo.com/"));

    public static DataSource CoinGecko { get; } = new("CoinGecko", new("https://www.coingecko.com/"));

    public static DataSource Bing { get; } = new("Bing", new("https://www.bing.com/"));

    /// <summary>What tells this PC its address on the internet.</summary>
    public static DataSource Ipify { get; } = new("ipify", new("https://www.ipify.org/"));

    /// <summary>What every widget of the weather shows.</summary>
    public static IReadOnlyList<DataSource> Weather { get; } = [OpenMeteo];

    /// <summary>What every widget of the air shows.</summary>
    public static IReadOnlyList<DataSource> Air { get; } = [Copernicus, OpenMeteo];
}
