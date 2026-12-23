using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-11540]..[S-11546] [S-17683] Each calendar kind's and style's size follows its own settings, never the box.</summary>
public sealed class CalendarSizingTests
{
    private static WidgetDescriptor KindOf(CalendarKindConfig config) => config switch
    {
        CalendarAgendaConfig => new CalendarAgendaModule().Descriptor,
        CalendarYearConfig => new CalendarYearModule().Descriptor,
        CalendarDayConfig => new CalendarDayModule().Descriptor,
        CalendarWeekConfig => new CalendarWeekModule().Descriptor,
        CalendarStripConfig => new CalendarStripModule().Descriptor,
        _ => new CalendarModule().Descriptor,
    };

    private static WidgetSizing Of(CalendarKindConfig config) => KindOf(config).Sizing(config);

    [Fact]
    public void S21895_the_agenda_is_300_by_240_new()
        => Assert.Equal(new SizeDip(300, 240), Of(new CalendarAgendaConfig()).Natural);

    [Fact]
    public void S11540_the_agenda_plans_one_column_of_its_lines_at_every_width()
    {
        var choices = new KitChoices(KitShow.None) { Rows = CalendarSizing.AgendaShown(new CalendarAgendaConfig { Lines = 2 }) };
        var plan = KitPlanner.Plan(new WidgetArea(900, 300), AgendaSpec.Spec, choices);
        Assert.Equal((1, 2), (plan.Columns, plan.Lines));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S11542_S15672_a_year_is_twelve_months_cells_edge_to_edge_and_a_larger_card_draws_them_larger(bool numbers)
    {
        var sizing = Of(new CalendarYearConfig { HiddenParts = numbers ? [] : [CalendarYearPart.DayNumbers] });

        // [S-15789] Its least is one month's cell under the head ([S-20230]), [S-17795] never narrower than the head
        // needs for the year, its arrows and the search icon: 12 + "2026" + 8 + three buttons of 24 - 4 + 12, 140 (130 cut it):
        // two squares' months (160), one numbers' month (130 of the 140).
        var least = CalendarSizing.YearCell(CalendarSizing.Year(numbers));

        // A new one: 4 × 3 cells, each its small month and the padding round it in whole grid cells, no inset round them.
        var fit = CalendarSizing.Year(numbers);
        Assert.Equal((12, 4, 3, numbers, numbers), (fit.Months, fit.Columns, fit.Rows, fit.Numbers, fit.Weekdays));
        var cell = CalendarSizing.YearCell(fit);
        Assert.Equal(numbers ? new SizeDip(130, 150) : new SizeDip(80, 80), cell);
        Assert.Equal(new SizeDip(4 * cell.Width, HeadLayout.NaturalBand + (3 * cell.Height)), sizing.Natural);
        Assert.True(Of(new CalendarYearConfig { HiddenParts = [] }).Natural.Width > Of(new CalendarYearConfig()).Natural.Width);

        // A new card: 4 × 3 cells at their one size.
        var natural = CalendarSizing.YearCells(fit, sizing.Natural.Width, sizing.Natural.Height - HeadLayout.NaturalBand, ItemGrid.Default());
        Assert.Equal((4, 3), (natural.Columns, natural.Lines));
        Assert.Equal((cell.Width, cell.Height), (natural.Across.Pitch, natural.Down.Pitch));
    }

    [Fact]
    public void S15780_S16438_the_months_keep_their_size_and_a_wider_card_holds_more_a_line_the_last_line_cut()
    {
        var fit = CalendarSizing.Year(false);
        var grid = ItemGrid.Default();

        // 80 × 80 cells at every size (WR-4, WR-6): 350 wide holds four whole a line (no month cut by the right edge with
        // later ones under it); 900 all twelve on one; a narrow card one; the lines the height reaches, the last cut by the foot.
        // [S-16438] Whole columns at their one size, the room past them less than a cell (owner: "Fixed size, gap at right").
        var reach = CalendarSizing.YearCells(fit, 350, 240, grid);
        Assert.Equal((4, 80.0, 80.0, 3), (reach.Columns, reach.Across.Pitch, reach.Down.Pitch, reach.Lines));
        Assert.Equal(4, CalendarSizing.YearCells(fit, 330, 140, grid).Columns);
        Assert.Equal(6, CalendarSizing.YearCells(fit, 520, 600, grid).Columns);
        Assert.Equal(12, CalendarSizing.YearCells(fit, 1800, 120, grid).Columns);
        Assert.Equal(1, CalendarSizing.YearCells(fit, 60, 1600, grid).Columns);
        Assert.Equal(80, CalendarSizing.YearCells(fit, 520, 600, grid).Across.Pitch);
        Assert.Equal(80, CalendarSizing.YearCells(fit, 1800, 120, grid).Across.Pitch);
    }

    [Fact]
    public void S11544_S14500_a_month_of_dots_is_six_weeks_of_three_cells()
    {
        // The head (30), the weekday line (20), six weeks of three cells; every cell from there.
        var sizing = Of(new CalendarWidgetConfig());
        Assert.Equal(30 + 20 + (6 * 30), sizing.Natural.Height);
        Assert.Equal(300d, sizing.Natural.Width); // [S-15798]
        Assert.Empty(sizing.Problems());
        Assert.Equal(MonthStyle.Month, new CalendarWidgetConfig().Style); // [S-17684] Dots, a new one's
    }

    [Fact]
    public void S11547_S17794_a_month_with_titles_is_seven_columns_from_where_a_chip_reads_to_180_its_height_its_lines()
    {
        var config = new CalendarWidgetConfig { Style = MonthStyle.Events };
        var sizing = Of(config);
        // [S-14500] Seven columns from where a chip reads ([S-17794], 560 in whole cells: at 56 a chip read "Bru…"), a new one
        // 130 each ([S-16448]), edge to edge, every cell between.
        Assert.Equal(7 * 130d, sizing.Natural.Width);

        // The head, the weekday line, six weeks of a number line over three chip lines, whole cells each.
        Assert.Equal(30 + 20 + (6 * (20 + (3 * 20))), sizing.Natural.Height);
    }

    [Fact]
    public void S11547_S14502_a_month_with_titles_lists_the_chip_lines_its_weeks_hold()
    {
        // [S-14502] [S-15794] No stored count of lines: a week as tall as its largest number line over chips and five chip
        // lines lists five.
        var grid = Themia.Core.Widgets.ItemGrid.Default();
        var top = HeadLayout.Height(grid);
        var week = FamilySpace.S1 + MonthLayouts.MostChipNumberLine + (5 * CalendarFit.ChipLine);
        var month = MonthLayouts.Plan(7 * 130, top + 20 + (6 * week), top, grid, anchorRow: 2, mostItems: 9, events: true);
        Assert.Equal((MonthFace.Chips, 5), (month.Face, month.ChipLanes));
    }

    [Fact]
    public void S11545_S19200_the_week_strip_is_the_weeks_seven_days_over_the_chosen_days_rows()
    {
        var config = new CalendarStripConfig();
        // [S-12815] The strip's day items stand on the card's top edge, their heads at the inset, the band whole cells (100),
        // the rows right under it and cut by the foot: no gap and no inset under them.
        Assert.Equal(100, CalendarSizing.WeekRowsOver);
        Assert.Equal(HeadLayout.NaturalBand + CalendarSizing.WeekRowsOver + (3 * 30), Of(config).Natural.Height); // [S-16231]

        // [S-17685] Its seven days, 40 a column new and least, sharing a wider card (WR-18: a week is its seven days).
        Assert.Equal(7 * CalendarSizing.StripColumn, Of(config).Natural.Width);
        Assert.Equal(7, config.Period.WeekDays);
        Assert.Equal(7, new CalendarStripConfig { WeekFrom = WeekFirstDay.Today }.Period.Days);
    }

    [Fact]
    public void S20230_every_kind_the_agenda_too_counts_the_head_over_its_content()
    {
        // The head base's band from the card's top edge (30 on the default grid; the period's line before it took 40).
        Assert.Equal(30, HeadLayout.NaturalBand);
        Assert.Equal(30 + CalendarSizing.MonthOver + (6 * 30), Of(new CalendarWidgetConfig()).Natural.Height);
        Assert.Equal(30 + CalendarSizing.StripBand(ItemGrid.Default()) + (3 * 30), Of(new CalendarStripConfig()).Natural.Height);
        Assert.Equal(30 + (3 * CalendarSizing.YearCell(CalendarSizing.Year(false)).Height), Of(new CalendarYearConfig()).Natural.Height);
        Assert.Equal(new SizeDip(300, 240), Of(new CalendarAgendaConfig()).Natural);
    }

    [Fact]
    public void S11540_settings_out_of_range_are_repaired_and_a_copy_keeps_them()
    {
        var agenda = new CalendarAgendaConfig { Lines = 3 };
        Assert.NotEmpty(agenda.Repair());
        Assert.Equal(2, agenda.Lines);

        var copy = (CalendarStripConfig)new CalendarStripConfig { WeekFrom = WeekFirstDay.Today }.Clone();
        Assert.Equal(WeekFirstDay.Today, copy.WeekFrom);
        Assert.Equal(WeekFirstDay.Today, ((CalendarWeekConfig)new CalendarWeekConfig { WeekFrom = WeekFirstDay.Today }.Clone()).WeekFrom);
        Assert.Equal(MonthStyle.Events, ((CalendarWidgetConfig)new CalendarWidgetConfig { Style = MonthStyle.Events }.Clone()).Style);
        Assert.True(((CalendarYearConfig)new CalendarYearConfig { HiddenParts = [] }.Clone()).DrawsNumbers);
    }

    [Theory]
    [InlineData(1.0, 8, 7, 1)]
    [InlineData(1.25, 10, 9, 1)]
    [InlineData(1.5, 12, 10, 2)]
    [InlineData(1.75, 14, 12, 2)]
    [InlineData(2.0, 16, 14, 2)]
    [InlineData(2.5, 20, 17, 3)]
    [InlineData(3.0, 24, 21, 3)]
    public void S17797_a_years_day_square_and_its_gap_are_whole_device_pixels(double scale, double cell, double side, double gap)
    {
        var day = CalendarSizing.YearDayOn(CalendarSizing.YearSquare, scale);

        Assert.Equal(cell, day.Cell * scale, 6);
        Assert.Equal(side, day.Side * scale, 6);
        Assert.Equal(gap, day.Gap * scale, 6);
        Assert.Equal(day.Cell, day.Side + day.Gap, 6);
    }

    [Fact]
    public void S17797_a_line_is_never_under_one_device_pixel_and_never_a_part_of_one()
    {
        Assert.Equal(2, CalendarSizing.WholeLine(1, 1.5) * 1.5, 6);
        Assert.Equal(3, CalendarSizing.WholeLine(2, 1.5) * 1.5, 6);
        Assert.Equal(3, CalendarSizing.WholeLine(2, 1.25) * 1.25, 6);
        Assert.Equal(1, CalendarSizing.WholeLine(0.2, 1) * 1, 6);
        Assert.Equal(1, CalendarSizing.WholeLine(1, double.NaN), 6);
    }
}
