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
            ? new PressNames([
                new PressName(label),
                .. Way(locale, Str.WidgetsC_Power_Tile_ScreenOff, 0, brief: true),
                .. Way(locale, Str.WidgetsC_Power_Small_ScreenOff, 1),
            ])
            : new PressNames(label);
        var consequence = Consequence(locale, action) with { Rows = Rows(locale, action, feeds) };
        return look switch
        {
            // [S-21064] The first click is asked for again, in the words the box holds; what the second one does stays under it.
            PowerLook.Armed => new PressCard(
                new PressNames([
                    new PressName(PowerActionRules.ArmedLabel(locale, action)),
                    new PressName(Strings.Get(locale, Str.WidgetsC_Power_ClickAgain), 0, Brief: true, Tail: StringCatalog.Raw(locale, Str.WidgetsC_Power_ToAction) is null
                        ? label
                        : Strings.Format(locale, Str.WidgetsC_Power_ToAction, ("action", PowerActionRules.Verb(locale, action)))),
                    new PressName(Strings.Get(locale, Str.WidgetsC_Power_ClickAgain), 1),
                    new PressName(Strings.Get(locale, Str.WidgetsC_Power_Again), 2),
                ]),
                consequence with { Words = [.. consequence.Words.Skip(consequence.Brief)], Brief = 0 },
                Runs: true),
            PowerLook.Running => new PressCard(names, new CardFacts([new(Strings.Get(locale, Str.WidgetsC_Power_Working))], 0, consequence.Rows)),
            PowerLook.Failed => new PressCard(
                new PressNames([
                    new PressName(PowerActionRules.FailureTitle(locale, action)),
                    .. names.Ways.Select(w => w with { Rank = w.Rank + 1 }),
                    .. Way(locale, Str.WidgetsC_Power_FailedShort, 3),
                ]),
                CardFacts.Of(PowerActionRules.FailureReason(locale, outcome) ?? string.Empty, PowerActionRules.ShortReasons(locale, outcome)) with { Rows = consequence.Rows }),
            PowerLook.Unavailable => new PressCard(
                names,
                CardFacts.Of(Strings.Get(locale, Str.WidgetsC_Power_HibernateUnavailable), Strings.Get(locale, Str.WidgetsC_Power_OffHere), StringCatalog.Raw(locale, Str.WidgetsC_Power_OffHereShort))),
            _ => new PressCard(names, consequence),
        };
    }

    /// <summary>A way to say the card's name, where the language has the words.</summary>
    private static IEnumerable<PressName> Way(Locale locale, Str words, int rank, bool brief = false)
        => StringCatalog.Raw(locale, words) is { } text ? [new PressName(text, rank, Brief: brief)] : [];

    /// <summary>[S-24071] What the action does to the apps and the PC, in a few words, for an icon's tip: "Closes all apps".</summary>
    public static string Effect(Locale locale, PowerAction action) => Strings.Get(locale, Effects(action).Brief);

    /// <summary>[S-21062] What a press does to the apps and the PC, whole and in fewer words.</summary>
    private static CardFacts Consequence(Locale locale, PowerAction action)
    {
        var (longFact, brief, least) = Effects(action);
        return CardFacts.Of(Strings.Get(locale, longFact), Strings.Get(locale, brief), StringCatalog.Raw(locale, least));
    }

    private static (Str Long, Str Brief, Str Least) Effects(PowerAction action) => action switch
    {
        PowerAction.Shutdown or PowerAction.Restart or PowerAction.SignOut => (Str.WidgetsC_Power_ClosesAllLong, Str.WidgetsC_Power_ClosesAll, Str.WidgetsC_Power_ClosesAllShort),
        PowerAction.Sleep => (Str.WidgetsC_Power_SleepLong, Str.WidgetsC_Power_StaysOpen, Str.WidgetsC_Power_StaysOpenShort),
        PowerAction.Hibernate => (Str.WidgetsC_Power_SavesLong, Str.WidgetsC_Power_Saves, Str.WidgetsC_Power_SavesShort),
        PowerAction.ScreenOff => (Str.WidgetsC_Power_KeyLong, Str.WidgetsC_Power_Key, Str.WidgetsC_Power_KeyShort),
        _ => (Str.WidgetsC_Power_LockLong, Str.WidgetsC_Power_StaysOpen, Str.WidgetsC_Power_StaysOpenShort),
    };

    private static List<FactRow> Rows(Locale locale, PowerAction action, PowerFeeds feeds)
    {
        var rows = new List<FactRow>(2);
        if (NeedsPlaying(action) && feeds.Playing is { Count: > 0 } playing)
        {
            var (name, shorter) = action is PowerAction.Lock or PowerAction.ScreenOff
                ? (Str.WidgetsC_Power_KeepsPlaying, new[] { Str.WidgetsC_Power_KeepsPlayingShort })
                : (Str.WidgetsC_Power_StopsPlaying, [Str.WidgetsC_Power_StopsPlayingShort, Str.WidgetsC_Power_StopsPlayingLeast]);
            rows.Add(new FactRow(Strings.Get(locale, name), [.. playing.Select(FactValue.Plain)]) { Shorter = [.. shorter.Select(s => StringCatalog.Raw(locale, s)).OfType<string>()] });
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
