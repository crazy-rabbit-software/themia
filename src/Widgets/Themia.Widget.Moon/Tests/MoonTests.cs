using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>
/// [S-11120] [S-11121] [S-6051] The moon reading: its item, its sizes and the month of phases.
/// </summary>
public sealed class MoonTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    [Fact]
    public void S11121_the_disc_is_the_item_bases_one_face_one_item_tall()
    {
        var sizing = MoonLayout.Sizing(new MoonConfig());
        var face = ItemLayout.Face(MoonLayout.Shape, 0, ItemLayout.ReadingWidth);

        Assert.True(sizing.KeepsHeight);
        Assert.Equal(face.Natural.Height, sizing.Natural.Height);
        Assert.Equal(sizing.Natural.Height, sizing.Max.Height);
        Assert.Equal(300, sizing.Natural.Width);
        Assert.InRange(sizing.Min.Width, 220, 300);
        Assert.True(MoonLayout.Shape.Reading);
        Assert.Equal(ItemBarAt.Value, MoonLayout.BarAt);
    }

    [Fact]
    public void S11120_the_disc_item_is_the_moon_its_phase_the_next_full_or_new_moon_and_how_much_is_lit()
    {
        // 2026-02-10 20:00 in Zurich: a waning moon a week before the new moon of 17 February.
        var moment = new DateTimeOffset(2026, 2, 10, 20, 0, 0, TimeSpan.FromHours(1));
        var moon = MoonPhase.At(moment);
        var item = MoonLayout.Item(Locale.En, moment, Zurich);

        // The kind's own name is the title (the owner's single readings), the phase leads the line before the next event.
        Assert.Equal("Moon", item.Title);
        Assert.Equal(MoonLayout.LeadKey, item.Lead!.Key);
        Assert.Equal(Glyphs.Moon, item.Lead.Glyph);
        Assert.StartsWith($"{MoonPhase.Label(Locale.En, moon.Name)} · {MoonPhase.Label(Locale.En, MoonPhaseName.NewMoon)} · ", item.Subtitle, StringComparison.Ordinal);
        Assert.Equal(ItemEndKind.Reading, item.End!.Kind);
        Assert.Equal(ItemEnd.Percent(Locale.En, moon.Illumination), item.End);
        Assert.Equal(moon.Illumination, item.Bar!.To, 9);
    }

    [Fact]
    public void S11120_the_line_names_the_event_on_its_day_where_the_observer_is()
    {
        // 23:30 UTC on 16 February is already the 17th in Zurich.
        var next = new MoonEvent(MoonPhaseName.FullMoon, new DateTimeOffset(2026, 2, 16, 23, 30, 0, TimeSpan.Zero));
        var day = LocaleFormat.Date(Locale.En, new DateOnly(2026, 2, 17), DateStyle.MonthDay);

        Assert.Equal($"{MoonPhase.Label(Locale.En, MoonPhaseName.FullMoon)} · {day}", MoonLayout.Next(Locale.En, next, Zurich));
    }

    [Fact]
    public void S11121_S15805_the_phase_month_is_seven_discs_across_five_rows_down_its_name_over_them_down_to_12_discs()
    {
        var sizing = MoonLayout.Sizing(new MoonConfig { Style = MoonStyle.PhaseMonth });

        // [S-15805] WR-14: down to where a cell's disc is the glyph floor, 12, its name kept over the cells.
        var room = Math.Ceiling(ScaleFloor.Glyph * MoonLayout.Pitch / MoonLayout.Disc);
        Assert.Equal(new SizeDip(7 * room, 12 + 16 + (5 * room)), sizing.Min);
        Assert.True(MoonLayout.Cells(sizing.Min.Width, sizing.Min.Height - 12 - 16, 31).Disc >= ScaleFloor.Glyph);
        // [S-15673] The grid its discs' ink: six pitches and a disc across, four and a disc down.
        Assert.Equal(new SizeDip(24 + (6 * 28) + 20, 12 + 16 + 8 + (4 * 28) + 20 + 12), sizing.Natural);
        Assert.True(MoonLayout.Columns * MoonLayout.Rows >= 31);
    }

    [Theory]
    [InlineData(212, 144, 31)]
    [InlineData(900, 264, 30)]
    [InlineData(330, 94, 28)]
    public void S15805_the_months_day_cells_are_the_cards_grid_a_disc_in_the_middle_of_each(double width, double height, int days)
    {
        // WR-9, WR-2, WR-3: at 900x300 the discs had stood on a fixed 28 pitch, 275 DIP of the card empty either side.
        var cells = MoonLayout.Cells(width, height, days);

        Assert.Equal((days + 6) / 7, cells.Rows);
        Assert.Equal(width, MoonLayout.Columns * cells.CellWidth, 6);
        Assert.Equal(height, cells.Rows * cells.CellHeight, 6);

        // The disc keeps its share of the cell's shorter side (a 20 in a 28), today's ring the whole of it.
        Assert.Equal(Math.Min(cells.CellWidth, cells.CellHeight), cells.Ring, 6);
        Assert.Equal(cells.Ring * MoonLayout.Disc / MoonLayout.Pitch, cells.Disc, 6);
        Assert.True(cells.Disc < cells.Ring);
    }

    [Fact]
    public void S15805_a_new_month_card_draws_its_discs_at_their_own_size()
    {
        // The natural card (212x180) gives the cells 212 x 152 (its name over them): about the old 28 pitch.
        var sizing = MoonLayout.Sizing(new MoonConfig { Style = MoonStyle.PhaseMonth });
        var cells = MoonLayout.Cells(sizing.Natural.Width, sizing.Natural.Height - 12 - FamilyType.Caption.LineHeight, 31);
        Assert.InRange(cells.Disc, MoonLayout.Disc - 1, MoonLayout.Disc + 2);
    }
    [Fact]
    public void S6051_the_phase_month_is_every_day_of_this_month_today_marked_once()
    {
        var now = new DateTimeOffset(2026, 2, 10, 20, 0, 0, TimeSpan.FromHours(1));
        var days = MoonMonth.Days(now, Zurich);

        Assert.Equal(28, days.Count);
        Assert.Equal(new DateOnly(2026, 2, 1), days[0].Date);
        Assert.Equal(new DateOnly(2026, 2, 10), days.Single(d => d.Today).Date);

        // A day on, the moon is a 29.53rd of its cycle further, wrapping at the new moon.
        for (var i = 1; i < days.Count; i++)
        {
            var step = (days[i].Phase - days[i - 1].Phase + 1) % 1;
            Assert.Equal(1 / 29.53058867, step, 3);
        }

        Assert.Equal(MoonPhase.At(new DateTimeOffset(2026, 2, 10, 12, 0, 0, TimeSpan.FromHours(1))).Phase, days[9].Phase, 9);
    }
}
