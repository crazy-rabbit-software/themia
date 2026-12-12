using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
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
    public void S11540_S14500_S17796_the_agenda_is_six_rows_of_its_lines_new_and_every_cell_from_its_first_item_up()
    {
        var config = new CalendarAgendaConfig();
        Assert.Equal(new SizeDip(300, 6 * 30), Of(config).Natural);

        // [S-17796] Its least is its first item in view: the day's heading and one event's row (at 30 only the heading showed).
        Assert.Equal((260d, 60d), (Of(config).Min.Width, Of(config).Min.Height));
        Assert.Equal(2 * 40, Of(new CalendarAgendaConfig { Lines = 2 }).Min.Height);
        Assert.Equal(60, Of(new CalendarAgendaConfig { Rows = 1 }).Natural.Height);
        Assert.Equal(4 * 40, Of(new CalendarAgendaConfig { Rows = 4, Lines = 2 }).Natural.Height);
        Assert.Equal(277, Of(config).FitHeight(277));
    }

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

        // [S-15789] Its least is one month's cell under the period's line ([S-16231]), [S-17795] as many whole cells across as
        // the line needs for the year and its arrows: 12 + "2026" + 8 + two arrows of 24 - 4 + 12, 110 (one cell, 80, cut it):
        // two squares' months (160), one numbers' month (130).
        var least = CalendarSizing.YearCell(CalendarSizing.Year(numbers));
        Assert.Equal(110, CalendarSizing.YearLineWidth);
        Assert.Equal(new SizeDip(numbers ? 130 : 160, CalendarSizing.LineBand + least.Height), sizing.Min);

        // Relaxed, [S-12411]: the card's size is the user's ([S-2449] retired).
        Assert.Equal(new SizeDip(SizeStretch.Ceiling, SizeStretch.Ceiling), sizing.Max);

        // A new one: 4 × 3 cells, each its small month and the padding round it in whole grid cells, no inset round them.
        var fit = CalendarSizing.Year(numbers);
        Assert.Equal((12, 4, 3, numbers, numbers), (fit.Months, fit.Columns, fit.Rows, fit.Numbers, fit.Weekdays));
        var cell = CalendarSizing.YearCell(fit);
        Assert.Equal(numbers ? new SizeDip(130, 150) : new SizeDip(80, 80), cell);
        Assert.Equal(new SizeDip(4 * cell.Width, CalendarSizing.LineBand + (3 * cell.Height)), sizing.Natural);
        Assert.True(Of(new CalendarYearConfig { HiddenParts = [] }).Natural.Width > Of(new CalendarYearConfig()).Natural.Width);

        // A new card: 4 × 3 cells at their one size.
        var natural = CalendarSizing.YearCells(fit, sizing.Natural.Width, sizing.Natural.Height - CalendarSizing.LineBand, ItemGrid.Default());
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
    public void S11543_S14502_a_day_is_its_band_line_over_its_hours_and_its_hours_what_the_card_holds()
    {
        // A new one's eight hours at their optimal (30) under its band row; [S-14810] [S-15671] the hours shown after are every
        // one its timeline reaches, the last cut by the card's foot, 4..24 (a day's).
        var config = new CalendarDayConfig { Style = DayStyle.Timeline };
        // [S-16231] Under the period's line (40).
        Assert.Equal(40 + 30 + (8 * 30), Of(config).Natural.Height); // [S-15789] the band's row an hour's size
        Assert.Equal(40 + 30 + 30, Of(config).Min.Height); // [S-15789] one hour at its least
        var grid = Themia.Core.Widgets.ItemGrid.Default();
        Assert.Equal((1, 8, 9, 24), (CalendarSizing.HoursIn(10, grid), CalendarSizing.HoursIn(240, grid), CalendarSizing.HoursIn(269, grid), CalendarSizing.HoursIn(2000, grid)));
        Assert.Equal(new DayBandFit(0, 0, false), CalendarSizing.DayBand(0));
        Assert.Equal(new DayBandFit(1, CalendarFit.DayBar, true), CalendarSizing.DayBand(3));
    }

    [Fact]
    public void S15671_the_days_hours_are_rows_of_one_size_from_its_band_row_to_the_foot_the_last_cut()
    {
        var grid = Themia.Core.Widgets.ItemGrid.Default();

        // [S-15789] The band's row on the card's top edge: an hour's one size (30), its line centred in it; none without an item.
        Assert.Equal(30, CalendarSizing.DayBandRow(CalendarSizing.DayBand(1), grid));
        Assert.Equal(30, CalendarSizing.DayBandRow(CalendarSizing.DayBand(2), grid));
        Assert.Equal(0, CalendarSizing.DayBandRow(CalendarSizing.DayBand(0), grid));

        // 162 tall under its band row of 30: four rows of 30 and a fifth cut after 12 by the foot.
        var hours = CalendarSizing.DayHours(162 - 30, grid);
        Assert.Equal((30.0, 5, 120.0), (hours.Pitch, hours.Shown, hours.Start(4)));
        Assert.All(Enumerable.Range(0, 5), i => Assert.Equal(30, hours.Height(i)));

        // Exactly whole: no row cut, none past the foot; [S-15789] shorter: every hour it reaches, at least one, the last cut;
        // taller than a day: 24, the room under empty.
        Assert.Equal(4, CalendarSizing.DayHours(120, grid).Shown);
        Assert.Equal(2, CalendarSizing.DayHours(50, grid).Shown);
        Assert.Equal(1, CalendarSizing.DayHours(0, grid).Shown);
        Assert.Equal(24, CalendarSizing.DayHours(900, grid).Shown);
        Assert.Equal(1, CalendarSizing.DayHours(double.NaN, grid).Shown);
    }

    [Fact]
    public void S11543_the_hours_are_the_counts_around_the_focus_or_the_wanted_day_grown_evenly()
    {
        // [S-14810] Every hour at its one fixed size, whatever the timeline's height.
        var focused = CalendarFit.HoursOf(4, 30, earliestHour: 9, latestHour: 17, focusHour: 14);
        Assert.Equal((13, 4, 30.0), (focused.First, focused.Count, focused.HourHeight));

        var whole = CalendarFit.HoursOf(16, 30, 9, 17, 14);
        Assert.Equal((6, 16), (whole.First, whole.Count));
        Assert.True(whole.End <= 24);
    }

    [Fact]
    public void S11544_S14500_a_month_of_dots_is_six_weeks_of_28_at_least_and_every_cell_taller_and_wider()
    {
        // The period's line with the inset (40), the weekday line (20), six weeks of three cells; every cell from there.
        var sizing = Of(new CalendarWidgetConfig());
        Assert.Equal(40 + 20 + (6 * 30), sizing.Natural.Height);
        Assert.Equal((160d, 240d, 300d), (sizing.Min.Width, sizing.Min.Height, sizing.Natural.Width)); // [S-15798]
        Assert.Equal(253, sizing.FitHeight(253));
        Assert.True(sizing.Max.Height > 1000 && sizing.Max.Width > 1000);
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
        Assert.Equal((560d, 7 * 130d), (sizing.Min.Width, sizing.Natural.Width));
        Assert.True(sizing.Min.Width >= 7 * CalendarSizing.ChipReadsColumn);
        Assert.True(sizing.Max.Width >= 7 * 180);

        // The period's line with the inset, the weekday line, six weeks of a number line over three chip lines, whole cells each.
        Assert.Equal(40 + 20 + (6 * (20 + (3 * 20))), sizing.Natural.Height);
        Assert.True(sizing.Max.Height > sizing.Natural.Height && sizing.Natural.Height > sizing.Min.Height);
    }

    [Fact]
    public void S11547_S14502_a_month_with_titles_lists_the_chip_lines_its_weeks_hold()
    {
        // [S-14502] [S-15794] No stored count of lines: a week as tall as its largest number line over chips and five chip
        // lines lists five.
        var grid = Themia.Core.Widgets.ItemGrid.Default();
        var top = FamilySpace.Inset + LineRules.Band(grid);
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
        Assert.Equal(CalendarSizing.LineBand + CalendarSizing.WeekRowsOver + (3 * 30), Of(config).Natural.Height); // [S-16231]

        // [S-17685] Its seven days, 40 a column new and least, sharing a wider card (WR-18: a week is its seven days).
        Assert.Equal(7 * CalendarSizing.StripColumn, Of(config).Natural.Width);
        Assert.Equal(7 * CalendarSizing.StripColumn, Of(config).Min.Width);
        Assert.True(Of(config).Min.Width >= CalendarSizing.AgendaWidths.Min); // [S-16459] its rows read at its least
        Assert.Equal(7, config.Period.WeekDays);
        Assert.Equal(7, new CalendarStripConfig { WeekFrom = WeekFirstDay.Today }.Period.Days);
    }

    [Fact]
    public void S11546_S17685_S17793_the_weeks_columns_are_its_seven_days_96_a_column_new_and_the_hours_follow_the_card()
    {
        var sizing = Of(new CalendarWeekConfig());

        // [S-17793] The hour labels' column at the left, the days to the card's right edge (no inset there), the hours from a
        // grid line (100: the inset and line, the heads, the band) at 30 each to the card's foot (no inset under them).
        Assert.Equal(FamilySpace.Inset + CalendarSizing.HourLabels + (7 * 96), sizing.Natural.Width);
        Assert.Equal(100, CalendarSizing.WeekHoursOver);
        Assert.Equal(100 + (CalendarSizing.WeekNaturalHours * 30), sizing.Natural.Height);

        // [S-17794] Its least column is where a chip reads (at 48 a chip read "Spri…"): 620 in whole cells.
        Assert.Equal(620, sizing.Min.Width);
        Assert.True(sizing.Min.Width >= FamilySpace.Inset + CalendarSizing.HourLabels + (7 * CalendarSizing.ChipReadsColumn));
        Assert.True(sizing.Min.Width < sizing.Natural.Width && sizing.Natural.Width < sizing.Max.Width);
    }

    [Fact]
    public void S17794_a_chip_line_reads_from_eight_letters_of_its_title_in_its_column()
    {
        // The widest chip's chrome (4 + 4 either end, a dot and its 4) and eight Caption letters: about 80.
        Assert.Equal(24, CalendarSizing.ChipChrome);
        Assert.Equal(CalendarSizing.ChipChrome + FamilyType.EstimateWidth(FamilyType.Caption, 8), CalendarSizing.ChipReadsColumn);
        Assert.InRange(CalendarSizing.ChipReadsColumn, 72, 88);
        Assert.Equal(CalendarSizing.ChipReadsColumn, CalendarSizing.MonthTitleColumn);
        Assert.Equal(CalendarSizing.ChipReadsColumn, CalendarSizing.WeekLeastColumn);
    }

    [Fact]
    public void S17793_the_weeks_hours_run_to_the_foot_the_last_cut()
    {
        // 520 tall: the hours from 100 to the foot, 420, are fourteen whole rows; 530 cuts a fifteenth by its foot.
        var grid = ItemGrid.Default();
        Assert.Equal(14, CalendarSizing.DayHours(520 - CalendarSizing.WeekHoursOver, grid).Shown);
        Assert.Equal(15, CalendarSizing.DayHours(530 - CalendarSizing.WeekHoursOver, grid).Shown);
    }

    [Fact]
    public void S17686_the_days_list_is_its_rows_under_the_periods_line()
    {
        var config = new CalendarDayConfig();
        Assert.Equal(DayStyle.List, config.Style);
        var sizing = Of(config);
        Assert.Equal(new SizeDip(300, CalendarSizing.LineBand + (5 * 30)), sizing.Natural);
        Assert.Equal(new SizeDip(260, CalendarSizing.LineBand + 30), sizing.Min);
        Assert.Equal(CalendarSizing.LineBand + (8 * 30), Of(new CalendarDayConfig { Rows = 8 }).Natural.Height);
        Assert.Equal([CalendarSetting.DayRows], config.ShownSettings);
        Assert.Empty(new CalendarDayConfig { Style = DayStyle.Timeline }.ShownSettings);
    }

    [Fact]
    public void S16231_every_kind_but_the_agenda_counts_its_periods_line_over_its_content()
    {
        // The period's line with the card's inset and its gap: whole cells from the card's top edge (40 on the default grid).
        Assert.Equal(40, CalendarSizing.LineBand);
        Assert.Equal(CalendarSizing.MonthOver + (6 * 30), Of(new CalendarWidgetConfig()).Natural.Height);
        Assert.Equal(40 + CalendarSizing.StripBand(ItemGrid.Default()) + (3 * 30), Of(new CalendarStripConfig()).Natural.Height);
        Assert.Equal(40 + 30 + (8 * 30), Of(new CalendarDayConfig { Style = DayStyle.Timeline }).Natural.Height); // [S-15789]
        Assert.Equal(40 + (3 * CalendarSizing.YearCell(CalendarSizing.Year(false)).Height), Of(new CalendarYearConfig()).Natural.Height);
        Assert.Equal(6 * 30d, Of(new CalendarAgendaConfig()).Natural.Height);
    }

    [Fact]
    public void S11540_settings_out_of_range_are_repaired_and_a_copy_keeps_them()
    {
        var agenda = new CalendarAgendaConfig { Rows = 40, Lines = 3 };
        Assert.NotEmpty(agenda.Repair());
        Assert.Equal((20, 2), (agenda.Rows, agenda.Lines));
        var strip = new CalendarStripConfig { WeekRows = 99 };
        Assert.NotEmpty(strip.Repair());
        Assert.Equal(12, strip.WeekRows);

        var copy = (CalendarStripConfig)new CalendarStripConfig { WeekFrom = WeekFirstDay.Today, WeekRows = 5 }.Clone();
        Assert.Equal((WeekFirstDay.Today, 5), (copy.WeekFrom, copy.WeekRows));
        Assert.Equal(WeekFirstDay.Today, ((CalendarWeekConfig)new CalendarWeekConfig { WeekFrom = WeekFirstDay.Today }.Clone()).WeekFrom);
        Assert.Equal(MonthStyle.Events, ((CalendarWidgetConfig)new CalendarWidgetConfig { Style = MonthStyle.Events }.Clone()).Style);
        Assert.Equal((DayStyle.Timeline, 7), ((CalendarDayConfig)new CalendarDayConfig { Style = DayStyle.Timeline, Rows = 7 }.Clone()) is var d ? (d.Style, d.Rows) : default);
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
