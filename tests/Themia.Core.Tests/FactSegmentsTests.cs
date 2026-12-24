using System.Text.RegularExpressions;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Tests;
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

    [Fact]
    public void S22400_at_every_width_all_segments_stand_two_apart_as_wide_as_each_other_and_one_is_lit()
    {
        foreach (var steps in new[] { FactSegments.Uv(En, 7), FactSegments.Air(En, AirQualityScale.European, 25), FactSegments.Pollen(En, PollenType.Birch, 140) })
        {
            // 44: the width a card 60 wide leaves.
            for (var width = 44; width <= 800; width++)
            {
                var bars = FactPictures.LaySmall(steps, 0, 0, width, FactPictures.Small(steps, width), ColourRole.Caution).OfType<FactShape>().ToList();
                Assert.Equal(steps.Words.Count, bars.Count);
                Assert.All(bars, b => Assert.Equal((FamilyShape.Track, Math.Round(b.Box.X), Math.Round(b.Box.Width)), (b.Box.Height, b.Box.X, b.Box.Width)));
                Assert.All(bars.Zip(bars.Skip(1)), p => Assert.Equal(FamilyShape.Stroke, p.Second.Box.X - p.First.Box.X - p.First.Box.Width));
                Assert.Equal((0, width), (bars[0].Box.X, bars[^1].Box.X + bars[^1].Box.Width));
                Assert.True(bars.Max(b => b.Box.Width) - bars.Min(b => b.Box.Width) <= 1);
                Assert.Equal(steps.Now, Assert.Single(Enumerable.Range(0, bars.Count), i => bars[i].Role != ColourRole.Track));
                Assert.Equal(ColourRole.Caution, bars[steps.Now].Role);
            }
        }
    }

    [Fact]
    public void S22400_the_slot_names_the_lit_band_at_every_width_and_no_word_touches_another()
    {
        foreach (var steps in new[] { FactSegments.Uv(En, 9), FactSegments.Uv(En, 1), FactSegments.Pollen(En, PollenType.Grass, 0), FactSegments.Pollen(En, PollenType.Grass, 12) })
        {
            for (var width = 76; width <= 800; width++)
            {
                var parts = FactPictures.Lay(steps, 0, 0, width, ColourRole.Accent, FactPlans.Measure, text => FactPlans.Measure(text, FamilyType.Caption));
                var words = parts.OfType<FactText>().OrderBy(t => t.Box.X).ToList();
                Assert.Contains(words, t => t.Text == steps.Words[steps.Now] && t.Runs[0].Role == ColourRole.TextPrimary);
                Assert.All(words, t => Assert.True(t.Box.X >= 0 && t.Box.X + t.Box.Width <= width));
                Assert.All(words.Zip(words.Skip(1)), p => Assert.True(p.First.Box.X + p.First.Box.Width < p.Second.Box.X));
            }
        }

        // None in the air lights nothing.
        Assert.DoesNotContain(FactPictures.LaySmall(FactSegments.Pollen(En, PollenType.Grass, 0.2), 0, 0, 60, FactPictures.Small(FactSegments.Pollen(En, PollenType.Grass, 0.2), 60), ColourRole.Accent).OfType<FactShape>(), s => s.Role == ColourRole.Accent);
    }

    /// <summary>The part not reached is one role in the whole family: a segment that is not lit, a rail, a meter's bar and the air card's marks.</summary>
    [Fact]
    public void S22400_a_segment_not_lit_has_the_role_of_a_meter_s_track()
    {
        var rail = Assert.IsType<FactShape>(FactPictures.LaySmall(new FactRail(0.5), 0, 0, 60, FactPictures.Small(new FactRail(0.5), 60), ColourRole.Accent)[0]).Role;
        foreach (var steps in new[] { FactSegments.Uv(En, 7), FactSegments.Air(En, AirQualityScale.Us, 130), FactSegments.Pollen(En, PollenType.Grass, 12) })
        {
            var bars = FactPictures.LaySmall(steps, 0, 0, 60, FactPictures.Small(steps, 60), ColourRole.Caution).OfType<FactShape>().ToList();
            Assert.All(bars.Where((_, i) => i != steps.Now), b => Assert.Equal(rail, b.Role));
        }

        // The views' own: the meter's bar (alone and in parts) and the air card's marks.
        var role = $"{nameof(ColourRole)}.{rail}";
        var tracks = Regex.Matches(File.ReadAllText(RepoFiles.At("src", "Themia.Sdk.WinUI", "Kit", "Family", "ChartBlock.cs")), @"(?:_track|var part) = \(?new Border \{ Background = Family\.Brush\(([\w.]+)\)");
        Assert.Equal([role, role], tracks.Select(m => m.Groups[1].Value));
        var marks = Regex.Match(File.ReadAllText(RepoFiles.At("src", "Widgets", "Themia.Widget.AirQuality", "AirQualityView.cs")), @"Family\.Brush\(lit \?\? ([\w.]+)\)");
        Assert.Equal(role, marks.Groups[1].Value);
    }
}
