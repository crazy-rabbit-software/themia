using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Timers;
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

/// <summary>
/// [S-21570]..[S-21574] What the focus session's card says: when it ends, what do not disturb does. A running session's length is its own (it may come from another widget), never this card's setting.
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
            return [FocusSessionStr.Panels_Focus_Windows.Text(locale), FocusSessionStr.FocusSession_WindowsShort.Text(locale)];
        }

        var time = Clock(locale, plan.Until, zone);
        var until = FocusSessionStr.FocusSession_Until.Format(locale, ("time", TimeWords.Bare(time)));
        return (plan.Running, plan.Quiet) switch
        {
            (false, _) => [FocusSessionStr.FocusSession_WouldEnd.Format(locale, ("time", time)), until],
            (_, FocusQuiet.Refused) => [FocusSessionStr.FocusSession_UntilNotMuted.Format(locale, ("time", time)), FocusSessionStr.FocusSession_NotMuted.Text(locale)],
            _ => [FocusSessionStr.FocusSession_Ends.Format(locale, ("time", time)), until],
        };
    }

    private static string Clock(Locale locale, DateTimeOffset at, TimeZoneInfo zone)
        => LocaleFormat.Time(locale, TimeZoneInfo.ConvertTime(at, zone).DateTime);
}
