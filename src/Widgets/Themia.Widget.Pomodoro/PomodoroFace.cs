using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Pomodoro;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-18704] The Pomodoro as one item on the bases (WR-59, WR-63): the phase's glyph (focus or break), "Focus · 3 of 8", what
/// comes next ("Next: Short break 5:00"), the time left as its value, the whole cycle as its bar at the item's foot, a segment
/// a phase in its colour ([S-8115], WR-66: focus the accent, a break calm); its controls Start or Pause (the primary), 5 minutes shorter and longer,
/// Reset and Skip, kept by the thin row and the tile as Start, Skip, Reset. On the gauge the arc is the whole cycle, one
/// segment a phase in its colour.
/// </summary>
public static class PomodoroFace
{
    /// <summary>[S-1466] The widest time the config's phases can show ("25:00" reads "88:88"), so neither a tick nor a new phase moves it.</summary>
    public static ReadoutText Worst(PomodoroConfig config)
    {
        var longest = PomodoroCycle.Lengths(config).DefaultIfEmpty(0).Max();
        var digits = new string([.. PomodoroCycle.Clock(longest).Select(c => char.IsDigit(c) ? '8' : c)]);
        return new ReadoutText(digits, OneReadout: true);
    }

    /// <summary>[S-8116] The longest caption the cycle can show.</summary>
    public static string WorstCaption(PomodoroConfig config, Locale locale)
    {
        var phases = PomodoroCycle.Phases(config);
        return Enumerable.Range(0, phases.Count).Select(i => PomodoroCycle.Caption(locale, phases, i)).MaxBy(c => c.Length) ?? string.Empty;
    }

    /// <summary>[S-16608] The primary's labels: Start and Pause.</summary>
    public static IReadOnlyList<string> MainLabels(Locale locale)
        => [PomodoroStr.WidgetsC_Pomodoro_Start.Text(locale), PomodoroStr.WidgetsC_Pomodoro_Pause.Text(locale)];

    /// <summary>[S-18704] Its five controls.</summary>
    public const int Controls = 5;

    /// <summary>[S-18704] Its item's parts: the lead, the next line, the time, the phase's bar under it.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Under, Controls: Controls);

    /// <summary>[S-18704] Its gauge: the widest time, the caption line, its controls (five: under the ring).</summary>
    public static GaugeSpec Gauge(PomodoroConfig config) => new(Worst(config) with { LineUnder = true }, Title: true, Controls: Math.Min(Controls, ItemControls.MostShown));

    /// <summary>[S-18704] Its card: its base's (<see cref="BaseStyles.Sizing"/>).</summary>
    public static WidgetSizing Sizing(PomodoroConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        var phases = PomodoroCycle.Phases(config);
        var lines = Enumerable.Range(0, phases.Count).Select(i => PomodoroCycle.NextLine(locale, config, i)).Append(WorstCaption(config, locale));
        return BaseStyles.Sizing(config.OnBase, Shape, ItemLayout.WidestLine(lines), ItemLayout.ValueWidth(Worst(config)), Gauge(config), MainLabels(locale));
    }

    /// <summary>
    /// [S-18704] Its controls, in the order the row's line draws them ([S-8111]): Start or Pause, − and + (greyed where the phase
    /// cannot be shorter or longer), Reset, Skip. The thin row and the tile keep Start, Skip and Reset.
    /// </summary>
    public static IReadOnlyList<ItemControl> ControlsOf(Locale locale, bool running, bool shorter, bool longer, Action toggle, Action less, Action more, Action reset, Action skip) =>
    [
        new(running ? Glyphs.Pause : Glyphs.Play, (running ? PomodoroStr.WidgetsC_Pomodoro_Pause : PomodoroStr.WidgetsC_Pomodoro_Start).Text(locale), toggle),
        new(Glyphs.Minus, PomodoroStr.Pomodoro_Shorter.Text(locale), less, Enabled: shorter, Keep: 3),
        new(Glyphs.Add, PomodoroStr.Pomodoro_Longer.Text(locale), more, Enabled: longer, Keep: 4),
        new(Glyphs.Reset, PomodoroStr.Pomodoro_Reset.Text(locale), reset, Keep: 2),
        new(Glyphs.Next, PomodoroStr.WidgetsC_Pomodoro_Skip.Text(locale), skip, Keep: 1),
    ];

