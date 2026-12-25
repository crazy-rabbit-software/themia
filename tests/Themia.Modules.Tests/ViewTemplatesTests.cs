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
