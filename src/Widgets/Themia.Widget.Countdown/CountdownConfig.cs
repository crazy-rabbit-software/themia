using System.Text.Json.Serialization;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Widget.Countdown;

namespace Themia.Core.Model;

/// <summary>How a countdown renders the time it has left. [C-11]</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CountdownFormat>))]
public enum CountdownFormat
{
    /// <summary>Pick the coarsest unit that still says something useful.</summary>
    Auto = 0,

    /// <summary>Whole days only.</summary>
    Days = 1,

    /// <summary>Days, hours and minutes.</summary>
    DaysHoursMinutes = 2,

    /// <summary>Days, hours, minutes and seconds — the only format that needs a one-second tick.</summary>
    DaysHoursMinutesSeconds = 3,
}

/// <summary>[S-18703] The countdown's look: its one item on a base (WR-59, WR-63).</summary>
[JsonConverter(typeof(StyleJsonConverter<CountdownStyle>))]
public enum CountdownStyle
{
    /// <summary>The row item.</summary>
    Row = 0,

    /// <summary>The thin row item.</summary>
    Thin = 1,

    /// <summary>The tile.</summary>
    Tile = 2,

    /// <summary>The gauge: the share of the span gone.</summary>
    Gauge = 3,
}

/// <summary>
/// [S-6036] One countdown: a target, its name and how it reads. A widget counts to one target;
/// several countdowns are several widgets. A new widget has no target and asks to be set up.
/// </summary>
public sealed class CountdownConfig : WidgetConfig, IStyled, ISetupRule, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => Target is null;

    /// <summary>[S-1862] Its Set up row says what it waits for.</summary>
    string? ISetupRule.SetupSentence => CountdownStr.Countdown_Setup.Text();

    /// <summary>The most a name says, in characters.</summary>
    public const int MostLabel = 60;

    private static readonly StyleOption[] CountdownStyles =
    [
        Themia.Sdk.Bases.BaseStyles.Row(CountdownStyle.Row),
        Themia.Sdk.Bases.BaseStyles.Thin(CountdownStyle.Thin),
        Themia.Sdk.Bases.BaseStyles.Tile(CountdownStyle.Tile),
        Themia.Sdk.Bases.BaseStyles.Gauge(CountdownStyle.Gauge),
    ];

    /// <summary>[S-18703] Its look: Row (the default), Thin row, Tile, Gauge.</summary>
    public CountdownStyle Style { get; set; } = CountdownStyle.Row;

    /// <summary>[S-18700] The base its item stands on; null on the gauge.</summary>
    [JsonIgnore]
    public Themia.Sdk.Bases.ItemBase? OnBase => Style switch
    {
        CountdownStyle.Thin => Themia.Sdk.Bases.ItemBase.Thin,
        CountdownStyle.Tile => Themia.Sdk.Bases.ItemBase.Tile,
        CountdownStyle.Gauge => null,
        _ => Themia.Sdk.Bases.ItemBase.Row,
    };

    Themia.Sdk.Bases.ItemBase Themia.Sdk.Bases.IItemBase.Base
    {
        get => OnBase ?? Themia.Sdk.Bases.ItemBase.Row;
        set => Style = value switch
        {
            Themia.Sdk.Bases.ItemBase.Thin => CountdownStyle.Thin,
            Themia.Sdk.Bases.ItemBase.Tile => CountdownStyle.Tile,
            _ => CountdownStyle.Row,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool Themia.Sdk.Bases.IItemBase.OffersBase => false;

    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Locale locale) => CountdownLayout.Worst(this, locale);

    IReadOnlyList<StyleOption> IStyled.Styles => CountdownStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (CountdownStyle)value;
    }

    /// <summary>Its name ("Holiday"); empty reads "Untitled".</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>[S-6036] The instant counted to, stored in UTC; null until it is set ([S-1860]). [C-53]</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? Target { get; set; }

    public CountdownFormat Format { get; set; } = CountdownFormat.Auto;

    /// <summary>
    /// [S-1448] When the target was set, so the tile can show how far along it is. The default
    /// (unset) means "unknown": no progress is drawn rather than one measured from year one.
    /// </summary>
    public DateTimeOffset Created { get; set; }

    /// <summary>
    /// [S-142] [C-20] One second only when the format shows seconds; otherwise half a minute, which is
    /// enough for minute granularity and costs the process 120 fewer wakes a minute.
    /// </summary>
    [JsonIgnore]
    public TimeSpan TickInterval => Format == CountdownFormat.DaysHoursMinutesSeconds
        ? TimeSpan.FromSeconds(1)
        : TimeSpan.FromSeconds(30);

    /// <summary>[S-6036] Point the countdown at <paramref name="target"/>, set <paramref name="now"/>: its progress starts again.</summary>
    public void Retarget(DateTimeOffset target, DateTimeOffset now)
    {
        Target = target.ToUniversalTime();
        Created = now.ToUniversalTime();
    }

    public override WidgetConfig Clone() => new CountdownConfig
    {
        Style = Style,
        Label = Label,
        Target = Target,
        Format = Format,
        Created = Created,
    };

    /// <summary>[S-6036] A hand-edited file: an unknown format reads Auto, a name is one line of at most <see cref="MostLabel"/>.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();

        if (!Enum.IsDefined(Format))
        {
            repairs.Add($"countdown: format {(int)Format} is not one; Auto");
            Format = CountdownFormat.Auto;
        }

        var name = (Label ?? string.Empty).ReplaceLineEndings(" ").Trim();
        name = name.Length <= MostLabel ? name : name[..MostLabel].TrimEnd();
        if (name != Label)
        {
            repairs.Add("countdown: the name was not one short line");
            Label = name;
        }

        return repairs;
    }
}
