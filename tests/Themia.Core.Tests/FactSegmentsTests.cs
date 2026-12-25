using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22400] The level segments: the band that holds, as the table of levels says it, lit at every width.</summary>
public sealed class FactSegmentsTests
{
    private const Locale En = Locale.En;

    [Fact]
    public void S22400_the_segment_that_is_lit_is_the_level_s_word_at_every_edge()
    {
        for (var tenth = 0; tenth <= 5200; tenth++)
        {
            var value = tenth / 10.0;
            Assert.Equal(FactLevels.UvWords(En).ToList().IndexOf(FactLevels.Uv(En, value).Word!), Lit(FactSegments.Uv(value)));
            foreach (var scale in new[] { AirQualityScale.European, AirQualityScale.Us })
            {
                Assert.Equal(FactLevels.AirWords(En, scale).ToList().IndexOf(FactLevels.Air(En, scale, value).Word!), Lit(FactSegments.Air(scale, value), edgeIsTheLower: true));
            }

            foreach (var type in Enum.GetValues<PollenType>())
            {
                Assert.Equal(Math.Max((int)AirQualityRules.Level(type, value) - 1, 0), Lit(FactSegments.Pollen(type, value)));
            }
        }

        Assert.Equal((5, 6, 6, 3), (FactSegments.Uv(0).Regions.Count, FactSegments.Air(AirQualityScale.European, 0).Regions.Count,
            FactSegments.Air(AirQualityScale.Us, 0).Regions.Count, FactSegments.Pollen(PollenType.Grass, 0).Regions.Count));
    }

    /// <summary>The step the value stands in. An edge is the step's that begins there, but the air's, whose boundary is in the better band ([S-5104]).</summary>
    private static int Lit(FactSteps steps, bool edgeIsTheLower = false)
        => Math.Max(steps.Regions.ToList().FindLastIndex(r => edgeIsTheLower ? r.From < steps.At - 1e-9 : r.From <= steps.At + 1e-9), 0);
}
