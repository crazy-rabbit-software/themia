using Themia.Core.Widgets;
using Xunit;
using S = Themia.Sdk.Kit.ShellMetrics.Shadow;

namespace Themia.Core.Tests;

/// <summary>[S-24940] The shadow round the edit bar and its panels.</summary>
public sealed class PanelShadowTests
{
    [Theory]
    [InlineData(S.OpacityLight)]
    [InlineData(S.OpacityDark)]
    public void S24940_it_fades_from_the_panels_edge_to_nothing_with_no_step_to_be_seen(double opacity)
    {
        var rings = PanelShadow.Rings(opacity, S.Blur, S.OffsetY);

        // How dark the shapes are together at a distance: each over those before it.
        double Seen(double d) => 1 - rings.Where(ring => ring.Spread > d).Aggregate(1.0, static (through, ring) => through * (1 - (ring.Alpha / 255.0)));
        for (var d = -S.OffsetY + 0.5; d < S.Blur; d++)
        {
            Assert.Equal(PanelShadow.At(d, opacity, S.Blur), Seen(d), 0.5 / 255 + 1e-9);
            Assert.InRange(Seen(d) - Seen(d + 1), 0, 0.035);
        }

        Assert.Equal(opacity, Seen(0), 0.02);
        Assert.Equal(0, Seen(S.Blur));
    }
}
