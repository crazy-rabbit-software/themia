using Themia.Sdk.Faces;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21478] The dial at every side: all of it inside its box, and a larger one never with fewer marks or a thinner or shorter hand.</summary>
public sealed class DialPlanTests
{
    [Fact]
    public void S21478_a_dial_stands_whole_in_its_box_and_only_gains_as_it_grows()
    {
        DialPlan? was = null;
        for (var side = 12; side <= 300; side++)
        {
            var dial = DialPlan.Of(side);
            Assert.All(dial.Marks, m => Assert.All(new[] { m.X1, m.Y1, m.X2, m.Y2 }, at => Assert.InRange(at, 0, side)));
            Assert.All(dial.Numerals, n => Assert.True(n.X is > 10 && n.X < side - 10 && n.Y > 10 && n.Y < side - 10));
            Assert.All(new[] { dial.Hour, dial.Minute, dial.Second }, h => Assert.InRange(h.Reach, 1, side / 2.0));
            Assert.All(dial.Numerals, n => Assert.True(Math.Sqrt(Math.Pow(n.X - (side / 2.0), 2) + Math.Pow(n.Y - (side / 2.0), 2)) - 8 >= dial.Minute.Reach, $"{side}: the minute hand covers {n.Hour}"));
            Assert.True(dial.Hour.Reach < dial.Minute.Reach && dial.Hour.Width > dial.Minute.Width);
            if (was is not null)
            {
                Assert.True(dial.Marks.Count >= was.Marks.Count && dial.Numerals.Count >= was.Numerals.Count, $"{side}");
                Assert.True(dial.Hour.Width >= was.Hour.Width && dial.Minute.Reach >= was.Minute.Reach && dial.Hub >= was.Hub, $"{side}");
            }

            was = dial;
        }
    }

    [Theory]
    [InlineData(20, 0, 0)]
    [InlineData(36, 4, 0)]
    [InlineData(68, 12, 0)]
    [InlineData(146, 60, 0)]
    [InlineData(276, 60, 12)]
    public void S21478_its_marks_join_by_its_side(double side, int marks, int numerals)
        => Assert.Equal((marks, numerals), (DialPlan.Of(side).Marks.Count, DialPlan.Of(side).Numerals.Count));
}
