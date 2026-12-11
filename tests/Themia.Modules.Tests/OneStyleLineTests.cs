using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-18686] WR-60 (owner, 2026-12-11: the base setting "should be called the same way it is called everywhere else"): the item
/// base's line reads "Style", so no kind's selection page may hold two lines called Style: a styled kind's picker (the page
/// draws it for every kind with two styles or more) and a line of its own of that name never stand together, in any of its styles.
/// </summary>
public sealed class OneStyleLineTests
{
    /// <summary>The kinds whose lines read a list only the running host installs (as <c>AskInPlaceGuardTests</c>).</summary>
    private static readonly string[] NeedsTheHost = ["brightness", "desktopItem", "disk", "diskRead", "diskWrite", "drive", "driveActivity", "driveCapacity", "driveFileSystem", "driveFree", "driveType", "driveUsed", "drives", "gpu", "gpuClock", "gpuDedicatedMemory", "gpuFan", "gpuLoad", "gpuMemoryClock", "gpuSharedMemory", "gpuTemperature"];

    [Fact]
    public void S18686_no_kind_s_page_holds_two_lines_called_style()
    {
        var style = Str.Styles_Label.Text();
        var offences = new List<string>();
        var walked = 0;
        foreach (var module in ModuleRegistry.Widgets)
        {
            var kind = module.Descriptor.Id;
            var picker = WidgetStyles.Offers(kind) ? 1 : 0;
            IEnumerable<int?> looks = picker > 0 ? WidgetStyles.For(kind).Select(s => (int?)s.Value) : [null];
            foreach (var look in looks)
            {
                var config = module.Descriptor.CreateDefault();
                if (look is { } value)
                {
                    WidgetStyles.Set(config, value);
                }

                var menu = new WidgetMenuLines(() => { }) { OpenSetting = _ => { } };
                try
                {
                    module.MenuLines(menu, config);
                }
                catch (InvalidOperationException) when (NeedsTheHost.Contains(kind.Value))
                {
                    break;
                }

                walked++;
                var named = picker + menu.StyleLines.Concat(menu.Lines).Count(l => l.Text == style);
                if (named > 1)
                {
                    offences.Add($"{kind.Value}{(look is null ? string.Empty : " / style " + look)}: {named} lines called Style");
                }
            }
        }

        Assert.True(offences.Count == 0, string.Join("\n", offences));
        Assert.True(walked > 100);
    }
}
