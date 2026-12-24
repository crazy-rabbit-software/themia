using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-3652] What an event of a list offers.</summary>
public sealed class AgendaSpecTests
{
    [Fact]
    public void S3652_an_event_opens_and_joins_and_a_birthday_offers_nothing()
    {
        Assert.Equal(AgendaSpec.OpenId, KitMenu.Primary(AgendaSpec.Actions(openable: true, joins: true))?.Id);
        Assert.Equal([AgendaSpec.OpenId, AgendaSpec.JoinId], AgendaSpec.Actions(openable: true, joins: true).Select(a => a.Id));
        Assert.Empty(AgendaSpec.Actions(openable: false)); // CalDAV: no page to open

        // A click never joins a meeting: only the button and the menu's line do.
        Assert.Null(KitMenu.Primary(AgendaSpec.Actions(openable: false, joins: true)));
    }
}
