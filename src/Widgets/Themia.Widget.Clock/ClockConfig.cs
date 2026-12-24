using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Widget.Clock;

namespace Themia.Core.Model;

/// <summary>
/// [S-6011] The clock's styles ([S-1483]): the same time, four faces. The first is the default; an unknown stored name is repaired
/// to it ([S-6004]), a retired one to its successor (<see cref="RetiredClockStyles"/>).
/// </summary>
[JsonConverter(typeof(StyleJsonConverter<ClockStyle, RetiredClockStyles>))]
public enum ClockStyle
{
    /// <summary>The time in figures, on one line or the hours over the minutes, whichever stands larger.</summary>
    Digital = 0,

    Analog = 1,

    /// <summary>[S-6012] Split-flap leaves, the hours and the minutes, that flip when they change.</summary>
    Flip = 2,

    /// <summary>[S-6013] The time in words, in five-minute steps ("It's quarter past ten").</summary>
    Word = 3,
}

/// <summary>[S-21475] The clock's styles that went: Digital stacks by itself in a tall card and names its city in a row.</summary>
public sealed class RetiredClockStyles : IRetiredStyles<ClockStyle>
{
    private RetiredClockStyles()
    {
    }

    public static IReadOnlyDictionary<string, ClockStyle> Retired { get; } = new Dictionary<string, ClockStyle>(StringComparer.OrdinalIgnoreCase)
    {
        ["stacked"] = ClockStyle.Digital,
        ["minimal"] = ClockStyle.Digital,
        ["thin"] = ClockStyle.Digital,
        ["row"] = ClockStyle.Digital,
        ["tile"] = ClockStyle.Digital,
    };
}

/// <summary>[S-1485] What a city's line says after its name: nothing, the offset from UTC, or how far it is from this PC's own time.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ClockOffsetMode>))]
public enum ClockOffsetMode
{
    None = 0,
    Utc = 1,
    Local = 2,
}

/// <summary>[S-6074] The clock's rows that only some styles draw (its seconds are a part, <see cref="ClockPart"/>).</summary>
public enum ClockSetting
{
    /// <summary>What a city's line says after its name, under the zone.</summary>
    Offset,
}

/// <summary>[S-19000] A part of the clock's face that can be left out.</summary>
public enum ClockPart
{
    /// <summary>[S-6015] The seconds: the faces that tick them; a new clock leaves them out.</summary>
    Seconds = 0,
}

/// <summary>[S-19001] The clock's part table: its seconds are a detail, left out on a new clock.</summary>
public sealed class ClockParts : IPartTable<ClockPart>
{
    private ClockParts()
    {
    }

    public static PartGroup Group(ClockPart part) => part switch
    {
        ClockPart.Seconds => PartGroup.Details,
    };

    public static string Name(ClockPart part) => part switch
    {
        ClockPart.Seconds => ClockStr.Clock_SecondsLabel.Text(),
    };

    public static bool StartsHidden(ClockPart part) => part == ClockPart.Seconds;
}

public sealed class ClockConfig : WidgetConfig, IStyled, IShownSettings<ClockSetting>, IContentAligned, IDrawsItems, IHasParts<ClockPart>
{
    /// <summary>[S-6573] The flip clock's leaves are items (<c>FlipCard</c>); every other face is the card's own.</summary>
    bool IDrawsItems.DrawsItems => Style == ClockStyle.Flip;

    /// <summary>[S-6581] Its one block aligns; where it sits when nothing was chosen.</summary>
    ContentAlign IContentAligned.DefaultAlign => ContentAlign.Center;

    /// <summary>[S-6000] The clock's look; what was its face.</summary>
    public ClockStyle Style { get; set; } = ClockStyle.Digital;

    private static readonly StyleOption[] ClockStyles =
    [
        StyleOption.Of(ClockStyle.Digital, ClockStr.Clock_StyleDigital.Local(), 0xEC92),
        StyleOption.Of(ClockStyle.Analog, ClockStr.Clock_StyleAnalog.Local(), 0xE917),
        StyleOption.Of(ClockStyle.Flip, ClockStr.Styles_Clock_Flip.Local(), 0xE8A9),
        StyleOption.Of(ClockStyle.Word, ClockStr.Styles_Clock_Words.Local(), 0xE8D2),
    ];

