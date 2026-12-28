using Themia.Core.Links;
using Themia.Modules.Tests.Modules;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-11930] The app under the pointer beyond screen time: who lights it, and that only screen time picks.</summary>
public sealed class ViewLinksAppKindsTests
{
    [Theory]
    [InlineData("topProcesses")]
    [InlineData("mixer")]
    public void S11930_a_list_of_apps_shares_the_app_pointed_at_and_takes_no_part_in_the_pick(string id)
    {
        var links = ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links;

        Assert.Contains(LinkTopicId.HoveredApp, links.Publishes);
        Assert.Contains(LinkTopicId.HoveredApp, links.Follows);
        Assert.DoesNotContain(LinkTopicId.SelectedApp, links.Topics);
    }

    [Fact]
    public void S11930_only_the_screen_time_widgets_pick_an_app()
    {
        var pickers = ModuleRegistry.Widgets
            .Where(m => m.Descriptor.Links.Publishes.Contains(LinkTopicId.SelectedApp))
            .Select(m => m.Descriptor.Id.Value)
            .ToList();

        Assert.NotEmpty(pickers);
        Assert.All(pickers, id => Assert.StartsWith("screenTime", id, StringComparison.Ordinal));
    }
}
