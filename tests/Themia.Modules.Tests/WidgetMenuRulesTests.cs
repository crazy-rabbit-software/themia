using Themia.App.Widgets;
using Themia.Core.Settings;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-2374] Karpo's menu rules (karpo-app <c>MenuRulesTests</c>, <c>MenuConventionTests.EveryNumberSaysItsUnit</c>) on every
/// widget's page: each kind's own lines and its style's, as a new widget of the kind has them (owner, 2026-11-19: "make
/// sure that you put the features of the karpo settings into themia too"). A kind added later keeps them or fails here.
/// What breaks a rule today and is still to be mended is <see cref="Allowed"/>, one line each; a line kept now fails too,
/// so the list only shrinks.
/// </summary>
public sealed class WidgetMenuRulesTests
{
    /// <summary>[S-2374] What still breaks a rule on a widget's page, by <see cref="RuleOffence.Key"/>: only shrinks.</summary>
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "R14 clock › Timezone", // its value "Current: Amsterdam, Berlin, …" is 57 characters
        "R21 stock › Shares owned", // the row's name is the unit
    };

    /// <summary>The kinds whose lines read a list only the running host installs (as <c>SettingOwnershipTests</c>).</summary>
    private static readonly string[] NeedsTheHost = ["brightness", "desktopItem", "disk", "diskRead", "diskWrite", "drive", "driveCapacity", "driveFileSystem", "driveFree", "driveType", "driveUsed", "drives", "gpu", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature"];

    /// <summary>[S-2374] A widget's entry as the rules read it.</summary>
    internal static RuleRow RowOf(SettingsLine entry)
    {
        RuleRow Row(RuleKind kind) => new(entry.Text, kind)
        {
            Glyph = entry.Glyph,
            Value = entry.Value,
            Danger = entry.Danger,
            Disabled = entry.Disabled,
            Colour = entry is SettingsColour or SettingsFill,
            Why = entry.Why,
        };

        return entry switch
        {
            SettingsSeparator => new RuleRow(string.Empty, RuleKind.Separator),
            SettingsNote => Row(RuleKind.Note),

            // [S-23400] A credit, no setting: a service's own name over the page's foot, every one with the link's icon.
            SettingsCommand credit when credit.Key.StartsWith(HostLines.SourceKey, StringComparison.Ordinal) => Row(RuleKind.Note),
            SettingsSlider or SettingsSteps or SettingsDuration => Row(RuleKind.Number),
            SettingsMoment or SettingsColour or SettingsFill or SettingsIcon or SettingsAsk => Row(RuleKind.Value),
            SettingsSearch => Row(RuleKind.Value),
            SettingsTicks ticks => Row(RuleKind.Level) with { Below = [.. ticks.Lines.Select(Inside)] },
            SettingsChoice choice => Row(RuleKind.Choice) with { Below = [.. entry.Children!.Select(Inside)] },
            SettingsSubmenu submenu => Row(RuleKind.Level) with { Thing = submenu.Order is not null, Below = [.. submenu.Lines.Select(Inside)] },
            SettingsRadio => Row(RuleKind.Option),
            SettingsToggle => Row(RuleKind.Toggle),
            SettingsLink => Row(RuleKind.Link),
            _ => Row(RuleKind.Action),
        };
    }

    /// <summary>[S-2348] An entry inside a card as drawn: no glyph of its setting, an icon of its own (a file's, a chosen one) kept.</summary>
    private static RuleRow Inside(SettingsLine entry)
    {
        var row = RowOf(entry);
        return entry.IconFile is not null || entry.Icon is not null ? row : row with { Glyph = null };
    }

    /// <summary>Every offence on every kind's page, each kind's path under its id.</summary>
    private static List<RuleOffence> Offences()
    {
        var found = new List<RuleOffence>();
        foreach (var module in ModuleRegistry.Widgets)
        {
            var kind = module.Descriptor.Id.Value;
            if (NeedsTheHost.Contains(kind))
            {
                continue;
            }

            var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
            var config = module.Descriptor.CreateDefault();
            module.MenuLines(menu, config);
            HostLines.Add(menu, module.Descriptor, config);

            var rows = menu.StyleLines.Concat(menu.Lines).Select(RowOf).ToList();
            found.AddRange(MenuRules.Check(rows).Select(o => o with { Path = kind + " › " + o.Path }));
        }

        return found;
    }

    /// <summary>[S-20500] The slider with the most stops there is: its ticks stand clear of each other on the one track.</summary>
    [Fact]
    public void S20500_no_widgets_slider_has_more_stops_than_its_track_shows_apart()
    {
        var most = 0;
        foreach (var module in ModuleRegistry.Widgets.Where(m => !NeedsTheHost.Contains(m.Descriptor.Id.Value)))
        {
            var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
            module.MenuLines(menu, module.Descriptor.CreateDefault());
            most = Math.Max(most, menu.StyleLines.Concat(menu.Lines).OfType<SettingsSteps>().Select(s => s.Stops.Count).DefaultIfEmpty().Max());
        }

        Assert.Equal(9, most);
        const double thumb = 18;
        Assert.True(ShellMetrics.Page.StopAt(1, most, ShellMetrics.Page.SlideTrack, thumb) - ShellMetrics.Page.StopAt(0, most, ShellMetrics.Page.SlideTrack, thumb) >= ShellMetrics.Page.Tick * 3);
    }

    [Fact]
    public void S2374_every_widgets_page_keeps_karpos_menu_rules()
    {
        var offences = Offences();
        var keys = offences.Select(o => o.Key).ToHashSet(StringComparer.Ordinal);
        var broken = offences.Where(o => !Allowed.Contains(o.Key)).GroupBy(o => o.Key).Select(g => g.First()).ToList();
        var mended = Allowed.Where(k => !keys.Contains(k)).ToList();

        var lines = broken.Select(o => $"        \"{o.Key}\", // {o.What}").ToList();
        if (Environment.GetEnvironmentVariable("THEMIA_MENU_RULES") is { Length: > 0 } dump)
        {
            File.WriteAllLines(dump, lines);
        }

        Assert.True(broken.Count == 0, "rules broken:\n" + string.Join("\n", lines));
        Assert.True(mended.Count == 0, "kept now; take them off the allowance:\n" + string.Join("\n", mended));
    }
}
