using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Stopwatch;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-18701] The stopwatch as one item on the bases (WR-59, WR-63): its glyph, "Stopwatch", the lap under way ("Lap 2 · 0:52",
/// none before the first lap; "Paused" while paused without laps), the time as its value, no bar; its controls Start, Pause
/// or Resume (the primary), Lap and Reset. On the gauge the arc is the second hand (the share of the minute under way).
/// [S-18702] Its laps, in the Row style where the card is taller than the item, are thin row items under it, newest first.
/// </summary>
public static class StopwatchFace
{
    /// <summary>[S-4603] The widest time of its form, every figure an 8: "88:88:88.8" from an hour, else "88:88.8".</summary>
    public static string Widest(bool hours, bool tenths = true)
    {
        var widest = hours ? StopwatchText.Widest : StopwatchText.Widest[3..];
        return tenths ? widest : widest[..^2];
    }

    /// <summary>[S-4603] Under an hour a stopped time shows its tenth; from an hour, never.</summary>
    public static bool Tenths(bool hours) => !hours;

    /// <summary>[S-4603] The widest reading it draws: "88:88.8" or "88:88:88", the wider (WR-51: one value width).</summary>
    public static ReadoutText Worst()
    {
        var under = new ReadoutText(Widest(hours: false, tenths: true), LineUnder: true, OneReadout: true);
        var over = under with { Value = Widest(hours: true, tenths: false) };
        return HeroFit.Ems(over.Value) > HeroFit.Ems(under.Value) ? over : under;
    }

    /// <summary>[S-18701] Its three controls: Start, Pause or Resume; Lap; Reset.</summary>
    public const int Controls = 3;

    /// <summary>[S-18701] Its item's parts: the lead, the lap line, the time; no bar.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: false, Note: false, Reading: true, BarAt: ItemBarAt.Value, Controls: Controls);

    /// <summary>[S-18701] Its gauge: the widest time, the name line, its controls.</summary>
    public static GaugeSpec Gauge => new(Worst(), Title: true, Controls: Controls);

    /// <summary>[S-18702] The most laps the Row card lists under its item.</summary>
    public const int MostLapRows = 10;

    /// <summary>The thin row a lap is.</summary>
    public static ItemShape LapShape { get; } = new(Lead: false, Subtitle: false, End: true, Bar: false, Note: false, Reading: true);

    /// <summary>
    /// [S-18701] Its card: its base's (<see cref="BaseStyles.Sizing"/>). [S-18702] The Row card may be taller, up to
    /// <see cref="MostLapRows"/> thin rows more, its laps under the item ([S-14410]: how many is the card's height).
    /// </summary>
    public static WidgetSizing Sizing(StopwatchConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        string[] lines = [$"{StopwatchStr.Stopwatch_LapNumber.Format(locale, ("n", "999"))} · {Widest(hours: true, tenths: false)}", StopwatchStr.Stopwatch_Paused.Text(locale)];
        string[] words = [StopwatchStr.Stopwatch_Start.Text(locale), StopwatchStr.Stopwatch_Pause.Text(locale), StopwatchStr.Stopwatch_Resume.Text(locale)];
        var face = BaseStyles.Sizing(config.OnBase, Shape, ItemLayout.WidestLine(lines), ItemLayout.ValueWidth(Worst()), Gauge, words);
        if (config.Style != StopwatchStyle.Row)
        {
            return face;
        }

        var lap = ItemSize.Optimal(ItemLayout.CompactNatural(LapShape), ItemGrid.Default());
        return WidgetSizing.Range(face.Min, face.Natural, face.Max with { Height = face.Natural.Height + (MostLapRows * lap) });
    }

    /// <summary>[S-4603] A time as it reads: whole seconds while it runs, the tenth when stopped under an hour.</summary>
    public static string Time(Locale locale, TimeSpan elapsed, bool tenths)
        => LocaleFormat.Digits(locale, StopwatchText.Time(elapsed, tenths, LocaleFormat.DecimalSeparator(locale)));

    /// <summary>[S-18701] The words of its primary: Start, Pause or Resume.</summary>
    public static string Primary(Locale locale, StopwatchState state)
        => (state.Running ? StopwatchStr.Stopwatch_Pause : state.Idle ? StopwatchStr.Stopwatch_Start : StopwatchStr.Stopwatch_Resume).Text(locale);

    /// <summary>
    /// [S-18701] Its controls (<paramref name="toggle"/>, <paramref name="lap"/>, <paramref name="reset"/> what they do): the
    /// primary first, Lap and Reset greyed where they do nothing ([S-4601]), kept by the thin row and the tile in that order.
    /// </summary>
    public static IReadOnlyList<ItemControl> ControlsOf(Locale locale, StopwatchState state, Action toggle, Action lap, Action reset) =>
    [
        new(state.Running ? Glyphs.Pause : Glyphs.Play, Primary(locale, state), toggle),
        new(StopwatchModule.LapGlyph, StopwatchStr.Stopwatch_Lap.Text(locale), lap, Enabled: state.CanLap, Keep: 1),
        new(Glyphs.Reset, StopwatchStr.Stopwatch_Reset.Text(locale), reset, Enabled: state.CanReset, Keep: 2),
    ];

    /// <summary>[S-18701] The lap line: the lap under way and its time, "Paused" while paused without laps, else none.</summary>
    public static string LapLine(Locale locale, StopwatchState state, TimeSpan now)
    {
        var laps = state.Splits;
        var tenths = Tenths(state.Elapsed(now) >= TimeSpan.FromHours(1)) && !state.Running;
        return state.Phase == StopwatchPhase.Paused && laps.Length == 0 ? StopwatchStr.Stopwatch_Paused.Text(locale)
            : laps.Length == 0 ? string.Empty
            : $"{StopwatchStr.Stopwatch_LapNumber.Format(locale, ("n", LocaleFormat.Integer(laps.Length + 1)))} · {Time(locale, state.CurrentLap(now), tenths)}";
    }

    /// <summary>[S-18701] The time as its value reads now ([S-4603]).</summary>
    public static string Value(Locale locale, StopwatchState state, TimeSpan now)
    {
        var elapsed = state.Elapsed(now);
        return Time(locale, elapsed, Tenths(elapsed >= TimeSpan.FromHours(1)) && !state.Running && !state.Idle);
    }

    /// <summary>[S-18701] Its one item.</summary>
    public static Item Item(Locale locale, StopwatchState state, TimeSpan now, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(controls);
        return new Item("stopwatch", StopwatchStr.Stopwatch_Label.Text(locale), new ItemLead(StopwatchModule.Glyph), LapLine(locale, state, now), ItemEnd.Reading(Value(locale, state, now), string.Empty))
        {
            Controls = controls,
        };
    }

    /// <summary>[S-18701] On the gauge: the arc the share of the minute under way (the second hand), the time, the lap line or its name.</summary>
    public static GaugeFill Fill(Locale locale, StopwatchState state, TimeSpan now)
    {
        var elapsed = state.Elapsed(now);
        var line = LapLine(locale, state, now);
        return new GaugeFill(
            (elapsed.TotalSeconds % 60) / 60,
            Value(locale, state, now),
            Title: line.Length > 0 ? line : StopwatchStr.Stopwatch_Label.Text(locale),
            ValueRole: state.Phase == StopwatchPhase.Paused ? ColourRole.TextSecondary : ColourRole.TextPrimary);
    }

    /// <summary>[S-18702] Its laps as thin rows, newest first: "Lap N" and its length, always with its tenth.</summary>
    public static IReadOnlyList<Item> Laps(Locale locale, StopwatchState state)
    {
        var laps = state.Splits;
        var items = new List<Item>();
        for (var i = laps.Length - 1; i >= 0; i--)
        {
            if (state.LapAt(i) is { } lap)
            {
                items.Add(new Item($"lap{i}", StopwatchStr.Stopwatch_LapNumber.Format(locale, ("n", LocaleFormat.Integer(i + 1))), End: ItemEnd.Reading(Time(locale, lap.Length, tenths: true), string.Empty)));
            }
        }

        // Before the first lap the room under the item says so, as its first row did.
        return items.Count > 0 ? items : [new Item("none", StopwatchStr.Stopwatch_NoLaps.Text(locale), Muted: true)];
    }
}
