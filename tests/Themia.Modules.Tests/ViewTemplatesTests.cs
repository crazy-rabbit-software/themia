using System.Text.Json;
using Themia.Core.Geometry;
using Themia.Core.Licensing;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-22971] The views Add a view offers filled.</summary>
public sealed class ViewTemplatesTests
{
    /// <summary>A small laptop, a common one, full HD, a wide screen, one stood upright; each over its taskbar.</summary>
    private static readonly ScaleScreen[] Desks =
    [
        new(new GridSpace(128, 72), new GridSpace(128, 67)),
        new(new GridSpace(153, 86), new GridSpace(153, 81)),
        new(new GridSpace(192, 108), new GridSpace(192, 103)),
        new(new GridSpace(344, 144), new GridSpace(344, 139)),
        new(new GridSpace(108, 192), new GridSpace(108, 187)),
    ];

    public static TheoryData<string> Ids() => [.. ViewTemplates.All.Select(t => t.Id)];

    [Theory]
    [MemberData(nameof(Ids))]
    public void S22971_every_widget_stands_on_the_desktop_clear_of_every_other(string id)
    {
        var template = ViewTemplates.Find(id)!;
        foreach (var desk in Desks)
        {
            foreach (var scale in new[] { 1, 1.25, 2 })
            {
                var boxes = ViewTemplates.Laid(template, desk, scale).Select(one => one.Box).ToList();
                var area = new CellBox(0, 0, desk.Area.Cols, desk.Area.Rows);
                Assert.All(boxes, box => Assert.True(area.Holds(box), $"{id} on {desk.Grid} at {scale}: {box} is off the desktop"));
                for (var i = 0; i < boxes.Count; i++)
                {
                    Assert.All(boxes.Skip(i + 1), other => Assert.False(boxes[i].Overlaps(other), $"{id} on {desk.Grid} at {scale}: {boxes[i]} over {other}"));
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void S22971_every_kind_is_installed_its_config_its_own_and_at_least_its_least_size(string id)
    {
        var screen = Desks[2];
        foreach (var (widget, box) in ViewTemplates.Laid(ViewTemplates.Find(id)!, screen))
        {
            Assert.True(WidgetPick.TryParse(widget.Kind, out var pick), $"{id}: '{widget.Kind}' is not installed");
            var config = pick.CreateConfig();
            if (widget.Config is { } fragment)
            {
                var known = StateJson.Options.GetTypeInfo(pick.Descriptor.ConfigType).Properties.Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
                using var document = JsonDocument.Parse(fragment);
                Assert.All(document.RootElement.EnumerateObject(), p => Assert.True(known.Contains(p.Name), $"{id}: {widget.Kind} has no '{p.Name}'"));
                config = StateJson.Merged(config, fragment) ?? throw new InvalidOperationException(widget.Kind);
                Assert.Empty(config!.Repair());
            }

            var built = WidgetInstance.Create(pick, new FracRect(0, 0, screen.Grid.X(box.W), screen.Grid.Y(box.H)));
            built.Config = config;
            var least = SizeFit.Limits(built, screen.Metrics, 1)!;
            Assert.True(built.W >= least.Width.Min - 1e-9 && built.H >= least.Height.Min - 1e-9, $"{id}: {widget.Kind} is smaller than it may be");
        }
    }

    /// <summary>
    /// [S-24453] The sizes each widget of these views still looks right at, in cells, as its renders at a series of sizes show: text at its own size, a
    /// bar slim, a graph calm, a list of four to eight rows, nothing cut and no empty room.
    /// </summary>
    private static readonly Dictionary<string, (int LeastW, int MostW, int LeastH, int MostH)> Good = new()
    {
        ["clock"] = (26, 34, 8, 13),
        ["clock on the wallpaper"] = (40, 70, 13, 24),
        ["date week"] = (24, 30, 10, 13),
        ["weatherNow"] = (30, 59, 18, 20),
        ["weatherForecast curve"] = (30, 59, 20, 22),
        ["rainNextHour"] = (30, 44, 10, 13),
        ["airQuality"] = (30, 44, 6, 6),
        ["sun"] = (30, 40, 8, 10),
        ["moon"] = (30, 40, 8, 10),
        ["calendarDay"] = (30, 40, 37, 43),
        ["tasks"] = (30, 34, 18, 27),
        ["email list"] = (30, 34, 19, 27),
        ["focusSession"] = (30, 40, 6, 6),
        ["notes"] = (30, 42, 20, 27),
        ["topProcesses table"] = (32, 36, 21, 27),
        ["cpu"] = (24, 30, 11, 14),
        ["gpu"] = (24, 30, 11, 14),
        ["memory"] = (24, 30, 11, 14),
        ["network"] = (24, 30, 11, 14),
        ["disk"] = (24, 30, 11, 14),
        ["drives standing"] = (30, 37, 13, 14),
        ["music"] = (30, 44, 10, 11),
        ["audioVisualizer bars"] = (30, 50, 10, 14),
        ["volume"] = (24, 40, 6, 6),
        ["mixer"] = (30, 40, 12, 18),
        ["rss"] = (36, 48, 27, 42),
        ["stock"] = (30, 36, 11, 16),
        ["quote"] = (30, 42, 10, 13),
        ["folder list"] = (26, 34, 21, 27),
        ["recentFiles details"] = (39, 48, 21, 27),
        ["clipboard"] = (30, 42, 21, 27),
        ["recycleBin"] = (30, 40, 6, 6),
    };

    [Theory]
    [MemberData(nameof(Ids))]
    public void S24453_every_widget_has_a_size_it_looks_right_at(string id)
    {
        foreach (var (widget, box) in ViewTemplates.Laid(ViewTemplates.Find(id)!, Desks[2]))
        {
            var name = widget.Bare ? $"{widget.Kind} on the wallpaper" : widget.Kind;
            var style = widget.Config is null ? null : JsonDocument.Parse(widget.Config).RootElement is var c && c.TryGetProperty("style", out var s) ? s.GetString() : null;
            Assert.True(Good.TryGetValue(style is null ? name : $"{name} {style}", out var good) || Good.TryGetValue($"{name} list", out good), $"{id}: no size is known for {name} {style}");
            Assert.True(box.W >= good.LeastW && box.W <= good.MostW && box.H >= good.LeastH && box.H <= good.MostH, $"{id}: {name} {style} is {box}, {good} looks right");
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void S24455_no_widget_stands_where_the_bar_of_views_covers_it(string id)
    {
        // A common laptop's desktop and larger; a smaller one has no room for both.
        foreach (var desk in Desks.Skip(1).Append(new(new GridSpace(137, 77), new GridSpace(137, 72))))
        {
            Assert.All(ViewTemplates.Laid(ViewTemplates.Find(id)!, desk), one => Assert.True(one.Box.Bottom <= desk.Area.Rows - ViewTemplates.Foot, $"{id} on {desk.Grid}: {one.Widget.Kind} reaches under the bar"));
        }
    }

    [Fact]
    public void S24454_the_large_clock_is_one_views_alone_and_nothing_else_stands_bare()
        => Assert.Equal([(ViewTemplates.Focus, "clock")], ViewTemplates.All.SelectMany(t => t.Widgets.Where(w => w.Bare).Select(w => (t, w.Kind))));

    [Theory]
    [MemberData(nameof(Ids))]
    public void S24451_one_cell_stands_between_neighbours_at_every_size_and_nothing_is_joined(string id)
    {
        var template = ViewTemplates.Find(id)!;
        foreach (var desk in Desks)
        {
            foreach (var scale in new[] { 0.7, 1, 1.25, 2 })
            {
                var boxes = ViewTemplates.Laid(template, desk, scale).Select(one => one.Box).ToList();
                var (right, foot) = (boxes.Max(b => b.Right), boxes.Max(b => b.Bottom));
                foreach (var box in boxes)
                {
                    var what = $"{id} on {desk.Grid} at {scale}: {box}";

                    // What stands beside it begins one cell on, and every side ends at a neighbour or at the edge of all of them.
                    var beside = boxes.Where(b => b.X >= box.Right && b.Y < box.Bottom && b.Bottom > box.Y).Select(b => b.X - box.Right).ToList();
                    var under = boxes.Where(b => b.Y >= box.Bottom && b.X < box.Right && b.Right > box.X).Select(b => b.Y - box.Bottom).ToList();
                    Assert.True(beside.Count == 0 ? box.Right == right : beside.Min() == 1, $"{what}: not one cell to its right");
                    Assert.True(under.Count == 0 ? box.Bottom == foot : under.Min() == 1, $"{what}: not one cell under it");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void S24452_a_larger_desktop_makes_no_widget_larger_and_a_common_laptop_none_smaller(string id)
    {
        var template = ViewTemplates.Find(id)!;
        var sizes = ViewTemplates.Laid(template, Desks[2]).Select(one => (one.Box.W, one.Box.H)).ToList();
        ScaleScreen[] others = [new(new GridSpace(137, 77), new GridSpace(137, 72)), new(new GridSpace(256, 144), new GridSpace(256, 139)), Desks[3]];
        Assert.All(others, desk => Assert.Equal(sizes, ViewTemplates.Laid(template, desk).Select(one => (one.Box.W, one.Box.H))));
        Assert.All(sizes.Zip(template.Widgets), p => Assert.Equal((p.First.W * 10.0, p.First.H * 10.0), (p.Second.Box.Right - p.Second.Box.X, p.Second.Box.Bottom - p.Second.Box.Y)));
    }

    [Fact]
    public void S24453_every_price_is_drawn_in_candles()
        => Assert.All(ViewTemplates.News.Widgets.Where(w => w.Kind == "stock"), w => Assert.Contains("candles", w.Config, StringComparison.Ordinal));

    [Fact]
    public void S22971_a_view_made_of_one_is_named_marked_and_filled_and_new_each_time()
    {
        var one = ViewTemplates.View(ViewTemplates.Focus, Desks[2]);
        var two = ViewTemplates.View(ViewTemplates.Focus, Desks[2]);

        Assert.Equal((Str.ViewTemplates_Focus.Text(), ViewTemplates.Focus.Glyph), (one.Name, one.Icon));
        Assert.Equal(ViewTemplates.Focus.Count, one.Widgets.Count);
        Assert.Equal(Desks[2].Grid, one.Design.Grid);
        Assert.Empty(one.Widgets.Select(w => w.Id).Intersect(two.Widgets.Select(w => w.Id)));
    }

    [Fact]
    public void S22971_they_are_offered_each_once_and_two_fit_the_free_allowance()
    {
        Assert.Equal(ViewTemplates.All, ViewTemplates.Offered());
        Assert.Equal(ViewTemplates.All.Count, ViewTemplates.All.Select(t => t.Id).Distinct().Count());
        Assert.All(ViewTemplates.All, t => Assert.InRange(t.Count, 3, LicenseRules.FreeWidgetLimit / 2));
    }
}
