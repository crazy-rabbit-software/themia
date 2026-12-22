using System.Reflection;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Motion;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Sync;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-3524]..[S-3531] The edit bar's settings menu as data: which lines each section offers, their
/// choices and words, and what each writes. Every line writes the field the settings page wrote, and
/// nothing else, through one change of the state.
/// </summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed partial class SettingsMenuTests
{
    /// <summary>A host over a state of its own: each change is applied to it and counted.</summary>
    private sealed class FakeHost : ISettingsMenuHost
    {
        public FakeHost()
        {
            Licence = FakeLicence;
            Backup = FakeBackup;
            About = FakeAbout;
        }

        public AppState State { get; } = AppState.CreateDefault();

        public int Mutations { get; private set; }

        public List<bool> RelayoutFlags { get; } = [];

        public AutostartStatus? Startup { get; set; }

        public List<bool> StartupAsked { get; } = [];

        public bool Suspended { get; set; }

        public bool AnimationsEnabled { get; set; } = true;

        public List<IntroMode> Replayed { get; } = [];

        public List<SettingsConfirm> Asked { get; } = [];

        /// <summary>[S-2351] The row each question was asked at, in place in its card.</summary>
        public List<string> AskedAt { get; } = [];

        public void Mutate(Action<AppState> change, bool relayout = true)
        {
            change(State);
            Mutations++;
            RelayoutFlags.Add(relayout);
        }

        public void SetStartup(bool on) => StartupAsked.Add(on);

        public void SetGameModeSuspend(bool on) => Mutate(s => s.Preferences.GameModeSuspend = on);

        public void ReplayIntro(IntroMode mode) => Replayed.Add(mode);

        public Locale WindowsLanguage { get; set; } = Locale.De;

        public bool WindowsDark { get; set; }

        public IAccountsMenuHost? Accounts { get; set; } = new FakeAccounts();

        public List<AppLanguage> LanguagesSet { get; } = [];

        public void SetLanguage(AppLanguage language)
        {
            LanguagesSet.Add(language);
            Mutate(s => s.Preferences.Language = language, relayout: false);
        }

        public void Confirm(string at, SettingsConfirm confirm)
        {
            AskedAt.Add(at);
            Asked.Add(confirm);
        }

        public FakeLicence FakeLicence { get; } = new();

        public FakeBackup FakeBackup { get; } = new();

        public FakeAbout FakeAbout { get; } = new();

        public ILicenceMenuHost Licence { get; }

        public IBackupMenuHost Backup { get; }

        public IAboutMenuHost About { get; }

        public SettingsOutcomes Outcomes { get; } = new();
    }

    /// <summary>Every section builder's lines, as the pages group them ([S-2300]): the lines found by their keys' paths.</summary>
    private static IReadOnlyList<SettingsLine> Root(FakeHost host) =>
    [
        .. SettingsMenu.General(host), .. SettingsMenu.Desktop(host), SettingsMenu.Appearance(host), SettingsMenu.Accounts(host), SettingsMenu.Language(host),
        SettingsMenu.OnlineUpdates(host), SettingsMenu.Motion(host),
        SettingsMenu.Pro(host), SettingsMenu.Backup(host), SettingsMenu.Uninstall(host), SettingsMenu.About(host),
    ];

    private static T At<T>(FakeHost host, params string[] path)
        where T : SettingsLine
        => Assert.IsType<T>(SettingsMenu.Find(Root(host), path));

    /// <summary>The design's properties by name and value, to tell which one a line wrote.</summary>
    private static Dictionary<string, string> Snapshot(object target)
        => target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .ToDictionary(p => p.Name, p => System.Text.Json.JsonSerializer.Serialize(p.GetValue(target)));

    private static string[] Changed(Dictionary<string, string> before, object after)
    {
        var now = Snapshot(after);
        return [.. before.Where(kv => now[kv.Key] != kv.Value).Select(kv => kv.Key)];
    }

    // ---- [S-3524] the first level ----------------------------------------------------------------

    /// <summary>
    /// [S-3532] Retired (owner, 2026-11-15: "dont show quit themia"; Karpo loses its Quit Karpo too): no page has a
    /// line that quits, and the pages' host has no way to quit for one to call.
    /// </summary>
    [Fact]
    public void S3532_no_page_shows_quit_themia()
    {
        var host = new FakeHost();
        var lines = SettingsPages.Lines(SettingsPages.General(host)).ToList();

        Assert.DoesNotContain(lines, l => l.Key == "quit" || l is SettingsCommand { Text: "Quit Themia" });
        Assert.Null(typeof(ISettingsMenuHost).GetMethod("Quit"));
    }

    [Fact]
    public void S3584_nothing_on_the_menu_opens_the_settings_window()
    {
        static IEnumerable<SettingsLine> All(IReadOnlyList<SettingsLine> lines) => lines.SelectMany(l => l switch
        {
            SettingsSubmenu s => [l, .. All(s.Lines)],
            SettingsChoice c => [l, .. c.Options],
            _ => (IEnumerable<SettingsLine>)[l],
        });

        Assert.DoesNotContain(All(Root(new FakeHost())), l => l.Key == "allSettings");
        Assert.DoesNotContain(typeof(ISettingsMenuHost).GetMethods(), m => m.Name == "ShowAllSettings");
    }

    [Fact]
    public void S3531_the_keys_are_the_same_in_every_language_so_a_switch_keeps_what_is_open()
    {
        static List<string> Keys(IReadOnlyList<SettingsLine> lines) => [.. lines.SelectMany(l => l switch
        {
            SettingsSubmenu s => (IEnumerable<string>)[s.Key, .. Keys(s.Lines)],
            SettingsChoice c => [c.Key, .. c.Options.Select(o => o.Key)],
            _ => [l.Key],
        })];

        var english = Keys(Root(new FakeHost()));
        try
        {
            Strings.SetLocale(Locale.De);
            var german = Keys(Root(new FakeHost()));
            Assert.Equal(english, german);
            Assert.Equal("Über Themia", Assert.IsType<SettingsSubmenu>(Root(new FakeHost())[^1]).Text);
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }

        Assert.Equal(english.Count, english.Distinct(StringComparer.Ordinal).Count());
    }

    // ---- [S-3525] General --------------------------------------------------------------------------

    [Fact]
    public void S3525_start_with_windows_shows_the_stored_value_until_windows_is_read()
    {
        var host = new FakeHost();
        host.State.Preferences.RunAtStartup = true;
        Assert.True(At<SettingsToggle>(host, "startup").On);

        host.Startup = new AutostartStatus(AutostartState.Unknown);
        Assert.True(At<SettingsToggle>(host, "startup").On);

        host.Startup = new AutostartStatus(AutostartState.TurnedOffInWindows);
        Assert.False(At<SettingsToggle>(host, "startup").On);
    }

    [Fact]
    public void S3525_start_with_windows_asks_windows_and_writes_nothing_itself()
    {
        var host = new FakeHost();
        At<SettingsToggle>(host, "startup").Set(true);

        Assert.Equal([true], host.StartupAsked);
        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3525_what_holds_against_start_with_windows_stands_under_it()
    {
        Assert.Equal((null, null), SettingsMenu.StartupAdvice(null));
        Assert.Equal((null, null), SettingsMenu.StartupAdvice(new AutostartStatus(AutostartState.On)));
        Assert.Equal((null, null), SettingsMenu.StartupAdvice(new AutostartStatus(AutostartState.Off, Detail: "raw")));

        var off = SettingsMenu.StartupAdvice(new AutostartStatus(AutostartState.TurnedOffInWindows));
        Assert.Equal(AutostartRules.Advice(AutostartProblem.TurnedOffInWindows), off.Advice);
        Assert.Null(off.Detail);

        var policy = SettingsMenu.StartupAdvice(new AutostartStatus(AutostartState.OnByPolicy));
        Assert.Equal(AutostartRules.Advice(AutostartProblem.Policy), policy.Advice);

        var failed = SettingsMenu.StartupAdvice(new AutostartStatus(AutostartState.Off, AutostartProblem.Failed, "0x80070005"));
        Assert.NotNull(failed.Advice);
        Assert.Equal("0x80070005", failed.Detail);

        var host = new FakeHost { Startup = new AutostartStatus(AutostartState.Off, AutostartProblem.Failed, "0x80070005") };
        var keys = SettingsMenu.General(host).Select(l => l.Key).ToArray();
        Assert.Equal(["startup", "startup/advice", "startup/detail", "gameMode"], keys);
        Assert.Equal(["desktopIconSize", "desktopIconLayout", "lockWidgets"], SettingsMenu.Desktop(host).Select(l => l.Key));
    }

    [Fact]
    public void S5593_the_desktops_icon_size_is_one_choice_on_general_for_every_display()
    {
        var host = new FakeHost();
        var line = At<SettingsChoice>(host, SettingsMenu.Keys.DesktopIconSize);

        Assert.Equal(["desktopIconSize/large", "desktopIconSize/medium", "desktopIconSize/small"], line.Options.Select(o => o.Key));
        Assert.Equal([false, true, false], line.Options.Select(o => o.Holds));
        Assert.Equal(Str.Desktop_Icons_Medium.Text(), line.Value);

        line.Options[0].Pick();

        Assert.Equal(Themia.Sdk.DesktopIconSize.Large, host.State.Preferences.DesktopIconSize);
        Assert.Equal(Str.Desktop_Icons_Large.Text(), At<SettingsChoice>(host, SettingsMenu.Keys.DesktopIconSize).Value);
    }

    [Fact]
    public void S13970_the_desktops_icon_layout_is_one_choice_beside_the_size_for_every_display()
    {
        var host = new FakeHost();
        var line = At<SettingsChoice>(host, SettingsMenu.Keys.DesktopIconLayout);

        Assert.Equal(["desktopIconLayout/below", "desktopIconLayout/beside", "desktopIconLayout/icononly"], line.Options.Select(o => o.Key));
        Assert.Equal([true, false, false], line.Options.Select(o => o.Holds));
        Assert.Equal(Str.Desktop_Icons_TextBelow.Text(), line.Value);
        Assert.Equal(Str.Desktop_Icons_Layout.Text(), line.Text);

        line.Options[2].Pick();

        Assert.Equal(Themia.Sdk.DesktopIconLayout.IconOnly, host.State.Preferences.DesktopIconLayout);
        Assert.Equal(Str.Desktop_Icons_IconOnly.Text(), At<SettingsChoice>(host, SettingsMenu.Keys.DesktopIconLayout).Value);

        // The size is its own setting: the layout's choice leaves it.
        Assert.Equal(Themia.Sdk.DesktopIconSize.Medium, host.State.Preferences.DesktopIconSize);
    }

    [Fact]
    public void S5500_S5594_S5595_desktop_icons_holds_the_icon_size_and_lock_widgets_no_show_arrange_or_align_toggle()
    {
        var lines = SettingsMenu.Desktop(new FakeHost());

        // [S-12950] Lock widgets is the one toggle here.
        Assert.Equal([SettingsMenu.Keys.LockWidgets], lines.OfType<SettingsToggle>().Select(l => l.Key));
        Assert.Equal([SettingsMenu.Keys.DesktopIconSize, SettingsMenu.Keys.DesktopIconLayout, SettingsMenu.Keys.LockWidgets], lines.Select(l => l.Key));
    }

    [Fact]
    public void S12950_lock_widgets_is_one_toggle_on_general_off_by_default()
    {
        var host = new FakeHost();
        var line = At<SettingsToggle>(host, SettingsMenu.Keys.LockWidgets);

        Assert.False(line.On);
        Assert.Equal(Str.Shell_Menu_LockWidgets.Text(), line.Text);

        line.Set(true);

        Assert.True(host.State.Preferences.LockWidgets);
        Assert.True(At<SettingsToggle>(host, SettingsMenu.Keys.LockWidgets).On);
    }
    [Fact]
    public void S3525_game_mode_says_paused_now_while_it_holds_the_widgets()
    {
        var host = new FakeHost();
        Assert.Null(At<SettingsToggle>(host, "gameMode").Value);

        host.Suspended = true;
        Assert.Equal(Str.Shell_Settings_General_PausedNow.Text(), At<SettingsToggle>(host, "gameMode").Value);

        At<SettingsToggle>(host, "gameMode").Set(true);
        Assert.True(host.State.Preferences.GameModeSuspend);
    }

    // ---- [S-3526] Appearance ----------------------------------------------------------------------

    [Fact]
    public void S3526_appearance_holds_the_pages_groups_in_order()
    {
        var appearance = At<SettingsSubmenu>(new FakeHost(), "appearance");

        Assert.Equal(
            ["appearance/style", "-", "appearance/theme", "appearance/items", "appearance/cards", "appearance/material", "appearance/edge", "appearance/text", "appearance/surfaces", "appearance/layout"],
            appearance.Lines.Select(l => l is SettingsSeparator ? "-" : l.Key));
    }

    /// <summary>[S-3526] Every line of Appearance writes the one field of the design its page row wrote.</summary>
    [Theory]
    [InlineData("appearance/theme/theme", "Theme")]
    [InlineData("appearance/theme/accent", "PrimaryColor")]
    [InlineData("appearance/theme/background", "Background")]
    [InlineData("appearance/theme/blur", "BlurBehind")]
    [InlineData("appearance/items/background", "ItemBackground")]
    [InlineData("appearance/items/text", "ItemTextColor")]
    [InlineData("appearance/cards/radius", "CornerRadiusPx")]
    [InlineData("appearance/cards/border", "BorderStyle")]
    [InlineData("appearance/cards/borderWidth", "BorderWidthPx")]
    [InlineData("appearance/cards/borderColour", "BorderColor")]
    [InlineData("appearance/cards/borderOpacity", "BorderOpacity")]
    [InlineData("appearance/text/font", "FontFamily")]
    [InlineData("appearance/text/size", "FontScale")]
    public void S3526_each_line_writes_its_pages_field_and_nothing_else(string path, string field)
    {
        var host = new FakeHost();
        var before = Snapshot(host.State.Design);
        var line = SettingsMenu.Find(Root(host), path.Split('/').Select((_, i) => string.Join('/', path.Split('/').Take(i + 1))).ToArray());

        switch (line)
        {
            case SettingsChoice choice:
                choice.Options.First(o => !o.Holds).Pick();
                break;
            case SettingsToggle toggle:
                toggle.Set(!toggle.On);
                break;
            case SettingsSlider slider:
                slider.Set(slider.Value == slider.Max ? slider.Min : slider.Max);
                break;
            case SettingsSteps steps:
                steps.Stops[steps.At == 0 ? 1 : 0].Pick();
                break;
            case SettingsColour colour:
                colour.Set("#123456");
                break;
            case SettingsFill fill:
                fill.Set(FillChoice.Of("#123456", 0.5));
                break;
            case SettingsFont font:
                font.Set("Georgia");
                break;
            default:
                Assert.Fail($"{path} is a {line?.GetType().Name ?? "missing line"}");
                break;
        }

        Assert.Equal([field], Changed(before, host.State.Design));
        Assert.Equal(1, host.Mutations);
    }

    [Fact]
    public void S2110_blur_behind_widgets_is_a_switch_under_the_background_and_says_what_holds()
    {
        var host = new FakeHost();
        var colours = At<SettingsSubmenu>(host, "appearance", "appearance/theme");
        var keys = colours.Lines.Select(l => l.Key).ToList();
        Assert.Equal(keys.IndexOf("appearance/theme/background") + 1, keys.IndexOf("appearance/theme/blur"));

        var blur = At<SettingsToggle>(host, "appearance", "appearance/theme", "appearance/theme/blur");
        Assert.True(blur.On);
        Assert.Equal(Str.Shell_Appearance_BlurBehind.Text(), blur.Text);

        blur.Set(false);
        Assert.False(host.State.Design.BlurBehind);
        Assert.False(At<SettingsToggle>(host, "appearance", "appearance/theme", "appearance/theme/blur").On);
    }

    [Fact]
    public void S3526_a_choice_of_the_option_that_holds_changes_nothing()
    {
        var host = new FakeHost();
        At<SettingsChoice>(host, "appearance", "appearance/theme", "appearance/theme/theme").Options.Single(o => o.Holds).Pick();
        At<SettingsChoice>(host, "appearance", "appearance/cards", "appearance/cards/border").Options.Single(o => o.Holds).Pick();

        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3526_the_lines_say_what_holds()
    {
        var host = new FakeHost();
        host.State.Design.Theme = AppTheme.Dark;
        host.State.Design.BorderStyle = WidgetBorderStyle.Dashed;

        Assert.Equal(Str.Settings_Theme_Dark.Text(), At<SettingsChoice>(host, "appearance", "appearance/theme", "appearance/theme/theme").Value);
        Assert.Equal(Str.Settings_Style_Dashed.Text(), At<SettingsSubmenu>(host, "appearance", "appearance/cards").Value);

        var accent = At<SettingsColour>(host, "appearance", "appearance/theme", "appearance/theme/accent");
        Assert.True(accent.DefaultIsWindowsAccent);
        Assert.Equal("Windows", accent.DefaultText);

        // [S-2372] What follows Windows is named so, with what Windows gives now.
        host.State.Design.Theme = AppTheme.System;
        host.WindowsDark = true;
        Assert.Equal("Windows (Dark)", At<SettingsChoice>(host, "appearance", "appearance/theme", "appearance/theme/theme").Value);
        Assert.Equal("Windows", SettingsMenu.FontName(Widgets.DesignLook.SystemFont));
    }

    [Fact]
    public void S3526_the_sliders_cover_the_pages_ranges()
    {
        var host = new FakeHost();
        SettingsSlider Slider(string group, string name) => At<SettingsSlider>(host, "appearance", "appearance/" + group, "appearance/" + group + "/" + name);

        Assert.Equal((0, 32, 1), (Slider("cards", "radius").Min, Slider("cards", "radius").Max, Slider("cards", "radius").Step));
        Assert.Equal((0, 8, 1), (Slider("cards", "borderWidth").Min, Slider("cards", "borderWidth").Max, Slider("cards", "borderWidth").Step));
        Assert.Equal((FamilyType.MinTextScale, FamilyType.MaxTextScale), (Slider("text", "size").Min, Slider("text", "size").Max));

        Assert.Equal("12px", Slider("cards", "radius").Format(12));
        Assert.Equal(LocaleFormat.Percent(Strings.Current, 50), Slider("cards", "borderOpacity").Format(0.5));
    }

    [Fact]
    public void S825_the_design_sliders_offer_the_ranges_the_load_holds_to()
    {
        // [S-825] One table: the slider and the repair of a loaded design read the same range and step.
        var host = new FakeHost();
        SettingsSlider Slider(string group, string name) => At<SettingsSlider>(host, "appearance", "appearance/" + group, "appearance/" + group + "/" + name);
        static (double, double, double) Range(DesignNumber n) => (n.Min, n.Max, n.Step);
        static (double, double, double) Offered(SettingsSlider s) => (s.Min, s.Max, s.Step);

        Assert.Equal(Range(DesignNumbers.CornerRadius), Offered(Slider("cards", "radius")));
        Assert.Equal(Range(DesignNumbers.BorderWidth), Offered(Slider("cards", "borderWidth")));
        Assert.Equal(Range(DesignNumbers.BorderOpacity), Offered(Slider("cards", "borderOpacity")));
        Assert.Equal(Range(DesignNumbers.FontScale), Offered(Slider("text", "size")));
        Assert.Equal(Range(DesignNumbers.AnimationMs), Offered(At<SettingsSubmenu>(host, "motion", "motion/startup").Lines.OfType<SettingsSlider>().Single()));
    }

    // ---- [S-3527] Style ----------------------------------------------------------------------------

    [Fact]
    public void S3527_a_preset_over_a_preset_applies_at_once()
    {
        var host = new FakeHost();
        var style = At<SettingsChoice>(host, "appearance", "appearance/style");
        Assert.DoesNotContain(style.Options, o => o.Key.EndsWith("/custom", StringComparison.Ordinal));

        var other = DesignPresets.All.First(p => p.Id != DesignPresets.Match(host.State.Design));
        style.Options.Single(o => o.Key == "appearance/style/" + other.Id).Pick();

        Assert.Equal(other.Id, DesignPresets.Match(host.State.Design));
        Assert.Empty(host.Asked);
        Assert.Equal(1, host.Mutations);
    }

    [Fact]
    public void S3527_a_preset_over_a_look_of_ones_own_asks_first_and_only_the_answer_applies_it()
    {
        var host = new FakeHost();
        host.State.Design.CornerRadiusPx = 17;
        host.State.Design.PrimaryColor = "#123456";
        Assert.Null(DesignPresets.Match(host.State.Design));

        var style = At<SettingsChoice>(host, "appearance", "appearance/style");
        var custom = style.Options.Single(o => o.Holds);
        Assert.Equal("appearance/style/custom", custom.Key);
        Assert.True(custom.Disabled);

        var target = DesignPresets.All[0];
        style.Options.Single(o => o.Key == "appearance/style/" + target.Id).Pick();

        var asked = Assert.Single(host.Asked);

        // [S-2351] In place in the Style card.
        Assert.Equal(["appearance/style"], host.AskedAt);
        Assert.Equal(Str.Shell_Appearance_ReplaceLook_Title.Text(), asked.Question);
        Assert.Contains(target.Label, asked.Detail, StringComparison.Ordinal);
        Assert.Equal(0, host.Mutations);

        asked.Done();
        Assert.Equal(target.Id, DesignPresets.Match(host.State.Design));
        Assert.Equal(1, host.Mutations);
    }

    // ---- [S-3529] Motion ---------------------------------------------------------------------------

    [Theory]
    [InlineData("startup", IntroMode.Startup)]
    [InlineData("unlock", IntroMode.Unlock)]
    [InlineData("transition", IntroMode.Transition)]
    public void S3529_a_moments_style_and_length_are_stored_and_played(string name, IntroMode mode)
    {
        var host = new FakeHost();
        string[] path = ["motion", "motion/" + name];
        var moment = At<SettingsSubmenu>(host, path);

        Assert.Equal(10, moment.Lines.OfType<SettingsRadio>().Count());
        Assert.Equal(SettingsMenu.IntroStyles().Single(s => s.Value == IntroMotion.StyleFor(host.State.Design, mode)).Text, moment.Value);

        moment.Lines.OfType<SettingsRadio>().Single(r => r.Key.EndsWith("/" + IntroAnimation.Hyperspace, StringComparison.Ordinal)).Pick();
        Assert.Equal(IntroAnimation.Hyperspace, IntroMotion.StyleFor(host.State.Design, mode));

        var length = At<SettingsSubmenu>(host, path).Lines.OfType<SettingsSlider>().Single();
        Assert.Equal((IntroMotion.MinMs, IntroMotion.MaxMs, 100d), (length.Min, length.Max, length.Step));
        length.Set(1200);
        Assert.Equal(1200, IntroMotion.MsFor(host.State.Design, mode));

        At<SettingsSubmenu>(host, path).Lines.OfType<SettingsCommand>().Single().Run();
        Assert.Equal([mode, mode, mode], host.Replayed);
        Assert.Equal(2, host.Mutations);
    }

    [Fact]
    public void S3529_a_moments_length_is_called_length_its_submenu_names_the_moment()
    {
        // Regression: "Animation length" read "Animation len…" beside its track at the menu's width.
        var length = At<SettingsSubmenu>(new FakeHost(), "motion", "motion/startup").Lines.OfType<SettingsSlider>().Single();

        Assert.Equal("Length", length.Text);
    }

    [Fact]
    public void S3525_start_with_windows_does_not_wear_a_power_button()
    {
        var startup = At<SettingsToggle>(new FakeHost(), SettingsMenu.Keys.Startup);

        Assert.Equal(Glyphs.StartWithWindows, startup.Glyph);
        Assert.NotEqual(Glyphs.Power, startup.Glyph);
    }

    [Fact]
    public void S3529_with_windows_animations_off_motion_says_so()
    {
        var host = new FakeHost();
        Assert.DoesNotContain(At<SettingsSubmenu>(host, "motion").Lines, l => l is SettingsNote);

        host.AnimationsEnabled = false;
        var note = Assert.Single(At<SettingsSubmenu>(host, "motion").Lines.OfType<SettingsNote>());
        Assert.Equal(Str.Shell_Motion_AnimationsOff.Text(), note.Text);
    }

    [Fact]
    public void S6334_motion_holds_the_smooth_graphs_switch_off_by_default_and_stores_it()
    {
        var host = new FakeHost();
        var toggle = At<SettingsToggle>(host, "motion", "motion/smoothGraphs");
        Assert.Equal(Str.Shell_Motion_SmoothGraphs.Text(), toggle.Text);
        Assert.False(toggle.On);
        Assert.False(new DesignState().SmoothGraphs);

        toggle.Set(true);

        Assert.True(host.State.Design.SmoothGraphs);
        Assert.True(host.State.Design.Clone().SmoothGraphs);
        Assert.True(At<SettingsToggle>(host, "motion", "motion/smoothGraphs").On);
    }

    // ---- [S-3530] Online updates -------------------------------------------------------------------

    [Fact]
    public void S3530_online_updates_has_one_line_per_cadence_with_its_intervals()
    {
        var host = new FakeHost();
        var online = At<SettingsSubmenu>(host, "online");
        var rows = online.Lines.OfType<SettingsChoice>().ToList();

        Assert.Equal(UpdateCadence.Rows.Select(r => "online/" + r.Id.Value), rows.Select(r => r.Key));
        foreach (var (row, line) in UpdateCadence.Rows.Zip(rows))
        {
            Assert.Equal(row.Label.Text(), line.Text);
            Assert.Equal(row.Choices.Select(UpdateCadence.Every), line.Options.Select(o => o.Text));
            Assert.Equal(UpdateCadence.Every(UpdateCadence.Minutes(host.State.Preferences.Refresh, row)), line.Value);
        }

        Assert.Equal(Str.WidgetPrefs_Updates_Note.Text(), Assert.Single(online.Lines.OfType<SettingsNote>()).Text);
    }

    [Fact]
    public void S3530_an_interval_picked_is_stored_without_a_relayout()
    {
        var host = new FakeHost();
        var weather = At<SettingsChoice>(host, "online", "online/weather");
        weather.Options.Single(o => o.Key == "online/weather/120").Pick();

        Assert.Equal(120, UpdateCadence.Minutes(host.State.Preferences.Refresh, HostCadences.Weather));
        Assert.Equal([false], host.RelayoutFlags);

        At<SettingsChoice>(host, "online", "online/weather").Options.Single(o => o.Holds).Pick();
        Assert.Equal(1, host.Mutations);
    }

    [Theory]
    [InlineData(1, "Every minute")]
    [InlineData(5, "Every 5 minutes")]
    [InlineData(60, "Every hour")]
    [InlineData(120, "Every 2 hours")]
    public void S3530_an_interval_reads_as_windows_writes_one(int minutes, string text)
        => Assert.Equal(text, UpdateCadence.Every(minutes));

    /// <summary>The lines that dress a card and nothing else, by key; the blur's, under the Background that decides it, is left out instead.</summary>
    private static readonly string[] OfCards =
    [
        "appearance/cards/material", "appearance/cards/border", "appearance/cards/borderWidth", "appearance/cards/borderColour", "appearance/cards/borderOpacity",
        "appearance/material/frostBlur", "appearance/material/frostSaturation", "appearance/material/frostBrightness", "appearance/material/accentTint",
        "appearance/material/grain", "appearance/material/glass", "appearance/edge",
    ];

    [Fact]
    public void S20066_under_a_transparent_look_with_no_card_the_lines_of_cards_are_greyed_and_say_why()
    {
        static IEnumerable<SettingsLine> All(IReadOnlyList<SettingsLine> lines) => lines.SelectMany(l => l is SettingsSubmenu s ? [l, .. All(s.Lines)] : (IEnumerable<SettingsLine>)[l]);

        var host = new FakeHost();
        host.State.Views.Clear();
        Assert.DoesNotContain(All(SettingsMenu.Appearance(host).Lines), l => l.Disabled);

        host.State.Design.Background = FillChoice.Transparent();
        var lines = All(SettingsMenu.Appearance(host).Lines).ToList();
        Assert.Equal(OfCards.Order(), lines.Where(l => l.Disabled).Select(l => l.Key).Order());
        Assert.All(lines.Where(l => l.Disabled), l => Assert.Equal(Str.Shell_Ground_NoCards.Text(), l.Why));
        Assert.DoesNotContain(lines, l => l.Key == "appearance/theme/blur");
    }
}
