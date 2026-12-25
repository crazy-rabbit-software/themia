using Themia.App.Services;
using Themia.Sdk;
using Themia.Sdk.Samples;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// The sample day ([S-11850], [S-1917], [S-2056]): a fixed month of sample usage to the sample moment — ten apps, quieter weekends, the morning so far today — so
/// <c>--render widget screenTime --state sample</c> draws what a month of tracking would. <c>hovered</c> and <c>selected</c> light an app
/// through the render's one board ([S-3300]), so every card on the page shows the link.
/// <c>packaged</c> lists the packaged (Store) apps running on this machine by their real executables,
/// so their icons go through the one icon path ([S-3960]) as a tracked app's do; <c>windows</c> is Windows' own programs, the same on every PC. <c>12m</c>, <c>23h59m</c> and <c>168h</c> use every
/// day that long (the last whole days, so a week of 168 hours): a card drawn by the longest words ([S-22651]) looks alike in all.
/// </summary>
public sealed class SampleScreenTime : IScreenTimeSource
{
    public const string HoveredApp = "code";
    public const string SelectedApp = "edge";

    private static readonly (string Key, string Name, int Minutes, string? Path)[] SampleApps =
    [
        ("code", "Visual Studio Code", 95, null),
        ("edge", "Microsoft Edge", 45, null),
        ("teams", "Microsoft Teams", 40, null),
        ("outlook", "Outlook", 30, null),
        ("figma", "Figma", 22, null),
        ("spotify", "Spotify", 15, null),
        ("explorer", "File Explorer", 12, null),
        ("slack", "Slack", 9, null),
        ("terminal", "Windows Terminal", 7, null),
        ("discord", "Discord", 4, null),
    ];

    private readonly (string Key, string Name, int Minutes, string? Path)[] _apps;

    private readonly ScreenTimePreferences _preferences;

    private readonly LocalDay? _today;

    /// <summary>What every day was used, in seconds; null: the sample's own amounts.</summary>
    private readonly long? _even;

    /// <summary>The sample history up to <paramref name="today"/>, the sample day where none is given: its amounts differ from day to day.</summary>
    public SampleScreenTime(string state = "sample", LocalDay? today = null)
    {
        _today = today;
        _even = state switch { "12m" => 12 * 60, "23h59m" => ScreenTimeRules.FullDay, "168h" => 24 * 3600, _ => null };

        // [S-11501] "empty": a recording with nothing in the window, for the chart's empty face.
        _apps = state == "packaged" ? RunningPackagedApps() : state == "windows" ? WindowsApps() : state == "empty" ? [] : SampleApps;

        _preferences = new ScreenTimePreferences();
    }

    public static IReadOnlyList<string> States { get; } = ["sample", "hovered", "selected", "packaged", "windows", "12m", "23h59m", "168h"];

    /// <summary>[S-2050] The sample day.</summary>
    public LocalDay Today => _today ?? LocalDay.From(SampleDay.Now);

    public ScreenTimePreferences Preferences => _preferences;

    public event Action? Changed
    {
        add { }
        remove { }
    }

    public void SetPreferences(ScreenTimePreferences preferences)
    {
        // ignore: a render's sample history is fixed
    }

    public string? ColourOf(string app) => _apps.Any(a => a.Key == app && a.Path is null) ? SampleAppColours.Of(app) : null;

    public ScreenTimeDay Day(string? date) => DayOf(date is not null && LocalDay.TryParse(date, out var day) ? day : Today);

    public IReadOnlyList<ScreenTimeDay> Range(int days)
        => [.. Enumerable.Range(0, Math.Max(0, days)).Select(back => DayOf(Today.AddDays(back - days + 1)))];

    /// <summary>One day: the same apps every day, scaled by a weekday factor and a little drift per app, so bars differ.</summary>
    private ScreenTimeDay DayOf(LocalDay day)
    {
        var offset = day.DaysUntil(Today);
        var weekend = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

        // Today is the morning so far (since half past eight): about a third of a day's use.
        var scale = offset == 0 ? 0.42 : (weekend ? 0.35 : 1.0) * (0.75 + (0.25 * Math.Abs(Math.Sin(offset * 1.7))));

        List<ScreenTimeApp> apps = [.. _apps.Select((app, i) => new ScreenTimeApp(
            app.Key,
            app.Name,
            (long)(app.Minutes * 60 * scale * (0.8 + (0.4 * Math.Abs(Math.Cos((offset + i) * 0.9))))),
            app.Path))];

        if (_even is { } even && apps.Sum(a => a.Seconds) is > 0 and var sum)
        {
            // The same shares of a day this long; what rounding leaves is the first app's.
            apps = [.. apps.Select(a => a with { Seconds = a.Seconds * even / sum })];
            apps[0] = apps[0] with { Seconds = apps[0].Seconds + even - apps.Sum(a => a.Seconds) };
        }

        return new ScreenTimeDay(day.Key, apps.Sum(a => a.Seconds), apps, 40);
    }

    /// <summary>[S-22691] Programs every Windows has, for their icons' colours.</summary>
    private static (string Key, string Name, int Minutes, string? Path)[] WindowsApps()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
        return
        [
            ("explorer", "File Explorer", 95, Path.Combine(windows, "explorer.exe")),
            ("taskmgr", "Task Manager", 45, Path.Combine(system, "Taskmgr.exe")),
            ("mstsc", "Remote Desktop", 40, Path.Combine(system, "mstsc.exe")),
            ("regedit", "Registry Editor", 30, Path.Combine(windows, "regedit.exe")),
            ("notepad", "Notepad", 22, Path.Combine(windows, "notepad.exe")),
            ("cmd", "Command Prompt", 15, Path.Combine(system, "cmd.exe")),
            ("charmap", "Character Map", 12, Path.Combine(system, "charmap.exe")),
            ("cleanmgr", "Disk Cleanup", 9, Path.Combine(system, "cleanmgr.exe")),
            ("perfmon", "Performance Monitor", 7, Path.Combine(system, "perfmon.exe")),
            ("calc", "Calculator", 4, Path.Combine(system, "calc.exe")),
        ];
    }

    /// <summary>
    /// The packaged apps running now (their executables under WindowsApps, read the way the tracker
    /// reads a foreground app's), one per executable, and Explorer as an unpackaged one beside them.
    /// </summary>
    private static (string Key, string Name, int Minutes, string? Path)[] RunningPackagedApps()
    {
        var found = new List<(string, string, int, string?)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var processes = System.Diagnostics.Process.GetProcesses();

        try
        {
            foreach (var process in processes)
            {
                if (ProcessPaths.ExePath((uint)process.Id) is not { } path
                    || PackagedApps.PackageOf(path) is null
                    || AppNames.ExeStem(path) is not { } stem
                    || !seen.Add(stem))
                {
                    continue;
                }

                found.Add((stem.ToLowerInvariant(), ProcessPaths.DisplayName(path) ?? stem, 0, path));
            }
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }

        // The apps a person uses first (WhatsApp, whose executable has no icon, leads), then the rest.
        string[] first = ["whatsapp.root", "spotify", "olk", "claude", "calculatorapp", "video.ui"];
        var chosen = found
            .OrderBy(app => Array.IndexOf(first, app.Item1) is var at and >= 0 ? at : first.Length)
            .ThenBy(app => app.Item1, StringComparer.Ordinal)
            .Take(7)
            .Select((app, i) => (app.Item1, app.Item2, 120 - (i * 15), app.Item4))
            .ToList();

        var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
        chosen.Add(("explorer", "File Explorer", 10, explorer));
        return [.. chosen];
    }
}
