using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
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
    public void S21895_the_agenda_is_300_by_230_new()
        => Assert.Equal(new SizeDip(300, 230), Of(new CalendarAgendaConfig()).Natural);

    [Theory]
    [InlineData(ItemDensity.Compact, 180)]
    [InlineData(ItemDensity.Dense, 230)]
    [InlineData(ItemDensity.Regular, 330)]
    public void S21898_a_new_agenda_stands_five_items_of_its_size_under_its_title_bar(ItemDensity density, double height)
        => Assert.Equal(new SizeDip(300, height), Of(new CalendarAgendaConfig { Density = density }).Natural);

    [Fact]
    public void S21898_settings_out_of_range_are_repaired_and_a_copy_keeps_them()
    {
        var agenda = new CalendarAgendaConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(agenda.Repair());
        Assert.Equal(ItemDensity.Dense, agenda.Density);
        Assert.Equal(ItemDensity.Regular, ((CalendarAgendaConfig)new CalendarAgendaConfig { Density = ItemDensity.Regular }.Clone()).Density);

        var copy = (CalendarStripConfig)new CalendarStripConfig { WeekFrom = WeekFirstDay.Today }.Clone();
        Assert.Equal(WeekFirstDay.Today, copy.WeekFrom);
        Assert.Equal(WeekFirstDay.Today, ((CalendarWeekConfig)new CalendarWeekConfig { WeekFrom = WeekFirstDay.Today }.Clone()).WeekFrom);
        Assert.Equal(MonthStyle.Events, ((CalendarWidgetConfig)new CalendarWidgetConfig { Style = MonthStyle.Events }.Clone()).Style);
        Assert.True(((CalendarYearConfig)new CalendarYearConfig { HiddenParts = [] }.Clone()).DrawsNumbers);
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

    [Fact]
    public void S21820_a_new_month_year_and_week_strip_with_their_bar()
    {
        Assert.Equal(new SizeDip(300, 230), Of(new CalendarWidgetConfig()).Natural);
        Assert.Equal(new SizeDip(910, 530), Of(new CalendarWidgetConfig { Style = MonthStyle.Events }).Natural);
        Assert.Equal(new SizeDip(350, 230), Of(new CalendarStripConfig()).Natural);
        Assert.Equal(new SizeDip(330, 330), Of(new CalendarYearConfig()).Natural);

        // A new one shows the whole year, as squares and as numbers.
        foreach (var numbers in new[] { false, true })
        {
            var natural = Of(new CalendarYearConfig { HiddenParts = numbers ? [] : [CalendarYearPart.DayNumbers] }).Natural;
            var card = YearCard.Of(natural.Width, natural.Height, HeadLayout.NaturalBand, numbers);
            Assert.Equal((12, numbers), (card.Shown, card.Block.Written));
        }

        // An events month names its events in a new card.
        Assert.Null(MonthCard.Of(910, 530, HeadLayout.NaturalBand, 5, lines: true).Days);
    }
}
