using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Xunit;

namespace Themia.Widget.Meetings.Tests;

/// <summary>
/// [S-21922] [S-21921] What the Meetings' rows and table draw, after cutting, walked every 10 from 20 to 800 on both clocks: only a name
/// is cut, a line of facts drops its last part whole.
/// </summary>
public sealed class MeetingRowsDrawnTests
{
    private static readonly DateTimeOffset Today = new(2026, 11, 12, 0, 0, 0, TimeSpan.Zero);
    private static readonly double[] Heights = [30, 40, 60];

    private static CalendarEvent At(string subject, double hour, double minutes, string? place = null, string? organizer = null, bool join = false) => new()
    {
        Id = subject,
        Subject = subject,
        Start = Today.AddHours(hour),
        End = Today.AddHours(hour).AddMinutes(minutes),
        AccountId = "a",
        Location = place,
        Organizer = organizer,
        JoinUrl = join ? "https://teams.microsoft.com/l/meetup-join/x" : null,
    };

    /// <summary>The next one, one with everything, one that runs into it, a bare one, and tomorrow's.</summary>
    private static readonly CalendarEvent[] Day =
    [
        At("Design review", 11, 45, "Room 4.12 · Microsoft Teams", "Ana Ruiz", join: true),
        At("Budget", 14, 90, "Room 2.01 · Building B", "Lena Hofer", join: true),
        At("Status call", 14.5, 30, "Microsoft Teams", "Jonas Weber"),
        At("1:1", 16, 30),
        At("Planning", 33.5, 60, organizer: "Ana Ruiz", join: true),
    ];

    private static double Wide(string text, TypeStep step) => Math.Ceiling(text.Length * step.FontSize * 0.52);

    private static IReadOnlyList<EventRow> Rows(Locale locale, double minutes)
        => [.. MeetingItems.Lines(Day, new MeetingsConfig(), new EventScope(Today.AddHours(10).AddMinutes(minutes), TimeZoneInfo.Utc, locale, _ => null, _ => null)).Where(l => l.IsItem).Select(l => l.Row!)];

    /// <summary>A text as it is drawn: whole, or what its lines hold with an ellipsis.</summary>
    private static string Drawn(EventText text)
    {
        var room = text.Box.Width * text.Lines;
        if (Wide(text.Text, text.Step) <= room)
        {
            return text.Text;
        }

        return text.Text[..Math.Max(0, (int)(room / (text.Step.FontSize * 0.52)) - 1)] + "…";
    }

    [Theory]
    [InlineData("en", 42)]
    [InlineData("de", 42)]
    [InlineData("en", 72)]
    [InlineData("de", 72)]
    public void S21922_a_row_drops_whole_facts_and_cuts_only_its_name(string code, double minutes)
    {
        var locale = code == "de" ? Locale.De : Locale.En;
        var times = EventRowLayout.TimeColumn(locale, Wide);
        foreach (var row in Rows(locale, minutes))
        {
            foreach (var height in Heights)
            {
                for (var width = 20.0; width <= 800; width += 10)
                {
                    Assert.DoesNotContain(EventRowLayout.Of(row, width, height, times, Wide, join: true).Texts,
                        t => t.Part != EventPart.Name && Drawn(t).EndsWith('…') && t.Text.Contains(ScheduleWords.Dot, StringComparison.Ordinal));
                }
            }
        }
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    public void S21921_every_value_of_the_table_stands_whole_and_a_wide_one_says_them_all(string code)
    {
        var locale = code == "de" ? Locale.De : Locale.En;
        var scope = new EventScope(Today.AddHours(10).AddMinutes(42), TimeZoneInfo.Utc, locale, _ => null, _ => null);
        var items = Rows(locale, 42).Select(r => MeetingItems.Item(r, scope)).ToList();
        var fields = MeetingItems.Fields(locale);
        double Widest(ItemField field) => items.Max(i => field switch
        {
            { Cell: >= 0 } => Wide(i.Cells[field.Cell].Text, FamilyType.Caption),
            { Part: ItemPart.Title } => Wide(i.Title, FamilyType.BodyStrong),
            { Part: ItemPart.End } => i.End is null ? 0 : 52,
            _ => Wide(i.Subtitle ?? string.Empty, FamilyType.Caption),
        });

        var shown = fields.Select(f => (f, Widest(f))).OrderBy(f => MeetingItems.Parts.ToList().IndexOf(f.f.Part)).ToList();
        HashSet<(ItemPart, int)> last = [];
        for (var width = 20.0; width <= 800; width += 10)
        {
            var columns = ItemTable.Choose(shown, f => fields.ToList().IndexOf(f), width - 24, lead: false);
            var stand = columns.Select(c => (c.Part, c.Cell)).ToHashSet();
            Assert.All(columns.Where(c => c.Part != ItemPart.Title), c => Assert.True(c.Width >= shown.Single(f => f.f.Part == c.Part && f.f.Cell == c.Cell).Item2, $"{width}: {c}"));
            last = stand;
        }

        Assert.Equal(fields.Count, last.Count);
    }
}
