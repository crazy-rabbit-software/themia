using System.Reflection;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-3592] The ownership guard over every widget's menu (Karpo's
/// <c>ConfigCoverageTests.NoSettingIsSetAtTwoLevels</c>, the widgets' half; the bar menus' half is
/// Core's <c>SettingsMenuTests.S3592_</c>): no widget's lines offer a setting under the words of one
/// the bar's pages (General, Display, Views) or the card's own rows (Style, Header, the Appearance
/// foot) set, nor links to one (a widget just follows it; its only link rows lead to an account); and no widget's config carries a field of a type only
/// a higher level owns or every widget shares (a temperature scale, a clock, a week start, a cadence, a theme, a language).
/// [S-24373] What is one value for all widgets, a format or a cadence, is set on their own pages, marked so, and on none of the bar's.
/// </summary>

public sealed partial class SettingOwnershipTests
{
    /// <summary>A settings host that reaches nothing: enough to build the settings' lines and read their words.</summary>
    private sealed class QuietSettingsHost : ISettingsMenuHost, ILicenceMenuHost, IBackupMenuHost, IAboutMenuHost
    {
        public AppState State { get; } = AppState.CreateDefault();

        public void Mutate(Action<AppState> change, bool relayout = true) => change(State);

        public AutostartStatus? Startup => null;

        public void SetStartup(bool on)
        {
            // ignore: nothing is asked of Windows here.
        }

        public bool WindowsOpensOnOneClick { get; init; }

        public bool PeekKeyTaken { get; init; }

        public void Browse(bool folder, Action<string> chosen)
        {
            // ignore: nothing is picked here.
        }

        public bool Suspended => false;

        public bool AnimationsEnabled => true;

        public void ReplayIntro(IntroMode mode)
        {
            // ignore: nothing plays here.
        }

        public Locale WindowsLanguage => Locale.En;

        public bool WindowsDark => false;

        public void SetLanguage(AppLanguage language) => State.Preferences.Language = language;

        public IAccountsMenuHost? Accounts => null;

        public ILicenceMenuHost Licence => this;

        public IBackupMenuHost Backup => this;

        public IAboutMenuHost About => this;

        public SettingsOutcomes Outcomes { get; } = new();

        public void Confirm(SettingsConfirm confirm)
        {
            // ignore: nothing is run here.
        }

        public LicenseStatus Status { get; } = new(LicenseTier.Unrestricted, LicenseBasis.DeveloperBuild);

        public bool CanPurchase => false;

        public string? Price => null;

        public string? Refusal => null;

        public void Purchase()
        {
            // ignore: nothing is bought here.
        }

        public void Restore()
        {
            // ignore: nothing is restored here.
        }

        public void Export()
        {
            // ignore: nothing is written here.
        }

        public void Import()
        {
            // ignore: nothing is read here.
        }

        public void AskReset()
        {
            // ignore: nothing is reset here.
        }

        public IReadOnlyList<Themia.Core.Storage.LayoutBackup> Kept => [];

        public void BackUpNow()
        {
            // ignore: nothing is saved here.
        }

        public void AskRestore(Themia.Core.Storage.LayoutBackup backup)
        {
            // ignore: nothing is restored here.
        }

        public string Version => "1.0.0";

        public string Runtime => ".NET";

        public void Open(Uri page)
        {
            // ignore: nothing is opened here.
        }

        public void AskUninstall()
        {
            // ignore: nothing is uninstalled here.
        }
    }

    private sealed class QuietDisplayHost(AppState state) : IDisplayMenuHost
    {
        public AppState State { get; } = state;

        public string DisplayId => "a";

        public IReadOnlyList<MenuDisplay> Displays { get; } =
        [
            new("a", "Screen a", "Screen a — 1920 × 1080", new DisplayInfo("a", true, new Core.Geometry.DeviceRect(0, 0, 1920, 1080), new Core.Geometry.DeviceRect(0, 0, 1920, 1040), true)),
        ];

        public void Mutate(Action<AppState> change, bool relayout = true) => change(State);

        public bool SetEnabled(string displayId, bool on) => false;

        public void SetScale(string displayId, double scale) => State.MonitorScales[displayId] = scale;

        public void Show(string displayId, string viewId) => State.ShowViewOn(displayId, viewId);
    }

    private sealed class QuietViewsHost(AppState state) : IViewsMenuHost
    {
        public AppState State { get; } = state;

        public string DisplayId => "a";

        public IReadOnlyList<MenuDisplay> Displays { get; } = [];

        public void Mutate(Action<AppState> change, bool relayout = true) => change(State);

        public void Show(string viewId)
        {
            // ignore: a command.
        }

        public void PickImage(Action<string> chosen) => chosen(@"C:\Pictures\Sea.jpg");

        public bool ImageUnusable(string path) => false;

