using Themia.Core.Localization;
using Themia.Modules.Tests.Modules;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-18649] Every kind whose items can stand as tiles (a single item's Tile base, a list's Grid) states its tiles' widest value
/// (WR-51: "One size per kind"), so a new kind cannot draw tiles whose value size follows the value shown.
/// </summary>
public sealed class TileValueTests
{
    /// <summary>
    /// The kinds whose widest value does not fit a tile at the smallest step: a value that wide is cut with its ellipsis. The clock's
    /// 12-hour time is not cut: its tile lets its glyph go and the time takes the band's whole width ([S-6026], <c>ClockItem.Lead</c>).
    /// </summary>
    private static readonly HashSet<string> Cut = new(StringComparer.Ordinal) { "alarm", "clock", "countdown", "networkAdapters", "recycleBin", "stock", "sun" };

    [Fact]
    public void S18649_every_tile_kind_states_its_widest_value()
    {
        var tiles = new List<string>();
        var cut = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var module in ModuleRegistry.Widgets)
        {
            var kind = module.Descriptor.Id.Value;
            var config = module.Descriptor.CreateDefault();
            if (config is not (IItemBase or IItemList))
            {
                continue;
            }

            tiles.Add(kind);
            var stated = Assert.IsAssignableFrom<ITileValue>(config);
            foreach (var locale in LanguageResolver.All)
            {
                if (stated.TileWidest(locale) is { } widest)
                {
                    Assert.False(string.IsNullOrWhiteSpace(widest.Value), $"{kind} ({locale}) states an empty widest value");
                    // Which kinds are cut is named in English: the estimate of other scripts' figures is wider than they draw.
                    if (locale == Locale.En && !TileLayout.Fits(widest, lead: true))
                    {
                        cut.Add(kind);
                    }
                }
            }
        }

        Assert.NotEmpty(tiles);

        // [S-19403] A single metric states its gauge's widest where it has one, else the one widest reading of every metric
        // (MetricRules.WidestValue): no kind states its own yet, so a metric's tile without a gauge range of its own is cut at
        // that width. Those are named by rule, not by hand, until each kind states its own.
        var metrics = ModuleRegistry.Widgets.OfType<MetricModule>()
            .Where(m => !TileLayout.Fits(MetricRules.Widest(m.Kind), lead: true)).Select(m => m.Kind.Id);
        Assert.True(Cut.Union(metrics).ToHashSet(StringComparer.Ordinal).SetEquals(cut), $"cut: {string.Join(", ", cut)}");
    }
}
