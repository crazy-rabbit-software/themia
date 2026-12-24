using Themia.Core.Localization;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22124] What the lists of devices and their batteries say in their small forms: the words alone.</summary>
public sealed class BatteryFacesTests
{
    private static readonly BatteryFacts Pen = new("pen", "Surface Slim Pen 2", DeviceKind.Pen, "Pen", 18, true) { State = "Low" };
    private static readonly BatteryFacts Mouse = new("mouse", "MX Master 3S", DeviceKind.Mouse, "Mouse", 64, false);
    private static readonly BatteryFacts Phone = new("phone", "Pixel 8", DeviceKind.Phone, "Phone", null, false) { Away = "Not connected", AwayShort = "Offline" };
    private static readonly ListAnswer Answer = ListAnswer.Of("2", n => $"{n} connected");

    private static ListFace Of(IReadOnlyList<BatteryFacts> devices, ItemStyle style = ItemStyle.DenseList, params ItemPart[] hidden) => BatteryFaces.Of(devices, style, hidden, Answer, "g", Locale.En);

    [Fact]
    public void S22124_the_first_devices_battery_is_the_reading_with_its_type_as_the_short_name()
    {
        var face = Of([Pen, Mouse]);
        var reading = face.Reading!;
        Assert.Equal(("Surface Slim Pen 2", "18", "Low", 0.18, ColourRole.Critical, ColourRole.Critical), (reading.Name, reading.Bare, reading.Note, reading.Level, reading.Role, reading.LevelRole));
        Assert.Equal(["Pen"], reading.Short);
        Assert.Equal("100%", reading.Hold);
        Assert.StartsWith("18", reading.Figure, StringComparison.Ordinal);
        Assert.Equal((null, (ListFaceItem?)null, 40d), (face.Answer, face.First, face.Row));
        Assert.Equal(["MX Master 3S"], face.Others);

        // Not low: the text's colour, no word; a type longer than the name is no shorter way to say it.
        Assert.Equal((ColourRole.TextPrimary, ColourRole.Accent, null), (Of([Mouse]).Reading!.Role, Of([Mouse]).Reading!.LevelRole, Of([Mouse]).Reading!.Note));
        Assert.Empty(Of([Mouse with { Name = "K3", Type = "Keyboard" }]).Reading!.Short);
    }

    [Fact]
    public void S22124_parts_left_out_of_the_list_are_left_out_of_its_small_forms()
    {
        Assert.Null(Of([Pen], ItemStyle.List, ItemPart.Bar).Reading!.Level);
        Assert.Null(Of([Pen], ItemStyle.List, ItemPart.Subtitle).Reading!.Note);

        // A word the least list of that item size has no room for is not said by a smaller card either.
        var weak = Mouse with { State = "Weak signal" };
        Assert.Null(Of([weak], ItemStyle.List).Reading!.Note);
        Assert.Null(Of([Pen], ItemStyle.ColumnList).Reading!.Note);

        // Without that word the next device's name would stand in its place.
        Assert.Empty(Of([Pen, Mouse], ItemStyle.ColumnList).Others);
        var bare = Of([Pen], ItemStyle.List, ItemPart.End);
        Assert.Equal((null, Answer), (bare.Reading, bare.Answer));
    }

    /// <summary>[S-22124] An icon's cell says no "Low" at every size, and a low card shows one line of them: no small form says it, or it would go as the card grows.</summary>
    [Theory]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.RowList)]
    public void S22124_the_small_forms_of_icon_cells_say_the_name_and_the_battery_alone(ItemStyle style)
    {
        var face = Of([Pen, Mouse], style);
        Assert.Equal((null, "18", ColourRole.Critical), (face.Reading!.Note, face.Reading.Bare, face.Reading.Role));
        Assert.Empty(face.Others);
        Assert.Equal(("Pixel 8", "Offline"), (Of([Phone, Pen], style).First!.Name, Of([Phone, Pen], style).First!.End!.Text));
    }

    [Fact]
    public void S22124_a_first_device_without_a_battery_leaves_the_lists_answer_over_its_name_and_why()
    {
        // The user's own order put it first: the small form names it too, never another.
        var face = Of([Phone, Pen], ItemStyle.ColumnList);
        Assert.Equal((null, Answer, "Pixel 8", "Not connected", ItemRows.Narrow, 30d), (face.Reading, face.Answer, face.First!.Name, face.First.End!.Text, face.First.EndFrom, face.Row));
        Assert.Equal("g", Of([]).Glyph);
        Assert.Null(Of([]).Answer);
        Assert.Null(Of([]).First);
    }
}
