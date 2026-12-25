using Themia.Core.Files;
using Themia.Core.Model;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21778] An own icon drawn small by its fence: the icon the user chose, and drawn again when a better picture comes.</summary>
public sealed class SmallIconsTests
{
    private const string Emoji = "\U0001F680";

    private static DeskIconFake Mouse() => new() { Thing = new DeskThing { Kind = DeskThingKind.Bluetooth, Id = "mouse" } };

    private static GhostIcon Picture(byte shade) => new(1, 1, [shade, shade, shade, 255]);

    [Fact]
    public void S21778_the_chosen_picture_or_emoji_wins_over_the_automatic_one()
    {
        var own = Mouse();
        Assert.Equal(SmallIconSource.Thing, SmallIcons.Choose(own, pictureReadable: true));

        own.IconEmoji = Emoji;
        Assert.Equal(SmallIconSource.Emoji, SmallIcons.Choose(own, pictureReadable: true));

        (own.IconEmoji, own.IconPicture) = (null, @"C:\Pictures\rocket.png");
        Assert.Equal(SmallIconSource.Picture, SmallIcons.Choose(own, pictureReadable: true));
        Assert.Equal(SmallIconSource.Thing, SmallIcons.Choose(own, pictureReadable: false));

        Assert.Equal(SmallIconSource.Target, SmallIcons.Choose(new DeskIconFake { Target = @"C:\Tools\app.exe" }, pictureReadable: true));
    }

    [Fact]
    public void S21778_an_own_icon_no_card_drew_carries_its_emoji()
    {
        var own = Mouse();
        own.IconEmoji = Emoji;
        Assert.Equal(Emoji, SmallIcons.Item(DesktopItemKeys.Of(own), own, new KeptIcons()).Emoji);
    }

    [Fact]
    public void S21777_a_things_small_icon_is_its_glyph()
    {
        var own = Mouse();
        own.Thing!.Device = Themia.Sdk.Devices.DeviceKind.Mouse;
        Assert.Equal(Themia.Sdk.Devices.DeviceItems.Glyph(Themia.Sdk.Devices.DeviceKind.Mouse), SmallIcons.Item(DesktopItemKeys.Of(own), own, new KeptIcons()).Glyph);
        Assert.Null(SmallIcons.Item("own", new DeskIconFake { Target = @"C:\Tools\app.exe" }, new KeptIcons()).Glyph);
    }

    [Fact]
    public void S21778_a_better_picture_is_another_small_icon_and_the_same_again_is_not()
    {
        var own = Mouse();
        var key = DesktopItemKeys.Of(own);
        var kept = new KeptIcons();
        string Drawn() => SmallIcons.Item(key, own, kept).Drawn;

        var before = Drawn();
        Assert.True(kept.Keep(key, own, Picture(10)));
        var first = Drawn();
        Assert.NotEqual(before, first);

        Assert.False(kept.Keep(key, own, Picture(10)));
        Assert.Equal(first, Drawn());

        Assert.True(kept.Keep(key, own, Picture(20)));
        Assert.NotEqual(first, Drawn());
        Assert.Equal(20, kept.Of(key, own)!.Value.Bgra[0]);
    }

    [Fact]
    public void S21778_a_picture_kept_of_another_look_is_not_drawn()
    {
        var own = Mouse();
        var key = DesktopItemKeys.Of(own);
        var kept = new KeptIcons();
        kept.Keep(key, own, Picture(10));

        own.IconEmoji = Emoji;
        Assert.Null(kept.Of(key, own));
        Assert.False(kept.Keep(key, own, new GhostIcon(0, 0, [])));
    }
}
