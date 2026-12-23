using Themia.Core.Geometry;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-2438]..[S-2441] [S-20600] [S-20601] The sizing contract's own rules: a natural, one shared least, one ceiling.</summary>
public sealed class WidgetSizingTests
{
    private static WidgetSizing Meter => WidgetSizing.Of(220, 144);

    [Fact]
    public void S20600_a_kind_states_its_natural_and_every_size_from_the_shared_least_to_the_ceiling_is_the_users()
    {
        // WR-156: "every widgets by rule resizable in every direction"; "the layout does not set the size now".
        Assert.True(Meter.Resizes);
        Assert.Equal(new SizeDip(220, 144), Meter.Natural);
        Assert.Equal(new SizeDip(WidgetSizing.Least, WidgetSizing.Least), Meter.Min);
        Assert.Equal(new SizeDip(WidgetSizing.Ceiling, WidgetSizing.Ceiling), Meter.Max);

        // Each axis on its own: no height follows a width, no width a height.
        foreach (var size in new SizeDip[] { new(20, 20), new(20, 900), new(900, 20), new(221, 143), new(3840, 3840) })
        {
            Assert.Equal(size, Meter.Fit(size));
        }
    }

    [Fact]
    public void S2438_a_size_is_held_to_the_least_and_the_ceiling_and_one_that_is_no_number_is_the_natural()
    {
        Assert.Equal(new SizeDip(20, 3840), Meter.Fit(new(3, 9000)));
        Assert.Equal(Meter.Natural, Meter.Fit(new(double.NaN, double.PositiveInfinity)));
    }

    [Fact]
    public void S20601_the_shared_least_is_two_whole_cells_and_the_hosts_floor()
    {
        Assert.Equal(2 * GridGeometry.CellDip, WidgetSizing.Least);
        Assert.Equal(WidgetSizing.Least, GridGeometry.MinWidgetDip);
        Assert.True(double.IsFinite(WidgetSizing.Ceiling));
    }

    [Fact]
    public void S20600_a_desktop_icon_is_one_size()
    {
        var icon = WidgetSizing.Fixed(new(76, 100));

        Assert.False(icon.Resizes);
        Assert.Equal((icon.Natural, icon.Natural), (icon.Min, icon.Max));
        Assert.Equal(new SizeDip(76, 100), icon.Fit(new(400, 400)));
        Assert.Equal(new SizeDip(76, 100), icon.Large);
        Assert.Empty(icon.Problems());
    }

    [Fact]
    public void S2441_a_natural_that_is_no_size_a_widget_takes_says_so()
    {
        Assert.Empty(Meter.Problems());
        Assert.NotEmpty(WidgetSizing.Of(0, 100).Problems());
        Assert.NotEmpty(WidgetSizing.Of(10, 100).Problems());
        Assert.NotEmpty(WidgetSizing.Of(100, double.PositiveInfinity).Problems());
        Assert.NotEmpty(WidgetSizing.Of(double.NaN, 100).Problems());
        Assert.NotEmpty(WidgetSizing.Fixed(new(0, 0)).Problems());
    }

    [Fact]
    public void S2448_the_large_size_checked_is_twice_the_natural() => Assert.Equal(new SizeDip(440, 288), Meter.Large);
}
