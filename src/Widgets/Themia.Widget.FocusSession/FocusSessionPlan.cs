using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.WinUI;
using Themia.Widget.FocusSession;

namespace Themia.Core.Widgets;

/// <summary>[S-21572] What Windows' do not disturb does for the session.</summary>
public enum FocusQuiet
{
    /// <summary>The setting is off: the session leaves it as it is.</summary>
    Unchanged = 0,

    /// <summary>Start will turn it on, or Windows has not answered yet.</summary>
    TurnsOn = 1,

    /// <summary>Windows says it is on.</summary>
    On = 2,

    /// <summary>Windows says it is off: switched off during the session.</summary>
    Off = 3,

    /// <summary>Windows does not let it be switched here: the session runs without it, and says so.</summary>
    Refused = 4,
}

/// <summary>[S-21573] One block of the session's strip: its share of the length and how much of it has gone.</summary>
public readonly record struct FocusBlock(double Share, double Fill, bool Now);

/// <summary>
/// [S-21570]..[S-21574] What the focus session's card says: when it ends, what do not disturb does, the time as blocks of
/// five minutes. A running session's length is its own (it may come from another widget), never this card's setting.
/// </summary>
/// <param name="Running">A session of Themia's runs.</param>
/// <param name="ByWindows">[S-21574] Windows' own session runs and none of Themia's: Windows gives no end, so there is no time to show.</param>
/// <param name="From">When it started; at rest, now.</param>
/// <param name="Until">When it ends; at rest, when it would.</param>
/// <param name="Left">What is left; at rest the whole length.</param>
/// <param name="Gone">The share gone, 0..1.</param>
/// <param name="Quiet">What do not disturb does.</param>
public readonly record struct FocusSessionPlan(bool Running, bool ByWindows, DateTimeOffset From, DateTimeOffset Until, TimeSpan Left, double Gone, FocusQuiet Quiet)
{
    /// <summary>[S-21573] The strip width from which a time stands at every block's edge, where they have room.</summary>
    public const double EveryEdge = 370;

    public static FocusSessionPlan Of(FocusSessionConfig config, FocusSnapshot snapshot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (snapshot.Session is { Started: { } started, Ends: { } ends } session)
        {
            return new FocusSessionPlan(true, false, started, ends, session.Remaining(now), session.Progress(now), QuietOf(snapshot));
        }

        var length = TimeSpan.FromMinutes(FocusSessionRules.ClampMinutes(config.Minutes));
        return new FocusSessionPlan(false, snapshot.WindowsFocus == true, now, now + length, length, 0, config.DoNotDisturb ? FocusQuiet.TurnsOn : FocusQuiet.Unchanged);
    }

    /// <summary>The whole length.</summary>
    public TimeSpan Length => Until - From;

    /// <summary>[S-4422] What it ticks on: the second while it runs, the minute at rest, as the end it would have moves on; null where it shows no time.</summary>
    public TimeSpan? Pace => Running ? TimeSpan.FromSeconds(1) : ByWindows ? null : TimeSpan.FromMinutes(1);

    /// <summary>[S-21573] A block's length: 5 minutes, 10 above an hour, 30 above two.</summary>
    public TimeSpan Block => TimeSpan.FromMinutes(Length > TimeSpan.FromHours(2) ? 30 : Length > TimeSpan.FromHours(1) ? 10 : 5);

    /// <summary>[S-21573] The strip: a block after the other from the start, the last one shorter where the length does not divide.</summary>
    public IReadOnlyList<FocusBlock> Blocks()
    {
        var blocks = new List<FocusBlock>();
        var (length, step, gone) = (Length, Block, Length * Gone);
        for (var at = TimeSpan.Zero; at < length; at += step)
        {
            var size = length - at < step ? length - at : step;
            var fill = Math.Clamp((gone - at) / size, 0, 1);
            blocks.Add(new FocusBlock(size / length, fill, Running && gone >= at && gone < at + size));
        }

        return blocks;
    }

    /// <summary>
    /// [S-21573] The times under a strip <paramref name="width"/> wide, the ways to say them the fullest first, for the first whose times have
    /// room: at every block's edge from <see cref="EveryEdge"/> on, else at every second one, then further apart, always at even steps from the
    /// start to the end. A length its blocks do not divide has its start and its end alone.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> Edges(Locale locale, TimeZoneInfo zone, double width)
    {
        var (from, length, block) = (From, Length, Block);
        if (length <= TimeSpan.Zero)
        {
            return [];
        }

        var ways = new List<IReadOnlyList<string>>();
        if (length.Ticks % block.Ticks == 0)
        {
            // An odd count has no even way of every second edge: every one stands where they have room.
            var count = (int)(length / block);
            for (var stride = width >= EveryEdge || count % 2 == 1 ? 1 : 2; stride < count; stride++)
            {
                if (count % stride == 0)
                {
                    ways.Add([.. Enumerable.Range(0, (count / stride) + 1).Select(i => Bare(locale, from + (i * stride * block), zone))]);
                }
            }
        }

        ways.Add([Bare(locale, from, zone), Bare(locale, Until, zone)]);
        return ways;
    }

    /// <summary>[S-21573] A time on the strip without its half of the day, which the facts say: "10:30".</summary>
    private static string Bare(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(at, zone).DateTime)
            .Replace(LocaleFormat.Am(locale), string.Empty, StringComparison.Ordinal)
            .Replace(LocaleFormat.Pm(locale), string.Empty, StringComparison.Ordinal)
            .Trim();

    private static FocusQuiet QuietOf(FocusSnapshot snapshot) => snapshot switch
    {
        { WantsQuiet: false } => FocusQuiet.Unchanged,
        { Quiet.On: true } => FocusQuiet.On,
        { Quiet.Block: not ToggleBlock.None and not ToggleBlock.Reading } => FocusQuiet.Refused,
        { Quiet.On: false } => FocusQuiet.Off,
        _ => FocusQuiet.TurnsOn,
    };
}

