using Themia.Core.Links;
using Themia.Modules.Tests.Modules;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-11945] The file under the pointer: who points at one and who lights for one.</summary>
public sealed class ViewLinksFileKindsTests
{
    [Theory]
    [InlineData("folder")]
    [InlineData("recentFiles")]
    [InlineData("fileQuery")]
    [InlineData("desktopItem")]
    public void S11945_a_folder_entry_a_recent_file_and_a_desktop_icon_point_at_a_file_and_a_list_answers(string id)
    {
        var links = ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links;

        Assert.Contains(LinkTopicId.HoveredFile, links.Publishes);
        Assert.Equal(id != "desktopItem", links.Follows.Contains(LinkTopicId.HoveredFile)); // [S-24533] a card of one thing shows nothing
    }
}
