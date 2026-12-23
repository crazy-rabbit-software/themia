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
/// a higher level owns (a temperature scale, a clock, a week start, a cadence, a theme, a language).
/// </summary>

public sealed class SettingOwnershipTests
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

        public bool Suspended => false;

        public void SetGameModeSuspend(bool on) => State.Preferences.GameModeSuspend = on;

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

        public void Confirm(string at, SettingsConfirm confirm)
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

        public string StatePath => "state.json";

        public void Export()
        {
            // ignore: nothing is written here.
        }

        public void Import()
        {
            // ignore: nothing is read here.
        }

        public void OpenFile()
        {
            // ignore: nothing is opened here.
        }

        public void Reset()
        {
            // ignore: nothing is reset here.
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

        public IReadOnlyList<Themia.Sdk.DesktopItem> DesktopItems => [];

        public void SetDesktopIcons(string viewId, ViewDesktopIcons value)
        {
            // ignore: the ownership guard only reads the lines.
        }

        public void ShowDesktopItem(string viewId, string key, bool shown)
        {
            // ignore: the ownership guard only reads the lines.
        }

        public Themia.Core.Geometry.GridSpace? Grid(string displayId) => null;

        public void DeleteLayout(string viewId, Themia.Core.Geometry.GridSpace grid)
        {
            // ignore: a command, not a setting.
        }

        public void RemakeLayout(string viewId, Themia.Core.Geometry.GridSpace grid, Themia.Core.Geometry.GridSpace from)
        {
            // ignore: a command, not a setting.
        }
    }

    /// <summary>The words of every setting the bar's menus and the card's own rows set: what a widget's line may not be called.</summary>
    private static HashSet<string> OwnedWords()
    {
        var settings = new QuietSettingsHost();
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

        // [S-2306] Every page of the edit bar.
        foreach (var page in new[]
        {
            SettingsPages.General(settings), SettingsPages.Accounts(settings), SettingsPages.Appearance(settings),
            SettingsPages.Display(new QuietDisplayHost(settings.State)), SettingsPages.Views(new QuietViewsHost(settings.State)),
        })
        {
            foreach (var section in page.Sections)
            {
                Walk(section.Lines);
            }
        }

        // The card's own rows ([S-3735], [S-3739]): Style, Header and the Appearance foot.
        words.UnionWith(
        [
            Str.Styles_Label.Text(), Str.App_ConfigHeaderLabel.Text(), Str.Group_Title_Label.Text(),
            Str.Widget_Align_Label.Text(), Str.Shell_Items_Background.Text(), Str.Shell_Items_TextShort.Text(), Str.Shell_Fill_Image.Text(),
            Str.Widget_Scale_Label.Text(), Str.Settings_Section_Appearance.Text(),
        ]);
        return words;
    }

    /// <summary>What a widget's line sets under: a switch, a choice, a colour, a slider or a line of text by its words; links, notes and commands set nothing.</summary>
    private static IEnumerable<(string Words, string Where)> SettingLines(IEnumerable<SettingsLine> lines, string where)
    {
        foreach (var line in lines)
        {
            // [S-18686] The item base's line is the card's own Style, on a kind without a Style picker (WR-60: called as everywhere
            // else; OneStyleLineTests holds that a page never has both): no higher level's setting.
            if (line.IsSeparator || line.Note || line.LinkTo is not null || line.Shares == Themia.Core.Model.SharedSettings.ItemBase.Key)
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
    /// title; [S-16501] Now playing's Title and Length are the track's title and its length, elements of its face it shows or hides).
    /// No widget has a Size of its own ([S-2449] retired: its size is its card's).
    /// </summary>
    private static readonly (string Kind, string Words)[] OwnWords = [("focusSession", "Length"), ("header", "Title"), ("music", "Title"), ("music", "Length")];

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

            // Held by a widget's config: some kind of the build holds it, new or as one of its presets ([S-17705]: the pair is the
            // Stocks widget's as its Exchange rate).
            Assert.Contains(ModuleRegistry.Widgets, m => setting.Holds(m.Descriptor.CreateDefault())
                || m.Descriptor.Presets.Any(p => setting.Holds(new WidgetPick(m.Descriptor.Id, p.Key).CreateConfig())));
        }
    }
}
