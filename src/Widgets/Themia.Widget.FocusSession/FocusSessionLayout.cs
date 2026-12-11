using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.FocusSession;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-18706] The focus session as one item on the bases (WR-59, WR-63): its glyph, "Focus session", what do not disturb or
/// Windows is doing (or its length) as its second line, the time left as its value (its length before it runs), the session's
/// progress as its bar; its one control Start or End session. On the gauge the arc is that progress. Sized for the widest
/// reading of its length (<see cref="FocusSessionRules.WidestClock"/>), so it never resizes as it counts.
/// </summary>
public static class FocusSessionLayout
{
    /// <summary>[S-11305] The widest the time reads for <paramref name="config"/>'s length, every figure an 8.</summary>
    public static ReadoutText Worst(FocusSessionConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var clock = FocusSessionRules.WidestClock(config.Minutes);
        return new ReadoutText(new string([.. clock.Select(c => char.IsDigit(c) ? '8' : c)]), LineUnder: true, OneReadout: true);
    }

    /// <summary>[S-18706] Its item's parts: the lead, the status line, the time, the session's bar; one control.</summary>
    public static ItemShape Shape { get; } = new(Lead: true, Subtitle: true, End: true, Bar: true, Note: false, Reading: true, BarAt: ItemBarAt.Value, Controls: 1);

    /// <summary>[S-18706] Its gauge: the widest time, the status line under it, its one control.</summary>
    public static GaugeSpec Gauge(FocusSessionConfig config) => new(Worst(config), Title: true, Controls: 1);

    /// <summary>[S-18706] The words its control may say: Start, End session.</summary>
    public static IReadOnlyList<string> Words(Locale locale) => [FocusSessionStr.Panels_Focus_Start.Text(locale), FocusSessionStr.Panels_Focus_End.Text(locale)];

    /// <summary>[S-18706] Its card: its base's (<see cref="BaseStyles.Sizing"/>), the control's widest words beside the texts.</summary>
    public static WidgetSizing Sizing(FocusSessionConfig config, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        string[] lines =
        [
            FocusSessionStr.Panels_Focus_Label.Text(locale), FocusSessionStr.Panels_Focus_QuietOn.Text(locale), FocusSessionStr.Panels_Focus_QuietUnavailable.Text(locale),
            FocusSessionStr.Panels_Focus_Windows.Text(locale), FocusSessionStr.Panels_Focus_WillQuiet.Text(locale), FocusSessionRules.Length(FocusSessionRules.MaxMinutes),
        ];
        return BaseStyles.Sizing(config.OnBase, Shape, ItemLayout.WidestLine(lines), ItemLayout.ValueWidth(Worst(config)), Gauge(config), Words(locale));
    }

    /// <summary>[S-4423] [S-4424] What do not disturb is doing, or Windows' own session, or what Start will do.</summary>
    public static string Status(FocusSessionConfig config, FocusSnapshot snapshot, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (snapshot.Session.Running)
        {
            if (!snapshot.WantsQuiet)
            {
                return FocusSessionRules.Length(config.Minutes);
            }

            return snapshot.Quiet switch
            {
                { On: true } => FocusSessionStr.Panels_Focus_QuietOn.Text(locale),
                { Block: not ToggleBlock.None and not ToggleBlock.Reading } => FocusSessionStr.Panels_Focus_QuietUnavailable.Text(locale),
                _ => FocusSessionRules.Length(config.Minutes),
            };
        }

        if (snapshot.WindowsFocus == true)
        {
            return FocusSessionStr.Panels_Focus_Windows.Text(locale);
        }

        return config.DoNotDisturb ? FocusSessionStr.Panels_Focus_WillQuiet.Text(locale) : FocusSessionRules.Length(config.Minutes);
    }

    /// <summary>[S-18706] The time it reads: what is left while it runs, else its length.</summary>
    public static string Clock(FocusSessionConfig config, FocusSnapshot snapshot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(config);
        return snapshot.Session.Running
            ? FocusSessionRules.Clock(snapshot.Session.Remaining(now))
            : FocusSessionRules.Clock(TimeSpan.FromMinutes(FocusSessionRules.ClampMinutes(config.Minutes)));
    }

    /// <summary>[S-18706] Its one control: Start, or End session while it runs.</summary>
    public static IReadOnlyList<ItemControl> ControlsOf(Locale locale, bool running, Action toggle)
        => [new ItemControl(running ? Themia.App.Shell.Glyphs.Dismiss : Themia.App.Shell.Glyphs.Play, (running ? FocusSessionStr.Panels_Focus_End : FocusSessionStr.Panels_Focus_Start).Text(locale), toggle)];

    /// <summary>[S-18706] Its one item: the name, the status, the time, the session's progress (none before it runs).</summary>
    public static Item Item(FocusSessionConfig config, FocusSnapshot snapshot, DateTimeOffset now, Locale locale, IReadOnlyList<ItemControl> controls)
    {
        ArgumentNullException.ThrowIfNull(config);
        var running = snapshot.Session.Running;
        return new Item(
            "focusSession",
            FocusSessionStr.Panels_Focus_Label.Text(locale),
            new ItemLead(FocusSessionModule.Glyph, running ? ColourRole.Accent : ColourRole.TextSecondary),
            Status(config, snapshot, locale),
            ItemEnd.Reading(Clock(config, snapshot, now), string.Empty),
            new ItemBar(running ? snapshot.Session.Progress(now) : 0))
        {
            Controls = controls,
        };
    }

    /// <summary>[S-18706] On the gauge: the session's progress, the time, the status under it.</summary>
    public static GaugeFill Fill(FocusSessionConfig config, FocusSnapshot snapshot, DateTimeOffset now, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new GaugeFill(snapshot.Session.Running ? snapshot.Session.Progress(now) : 0, Clock(config, snapshot, now), Title: Status(config, snapshot, locale));
    }
}
