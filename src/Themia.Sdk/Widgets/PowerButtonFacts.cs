using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Cards;

namespace Themia.Core.Widgets;

/// <summary>[S-21062] What a power button shows.</summary>
public enum PowerLook
{
    Rest = 0,

    /// <summary>The first click is in: the next one runs it.</summary>
    Armed = 1,

    /// <summary>The action is on its way; a press does nothing.</summary>
    Running = 2,

    /// <summary>The last run failed, and why.</summary>
    Failed = 3,

    /// <summary>This PC cannot.</summary>
    Unavailable = 4,
}

/// <summary>[S-21063] What the host's feeds last read, for the rows. Null: not asked for, or nothing to say; its row is then left out.</summary>
/// <param name="Playing">What plays now, the ways to say it (<see cref="PlayingApps.Says"/>).</param>
public sealed record PowerFeeds(BatteryPower? Battery = null, TimeSpan? Uptime = null, IReadOnlyList<string>? Playing = null)
{
    public static PowerFeeds None { get; } = new();
}

/// <summary>
/// [S-21062] [S-21063] What a power button's card says in each state: its names, the consequence of a press short and long, and the
/// rows of a larger card. Pure.
/// </summary>
public static class PowerButtonFacts
{
    /// <summary>Which feeds an action's rows come from.</summary>
    public static bool NeedsBattery(PowerAction action) => action is PowerAction.Sleep or PowerAction.Hibernate;

    public static bool NeedsPlaying(PowerAction action) => !NeedsBattery(action);

    public static bool NeedsUptime(PowerAction action) => action is PowerAction.Shutdown or PowerAction.Restart;

    /// <summary>[S-21062] What a button shows now: that it cannot before anything else, then what is on its way.</summary>
    public static PowerLook Look(PowerButton button, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(button);
        return !button.Available ? PowerLook.Unavailable
            : button.Running ? PowerLook.Running
            : button.IsArmed(now) ? PowerLook.Armed
            : button.Outcome.Succeeded ? PowerLook.Rest
            : PowerLook.Failed;
    }

    /// <summary>The card of <paramref name="action"/> in <paramref name="look"/>; <paramref name="outcome"/> is the failed run's.</summary>
    public static PressCard Card(Locale locale, PowerAction action, PowerLook look, PowerOutcome outcome, PowerFeeds feeds)
    {
        ArgumentNullException.ThrowIfNull(feeds);
        var label = PowerActionRules.Label(locale, action);
        var names = action == PowerAction.ScreenOff
            ? new PressNames(label, StringCatalog.Raw(locale, Str.WidgetsC_Power_Tile_ScreenOff), StringCatalog.Raw(locale, Str.WidgetsC_Power_Small_ScreenOff))
            : new PressNames(label);
        var (shortFact, longFact) = Consequence(locale, action);
        var rows = Rows(locale, action, feeds);
        return look switch
        {
            // [S-21064] The first click is asked for again, in the words the box holds; what the second one does stays under it.
            PowerLook.Armed => new PressCard(
                new PressNames(PowerActionRules.ArmedLabel(locale, action), Strings.Get(locale, Str.WidgetsC_Power_ClickAgain), Strings.Get(locale, Str.WidgetsC_Power_Again))
                {
                    TileFact = StringCatalog.Raw(locale, Str.WidgetsC_Power_ToAction) is null
                        ? label
                        : Strings.Format(locale, Str.WidgetsC_Power_ToAction, ("action", PowerActionRules.Verb(locale, action))),
                },
                new CardFacts(shortFact, shortFact, rows),
                Disc: false,
                WordFirst: true,
                Runs: true),
            PowerLook.Running => new PressCard(names, CardFacts.Of(Strings.Get(locale, Str.WidgetsC_Power_Working)), Disc: false, WordFirst: true),
            PowerLook.Failed => new PressCard(
                new PressNames(PowerActionRules.FailureTitle(locale, action), names.Tile ?? names.Name, names.Small),
                CardFacts.Of(PowerActionRules.ShortReason(locale, outcome), PowerActionRules.FailureReason(locale, outcome) ?? string.Empty) with { Rows = rows },
                Disc: false),
            PowerLook.Unavailable => new PressCard(
                names,
                CardFacts.Of(Strings.Get(locale, Str.WidgetsC_Power_OffHere), Strings.Get(locale, Str.WidgetsC_Power_HibernateUnavailable)),
                Disc: false,
                WordFirst: true),
            _ => new PressCard(names, new CardFacts(shortFact, longFact, rows), Disc: false, WordFirst: true),
        };
    }

    /// <summary>[S-21062] What a press does to the apps and the PC, short and long.</summary>
    private static (string Short, string Long) Consequence(Locale locale, PowerAction action)
    {
        var (shortFact, longFact) = action switch
        {
            PowerAction.Shutdown or PowerAction.Restart or PowerAction.SignOut => (Str.WidgetsC_Power_ClosesAll, Str.WidgetsC_Power_ClosesAllLong),
            PowerAction.Sleep => (Str.WidgetsC_Power_StaysOpen, Str.WidgetsC_Power_SleepLong),
            PowerAction.Hibernate => (Str.WidgetsC_Power_Saves, Str.WidgetsC_Power_SavesLong),
            PowerAction.ScreenOff => (Str.WidgetsC_Power_Key, Str.WidgetsC_Power_KeyLong),
            _ => (Str.WidgetsC_Power_StaysOpen, Str.WidgetsC_Power_LockLong),
        };
        return (Strings.Get(locale, shortFact), Strings.Get(locale, longFact));
    }

    private static List<FactRow> Rows(Locale locale, PowerAction action, PowerFeeds feeds)
    {
        var rows = new List<FactRow>(2);
        if (NeedsPlaying(action) && feeds.Playing is { Count: > 0 } playing)
        {
            var name = action is PowerAction.Lock or PowerAction.ScreenOff ? Str.WidgetsC_Power_KeepsPlaying : Str.WidgetsC_Power_StopsPlaying;
            rows.Add(new FactRow(Strings.Get(locale, name), [.. playing.Select(FactValue.Plain)]));
        }

        if (NeedsUptime(action) && feeds.Uptime is { } up)
        {
            rows.Add(new FactRow(Strings.Get(locale, Str.WidgetsC_Power_RunningFor), FactValue.Plain(Formatting.Duration(locale, up, 2))));
        }

        if (NeedsBattery(action) && feeds.Battery is { HasBattery: true, Percent: { } percent } battery)
        {
            var share = LocaleFormat.Percent(locale, percent);
            var name = Strings.Get(locale, Str.WidgetsC_Power_Battery);
            if (battery.Remaining is { } left)
            {
                var time = Formatting.Duration(locale, left);
                rows.Add(new FactRow(name, FactValue.Of(Strings.Format(locale, Str.WidgetsC_Power_BatteryLeft, ("percent", share), ("time", time)), share, time), FactValue.Figure(share)));
            }
            else
            {
                rows.Add(new FactRow(name, FactValue.Figure(share)));
            }
        }

        return rows;
    }
}
