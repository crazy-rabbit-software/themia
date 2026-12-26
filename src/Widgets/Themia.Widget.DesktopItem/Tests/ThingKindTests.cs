using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Widget.DesktopItem;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>[S-24063] The icon's side of every kind of thing, and what an icon wants kept fresh.</summary>
public sealed class ThingKindTests
{
    [Fact]
    public void S24063_every_kind_of_thing_has_an_icon_that_names_it_and_asks_for_it()
    {
        Assert.Equal(Enum.GetValues<DeskThingKind>().Order(), ThingKind.All.Select(k => k.Kind).Order());
        Assert.All(ThingKind.All, kind =>
        {
            var config = new DesktopItemConfig { Thing = new DeskThing { Kind = kind.Kind } };
            Assert.Equal(kind.Label.Text(), config.OwnName);
            Assert.Equal(kind.Setup.Text(), ((ISetupRule)config).SetupSentence);
        });
    }

    [Fact]
    public void S24063_an_icon_wants_read_what_its_thing_draws_and_any_other_icon_nothing()
    {
        Assert.Contains(FeedKey.Create(SystemSource.Network), SystemInterests.For(new DesktopItemConfig { Thing = new DeskThing { Kind = DeskThingKind.Adapter, Id = "{lan}" } }, @"C:\").Feeds);
        Assert.Empty(SystemInterests.For(new DesktopItemConfig { Target = "https://example.com" }, @"C:\").Feeds);
        Assert.Empty(SystemInterests.For(new DesktopItemConfig { Item = @"C:\Users\x\Desktop\a.txt" }, @"C:\").Feeds);
    }
}
