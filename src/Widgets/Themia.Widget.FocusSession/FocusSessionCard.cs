using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI;
using Themia.Widget.FocusSession;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21575] What the focus session hands the timers' frame: the time left (its length before it runs) as its figure, when it ends and
/// do not disturb beside it, the time as its strip, one button. While Windows' own session runs and none of Themia's, one sentence. Pure.
/// </summary>
public static class FocusSessionCard
{
    /// <summary>[S-21575] A new card: the title bar, the figure with its facts, the strip.</summary>
    public const double NaturalWidth = 300, NaturalHeight = 130;

    public static WidgetSizing Sizing(FocusSessionConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return HeadLayout.Over(WidgetSizing.Of(NaturalWidth, NaturalHeight - HeadLayout.NaturalBand), config.Head);
    }

    /// <summary>[S-21575] Its one button: Start or End, a plain word both.</summary>
    public static TimeAction Button(Locale locale, FocusSessionPlan plan, Action toggle) => plan.Running
        ? new TimeAction(Glyphs.Stop, FocusSessionStr.Panels_Focus_End.Text(locale), toggle) { Word = FocusSessionStr.FocusSession_End.Text(locale) }
        : new TimeAction(Glyphs.Play, FocusSessionStr.Panels_Focus_Start.Text(locale), toggle) { Word = FocusSessionStr.Panels_Focus_Start.Text(locale) };

    /// <summary>What the frame shows.</summary>
    public static TimeShown Shown(Locale locale, FocusSessionConfig config, FocusSessionPlan plan, TimeZoneInfo zone, Action toggle)
    {
        var phases = new Lazy<IReadOnlyList<TimeShown>>(() => [.. Phases(plan, zone).Select(p => One(locale, config, p, zone, toggle))]);
        return One(locale, config, plan, zone, toggle) with { Phases = plan.ByWindows ? null : () => phases.Value };
    }

    /// <summary>[S-21575] At rest and running with every answer of do not disturb, with an end as wide as the clock's gets; a session that leaves it as it is has no word of it in either.</summary>
    private static IEnumerable<FocusSessionPlan> Phases(FocusSessionPlan plan, TimeZoneInfo zone)
    {
        // Late in the evening: two digits for the hour in either clock.
        var late = new DateTime(2026, 12, 23, 22, 48, 0, DateTimeKind.Unspecified);
        var until = new DateTimeOffset(late, zone.GetUtcOffset(late));
        var held = plan with { From = until - plan.Length, Until = until };
        IEnumerable<FocusQuiet> answers = plan.Quiet == FocusQuiet.Unchanged ? [FocusQuiet.Unchanged] : [FocusQuiet.TurnsOn, FocusQuiet.On, FocusQuiet.Off, FocusQuiet.Refused];
        return answers.Select(quiet => held with { Running = true, Quiet = quiet }).Prepend(held with { Running = false, Quiet = plan.Quiet == FocusQuiet.Unchanged ? FocusQuiet.Unchanged : FocusQuiet.TurnsOn });
    }

    private static TimeShown One(Locale locale, FocusSessionConfig config, FocusSessionPlan plan, TimeZoneInfo zone, Action toggle)
    {
        ArgumentNullException.ThrowIfNull(config);
        var names = FocusSessionWords.Names(locale);
        var name = HeadLayout.Title(config.Head.Title, names[0]);
        var brief = new TimeWord(names[^1]);
        var context = FocusSessionWords.Context(locale, plan, zone);
        if (plan.ByWindows)
        {
            // [S-21574] Windows gives its session no end: that it is on is all there is to say, and nothing to press.
            var on = new TimeWord(FocusSessionWords.Quiet(locale, FocusQuiet.On));
            return new TimeShown
            {
                Name = name,
                ShortName = names[^1],
                Says = context[0],
                Tiny = new TimeWord(Glyphs.Bullseye, ColourRole.TextSecondary, Glyph: true),
                Short = on,
                Line = new TimePair(brief, on),
                Mini = new TimePair(brief, on),
                Tooltip = context[0],
            };
        }

        var two = new TimeWord(ShortSpan.Two(locale, plan.Left));
        var refused = plan is { Running: true, Quiet: FocusQuiet.Refused } ? Glyphs.Warning : null;
        IReadOnlyList<TimeSegment> strip = [.. plan.Blocks().Select(b => new TimeSegment(b.Share, b.Fill <= 0 ? TimeTone.Ahead : b.Now ? TimeTone.Now : TimeTone.Past, b.Fill))];
        return new TimeShown
        {
            Name = name,
            ShortName = names[^1],
            Figure = LocaleFormat.Digits(locale, FocusSessionRules.Clock(plan.Left)),
            Widest = Widest(plan),
            Dim = !plan.Running,
            Tiny = new TimeWord(ShortSpan.One(locale, plan.Left)),
            Short = two,
            Line = new TimePair(brief, two),
            Mini = new TimePair(brief, two),
            Context = context,
            ContextWarning = refused,
            Facts = [.. FocusSessionWords.Facts(locale, plan, zone).Select((f, i) => new TimeFact(f.Label, f.Value, i == 1 ? refused : null))],
            Actions = [Button(locale, plan, toggle)],
            Strip = room => new TimeStrip(strip, Labels(locale, plan, zone, room.Width)),
            Foot = plan.Running ? [new TimeSegment(1, TimeTone.Now, plan.Gone)] : [],
        };
    }

    /// <summary>[S-21575] The widest the time gets as it runs down from its length: "88:88", "8:88:88" from an hour.</summary>
    public static string Widest(FocusSessionPlan plan) => plan.Length >= TimeSpan.FromHours(1) ? "8:88:88" : "88:88";

    private static IReadOnlyList<TimeLabels> Labels(Locale locale, FocusSessionPlan plan, TimeZoneInfo zone, double width)
        => [.. plan.Edges(locale, zone, width).Select(times => new TimeLabels(times.Count == 2 ? TimeLabelsAt.Ends : TimeLabelsAt.Edges, [.. times.Select(t => new TimeLabel(t))]))];
}
