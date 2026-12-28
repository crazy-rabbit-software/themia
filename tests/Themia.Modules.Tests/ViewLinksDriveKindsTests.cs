using Themia.Core.Links;
using Themia.Modules.Tests.Modules;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-11950] [S-11955] The drive and the Bluetooth device under the pointer: who points at one and who lights for one.</summary>
public sealed class ViewLinksDriveKindsTests
{
    [Theory]
    [InlineData("drive")]
    [InlineData("driveUsed")]
    [InlineData("driveFree")]
    [InlineData("driveCapacity")]
    [InlineData("driveFileSystem")]
    [InlineData("driveType")]
    [InlineData("disk")]
    [InlineData("drives")]
    [InlineData("folder")]
    public void S11950_a_drive_card_a_disk_atom_a_drives_item_and_a_folder_point_at_a_drive_and_a_list_answers(string id)
    {
        var links = Links(id);

        Assert.Contains(LinkTopicId.HoveredDrive, links.Publishes);
        Assert.Equal(id == "drives", links.Follows.Contains(LinkTopicId.HoveredDrive)); // [S-24533] a card of one thing shows nothing
    }

    [Theory]
    [InlineData("bluetooth")]
    [InlineData("bluetoothDevice")]
    [InlineData("deviceBatteries")]
    public void S11955_a_bluetooth_row_and_a_battery_row_point_at_a_device_and_a_list_answers(string id)
    {
        var links = Links(id);

        Assert.Contains(LinkTopicId.HoveredDevice, links.Publishes);
        Assert.Equal(id != "bluetoothDevice", links.Follows.Contains(LinkTopicId.HoveredDevice));
    }

    private static LinkUse Links(string id) => ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links;
}
