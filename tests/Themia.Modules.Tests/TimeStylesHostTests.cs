using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-6000] The time widgets' styles, over every widget of the build (they are module projects, which
/// only this host has): the timers have none. The rest of the time styles' tests are the modules' own.
/// </summary>
public sealed class TimeStylesHostTests
{
    [Theory]
    [InlineData("countdown", "")]
    [InlineData("alarm", "")]
    [InlineData("clock", "digital,analog,flip,word")]
    [InlineData("date", "written,page,numbers,bigDay,stack,cropped,line,outline,columns,deskCalendar,block,flip,wheels,watch,dots,digital,stamp,week,neighbours,month,yearRing,rings")]
    public void S6000_each_kind_offers_its_styles_in_order_the_default_first(string kindId, string names)
    {
        var kind = new WidgetId(kindId);
        Assert.Equal(names, string.Join(",", WidgetStyles.For(kind).Select(s => s.Name)));
    }

    [Theory]
    [InlineData("stopwatch")]
    [InlineData("pomodoro")]
    [InlineData("focusSession")]
    public void S21585_a_timer_has_no_style_and_its_items_are_no_items_of_the_item_layer(string kindId)
    {
        var kind = new WidgetId(kindId);
        Assert.Empty(WidgetStyles.For(kind));
        Assert.False(ItemKinds.Has(kind));
    }
}
