using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-6000] [S-18700] The time widgets' styles, over every widget of the build (they are module projects, which
/// only this host has): the timers' are their bases. The rest of the time styles' tests are the modules' own.
/// </summary>
public sealed class TimeStylesHostTests
{
    [Theory]
    [InlineData("countdown", "row,thin,tile,gauge")]
    [InlineData("pomodoro", "row,thin,tile,gauge")]
    [InlineData("stopwatch", "row,thin,tile,gauge")]
    [InlineData("focusSession", "row,thin,tile,gauge")]
    [InlineData("alarm", "row,thin,tile")]
    [InlineData("sun", "arc,dayBar,thinRow,row,tile")]
    [InlineData("clock", "digital,analog,flip,word")]
    [InlineData("date", "written,page,numbers")]
    public void S18700_each_kind_offers_its_styles_in_order_the_default_first(string kindId, string names)
    {
        var kind = new WidgetId(kindId);
        Assert.Equal(names, string.Join(",", WidgetStyles.For(kind).Select(s => s.Name)));
    }
}