    IReadOnlyList<StyleOption> IStyled.Styles => ClockStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ClockStyle)value;
    }

    /// <summary>[S-19000] The parts left out; a new clock leaves out its seconds.</summary>
    [JsonConverter(typeof(PartsJsonConverter<ClockPart>))]
    public List<ClockPart> HiddenParts { get; set; } = PartRules.Initial<ClockPart, ClockParts>();

    /// <summary>[S-6015] [S-19002] Words come in five-minute steps and draw no seconds.</summary>
    bool IHasParts<ClockPart>.Offers(ClockPart part) => Style != ClockStyle.Word;

    /// <summary>
    /// [S-1480] IANA id of the zone to show ("Asia/Tokyo"), or null for the machine's own zone. Resolved
    /// through <see cref="ZoneCatalog"/> (IANA ids do not resolve under <c>InvariantGlobalization</c>).
    /// </summary>
    public string? TimeZoneId { get; set; }

    public ClockOffsetMode OffsetMode { get; set; } = ClockOffsetMode.None;

    public override WidgetConfig Clone() => new ClockConfig
    {
        Style = Style,
        HiddenParts = [.. HiddenParts ?? []],
        TimeZoneId = TimeZoneId,
        OffsetMode = OffsetMode,
    };

    /// <summary>
    /// [S-53] The zone to draw. An unset, unknown or (on this Windows) missing zone is the local
    /// one; it never throws, because this runs on every tick.
    /// </summary>
    public TimeZoneInfo ResolveTimeZone() => ZoneCatalog.Resolve(TimeZoneId) ?? TimeZoneInfo.Local;

    /// <summary>True when a zone is chosen and resolves: what makes the clock a world clock.</summary>
    [JsonIgnore]
    public bool IsWorldClock => ZoneCatalog.Resolve(TimeZoneId) is not null;

    /// <summary>[S-1481] [S-20386] Shows <paramref name="ianaId"/>'s time, null this PC's own, which is no city's and says nothing beside the time.</summary>
    public void ShowZone(string? ianaId)
    {
        TimeZoneId = ianaId;
        if (ianaId is null)
        {
            OffsetMode = ClockOffsetMode.None;
        }
    }

    /// <summary>
    /// [S-15802] A zone is chosen but does not resolve on this Windows (or is unknown): the clock tells local time and its
    /// line under says so (WR-10: it keeps its face and says why in a compact line).
    /// </summary>
    [JsonIgnore]
    public bool ZoneMissing => !string.IsNullOrWhiteSpace(TimeZoneId) && !IsWorldClock;

    /// <summary>
    /// [S-6074] The rows the menu offers (the seconds are a part, offered where the face ticks them): the offset where a city is
    /// chosen, whose line it is in; this PC's own time has no such line. The date is the Date widget's ([S-12805]). The zone
    /// applies to every style; the alignment is the selection's page's ([S-6580]).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<ClockSetting> ShownSettings => IsWorldClock ? [ClockSetting.Offset] : [];

    /// <summary>
    /// [S-6015] Whether this clock draws seconds at all: words come in five-minute steps ([S-6013]).
    /// </summary>
    [JsonIgnore]
    public bool DrawsSeconds => PartRules.Shows(this, ClockPart.Seconds);

    /// <summary>
    /// [S-52] The tick cadence this config actually needs: every second only while seconds are drawn
    /// (the digits' or the analog face's second hand). Every other clock wakes once a minute, on the
    /// minute — an analog face without its second hand too, whose minute hand then stands on the
    /// whole minute ([S-51]).
    /// </summary>
    [JsonIgnore]
    public TimeSpan TickInterval => DrawsSeconds ? TimeSpan.FromSeconds(1) : TimeSpan.FromMinutes(1);

    /// <summary>
    /// [S-1486] Back inside the invariants after a hand edit: an enum value outside its set falls back
    /// to the default (the style is the registry's, [S-6004]) and an id the catalog does not know means "local".
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>(PartRules.Repair<ClockPart, ClockParts>(this, "clock"));

        if (!Enum.IsDefined(OffsetMode))
        {
            repairs.Add($"clock offset mode {(int)OffsetMode} unknown; none");
            OffsetMode = ClockOffsetMode.None;
        }

        if (!string.IsNullOrWhiteSpace(TimeZoneId) && ZoneCatalog.Find(TimeZoneId) is null)
        {
            repairs.Add($"clock time zone '{TimeZoneId}' unknown; local");
            TimeZoneId = null;
        }

        return repairs;
    }
}