        public void Add()
        {
            // ignore: a command.
        }

        public void Duplicate(string viewId)
        {
            // ignore: a command.
        }

        public void Delete(string viewId)
        {
            // ignore: a command.
        }

        public void Reorder(string viewId, string targetId)
        {
            // ignore: a command.
        }
    }

    /// <summary>[S-2306] Every page of the edit bar.</summary>
    private static IEnumerable<SettingsLine> PageLines()
    {
        var settings = new QuietSettingsHost();
        return new[]
        {
            SettingsPages.General(settings), SettingsPages.Accounts(settings), SettingsPages.Appearance(settings),
            SettingsPages.Display(new QuietDisplayHost(settings.State)), SettingsPages.Views(new QuietViewsHost(settings.State)),
        }.SelectMany(p => p.Sections).SelectMany(s => s.Lines);
    }

    /// <summary>The words of every setting the bar's menus and the card's own rows set: what a widget's line may not be called.</summary>
    private static HashSet<string> OwnedWords()
    {
        var words = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        void Walk(IReadOnlyList<SettingsLine> lines)
        {
            foreach (var line in lines)
            {
                switch (line)
                {
                    case SettingsSubmenu submenu:
                        Walk(submenu.Lines);
                        break;
                    case SettingsChoice choice:
                        words.Add(choice.Text);
                        break;
                    case SettingsToggle t:
                        words.Add(t.Text);
                        break;
                    case SettingsSlider or SettingsSteps or SettingsMoment or SettingsDuration:
                        words.Add(line.Text);
                        break;
                    case SettingsColour c:
                        words.Add(c.Text);
                        break;
                    case SettingsFill f:
                        words.Add(f.Text);
                        break;
                    case SettingsFont f:
                        words.Add(f.Text);
                        break;
                }
            }
        }

        Walk([.. PageLines()]);

        // The card's own rows ([S-3735], [S-3739]): Style, Header and the Appearance foot.
        words.UnionWith(
        [
            Str.Styles_Label.Text(),
            Str.Widget_Align_Label.Text(), Str.Shell_Items_Background.Text(), Str.Shell_Items_Text.Text(), Str.Shell_Fill_Image.Text(),
            Str.Widget_Scale_Label.Text(), Str.Settings_Section_Appearance.Text(),
        ]);
        return words;
    }

    /// <summary>What a widget's line sets under: a switch, a choice, a colour, a slider or a line of text by its words; links, notes and commands set nothing.</summary>
    private static IEnumerable<(string Words, string Where)> SettingLines(IEnumerable<SettingsLine> lines, string where)
    {
        foreach (var line in lines)
        {
            if (line.IsSeparator || line.Note || line.LinkTo is not null)
            {
                continue;
            }

            var choice = line is SettingsChoice;
            if (choice || line is SettingsToggle or SettingsColour or SettingsFill or SettingsSlider or SettingsSteps or SettingsMoment or SettingsDuration or SettingsAsk || line.Asks)
            {
                yield return (line.Text, where + " › " + line.Text);
            }

            if (!choice && line.Children is { } children)
            {
                foreach (var below in SettingLines(children, where + " › " + line.Text))
                {
                    yield return below;
                }
            }
        }
    }

    /// <summary>
    /// [S-3592] A widget's own setting under words a higher level uses too, each for its reason: it is
    /// the widget's own and only shares a word (a focus session's Length is the session's, never an
    /// animation's, settings › Appearance › Motion's; [S-9602] a Header widget's Title is the words it shows, never a page's
    /// title; [S-16501] Now playing's Title and Length are the track's title and its length, elements of its face it shows or hides;
    /// [S-24610] a View switcher's Labels are its own card's, the view bar's are its display's).
    /// No widget has a Size of its own ([S-2449] retired: its size is its card's).
    /// </summary>
    private static readonly (string Kind, string Words)[] OwnWords = [("focusSession", "Length"), ("header", "Title"), ("music", "Title"), ("music", "Length"), ("viewSwitcher", "Labels")];

