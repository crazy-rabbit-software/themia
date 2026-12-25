using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20450] The boxes the product itself draws a headed list at (a gallery card, a ready-made group's member) hold its head
/// and whole rows. A kind that gets a head gets 30 taller; its boxes written before that ended on half a row.
/// </summary>
public sealed class HeadedBoxesTests
{
    /// <summary>Headed kinds whose body fills any height (a page, a month, a grid of icons, a chart, a price, a level, a drive: its links are its items, its card a meter): they have no row to cut.</summary>
    private static readonly string[] Fluid = ["calendarWeek", "calendar", "calendarYear", "calendarStrip", "calendarDay", "scratchpad", "notes", "fence", "screenTime", "drive/drive", "drive/usbStick", "drive/networkDrive", "stock/stock", "stock/exchangeRate", "text", "quote", "recycleBin", "volume", "brightness",
        // [S-22700] Columns and cells of drives and batteries: as high as the card, or a line of three.
        "bluetooth", "bluetoothDevice", "deviceBatteries", "drives/drives", "drives/usbSticks", "drives/networkDrives"];

    /// <summary>Kinds with an add row under their rows, a row tall.</summary>
    private static readonly string[] WithAddRow = ["tasks", "habitTracker"];

    /// <summary>The rows <paramref name="height"/> holds under the head: a row is a new card's room under it over its rows.</summary>
    private static double RowsOver(string kind, double height, WidgetConfig config)
    {
        var rows = (config is IKitRows kit ? kit.Rows : 5) + (WithAddRow.Contains(kind) ? 1 : 0);
        // The forecast's row is every card's ([S-21211]): its new card ends on whole ones and the foot's few pixels.
        var row = kind == "weatherForecast" ? CardForms.Row
            : config is IListDensity { OffersDensity: true } list ? ItemGrid.Default().Whole(ItemLayout.RowNatural(list.Density))
            : (SizeFit.Of(config).Natural.Height - HeadLayout.NaturalBand) / rows;
        return (height - HeadLayout.NaturalBand) / row;
    }

    /// <summary>A list under a title bar: a card with a bar and no items (a meter, a timer, the weather) has no rows to cut.</summary>
    private static bool HeadedList(WidgetPick pick)
        => pick.Descriptor.CreateDefault() is IHeaded && pick.Descriptor.Traits.HasFlag(WidgetTraits.HasItems);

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
                if (card.Style is not null || Fluid.Contains(card.Pick) || !HeadedList(pick))
                {
                    continue;
                }

                Assert.Null(card.Config);
                var rows = RowsOver(card.Pick, card.H * 10, pick.CreateConfig());
                Assert.True(rows >= 1 && rows == Math.Floor(rows), $"{tab}: {card.Pick} at {card.H} cells holds {rows:0.##} rows");
                judged++;
            }
        }

        Assert.True(judged >= 18, $"{judged} judged");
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
                if (Fluid.Contains(part.Kind) || !HeadedList(pick))
                {
                    continue;
                }

                var widget = FirstRunDesktop.Build(new FirstRunDesktop.Seed(part.Kind, new FracRect(0, 0, 0.1, 0.1), Config: part.Fragment))!;
                var rows = RowsOver(part.Kind, part.Box.Height, widget.Config);
                Assert.True(rows >= 1 && rows == Math.Floor(rows), $"{group.Id}: {part.Kind} at {part.Box.Height} holds {rows:0.##} rows");
                judged++;
            }
        }

        Assert.True(judged >= 10, $"{judged} judged");
    }

    [Theory]
    [InlineData("myDay", false)]
    [InlineData("nextMeetings", true)]
    public void S22915_the_day_stands_under_the_next_meeting(string id, bool timeline)
    {
        var widgets = ReadyMadeGroups.Find(id)!.Widgets;
        var (next, day) = (widgets.Single(w => w.Kind == "meeting"), widgets.Single(w => w.Kind == "calendarDay"));
        Assert.Equal(next.Box.Y + next.Box.Height, day.Box.Y);
        Assert.Equal(timeline, day.Fragment?.Contains("timeline", StringComparison.Ordinal) == true);
    }
}
