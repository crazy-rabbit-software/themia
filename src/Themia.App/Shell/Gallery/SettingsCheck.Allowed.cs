#if DEBUG
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk;
using Themia.Sdk.Samples;

namespace Themia.App.Shell.Gallery;

internal static partial class SettingsCheck
{
    /// <summary>A setting that may draw nothing on the sample, and why.</summary>
    /// <param name="Kinds">The kinds it is about, by id; empty for all.</param>
    /// <param name="Setting">The setting's path on the page begins with this.</param>
    private sealed record Allowance(string[] Kinds, string Setting, string Why)
    {
        public bool Covers(WidgetId kind, string setting)
            => setting.StartsWith(Setting, StringComparison.Ordinal) && (Kinds.Length == 0 || Kinds.Contains(kind.Value, StringComparer.Ordinal));
    }

    /// <summary>[S-24285] What a setting does beside drawing, each with the test that proves it. Keep it short: a setting that does nothing is not offered.</summary>
    private static readonly Allowance[] Allowed =
    [
        new([], "refresh", "how often the data is read, no look (RefreshLineTests)"),
        new([], FormatLines.Clock, "one value for every widget, not a card's own: tried on the page of the app's settings (LookAsync)"),
        new([], FormatLines.WeekStart, "one value for every widget, not a card's own: tried on the page of the app's settings (LookAsync)"),
        new([], FormatLines.Temperature, "one value for every widget, not a card's own: tried on the page of the app's settings (LookAsync)"),
        new(["alarm"], "Sound", "what rings (RingtoneTests)"),
        new(["alarm"], "Volume", "how loud it rings (RingtoneTests.S1462)"),
        new(["alarm"], "Snooze for", "when it rings again (AlarmTests.S4625)"),
        new(["focusSession"], "Turn on do not disturb", "Windows' own switch (WindowsPanelsTests, FocusQuietHold)"),
        new(["clipboard"], "Entries", "how many are kept, more than the sample copies (ClipboardHistoryTests)"),
        new(["desktopItem", "folder", "fileQuery", "recentFiles", "apps"], "Always open with one click", "which click opens (DesktopCommandsTests.S21763, FolderPressTests.S4121, AppsTests.S24891)"),
        new(["fileQuery"], "Include subfolders", "what is searched; the sample searches nothing (FileQueryServiceTests.S20263)"),
        new(["fileQuery"], "Show hidden items", "what is searched; the sample searches nothing (FileQueryServiceTests.S20263)"),
        new(["folder"], "Show hidden items", "which of the folder's files are listed; the sample hides none (FolderRulesTests)"),
        new(["pomodoro"], "Alarm sound", "what rings at a phase's end (RingtoneTests)"),
        new(["pomodoro"], "Alarm volume", "how loud it rings (RingtoneTests.S1462)"),
        new(["pingAnswered", "pingLoss"], "Host", "what is asked; the sample's answers are given (PingMetricTests.S14650)"),
        new(["stock"], "Timeframe", "which days are asked for; the sample's day is given (StockFactsTests.S21103)"),
        new(["stock"], "Extended hours", "whether the hours round the market's are asked for (StockTests.S1308)"),
        new(["music"], "Hide when idle", "whether the widget is on the desktop at all, a sample is never idle (MusicParityTests)"),
        new(["gallery"], "Include subfolders", "which pictures are found; the sample's are given (GalleryMemoryTests.S3410)"),
        new(["gallery"], "Shuffle", "the order they come in; the sample keeps one (ImageFilesTests.S304, GalleryMemoryTests.S3412)"),
        new(["gallery"], "Slide time", "how long one stays (GalleryLayoutTests.S1620)"),
        new(["fence"], "New items", "which new files it takes from the desktop (DesktopFencesTests, FenceRulesTests)"),
        new(["fence"], "More rules", "which files it takes from the desktop (FenceRuleTests, FenceSortingTests)"),
        new(["fence"], "Sort by", "the order of the desktop's own icons in it (DesktopSortTests)"),
        new(["fence"], "Shows", "what of this PC's files it holds; the sample's are given (FenceSourceTests)"),
        new(["fence"], "Which items", "what of this PC's files it holds (FenceSourceTests, FenceRulesTests)"),
        new(["fence"], "Look in", "what of this PC's files it holds (FenceSourceTests)"),
        new(["fence"], "Changed", "what of this PC's files it holds (FenceSourceTests)"),
        new(["fence"], "At most", "what of this PC's files it holds (FenceSourceTests)"),
        // On the week's first day a week from today is the same seven days.
        .. CalendarDays.StartOfWeek(SampleDay.Today, RegionFormat.Current.WeekStart) == SampleDay.Today
            ? (Allowance[])[new(["calendarStrip", "calendarWeek"], "Starts on", "the same week today, the first day of it (CalendarKindsTests)")] : [],
        new(["fence"], "Show on every view", "which views it stands on, not how it looks (EveryViewFenceTests, --check desk-files --part views)"),
        new(["viewSwitcher"], "Show on every view", "which views it stands on, not how it looks (EveryViewTests, --check switch --widget)"),
    ];

    /// <summary>[S-24285] The same of the app's own settings.</summary>
    private static readonly (string Setting, string Why)[] LookAllowed =
    [
        ("motion/animations", "what moves, and a still card moves nothing (--check still-parts)"),
        ("motion/smoothGraphs", "how a graph goes from one reading to the next (--check smooth-graph)"),
        ("motion/startup", "the cards' way in (MotionTests, --render motion)"),
        ("motion/unlock", "the cards' way in (MotionTests, --render motion)"),
        ("motion/transition", "the way from view to view (--check switch)"),
        (FormatLines.Temperature, "which scale the service is asked in; the sample's degrees are given (SyncHousekeepingTests, FormatLinesTests)"),
        ("appearance/more/fade", "how a widget nobody uses fades, after seconds, and these are used (IdleFadeTests, --check fade)"),
    ];
}
#endif
