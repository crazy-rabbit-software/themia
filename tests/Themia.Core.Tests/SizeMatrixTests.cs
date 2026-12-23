using Themia.Core.Geometry;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20606] The boxes a kind is reviewed at.</summary>
public sealed class SizeMatrixTests
{
    [Fact]
    public void S20606_the_matrix_is_the_same_boxes_for_every_kind_with_its_own_natural()
    {
        var sizes = SizeFit.CheckedMatrix(WidgetSizing.Of(300, 30));
        Assert.Equal(sizes.Count, sizes.Select(s => s.Name).Distinct().Count());
        Assert.Contains(sizes, s => s is { Width: 20, Height: 20 });
        Assert.Contains(sizes, s => s is { Name: CheckedSize.Natural, Width: 300, Height: 30 });
        Assert.Contains(sizes, s => s is { Width: 800, Height: 800 });
        Assert.All(sizes, s => Assert.True(s.Width >= WidgetSizing.Least && s.Height >= WidgetSizing.Least));
    }
}
