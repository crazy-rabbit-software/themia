using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Motion;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3529] Appearance › Motion: the startup, unlock and view-change intros ([S-1014]), each a
/// section of the same three things (its style, its length, Play now), and any change replays that
/// moment on the desktop, so the user sees what they picked; and Smooth graphs ([S-6334]), the one
/// switch for the widgets' live values, which step unless it is on ([S-6330]). Deliberately not part
/// of a style preset: motion is the user's accessibility choice.
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>[S-1014] The ten styles, in the original's order, for all three moments; named in the current language.</summary>
    public static IReadOnlyList<(IntroAnimation Value, string Text)> IntroStyles() =>
    [
        (IntroAnimation.None, Str.Settings_Style_StartupAnim_None.Text()),
        (IntroAnimation.Fade, Str.Settings_Style_StartupAnim_Fade.Text()),
        (IntroAnimation.Scale, Str.Settings_Style_StartupAnim_Scale.Text()),
        (IntroAnimation.Slide, Str.Shell_Motion_Slide.Text()),
        (IntroAnimation.Sides, Str.Shell_Motion_Sides.Text()),
        (IntroAnimation.TopBottom, Str.Shell_Motion_TopBottom.Text()),
        (IntroAnimation.Flip, Str.Settings_Style_StartupAnim_Flip.Text()),
        (IntroAnimation.Blur, Str.Settings_Style_StartupAnim_Blur.Text()),
        (IntroAnimation.Hyperspace, Str.Settings_Style_StartupAnim_Hyperspace.Text()),
        (IntroAnimation.Hacker, Str.Settings_Style_StartupAnim_Hacker.Text()),
    ];

    /// <summary>
    /// [S-3529] The Motion line: the switch over all of it ([S-24264]), the three moments and the graphs' switch, each greyed and saying why
    /// while Windows' animations are off ([S-1010]) or, under the switch, while it is.
    /// </summary>
    public static SettingsSubmenu Motion(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        const string key = Keys.Motion;

        // [S-20353] With Windows' animation effects off nothing here plays: no moment whatever its style, no graph's glide.
        var design = host.State.Design;
        var windows = host.AnimationsEnabled ? null : Str.Shell_Motion_AnimationsOff.Text();
        var why = windows ?? (design.Animations ? null : Str.Shell_Motion_OffAbove.Text());
        SettingsLine Played(SettingsLine line) => AppearanceReach.Greyed(line, why);
        return new SettingsSubmenu(key, Str.Shell_Motion_Header.Text(), Glyphs.Motion,
        [
            AppearanceReach.Greyed(new SettingsToggle(key + "/animations", Str.Shell_Motion_Animations.Text(), Glyphs.Motion, design.Animations,
                on => host.Mutate(s => s.Design.Animations = on)), windows),

            // [S-6334] WR-72: the one switch for the widgets' live values: their graphs glide between two readings.
            Played(new SettingsToggle(key + "/smoothGraphs", Str.Shell_Motion_SmoothGraphs.Text(), Glyphs.ChartType, host.State.Design.SmoothGraphs,
                on => host.Mutate(s => s.Design.SmoothGraphs = on))),
            Played(Moment(host, key + "/startup", IntroMode.Startup, Glyphs.Startup, Str.Shell_Motion_Startup.Text())),
            Played(Moment(host, key + "/unlock", IntroMode.Unlock, Glyphs.Lock, Str.Shell_Motion_Unlock.Text())),
            Played(Moment(host, key + "/transition", IntroMode.Transition, Glyphs.View, Str.Shell_Motion_Transition.Text())),
        ]);
    }

    /// <summary>
    /// [S-1014] [S-20645] One moment, a section: its style (a choice), its length (a slider, 100 ms to
    /// 5 s in tenths of a second) and Play now, both there while it has a style. A new style or length is stored and played at once.
    /// </summary>
    private static SettingsSubmenu Moment(ISettingsMenuHost host, string key, IntroMode mode, string glyph, string text)
    {
        var design = host.State.Design;
        var current = IntroMotion.StyleFor(design, mode);

        void Set(Action<DesignState> change)
        {
            host.Mutate(s => change(s.Design));
            host.ReplayIntro(mode);
        }

        var styles = new List<SettingsRadio>();
        foreach (var (style, label) in IntroStyles())
        {
            var holds = style == current;
            styles.Add(new SettingsRadio(key + "/style/" + style, label, holds, () =>
            {
                if (!holds)
                {
                    Set(d => SetStyle(d, mode, style));
                }
            }));
        }

        List<SettingsLine> lines = [new SettingsChoice(key + "/style", Str.Settings_Nav_Style.Text(), glyph, styles)];

        // [S-20353] No style, nothing that lasts or plays.
        if (current != IntroAnimation.None)
        {
            lines.Add(new SettingsSlider(key + "/length", Str.Shell_Motion_Length.Text(), Glyphs.Timer, IntroMotion.MsFor(design, mode), DesignNumbers.AnimationMs.Min, DesignNumbers.AnimationMs.Max, DesignNumbers.AnimationMs.Step,
                Seconds, v => Set(d => SetLength(d, mode, v))));
            lines.Add(new SettingsCommand(key + "/play", Str.Shell_Motion_PlayNow.Text(), Glyphs.Play, () => host.ReplayIntro(mode)));
        }

        return new SettingsSubmenu(key, text, glyph, lines);
    }

    /// <summary>[S-1014] A length as the menu writes it: seconds to a tenth ("0.5 s"), short enough for the slider's value column.</summary>
    public static string Seconds(double ms) => $"{LocaleFormat.Number(ms / 1000, 1)} s";

    private static void SetStyle(DesignState design, IntroMode mode, IntroAnimation style)
    {
        switch (mode)
        {
            case IntroMode.Transition: design.TransitionAnimation = style; break;
            case IntroMode.Unlock: design.UnlockAnimation = style; break;
            default: design.IntroAnimation = style; break;
        }
    }

    private static void SetLength(DesignState design, IntroMode mode, double ms)
    {
        switch (mode)
        {
            case IntroMode.Transition: design.TransitionAnimationMs = ms; break;
            case IntroMode.Unlock: design.UnlockAnimationMs = ms; break;
            default: design.IntroAnimationMs = ms; break;
        }
    }
}
