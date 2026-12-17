using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Tasks.Tests;

/// <summary>[S-18850] The task list's head: its band counted in the sizing, its search over the tasks' titles.</summary>
public sealed class TasksHeadTests
{
    [Fact]
    public void S18850_the_head_is_counted_in_the_least_natural_and_most()
    {
        foreach (var density in new[] { Themia.Sdk.Items.ItemDensity.Compact, Themia.Sdk.Items.ItemDensity.Regular })
        {
            var config = new TasksConfig { Density = density };
            var body = KitSizing.Sizing(config.RowsShown, addFooter: true);
            var sizing = new TasksModule().Descriptor.Sizing(config);
            Assert.Equal((body.Min.Height + 30, body.Natural.Height + 30), (sizing.Min.Height, sizing.Natural.Height));
            Assert.Equal((body.Min.Width, body.Natural.Width), (sizing.Min.Width, sizing.Natural.Width));
            Assert.True(sizing.Max.Height >= body.Max.Height);
        }
    }

    [Fact]
    public void S18850_the_heads_search_finds_tasks_by_their_title_in_their_order()
    {
        TaskItem[] tasks =
        [
            new("t1", "l1", "Pick up the parcel", Completed: false),
            new("t2", "l1", "Water the plants", Completed: true),
            new("t3", "l1", "Send the invoice", Completed: false, DueRaw: "parcel"),
        ];

        Assert.Equal(["t1"], HeadSearch.Filter(tasks, "PARCEL", t => [t.Title]).Select(t => t.Id));
        Assert.Equal(["t1", "t2"], HeadSearch.Filter(tasks, "the p", t => [t.Title]).Select(t => t.Id));
        Assert.Same(tasks, HeadSearch.Filter(tasks, string.Empty, t => [t.Title]));
        Assert.Empty(HeadSearch.Filter(tasks, "dentist", t => [t.Title]));
    }
}
