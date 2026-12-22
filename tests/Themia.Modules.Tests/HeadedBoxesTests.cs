using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20450] The boxes the product itself draws a headed list at (a gallery card, a ready-made group's member) hold its head
/// and whole rows. A kind that gets a head gets 30 taller; its boxes written before that ended on half a row.
/// </summary>
public sealed class HeadedBoxesTests
{
    /// <summary>Headed kinds whose body fills any height (a page, a month, a grid of icons): they have no row to cut.</summary>
    private static readonly string[] Fluid = ["calendarWeek", "calendar", "calendarYear", "calendarStrip", "calendarDay", "scratchpad", "notes", "fence"];

    /// <summary>Kinds whose least is two rows (one and the add row under it).</summary>
    private static readonly string[] WithAddRow = ["tasks", "habitTracker"];

    private static double RowsOver(string kind, double height, WidgetSizing sizing)
    {
        var row = (sizing.Min.Height - HeadLayout.NaturalBand) / (WithAddRow.Contains(kind) ? 2 : 1);
        return (height - HeadLayout.NaturalBand) / row;
    }

    [Fact]
    public void S20450_every_headed_list_in_the_gallery_shows_its_head_and_whole_rows()
    {
        var judged = 0;
        foreach (var tab in CuratedLayouts.Shipped())
        {
            foreach (var card in CuratedLayouts.Load(tab, 2)!.Columns.SelectMany(c => c.Sections).SelectMany(s => s.Widgets))
            {
                // Another style than the kind's list (a forecast's grid, its curve) has no one row.
                var pick = CuratedLayouts.PickOf(card.Pick)!.Value;
                if (card.Style is not null || Fluid.Contains(card.Pick) || pick.Descriptor.CreateDefault() is not IHeaded)
                {
                    continue;
                }

                Assert.Null(card.Config);
                var rows = RowsOver(card.Pick, card.H * 10, SizeFit.Of(pick));
                Assert.True(rows >= 1 && rows == Math.Floor(rows), $"{tab}: {card.Pick} at {card.H} cells holds {rows:0.##} rows");
                judged++;
            }
        }

        Assert.True(judged >= 20, $"{judged} judged");
    }

    [Fact]
    public void S20450_every_headed_list_in_a_ready_made_group_shows_its_head_and_whole_rows()
    {
        var judged = 0;
        foreach (var group in ReadyMadeGroups.All)
        {
            foreach (var part in group.Widgets)
            {
                var pick = CuratedLayouts.PickOf(part.Kind)!.Value;
                if (Fluid.Contains(part.Kind) || pick.Descriptor.CreateDefault() is not IHeaded)
                {
                    continue;
                }

                var widget = FirstRunDesktop.Build(new FirstRunDesktop.Seed(part.Kind, new FracRect(0, 0, 0.1, 0.1), Config: part.Fragment))!;
                var rows = RowsOver(part.Kind, part.Box.Height, pick.Descriptor.Sizing(widget.Config));
                Assert.True(rows >= 1 && rows == Math.Floor(rows), $"{group.Id}: {part.Kind} at {part.Box.Height} holds {rows:0.##} rows");
                judged++;
            }
        }

        Assert.True(judged >= 10, $"{judged} judged");
    }

    [Theory]
    [InlineData("myDay")]
    [InlineData("nextMeetings")]
    public void S20450_the_meetings_under_the_next_one_still_show_four(string id)
    {
        var part = ReadyMadeGroups.Find(id)!.Widgets.Single(w => w.Kind == "meetings");
        Assert.Equal(HeadLayout.NaturalBand + (4 * 30), part.Box.Height);
    }
}
