using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-24060]..[S-24062] What every kind of thing a desktop icon stands for answers, whatever it is.</summary>
public sealed class DeskThingRulesTests
{
    [Fact]
    public void S24060_every_kind_of_thing_has_its_rules_once()
    {
        Assert.Equal(Enum.GetValues<DeskThingKind>().Order(), DeskThingRules.All.Select(r => r.Kind).Order());
        Assert.All(DeskThingRules.All, rules => Assert.Same(rules, DeskThingRules.Of(new DeskThing { Kind = rules.Kind })));
    }

    [Fact]
    public void S24060_a_thing_not_chosen_yet_has_a_picture_opens_nothing_and_wants_nothing_read()
        => Assert.All(DeskThingRules.All, rules =>
        {
            var thing = new DeskThing { Kind = rules.Kind };
            Assert.NotEmpty(DeskThings.Remembered(thing).Glyph);
            Assert.Equal(string.Empty, DeskThings.Target(thing));
            Assert.Empty(rules.Wants(thing, @"C:\").Feeds);
        });

    [Fact]
    public void S24061_a_live_thing_acts_only_when_it_is_opened_alone()
    {
        var one = DeskIcon.Of(new DeskIconFake { ItemId = "one", Thing = new DeskThing { Kind = DeskThingKind.Wifi, Id = "Home" } }, _ => false);
        var other = DeskIcon.Of(new DeskIconFake { ItemId = "other", Thing = new DeskThing { Kind = DeskThingKind.Drive, Id = @"E:\" } }, _ => false);

        Assert.Same(one, DesktopCommands.OpenedAlone([one]));
        Assert.Null(DesktopCommands.OpenedAlone([one, other]));
        Assert.Null(DesktopCommands.OpenedAlone([DeskIcon.Of(new DeskIconFake { ItemId = "w", Thing = new DeskThing { Kind = DeskThingKind.Wifi } }, _ => false)]));
    }

    [Fact]
    public void S24062_an_adapters_minute_is_kept_while_its_view_is_not_shown()
    {
        var wants = DeskThingRules.Of(DeskThingKind.Adapter).Wants(new DeskThing { Kind = DeskThingKind.Adapter, Id = "{lan}" }, @"C:\");

        Assert.Contains(new SeriesInterest(FeedKey.Create(SystemSource.Network), "{lan}"), wants.Series);
        Assert.Contains(FeedKey.Create(SystemSource.Network), wants.Feeds);
    }
}
