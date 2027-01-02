using System.Reflection;
using Themia.App.Shell;
using Themia.Core.Desktop;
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

        public void Mutate(Action<AppState> change, bool relayout = true)
        {
            change(State);
            Mutations++;
            RelayoutFlags.Add(relayout);
        }

        public void SetStartup(bool on) => StartupAsked.Add(on);

        public bool WindowsOpensOnOneClick { get; set; }

        public bool PeekKeyTaken { get; set; }

        /// <summary>[S-24970] What the picker gives.</summary>
        public string Picked { get; set; } = @"C:\Picked";

        public void Browse(bool folder, Action<string> chosen) => chosen(Picked);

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

        public void Confirm(SettingsConfirm confirm)
        {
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
        .. SettingsMenu.General(host), SettingsMenu.Appearance(host), SettingsMenu.Accounts(host),
        SettingsMenu.Motion(host),
        .. SettingsMenu.Pro(host), SettingsMenu.Data(host), SettingsMenu.About(host),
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

    [Fact]
    public void S3531_the_keys_are_the_same_in_every_language_so_a_switch_keeps_what_is_open()
    {
        static List<string> Keys(IReadOnlyList<SettingsLine> lines) => [.. lines.SelectMany(l => l switch
        {
            SettingsSubmenu s => (IEnumerable<string>)[s.Key, .. Keys(s.Lines)],
            SettingsChoice c => [c.Key, .. c.Options.Select(o => o.Key)],
            _ => [l.Key],
        })];

        // Motion stands in Appearance's More ([S-24355]); its own way in is the same lines again.
        static IReadOnlyList<SettingsLine> Once() => [.. Root(new FakeHost()).Where(l => l.Key != SettingsMenu.Keys.Motion)];
        var english = Keys(Once());
        try
        {
            Strings.SetLocale(Locale.De);
            var german = Keys(Once());
            Assert.Equal(english, german);
            Assert.Equal("Themia deinstallieren", SettingsMenu.Uninstall(new FakeHost()).Text);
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
        Assert.Equal(["language/display", "startup", "startup/advice", "startup/detail", "gameMode", "clicks", "clicks/openItems", "clicks/peek", "clicks/doubleClick"], keys);
    }

    [Fact]
    public void S23643_general_sets_no_desktop_icons_and_the_desktops_menu_loses_nothing()
    {
        // Owner, 2026-12-25: "desktop icon settings should be removed from the general settings as they are already accessible via right click".
        Assert.DoesNotContain(SettingsPages.Lines(SettingsPages.General(new FakeHost())), l => l.Key.StartsWith("desktop", StringComparison.OrdinalIgnoreCase));

        var view = DesktopBackground.Menu(new DesktopBackgroundFacts(ClipboardHasFiles: false, HasTerminal: false))
            .Single(e => e.Group == DesktopMenuGroup.View).Children.Select(e => e.Command).ToList();
        Assert.All(Enum.GetValues<Themia.Sdk.DesktopIconSize>(), size => Assert.Contains(view, c => c is { } line && DesktopBackground.SizeOf(line) == size));
        Assert.All(Enum.GetValues<Themia.Sdk.DesktopIconLayout>(), layout => Assert.Contains(view, c => c is { } line && DesktopBackground.LayoutOf(line) == layout));
    }

    [Fact]
    public void S12950_no_page_holds_a_lock_widgets_setting()
    {
        // Owner, 2026-12-25: "locking widgets should not be a separate thing anymore."
        var host = new FakeHost();
        Assert.DoesNotContain(SettingsMenu.General(host), l => l.Key.Contains("lock", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(typeof(AppPreferences).GetProperties(), p => p.Name.Contains("Lock", StringComparison.Ordinal));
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

    /// <summary>The page is drawn again by the host's one change of the state alone: a way of its own changed the setting and left the switch as it was.</summary>
    [Fact]
    public void S24773_the_pause_switch_changes_the_state_as_every_line_does()
    {
        var host = new FakeHost();
        At<SettingsToggle>(host, "gameMode").Set(true);
        Assert.Equal(1, host.Mutations);
        Assert.Equal([false], host.RelayoutFlags);
        Assert.True(At<SettingsToggle>(host, "gameMode").On);
        At<SettingsToggle>(host, "gameMode").Set(false);
        Assert.False(At<SettingsToggle>(host, "gameMode").On);
    }

    // ---- [S-3526] Appearance ----------------------------------------------------------------------

    /// <summary>A line of the Appearance page, or of its More, by the end of its key.</summary>
    private static T Look<T>(FakeHost host, string name) where T : SettingsLine
        => Assert.IsAssignableFrom<T>(Assert.Single(AppearanceLines(host), l => l.Key == "appearance/" + name || l.Key == SettingsMenu.Keys.MoreLook + "/" + name));

    [Fact]
    public void S24351_the_page_is_the_style_then_make_it_yours_then_more()
    {
        var appearance = At<SettingsSubmenu>(new FakeHost(), "appearance");

        Assert.Equal(
            ["appearance/style", "appearance/yours", "appearance/mode", "appearance/accent", "appearance/cards", "appearance/corners", "appearance/font", "appearance/textSize", "appearance/more"],
            appearance.Lines.Select(l => l.Key));
        Assert.Equal("Make it yours", Assert.IsType<SettingsHeading>(appearance.Lines[1]).Text);
    }

    /// <summary>[S-25022] How soon and how far widgets fade is asked for while they fade at all, and each line sets its own.</summary>
    [Fact]
    public void S25022_how_soon_and_how_far_is_asked_while_widgets_fade()
    {
        var host = new FakeHost();
        IReadOnlyList<SettingsLine> Lines() => At<SettingsSubmenu>(host, "appearance", SettingsMenu.Keys.MoreLook).Lines;
        List<SettingsSlider> Fades() => [.. Lines().OfType<SettingsSlider>().Where(s => s.Key.Contains("fade", StringComparison.Ordinal))];
        Assert.Empty(Fades());

        host.State.Design.FadeUnused = true;
        var fades = Fades();
        Assert.Equal(2, fades.Count);
        fades[0].Set(30);
        fades[1].Set(0.2);
        Assert.Equal((30, 0.2), (host.State.Design.FadeAfterSeconds, host.State.Design.FadeStrength));
    }

    [Fact]
    public void S24355_more_is_a_page_of_text_cards_lists_icons_unused_and_motion()
    {
        var more = At<SettingsSubmenu>(new FakeHost(), "appearance", SettingsMenu.Keys.MoreLook);

        Assert.True(more.Page);
        Assert.Equal(["Text", "Cards", "Lists", "Icons", "When not used", "Motion"], more.Lines.OfType<SettingsHeading>().Select(h => h.Text));
        Assert.IsType<SettingsHeading>(more.Lines[0]);
    }

    /// <summary>[S-3526] Every line of Appearance writes the one field of the design it names.</summary>
    [Theory]
    [InlineData("mode", "Theme")]
    [InlineData("accent", "AccentColours")]
    [InlineData("cards", "Background")]
    [InlineData("corners", "CornerRadiusPx")]
    [InlineData("textSize", "FontScale")]
    [InlineData("colour", "Background")]
    [InlineData("blur", "BlurBehind")]
    [InlineData("items", "ItemBackground")]
    [InlineData("itemText", "ItemTextColours")]
    [InlineData("border", "BorderStyle")]
    [InlineData("borderWidth", "BorderWidthPx")]
    [InlineData("borderColour", "BorderColours")]
    [InlineData("borderOpacity", "BorderOpacity")]
    [InlineData("font", "FontFamily")]
    [InlineData("material", "Material")]
    [InlineData("accentTint", "Tokens")]
    [InlineData("iconTint", "IconTint")]
    [InlineData("fade", "FadeUnused")]
    public void S3526_each_line_writes_its_pages_field_and_nothing_else(string path, string field)
    {
        var host = new FakeHost();
        var before = Snapshot(host.State.Design);
        var line = Look<SettingsLine>(host, path);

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
    public void S2110_blur_behind_widgets_is_a_switch_and_says_what_holds()
    {
        var host = new FakeHost();
        var blur = Look<SettingsToggle>(host, "blur");
        Assert.True(blur.On);
        Assert.Equal(Str.Shell_Appearance_BlurBehind.Text(), blur.Text);

        blur.Set(false);
        Assert.False(host.State.Design.BlurBehind);
        Assert.False(Look<SettingsToggle>(host, "blur").On);
    }

    [Fact]
    public void S3526_a_choice_of_the_option_that_holds_changes_nothing()
    {
        var host = new FakeHost();
        Look<SettingsChoice>(host, "mode").Options.Single(o => o.Holds).Pick();
        Look<SettingsChoice>(host, "corners").Options.Single(o => o.Holds).Pick();
        Look<SettingsChoice>(host, "border").Options.Single(o => o.Holds).Pick();

        Assert.Equal(0, host.Mutations);
    }

    [Fact]
    public void S3526_the_lines_say_what_holds()
    {
        var host = new FakeHost();
        host.State.Design.Theme = AppTheme.Dark;
        host.State.Design.BorderStyle = WidgetBorderStyle.Dashed;

        Assert.Equal(Str.Settings_Theme_Dark.Text(), Look<SettingsChoice>(host, "mode").Value);
        Assert.Equal(Str.Settings_Style_Dashed.Text(), Look<SettingsChoice>(host, "border").Value);

        var accent = Look<SettingsColour>(host, "accent");
        Assert.True(accent.DefaultIsWindowsAccent);
        Assert.Equal("Windows", accent.DefaultText);
        Assert.Equal("Windows", SettingsMenu.FontName(Widgets.DesignLook.SystemFont));
    }

    [Fact]
    public void S24846_a_colours_dots_are_six_of_its_table_and_the_one_that_holds_before_them()
    {
        Assert.Equal(ColorPresets.AccentDots, ColorPresets.Dots(ColorPresets.Windows, string.Empty, []));
        Assert.Equal(ColorPresets.CardDots, ColorPresets.Dots(ColorPresets.Surfaces, null, []));
        Assert.Equal(["#123456", .. ColorPresets.AccentDots.Select(p => p.Hex)], ColorPresets.Dots(ColorPresets.Windows, "#123456", []).Select(d => d.Hex));

        // One of the six is no seventh, however it is written.
        Assert.Equal(6, ColorPresets.Dots(ColorPresets.Windows, ColorPresets.AccentDots[2].Hex.ToLowerInvariant(), []).Count);

        // A table of a kind's own gives its first.
        ColorPreset[] own = [.. ColorPresets.Windows.Skip(8).Take(9)];
        Assert.Equal(own.Take(6), ColorPresets.Dots(own, string.Empty, []));
        Assert.Equal(own[7].Hex, ColorPresets.Dots(own, own[7].Hex, [])[0].Hex);
    }

    [Fact]
    public void S24844_an_icons_quick_picks_are_the_first_suggested_and_the_one_that_holds_before_them()
    {
        var quick = Icons.FluentIcons.Quick(null);
        Assert.Equal(6, quick.Count);
        Assert.All(quick, glyph => Assert.NotNull(Icons.FluentIcons.ByGlyph(glyph)));
        Assert.Equal(quick, Icons.FluentIcons.Quick(quick[3]));
        Assert.Equal(["\uE790", .. quick], Icons.FluentIcons.Quick("\uE790"));
    }

    [Fact]
    public void S24351_a_radius_between_the_three_corners_holds_at_the_nearest()
    {
        var host = new FakeHost();
        string Held() => Look<SettingsChoice>(host, "corners").Options.Single(o => o.Holds).Key.Split('/')[^1];
        Assert.Equal("rounded", Held());
        foreach (var (radius, held) in new[] { (0.0, "square"), (3, "square"), (9, "rounded"), (32, "round") })
        {
            host.State.Design.CornerRadiusPx = radius;
            Assert.Equal(held, Held());
        }

        Assert.Equal([0, DesignState.DefaultCornerRadiusPx, Widgets.LiquidGlass.Light.RadiusPx], Look<SettingsChoice>(host, "corners").Options.Select(o => o.Corner));
    }

    [Fact]
    public void S825_the_design_sliders_offer_the_ranges_the_load_holds_to()
    {
        // [S-825] One table: the slider and the repair of a loaded design read the same range and step.
        var host = Dressed(d => d.BorderStyle = WidgetBorderStyle.Solid);
        static (double, double, double) Range(DesignNumber n) => (n.Min, n.Max, n.Step);
        static (double, double, double) Offered(SettingsSlider s) => (s.Min, s.Max, s.Step);

        Assert.Equal(Range(DesignNumbers.BorderWidth), Offered(Look<SettingsSlider>(host, "borderWidth")));
        Assert.Equal(Range(DesignNumbers.BorderOpacity), Offered(Look<SettingsSlider>(host, "borderOpacity")));
        Assert.Equal(Range(DesignNumbers.FontScale), Offered(Look<SettingsSlider>(host, "textSize")));
        Assert.Equal(Range(DesignNumbers.AnimationMs), Offered(At<SettingsSubmenu>(host, "motion", "motion/startup").Lines.OfType<SettingsSlider>().Single()));
        Assert.Equal(LocaleFormat.Percent(Strings.Current, 50), Look<SettingsSlider>(host, "borderOpacity").Format(0.5));
    }

    // ---- [S-24341] a colour of the user's, for the mode in sight -------------------------------------

    [Fact]
    public void S24341_a_colour_picked_over_a_styles_pair_is_the_users_for_both_modes_until_they_set_the_other()
    {
        var host = new FakeHost { WindowsDark = true };
        DesignPresets.Apply(host.State.Design, DesignPresetId.Moss);
        var ofStyle = host.State.Design.AccentColours.In(false);

        Look<SettingsColour>(host, "accent").Set("#C239B3");
        Assert.Equal("#C239B3", host.State.Design.AccentColours.In(true));
        Assert.NotEqual(ofStyle, host.State.Design.AccentColours.In(false));

        host.State.Design.Theme = AppTheme.Light;
        Look<SettingsColour>(host, "accent").Set("#10893E");
        Assert.Equal("#10893E", host.State.Design.AccentColours.In(false));
        Assert.Equal("#C239B3", host.State.Design.AccentColours.In(true));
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
        host.State.Design.AccentColours = ColourPair.Of("#123456");
        Assert.Null(DesignPresets.Match(host.State.Design));

        var style = At<SettingsChoice>(host, "appearance", "appearance/style");
        var custom = style.Options.Single(o => o.Holds);
        Assert.Equal("appearance/style/custom", custom.Key);
        Assert.True(custom.Disabled);

        var target = DesignPresets.All[0];
        style.Options.Single(o => o.Key == "appearance/style/" + target.Id).Pick();

        var asked = Assert.Single(host.Asked);

        // [S-2351] In place in the Style card.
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

        var styles = Assert.IsType<SettingsChoice>(moment.Lines[0]);
        Assert.Equal(10, styles.Options.Count);
        Assert.Equal(SettingsMenu.IntroStyles().Single(s => s.Value == IntroMotion.StyleFor(host.State.Design, mode)).Text, styles.Value);

        styles.Options.Single(r => r.Key.EndsWith("/" + IntroAnimation.Hyperspace, StringComparison.Ordinal)).Pick();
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
        Assert.DoesNotContain(At<SettingsSubmenu>(host, "motion").Lines, l => l.Disabled);

        // [S-20353] Every line is greyed with that for its reason; no note beside them.
        host.AnimationsEnabled = false;
        Assert.All(At<SettingsSubmenu>(host, "motion").Lines, l => Assert.Equal((true, Str.Shell_Motion_AnimationsOff.Text()), (l.Disabled, l.Why)));
    }

    [Fact]
    public void S24264_the_animations_switch_is_on_first_in_motion_and_greys_the_rest_while_off()
    {
        var host = new FakeHost();
        var toggle = Assert.IsType<SettingsToggle>(At<SettingsSubmenu>(host, "motion").Lines[0]);
        Assert.Equal(("motion/animations", true), (toggle.Key, toggle.On));

        toggle.Set(false);

        Assert.False(host.State.Design.Animations);
        var lines = At<SettingsSubmenu>(host, "motion").Lines;
        Assert.False(lines[0].Disabled);
        Assert.All(lines.Skip(1), l => Assert.Equal((true, Str.Shell_Motion_OffAbove.Text()), (l.Disabled, l.Why)));

        // Off in Windows too: that is what the user has to change first.
        host.AnimationsEnabled = false;
        Assert.All(At<SettingsSubmenu>(host, "motion").Lines, l => Assert.Equal((true, Str.Shell_Motion_AnimationsOff.Text()), (l.Disabled, l.Why)));
    }

    [Fact]
    public void S24264_no_style_changes_the_animations_and_they_are_on_by_default()
    {
        var design = new DesignState { Animations = false };
        foreach (var preset in Enum.GetValues<DesignPresetId>())
        {
            DesignPresets.Apply(design, preset);
            Assert.False(design.Animations);
        }

        Assert.True(new DesignState().Animations);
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

    /// <summary>The lines that dress a card and nothing else, by key; the blur's is left out instead, and how solid the cards are brings them back.</summary>
    private static readonly string[] OfCards =
    [
        "appearance/more/material", "appearance/more/border", "appearance/more/borderWidth", "appearance/more/borderColour", "appearance/more/borderOpacity",
        "appearance/more/accentTint",
    ];

    [Fact]
    public void S20066_under_a_transparent_look_with_no_card_the_lines_of_cards_are_greyed_and_say_why()
    {
        // What a look without a card greys and one with a card does not.
        static List<SettingsLine> Lines(FillChoice background) => AppearanceLines(Dressed(d => (d.Background, d.BorderStyle) = (background, WidgetBorderStyle.Solid)));
        static string[] Greyed(List<SettingsLine> lines) => [.. lines.Where(l => l.Why == Str.Shell_Ground_NoCards.Text() && l.Disabled).Select(l => l.Key).Order(StringComparer.Ordinal)];

        Assert.Empty(Greyed(Lines(FillChoice.Default())));
        Assert.Equal(OfCards.Order(StringComparer.Ordinal), Greyed(Lines(FillChoice.Transparent())));
        Assert.DoesNotContain(Lines(FillChoice.Transparent()), l => l.Key == "appearance/more/blur");
    }
}