    /// <summary>
    /// The kinds whose menus read a list only the running host installs (the displays with a brightness,
    /// the drives, the graphics adapters, the app-layout editor a new desktop icon's Target offers): built with
    /// stand-ins by their own menu tests.
    /// </summary>
    private static readonly string[] NeedsTheHost = ["brightness", "desktopItem", "disk", "diskRead", "diskWrite", "drive", "driveCapacity", "driveFileSystem", "driveFree", "driveType", "driveUsed", "drives", "gpu", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature"];

    [Fact]
    public void S3592_no_widget_sets_what_a_higher_level_owns_nor_links_to_it()
    {
        var owned = OwnedWords();
        var found = new List<string>();
        var links = new List<string>();
        var unbuilt = new List<string>();
        var unmarked = new List<string>();
        var seen = 0;
        foreach (var module in ModuleRegistry.Widgets)
        {
            var kind = module.Descriptor.Id.Value;
            var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
            try
            {
                var config = module.Descriptor.CreateDefault();
                module.MenuLines(menu, config);
                HostLines.Add(menu, config);
            }
            catch (InvalidOperationException) when (NeedsTheHost.Contains(kind))
            {
                unbuilt.Add(kind);
                continue;
            }

            // [S-3749] A widget just follows what a higher level sets: its only link rows lead where the user must go to do something (an account).
            links.AddRange(Links(menu.StyleLines.Concat(menu.Lines)).Where(l => l.LinkTo != Str.Shell_Settings_Nav_Accounts.Text()).Select(l => kind + " › " + l.Text));

            // [S-20661] What is stored once for all is marked so, and nothing else is.
            unmarked.AddRange(menu.StyleLines.Concat(menu.Lines)
                .Where(l => SharedSettings.Find(l.Shares) is { } shared && shared.OneForAll != (l.ForAll is { Length: > 0 })).Select(l => kind + " › " + l.Text));

            // [S-24373] What one of them sets for all is no page's of the bar as well.
            found.AddRange(menu.StyleLines.Concat(menu.Lines).Where(l => l.ForAll is not null && owned.Contains(l.Text)).Select(l => kind + " › " + l.Text + " (for all)"));

            foreach (var (words, where) in SettingLines(menu.StyleLines.Concat(menu.Lines), kind))
            {
                seen++;
                if (owned.Contains(words) && !OwnWords.Contains((kind, words)))
                {
                    found.Add(where);
                }
            }
        }

        Assert.Equal(NeedsTheHost, unbuilt.Order(StringComparer.Ordinal));

        // The walk reads the widgets' settings at all: a vocabulary change that hid them would pass empty.
        Assert.True(seen > 150, $"only {seen} settings read off the widgets' menus");
        Assert.True(found.Count == 0, "a widget sets what a higher level owns (follow it instead, [S-3590]): " + string.Join("; ", found));
        Assert.True(unmarked.Count == 0, "a setting for all widgets not marked so, or a widget's own that is ([S-20661]): " + string.Join("; ", unmarked));
        Assert.True(links.Count == 0, "a widget links to a setting it follows (no link row, [S-3749]): " + string.Join("; ", links));
    }

    /// <summary>
    /// [S-24010] No line of any widget, in any of its styles, and none of the bar's pages lists times of the day, parts of it or dates to pick from: a
    /// time is a <see cref="SettingsMoment"/> on the clock dial, a day one on the calendar.
    /// </summary>
    [Fact]
    public void S24010_no_choice_lists_clock_times_or_dates()
    {
        var (seen, moments) = (0, 0);
        var found = new List<string>();
        void Judge(IEnumerable<SettingsLine> lines, string where)
        {
            foreach (var line in lines)
            {
                moments += line is SettingsMoment ? 1 : 0;
                var here = where + " › " + line.Text;
                if (Listed(line) is { Count: > 0 } options)
                {
                    seen++;
                    if (ListsTimes(options))
                    {
                        found.Add(here + ": " + string.Join(", ", options.Take(4)));
                    }
                }

                if (line.Children is { } children)
                {
                    Judge(children, here);
                }
            }
        }

        Judge(PageLines(), "settings");
        foreach (var module in ModuleRegistry.Widgets.Where(m => !NeedsTheHost.Contains(m.Descriptor.Id.Value)))
        {
            var kind = module.Descriptor.Id.Value;
            var styles = Themia.Core.Widgets.WidgetStyles.For(module.Descriptor.Id);
            foreach (var config in styles.Select(s => Styled(module, s.Value)).Prepend(module.Descriptor.CreateDefault()))
            {
                var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
                module.MenuLines(menu, config);
                Judge(menu.StyleLines.Concat(menu.Lines), kind);
            }
        }

        // The walk reads the lists, and the times that are picked as they should be.
        Assert.True(seen > 100 && moments >= 4, $"only {seen} lists and {moments} times read");
        Assert.True(found.Count == 0, "times are picked on the dial (menu.Time, menu.Span), dates on the calendar (menu.Date), never from a list ([S-24010]): " + string.Join("; ", found.Distinct()));
    }

    /// <summary>What a line lists to pick one of: a choice's options, a slider's stops, the options or commands of a level.</summary>
    private static List<string> Listed(SettingsLine line) => line switch
    {
        SettingsChoice choice => [.. choice.Options.Select(o => o.Text)],
        SettingsSteps steps => [.. steps.Stops.Select(s => s.Text)],
        SettingsSubmenu level => [.. level.Lines.Where(l => l is SettingsRadio or SettingsCommand or SettingsToggle).Select(l => l.Text)],
        _ => [],
    };

    /// <summary>Two of them say a time of the day or a date ("8 AM", "08:00 – 18:00", "24 Dec 2026"); one alone is an option that tells what it comes to.</summary>
    private static bool ListsTimes(IEnumerable<string> options) => options.Count(o => ClockTime().IsMatch(o) || Date().IsMatch(o)) > 1;

    [System.Text.RegularExpressions.GeneratedRegex(@"(?<![\d:.])(?:[01]?\d|2[0-4])[:.][0-5]\d(?![\d:.])|\b\d{1,2}\s?[ap]\.?m\b|\b(?:noon|midnight|o'clock)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase)]
    private static partial System.Text.RegularExpressions.Regex ClockTime();

    [System.Text.RegularExpressions.GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b|\b(?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)[a-z]*\.? \d{1,2}\b|\b\d{1,2}\.? (?:Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec)")]
    private static partial System.Text.RegularExpressions.Regex Date();

    [Theory]
    [InlineData(true, "8 AM", "9 AM")]
    [InlineData(true, "08:00", "09:00")]
    [InlineData(true, "Whole day", "08:00 – 18:00", "09:00 to 17:00")]
    [InlineData(true, "Automatic", "Noon", "Midnight")]
    [InlineData(true, "Dec 24", "Dec 25")]
    [InlineData(true, "24 December", "25 December")]
    [InlineData(false, "1 hour", "24 hours", "7 days")]
    [InlineData(false, "Every 5 minutes", "Every 2 hours")]
    [InlineData(false, "Today", "Tomorrow", "In 3 days")]
    [InlineData(false, "24-hour clock", "12-hour clock")]
    [InlineData(false, "Windows setting (3:05 PM)", "Off")]
    [InlineData(false, "4K 3840 × 2160", "0.5", "1.25", "16:9")]
    public void S24010_the_guard_knows_a_list_of_times_from_a_list_of_lengths(bool times, params string[] options) => Assert.Equal(times, ListsTimes(options));

    private static IEnumerable<SettingsLine> Links(IEnumerable<SettingsLine> lines)
        => lines.SelectMany(l => (l.LinkTo is not null ? [l] : Array.Empty<SettingsLine>()).Concat(l.Children is { } children ? Links(children) : []));

    /// <summary>[S-3590] The types only a higher level holds: a widget follows them, never keeps its own.</summary>
    private static readonly Type[] OwnedTypes =
    [
        typeof(TemperatureUnit), typeof(TemperatureScale), typeof(ClockHours), typeof(FirstWeekday), typeof(WeekStartDay),
        typeof(AppLanguage), typeof(AppTheme), typeof(RefreshPreferences), typeof(RegionPreferences),
    ];

    [Fact]
    public void S3592_no_widget_config_keeps_its_own_copy_of_a_format_a_cadence_a_theme_or_a_language()
    {
        var copies = ModuleRegistry.Widgets
            .Select(m => m.Descriptor.ConfigType)
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && OwnedTypes.Contains(Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType))
                .Select(p => $"{t.Name}.{p.Name}"))
            .Distinct()
            .ToList();

        Assert.True(copies.Count == 0, "a widget keeps its own copy of what the settings own: " + string.Join(", ", copies));
    }

    /// <summary>
    /// [S-3590] [S-11750] A group's For all of them is no second home: every setting it shows is one a
    /// widget holds on its own config (over a contract its kinds implement) and sets on its own page, never
    /// a format, a cadence, a theme or a language a higher level owns, and never a field of the group's.
    /// </summary>
    [Fact]
    public void S3592_a_shared_setting_is_the_widgets_own_and_never_one_a_higher_level_owns()
    {
        foreach (var setting in SharedSettings.All)
        {
            var contract = setting.GetType().GetGenericArguments().Single();
            var owned = contract.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && OwnedTypes.Contains(Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType))
                .Select(p => p.Name)
                .ToList();
            Assert.True(owned.Count == 0, $"{setting} reads {string.Join(", ", owned)}, which a higher level owns: link to it instead ([S-3749])");

            // Held by a widget's config: some kind of the build holds it, new, as one of its presets ([S-17705]: the pair is the
            // Stocks widget's as its Exchange rate) or in one of its styles ([S-17720]: a graph's type).
            Assert.Contains(ModuleRegistry.Widgets, m => setting.Holds(m.Descriptor.CreateDefault())
                || m.Descriptor.Presets.Any(p => setting.Holds(new WidgetPick(m.Descriptor.Id, p.Key).CreateConfig()))
                || Themia.Core.Widgets.WidgetStyles.For(m.Descriptor.Id).Any(s => setting.Holds(Styled(m, s.Value))));
        }
    }

    private static WidgetConfig Styled(IWidgetModule module, int style)
    {
        var config = module.Descriptor.CreateDefault();
        Themia.Core.Widgets.WidgetStyles.Set(config, style);
        return config;
    }
}
