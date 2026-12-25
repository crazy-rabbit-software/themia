using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Widget.FocusSession;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-21575] What the focus session says on the timers' card ([S-21510]): the time left (its length before it runs) in the title bar, when it ends with its
/// one button under it, the time gone as the bar. While Windows' own session runs and none of Themia's, one sentence. Pure.
/// </summary>
public static class FocusSessionCard
{
    /// <summary>[S-21575] Its one button: Start or End.</summary>
    public static TimeAction Button(Locale locale, FocusSessionPlan plan, Action toggle)
        => new(plan.Running ? Glyphs.Stop : Glyphs.Play, (plan.Running ? FocusSessionStr.Panels_Focus_End : FocusSessionStr.Panels_Focus_Start).Text(locale), toggle) { Main = true, InBar = true };

    /// <summary>What the card shows.</summary>
    public static TimeShown Shown(Locale locale, FocusSessionPlan plan, TimeZoneInfo zone, Action toggle)
    {
        var names = FocusSessionWords.Names(locale);
        var line = FocusSessionWords.Context(locale, plan, zone);

        // [S-21574] Windows gives its session no end: that it is on is all there is to say, and nothing to press.
        return plan.ByWindows ? new TimeShown { Names = names, Line = line, Mark = Glyphs.Bullseye, Tooltip = line[0] } : new TimeShown
        {
            Names = names,
            Figure = LocaleFormat.Digits(locale, FocusSessionRules.Clock(plan.Left)),
            Widest = Widest(plan),
            Role = plan.Running ? ColourRole.TextPrimary : ColourRole.TextSecondary,
            Short = [ShortSpan.Two(locale, plan.Left), ShortSpan.One(locale, plan.Left)],
            Line = line,
            Warning = plan is { Running: true, Quiet: FocusQuiet.Refused } ? Glyphs.Warning : null,
            Actions = [Button(locale, plan, toggle)],
            Bar = TimeBar.Of(plan.Running ? plan.Gone : 0),
        };
    }

    /// <summary>[S-21575] The widest the time gets as it runs down from its length: "88:88", "8:88:88" from an hour.</summary>
    public static string Widest(FocusSessionPlan plan) => plan.Length >= TimeSpan.FromHours(1) ? "8:88:88" : "88:88";
}