/// <summary>[S-21570]..[S-21574] The focus session's lines, each a whole pattern; a list of wordings is longest first.</summary>
public static class FocusSessionWords
{
    /// <summary>[S-21570] Its name: "Focus session", "Focus" where that has no room.</summary>
    public static IReadOnlyList<string> Names(Locale locale) => [FocusSessionStr.Panels_Focus_Label.Text(locale), FocusSessionStr.FocusSession_Short.Text(locale)];

    /// <summary>[S-21571] The line under the name: when it ends, or that nothing is held back though it should be.</summary>
    public static IReadOnlyList<string> Context(Locale locale, FocusSessionPlan plan, TimeZoneInfo zone)
    {
        if (plan.ByWindows)
        {
            return [FocusSessionStr.Panels_Focus_Windows.Text(locale)];
        }

        var time = Clock(locale, plan.Until, zone);
        var to = FocusSessionStr.FocusSession_To.Format(locale, ("time", time));
        var until = FocusSessionStr.FocusSession_Until.Format(locale, ("time", time));
        return (plan.Running, plan.Quiet) switch
        {
            (false, _) => [FocusSessionStr.FocusSession_WouldEnd.Format(locale, ("time", time)), to],
            (_, FocusQuiet.Refused) => [FocusSessionStr.FocusSession_UntilNotMuted.Format(locale, ("time", time)), FocusSessionStr.FocusSession_NotMuted.Text(locale)],
            (_, FocusQuiet.On) => [FocusSessionStr.FocusSession_UntilQuiet.Format(locale, ("time", time)), until, to],
            _ => [until, to],
        };
    }

    /// <summary>[S-21571] [S-21572] The facts: when it ends (or would), and do not disturb; that alone where the session leaves it as it is.</summary>
    public static IReadOnlyList<(string Label, string Value)> Facts(Locale locale, FocusSessionPlan plan, TimeZoneInfo zone)
    {
        if (plan.ByWindows)
        {
            return [];
        }

        var ends = ((plan.Running ? FocusSessionStr.FocusSession_Fact_Ends : FocusSessionStr.FocusSession_Fact_WouldEnd).Text(locale), Clock(locale, plan.Until, zone));
        return Quiet(locale, plan.Quiet) is { Length: > 0 } quiet ? [ends, (FocusSessionStr.FocusSession_Fact_Quiet.Text(locale), quiet)] : [ends];
    }

    /// <summary>[S-21572] Do not disturb in a word; a refusal is "Off", its warning beside it; nothing where the session leaves it as it is.</summary>
    public static string Quiet(Locale locale, FocusQuiet quiet) => quiet switch
    {
        FocusQuiet.On => FocusSessionStr.FocusSession_Quiet_On.Text(locale),
        FocusQuiet.Off or FocusQuiet.Refused => FocusSessionStr.FocusSession_Quiet_Off.Text(locale),
        FocusQuiet.TurnsOn => FocusSessionStr.FocusSession_Quiet_TurnsOn.Text(locale),
        _ => string.Empty,
    };

    private static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(at, zone).DateTime);
}