    /// <summary>[S-18704] The glyph of a phase: focus the Pomodoro's, a break the timer's.</summary>
    public static string GlyphOf(PomodoroPhaseKind kind) => kind == PomodoroPhaseKind.Focus ? PomodoroModule.Glyph : Glyphs.Timer;

    /// <summary>
    /// [S-18704] Its one item at phase <paramref name="index"/> of <paramref name="config"/>'s cycle, <paramref name="remaining"/>
    /// seconds left of <paramref name="length"/> (a nudge included).
    /// </summary>
    public static Item Item(Locale locale, PomodoroConfig config, int index, int remaining, int length, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(controls);
        var phases = PomodoroCycle.Phases(config);
        var at = PomodoroCycle.Normalise(index, phases.Count);
        var kind = phases.Count > 0 ? phases[at].Kind : PomodoroPhaseKind.Focus;
        var progress = PomodoroCycle.Progress(new PomodoroState(at, remaining), length);
        var sections = Sections(config, at, remaining, length);
        return new Item(
            "pomodoro",
            PomodoroCycle.Caption(locale, phases, at),
            new ItemLead(GlyphOf(kind)),
            phases.Count > 1 ? PomodoroCycle.NextLine(locale, config, at) : string.Empty,
            ItemEnd.Reading(PomodoroCycle.Clock(remaining), string.Empty),
            new ItemBar(progress, Role: PomodoroSections.Role(kind))
            {
                // [S-8115] WR-66: the bar at the item's foot is the whole cycle, a segment a phase.
                Segments = sections.Count > 1 ? [.. sections.Select(s => new BarSegment(s.Share, s.Fill, s.Role))] : null,
            })
        {
            Controls = controls,
        };
    }

    /// <summary>
    /// [S-8115] The cycle's sections at phase <paramref name="at"/>, <paramref name="remaining"/> seconds left of
    /// <paramref name="length"/> (the current phase's length as it runs now, a nudge included).
    /// </summary>
    private static IReadOnlyList<PomodoroSection> Sections(PomodoroConfig config, int at, int remaining, int length)
    {
        var phases = PomodoroCycle.Phases(config);
        var lengths = PomodoroCycle.Lengths(config);
        if (lengths.Length > 0)
        {
            lengths[at] = length;
        }

        return PomodoroSections.Of(lengths, [.. phases.Select(p => p.Kind)], at, PomodoroCycle.Progress(new PomodoroState(at, remaining), length));
    }

    /// <summary>
    /// [S-18704] On the gauge: the arc the whole cycle (the phases done, the current one by its progress), a segment a phase in
    /// its colour ([S-8115]), the time left, the caption under it.
    /// </summary>
    public static GaugeFill Fill(Locale locale, PomodoroConfig config, int index, int remaining, int length)
    {
        ArgumentNullException.ThrowIfNull(config);
        var phases = PomodoroCycle.Phases(config);
        var at = PomodoroCycle.Normalise(index, phases.Count);
        var sections = Sections(config, at, remaining, length);
        var segments = new List<GaugeSegment>();
        var from = 0.0;
        var share = 0.0;
        foreach (var section in sections)
        {
            var to = Math.Min(1, from + section.Share);
            segments.Add(new GaugeSegment(from, to, section.Role));
            share += section.Share * section.Fill;
            from = to;
        }

        return new GaugeFill(share, PomodoroCycle.Clock(remaining), Title: PomodoroCycle.Caption(locale, phases, at), Segments: segments.Count > 1 ? segments : null);
    }
}
