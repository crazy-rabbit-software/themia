using Themia.Core.Localization;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21550] A timer's time in the smallest boxes.</summary>
public sealed class ShortSpanTests
{
    [Theory]
    [InlineData(-5, "0″", "0:00")]
    [InlineData(0, "0″", "0:00")]
    [InlineData(59.9, "59″", "0:59")]
    [InlineData(60, "1′", "1:00")]
    [InlineData(347, "5′", "5:47")]
    [InlineData(3599.9, "59′", "59:59")]
    [InlineData(3600, "1h", "1:00h")]
    [InlineData(3723, "1h", "1:02h")]
    [InlineData(359999, "99h", "99:59h")]
    public void S21550_the_largest_unit_stays_and_the_finer_ones_leave(double seconds, string one, string two)
    {
        Assert.Equal(one, ShortSpan.One(Locale.En, TimeSpan.FromSeconds(seconds)));
        Assert.Equal(two, ShortSpan.Two(Locale.En, TimeSpan.FromSeconds(seconds)));
    }
}
