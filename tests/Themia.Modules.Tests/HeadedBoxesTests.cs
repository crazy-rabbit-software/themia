using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Storage;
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
    /// <summary>Headed kinds whose body fills any height (a page, a month, a grid of icons, a chart, a price, a level, a player, a drive, bars that share its height: its links are its items, its card a meter; the next event, one entry with its notes): they have no row to cut.</summary>
    private static readonly string[] Fluid = ["calendarWeek", "calendar", "calendarYear", "calendarStrip", "calendarDay", "meeting", "scratchpad", "notes", "fence", "screenTime", "screenTimeApps", "drive/drive", "drive/usbStick", "drive/networkDrive", "stock/stock", "stock/exchangeRate", "text", "quote", "recycleBin", "volume", "brightness", "music",
        // [S-22700] Columns and cells of drives and batteries: as high as the card, or a line of three.
        "bluetooth", "bluetoothDevice", "deviceBatteries", "drives/drives", "drives/usbSticks", "drives/networkDrives",
        // [S-24891] A grid first: its cells, no rows.
        "apps"];

    /// <summary>Kinds with an add row under their rows, a row tall.</summary>
    private static readonly string[] WithAddRow = ["tasks", "habitTracker"];

    /// <summary>[S-16742] A gallery card's config: its pick's, the file's fragment over it, its style.</summary>
    internal static WidgetConfig ConfigOf(CuratedWidget card)
    {
        var piece = CuratedBento.Piece(card)!;
        var config = piece.Pick!.Value.CreateConfig();
        config = piece.Config is { } fragment ? StateJson.Merged(config, fragment.ToJsonString()) : config;
        if (piece.Style is { } style)
        {
            WidgetStyles.Set(config, style);
            Assert.Equal(style, ((IStyled)config).StyleValue); // Set says whether it changed: a file may name the look the kind starts in.
        }

        return config;
    }

    /// <summary>The room its head takes: none where it is hidden.</summary>
    private static double Band(WidgetConfig config) => config is IHeaded { Head.Place: HeadPlace.Hidden } ? 0 : HeadLayout.NaturalBand;

    /// <summary>The rows <paramref name="height"/> holds under the head: a row is a new card's room under it over its rows.</summary>
    private static double RowsOver(string kind, double height, WidgetConfig config)
    {
        var rows = (config is IKitRows kit ? kit.Rows : 5) + (WithAddRow.Contains(kind) ? 1 : 0);
        // The forecast's row is every card's ([S-21211]): its new card ends on whole ones and the foot's few pixels.
        var row = kind == "weatherForecast" ? CardForms.Row
            : config is IListDensity { OffersDensity: true } list ? ItemGrid.Default().Whole(ItemLayout.RowNatural(list.Density))
            : config is IListLayout { ListKind: ItemStyle.Table } ? ItemGrid.Default().Whole(ItemLayout.TableNatural)
            : (SizeFit.Of(config).Natural.Height - Band(config)) / rows;
        return (height - Band(config)) / row;
    }

    /// <summary>A list under a title bar: a card with a bar and no items (a meter, a timer, the weather) has no rows to cut.</summary>
    private static bool HeadedList(WidgetPick pick)
        => pick.Descriptor.CreateDefault() is IHeaded && pick.Descriptor.Traits.HasFlag(WidgetTraits.HasItems);

    /// <summary>In the look its kind starts in, named in the file or not.</summary>
    private static bool InItsFirstLook(CuratedWidget card)
        => card.Style is null || (CuratedLayouts.PickOf(card.Pick)!.Value.CreateConfig() is IStyled first && ConfigOf(card) is IStyled shown && first.StyleValue == shown.StyleValue);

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
                if (!InItsFirstLook(card) || Fluid.Contains(card.Pick) || !HeadedList(pick))
                {
                    continue;
                }

                var rows = RowsOver(card.Pick, card.H * 10, ConfigOf(card));
                Assert.True(rows >= 1 && rows == Math.Floor(rows), $"{tab}: {card.Pick} at {card.H} cells holds {rows:0.##} rows");
                judged++;
            }
        }

        Assert.True(judged >= 16, $"{judged} judged");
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

        Assert.True(judged >= 8, $"{judged} judged");
    }

    [Theory]
    [InlineData("myDay")]
    [InlineData("nextMeetings")]
    public void S22915_the_day_stands_under_the_next_meeting(string id)
    {
        var widgets = ReadyMadeGroups.Find(id)!.Widgets;
        var (next, day) = (widgets.Single(w => w.Kind == "meeting"), widgets.Single(w => w.Kind == "calendarDay"));
        Assert.Equal(next.Box.Y + next.Box.Height, day.Box.Y);
    }
}
