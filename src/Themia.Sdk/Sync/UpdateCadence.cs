using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Sync;

/// <summary>
/// [S-3780] The host's own cadences: the kinds of online source it asks
/// itself. A provider module may add its own row ([S-6910]).
/// </summary>
public static class HostCadences
{
    /// <summary>[S-3781] Weather: never faster than open-meteo's own 15-minute cycle.</summary>
    public static readonly CadenceRow Weather = new()
    {
        Id = new("weather"), Label = Str.WidgetPrefs_Updates_Weather.Local(), Everyone = Str.WidgetPrefs_Updates_AllWeather.Local(),
        Least = 15, Default = 30, Rank = 0,
    };

    /// <summary>[S-3781] Markets (Yahoo, CoinGecko): a minute is the floor, as both quote services are unauthenticated.</summary>
    public static readonly CadenceRow Markets = new()
    {
        Id = new("markets"), Label = Str.WidgetPrefs_Updates_Markets.Local(), Everyone = Str.WidgetPrefs_Updates_AllMarkets.Local(),
        Least = 1, Default = 5, Rank = 1,
    };

    /// <summary>[S-3781] News feeds: publishers rarely post more than a few times an hour.</summary>
    public static readonly CadenceRow Feeds = new()
    {
        Id = new("feeds"), Label = Str.WidgetPrefs_Updates_Feeds.Local(), Everyone = Str.WidgetPrefs_Updates_AllFeeds.Local(),
        Least = 15, Default = 30, Rank = 2,
    };

    /// <summary>[S-3781] Mail, calendars and task lists of the signed-in accounts: mail is probed cheaply (counts only), so it may go to a minute.</summary>
    public static readonly CadenceRow Accounts = new()
    {
        Id = new("accounts"), Label = Str.WidgetPrefs_Updates_Accounts.Local(), Everyone = Str.WidgetPrefs_Updates_AllAccounts.Local(),
        Least = 1, Default = 2, Rank = 3,
    };

    /// <summary>[S-24830] This PC's own figures (the meters, their facts, the process list): in seconds, every second unless the user says less often.</summary>
    public static readonly CadenceRow System = new()
    {
        Id = new("system"), Label = Str.WidgetPrefs_Updates_System.Local(), Everyone = Str.WidgetPrefs_Updates_AllSystem.Local(),
        InSeconds = true, Least = 1, Default = 1, Rank = 4,
    };

    public static IReadOnlyList<CadenceRow> All { get; } = [Weather, Markets, Feeds, Accounts, System];
}

/// <summary>
/// [S-3780] How often each kind of online source is asked, for every widget at once. Set on the page of any
/// widget it feeds and marked there as every such widget's ([S-20660]), never one value per widget: two weather widgets
/// on one desktop asking at different rates is a setting nobody can reason about, and the services behind them are
/// shared and free.
/// <para>
/// Every row offers the same steps ([S-20662]); anything else (a hand edit) snaps to the nearest one it takes,
/// and a row without an entry follows its default. <see cref="Current"/> is what the running app
/// uses, set from the state whenever it changes; the pure overloads take the preferences, for the
/// sync and the tests.
/// </para>
/// </summary>
public static class UpdateCadence
{
    private static volatile RefreshPreferences _current = RefreshPreferences.WithDefaults();

    /// <summary>
    /// [S-20662] The one row of intervals every cadence is picked from, in minutes (owner, 2026-12-23, WR-161: "the intervalls
    /// that can be selected should be the same for all the different types").
    /// </summary>
    public static IReadOnlyList<int> Steps { get; } = [1, 2, 5, 15, 30, 60, 3 * 60, 6 * 60, 12 * 60, 24 * 60];

    /// <summary>[S-24830] The row of this PC's own figures, in seconds, up to the minute the shared ticker takes at most.</summary>
    public static IReadOnlyList<int> SecondSteps { get; } = [1, 2, 5, 10, 15, 30, 60];

    /// <summary>The steps a source takes that may be asked no more often than every <paramref name="least"/>; never none.</summary>
    /// <param name="seconds">Of <see cref="SecondSteps"/> in place of the minutes.</param>
    public static IReadOnlyList<int> From(int least, bool seconds = false)
    {
        var all = seconds ? SecondSteps : Steps;
        var steps = all.Where(s => s >= least).ToList();
        return steps.Count > 0 ? steps : [all[^1]];
    }

    /// <summary>Every cadence: the host's, then the providers' own, by rank.</summary>
    public static IReadOnlyList<CadenceRow> Rows
        => [.. HostCadences.All.Concat(ProviderCatalog.All.Select(p => p.Cadence).OfType<CadenceRow>()).OrderBy(r => r.Rank)];

