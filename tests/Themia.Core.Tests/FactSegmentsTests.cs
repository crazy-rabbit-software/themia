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
            var uv = FactSegments.Uv(En, value);
            Assert.Equal(FactLevels.Uv(En, value).Word, uv.Words[uv.Now]);
            foreach (var scale in new[] { AirQualityScale.European, AirQualityScale.Us })
            {
                var air = FactSegments.Air(En, scale, value);
                Assert.Equal(FactLevels.Air(En, scale, value).Word, air.Words[air.Now]);
            }

            foreach (var type in Enum.GetValues<PollenType>())
            {
                var pollen = FactSegments.Pollen(En, type, value);
                Assert.Equal(FactLevels.Pollen(En, type, value).Word, pollen.Words[pollen.Now]);
                Assert.Equal(value < 1, pollen.Quiet);
            }
        }

        Assert.Equal((5, 6, 6, 4), (FactSegments.Uv(En, 0).Words.Count, FactSegments.Air(En, AirQualityScale.European, 0).Words.Count,
            FactSegments.Air(En, AirQualityScale.Us, 0).Words.Count, FactSegments.Pollen(En, PollenType.Grass, 0).Words.Count));
    }
}
