using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Calendar.Tests;

/// <summary>[S-20820]..[S-20834] Where a calendar has its head, and its lists' last row.</summary>
public sealed class CalendarFormsTests
{
    private const double Title = 110;
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static readonly CalendarKindConfig[] Kinds =
    [
        new CalendarWidgetConfig(), new CalendarWidgetConfig { Style = MonthStyle.Events }, new CalendarDayConfig(), new CalendarDayConfig { Style = DayStyle.Timeline },
        new CalendarWeekConfig(), new CalendarWeekConfig { Style = WeekStyle.Hours }, new CalendarStripConfig(), new CalendarYearConfig(),
        new CalendarAgendaConfig(),
    ];

    private static CalendarShape Of(CalendarKindConfig config, double width, double height) => CalendarForms.Of(config, width, height, Title);

    [Fact]
    public void S20820_a_new_card_is_the_whole_face_and_the_smallest_has_no_head()
    {
        foreach (var config in Kinds)
        {
            var natural = CalendarSizing.Sizing(config).Natural;
            var shape = Of(config, natural.Width, natural.Height);
            Assert.Equal((CalendarForm.Headed, true, true), (shape.Form, shape.Arrows, shape.Search));
            // [S-21880] [S-21820] Every kind draws its smallest cards itself.
            Assert.All(new[] { (20, 20), (80, 20), (20, 80), (60, 60) }, box => Assert.Equal(CalendarForm.Bare, Of(config, box.Item1, box.Item2).Form));
        }
    }

    [Fact]
    public void S20820_growing_a_card_never_takes_a_form_a_face_or_a_button_back()
    {
        foreach (var config in Kinds)
        {
            for (var length = 20; length <= 900; length += 5)
            {
                foreach (var other in new[] { 20, 40, 60, 80, 100, 130, 160, 300, 400, 800 })
                {
                    var held = new[] { (Of(config, length, other), Of(config, length + 5, other)), (Of(config, other, length), Of(config, other, length + 5)) };
                    foreach (var (small, large) in held)
                    {
                        Assert.True(large.Form <= small.Form, $"{config.GetType().Name} {length} with {other}: {small.Form} then {large.Form}");
                        Assert.True((large.Arrows || !small.Arrows) && (large.Search || !small.Search));

                        // The agenda's small forms and its list: never back and forth.
                        Assert.False(small.Face == CalendarFaceKind.Rows && large.Face == CalendarFaceKind.Board, $"{length} with {other}");
                    }
                }
            }
        }
    }

    [Fact]
    public void S20823_the_search_leaves_before_the_arrows_and_never_as_the_month_changes()
    {
        var all = CalendarForms.HeadWidth(Title * CalendarForms.TitleShare, 3);
        Assert.Equal((true, true), CalendarForms.HeadButtons(all, Title));
        Assert.Equal((true, false), CalendarForms.HeadButtons(all - 1, Title));
        Assert.Equal((false, false), CalendarForms.HeadButtons(CalendarForms.HeadWidth(Title * CalendarForms.TitleShare, 2) - 1, Title));

        // The widest of the year's months, not the one on screen; a month 200 wide has them all, as it always had.
        var widest = CalendarForms.WidestTitle(CalendarStyle.Month, 2026, 7, Locale.En);
        var may = HeroFit.Ems(CalendarRules.Title(CalendarStyle.Month, new DateOnly(2026, 5, 1), Today, new CalendarPeriod(WeekStartDay.Sunday, 7, WeekFirstDay.Week), Locale.En)) * FamilyType.BodyStrong.FontSize;
        Assert.True(widest > may);
        Assert.Equal((true, true), CalendarForms.HeadButtons(200, widest));
    }

    [Fact]
    public void S20827_a_failed_sync_has_its_own_room_on_every_card_but_the_two_smallest()
    {
        foreach (var (width, height) in new[] { (80.0, 20.0), (40, 40), (60, 60), (100, 30), (20, 80), (60, 160), (160, 60), (30, 400), (600, 20), (200, 20) })
        {
            var (end, top) = CalendarForms.MarkAt(width, height);
            Assert.True((end > 0) != (top > 0), $"{width} x {height}");
        }

        Assert.Equal((0.0, 0.0), CalendarForms.MarkAt(20, 20));
        Assert.Equal((0.0, 0.0), CalendarForms.MarkAt(40, 20));
    }

    [Fact]
    public void S20827_a_narrow_months_buttons_leave_before_the_mark_of_a_failed_sync_does()
    {
        var month = CalendarForms.WidestTitle(CalendarStyle.Month, 2026, 7, Locale.En);
        CalendarShape At(double width, bool marked) => CalendarForms.Of(new CalendarWidgetConfig(), width, 400, month, marked);

        Assert.Equal((true, true), (At(200, marked: false).Arrows, At(200, marked: false).Search));
        Assert.Equal((false, false), (At(200, marked: true).Arrows, At(200, marked: true).Search));
        Assert.Equal((true, true), (At(240, marked: true).Arrows, At(240, marked: true).Search));
    }

    [Fact]
    public void S20823_a_months_title_shortens_by_its_words_and_is_never_cut()
    {
        var month = new DateOnly(2026, 12, 1);
        string In(double room) => CalendarForms.MonthTitle(month, room, Locale.En, t => t.Length);

        Assert.Equal(("December 2026", "Dec 2026", "Dec", "Dec"), (In(13), In(12), In(7), In(1)));
        Assert.Equal("Dez. 2026", CalendarForms.MonthTitle(month, 10, Locale.De, t => t.Length));

        // Beside its buttons and the mark every title of the year has its room from the least bar on.
        for (var width = 180.0; width <= 300; width += 10)
        {
            foreach (var marked in new[] { false, true })
            {
                var shape = CalendarForms.Of(new CalendarWidgetConfig(), width, 400, CalendarForms.WidestTitle(CalendarStyle.Month, 2026, 7, Locale.En), marked);
                Assert.True(CalendarForms.TitleRoom(width, shape, marked) >= 60, $"{width} {marked}: {CalendarForms.TitleRoom(width, shape, marked)}");
            }
        }
    }
}
