using Themia.Core.Links;
using Themia.Modules.Tests.Modules;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-11940] [S-24530] Who takes part for a person and a task: a contact is a person; a mail, a meeting and an event are themselves and belong to
/// theirs, so a contact pointed at means every one of them and one mail means the contact, never the sender's other mails.
/// </summary>
public sealed class ViewLinksPersonKindsTests
{
    private static LinkUse Links(string id) => ModuleRegistry.Widgets.Single(m => m.Descriptor.Id.Value == id).Descriptor.Links;

    [Fact]
    public void S11940_every_widget_that_knows_a_person_publishes_and_follows_one()
    {
        string[] people = ["calendar", "calendarAgenda", "calendarDay", "calendarStrip", "calendarWeek", "calendarYear", "contact", "contacts", "email", "meeting"];
        IEnumerable<string> Of(Func<LinkUse, IReadOnlyList<LinkTopicId>> side)
            => ModuleRegistry.Widgets.Where(m => side(m.Descriptor.Links).Contains(LinkTopicId.HoveredPerson)).Select(m => m.Descriptor.Id.Value).Order(StringComparer.Ordinal);

        Assert.Equal(people.Except(["contact"]), Of(l => l.Follows)); // [S-24533] a card of one thing shows nothing
        Assert.Equal(people, Of(l => l.Publishes));
    }

    [Theory]
    [InlineData("email", LinkTopicId.HoveredMessage)]
    [InlineData("meeting", LinkTopicId.HoveredEvent)]
    [InlineData("calendar", LinkTopicId.HoveredEvent)]
    [InlineData("tasks", LinkTopicId.HoveredTask)]
    public void S11965_an_item_is_itself_first(string id, LinkTopicId topic)
    {
        Assert.Contains(topic, Links(id).Publishes);
        Assert.Contains(topic, Links(id).Follows);
    }
}