    /// <summary>The preferences the running app follows. Replaced whole, never edited in place.</summary>
    public static RefreshPreferences Current
    {
        get => _current;
        set => _current = (value ?? throw new ArgumentNullException(nameof(value))).Clone();
    }

    /// <summary>The stored amount for <paramref name="row"/>, in its minutes or seconds, snapped to an offered choice; its default when none is stored.</summary>
    public static int Amount(RefreshPreferences preferences, CadenceRow row)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        ArgumentNullException.ThrowIfNull(row);

        return preferences.TryGetValue(row.Id.Value, out var stored) ? Snap(stored, row.Choices) : row.Default;
    }

    public static TimeSpan Interval(RefreshPreferences preferences, CadenceRow row)
    {
        var amount = Amount(preferences, row);
        return row.InSeconds ? TimeSpan.FromSeconds(amount) : TimeSpan.FromMinutes(amount);
    }

    /// <summary>The running app's interval for <paramref name="row"/>.</summary>
    public static TimeSpan Interval(CadenceRow row) => Interval(_current, row);

    public static void Set(RefreshPreferences preferences, CadenceRow row, int amount)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        ArgumentNullException.ThrowIfNull(row);

        preferences[row.Id.Value] = Snap(amount, row.Choices);
    }

    /// <summary>
    /// [S-3781] Every stored cadence back on an offered choice, and an entry that is no row's id
    /// dropped; each change is said. A row without an entry is not a repair: it follows its default.
    /// </summary>
    public static IReadOnlyList<string> Repair(RefreshPreferences preferences) => Repair(preferences, Rows);

    /// <summary>The repair over explicit rows (the tests' and a host without providers').</summary>
    public static IReadOnlyList<string> Repair(RefreshPreferences preferences, IReadOnlyList<CadenceRow> rows)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        ArgumentNullException.ThrowIfNull(rows);

        var repairs = new List<string>();
        foreach (var key in preferences.Keys.ToList())
        {
            if (rows.FirstOrDefault(r => string.Equals(r.Id.Value, key, StringComparison.Ordinal)) is not { } row)
            {
                repairs.Add($"refresh: '{key}' is no cadence of this build; dropped");
                preferences.Remove(key);
                continue;
            }

            var before = preferences[key];
            var after = Snap(before, row.Choices);
            if (after != before)
            {
                repairs.Add($"refresh: {row.Id} every {before} {(row.InSeconds ? "s" : "min")} is not offered; every {after}");
                preferences[key] = after;
            }
        }

        return repairs;
    }

    /// <summary>[S-20662] "Every minute", "Every 5 minutes", "Every hour", "Every 3 hours", "Every day": a cadence's words.</summary>
    public static string Every(int minutes) => Every(Strings.Current, minutes);

    /// <summary><see cref="Every(int)"/> in <paramref name="locale"/>'s words.</summary>
    public static string Every(Locale locale, int minutes) => minutes switch
    {
        1 => Strings.Get(locale, Str.Shell_Refresh_EveryMinute),
        60 => Strings.Get(locale, Str.Shell_Refresh_EveryHour),
        24 * 60 => Strings.Get(locale, Str.Alarm_EveryDay),
        _ when minutes % 60 == 0 => Strings.Plural(locale, Str.WidgetPrefs_Updates_EveryHours, minutes / 60),
        _ => Strings.Plural(locale, Str.Shell_Refresh_EveryMinutes, minutes),
    };

    /// <summary>[S-24830] A step of <paramref name="row"/> in words: "Every 5 minutes", of a row in seconds "Every second", "Every 5 seconds", "Every minute".</summary>
    public static string Every(CadenceRow row, int amount) => Every(Strings.Current, row, amount);

    /// <summary><see cref="Every(CadenceRow, int)"/> in <paramref name="locale"/>.</summary>
    public static string Every(Locale locale, CadenceRow row, int amount)
    {
        ArgumentNullException.ThrowIfNull(row);
        return !row.InSeconds ? Every(locale, amount)
            : amount == 1 ? Strings.Get(locale, Str.Shell_Refresh_EverySecond)
            : amount % 60 == 0 ? Every(locale, amount / 60)
            : Strings.Plural(locale, Str.Shell_Refresh_EverySeconds, amount);
    }

    /// <summary>The nearest offered choice; a tie goes to the slower one (kinder to the service).</summary>
    public static int Snap(int minutes, IReadOnlyList<int> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);

        var best = choices[0];
        foreach (var choice in choices)
        {
            if (Math.Abs(choice - minutes) <= Math.Abs(best - minutes))
            {
                best = choice;
            }
        }

        return best;
    }
}
