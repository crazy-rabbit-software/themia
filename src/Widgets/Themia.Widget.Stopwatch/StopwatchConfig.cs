using System.Text.Json.Serialization;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>[S-18701] The stopwatch's look: its one item on a base (WR-59, WR-63).</summary>
[JsonConverter(typeof(StyleJsonConverter<StopwatchStyle>))]
public enum StopwatchStyle
{
    /// <summary>The row item, its controls on a line under it, its laps under that where the card is taller.</summary>
    Row = 0,

    /// <summary>The thin row item, its controls inline.</summary>
    Thin = 1,

    /// <summary>The tile, its controls in its band.</summary>
    Tile = 2,

    /// <summary>The gauge: the second hand, the share of the minute under way.</summary>
    Gauge = 3,
}

/// <summary>
/// [S-4602] A stopwatch widget: what it holds is the stopwatch itself, kept here so a running
/// stopwatch is still running after a restart (<see cref="StopwatchRecord"/>), and so each widget is a
/// stopwatch of its own. How many laps it lists is the card's height ([S-14410], [S-14500]), never stored.
/// </summary>
public sealed class StopwatchConfig : WidgetConfig, IStyled, IItemBase
{
    private static readonly StyleOption[] StopwatchStyles =
    [
        BaseStyles.Row(StopwatchStyle.Row),
        BaseStyles.Thin(StopwatchStyle.Thin),
        BaseStyles.Tile(StopwatchStyle.Tile),
        BaseStyles.Gauge(StopwatchStyle.Gauge),
    ];

    /// <summary>[S-18701] Its look: Row (the default), Thin row, Tile, Gauge.</summary>
    public StopwatchStyle Style { get; set; } = StopwatchStyle.Row;

    IReadOnlyList<StyleOption> IStyled.Styles => StopwatchStyles;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (StopwatchStyle)value;
    }

    /// <summary>[S-18700] The base its item stands on; null on the gauge.</summary>
    [JsonIgnore]
    public ItemBase? OnBase => Style switch
    {
        StopwatchStyle.Thin => ItemBase.Thin,
        StopwatchStyle.Tile => ItemBase.Tile,
        StopwatchStyle.Gauge => null,
        _ => ItemBase.Row,
    };

    ItemBase IItemBase.Base
    {
        get => OnBase ?? ItemBase.Row;
        set => Style = value switch
        {
            ItemBase.Thin => StopwatchStyle.Thin,
            ItemBase.Tile => StopwatchStyle.Tile,
            _ => StopwatchStyle.Row,
        };
    }

    // [S-18686] Its base is its Style picker: no base line beside it.
    bool IItemBase.OffersBase => false;

    ReadoutText? ITileValue.TileWidest(Locale locale) => StopwatchFace.Worst();

    public StopwatchPhase Phase { get; set; }

    /// <summary>What it counted before its current run, in milliseconds.</summary>
    public long BankedMs { get; set; }

    /// <summary>While running, when its current run started (UTC). Null otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? StartedAt { get; set; }

    /// <summary>Where each lap ended, from the start, in milliseconds, oldest first.</summary>
    public List<long> LapsMs { get; set; } = [];

    /// <summary>What it holds, as the rules read it.</summary>
    [JsonIgnore]
    public StopwatchRecord Record => new(Phase, BankedMs, StartedAt, LapsMs ?? []);

    /// <summary>Write <paramref name="record"/> back.</summary>
    public void Store(StopwatchRecord record)
    {
        Phase = record.Phase;
        BankedMs = record.BankedMs;
        StartedAt = record.StartedAt;
        LapsMs = [.. record.LapsMs];
    }

    /// <summary>
    /// A phase this build does not know, negative figures, too many laps or laps out of order (a hand
    /// edit) are put right, loudly; a running stopwatch with no start is paused where it was.
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();

        if (!Enum.IsDefined(Phase))
        {
            repairs.Add("Stopwatch had an unknown phase; reset");
            Store(StopwatchRecord.Of(StopwatchState.None, DateTimeOffset.UtcNow, TimeSpan.Zero));
            return repairs;
        }

        // The rules already read a damaged record safely; writing back what they read keeps the file honest.
        var now = DateTimeOffset.UtcNow;
        var read = StopwatchRecord.Of(Record.ToState(now, TimeSpan.Zero), now, TimeSpan.Zero);
        var lapsChanged = !read.LapsMs.SequenceEqual(LapsMs ?? []);

        if (read.Phase != Phase || lapsChanged || (Phase != StopwatchPhase.Running && read.BankedMs != BankedMs) || (Phase == StopwatchPhase.Running && StartedAt is null))
        {
            repairs.Add("Stopwatch state was damaged and has been repaired");
            Phase = read.Phase;
            LapsMs = [.. read.LapsMs];
            if (read.Phase != StopwatchPhase.Running)
            {
                BankedMs = read.BankedMs;
                StartedAt = null;
            }
        }

        return repairs;
    }

    public override WidgetConfig Clone() => new StopwatchConfig
    {
        Style = Style,
        Phase = Phase,
        BankedMs = BankedMs,
        StartedAt = StartedAt,
        LapsMs = [.. LapsMs ?? []],
    };
}
