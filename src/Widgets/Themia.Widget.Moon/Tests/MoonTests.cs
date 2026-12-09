using Themia.App.Shell;
using Themia.Core.Astronomy;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Moon.Tests;

/// <summary>
/// [S-11120] [S-11121] [S-6051] The moon reading: its item, its sizes and the month of phases.
/// </summary>
public sealed class MoonTests
{
    private static readonly TimeZoneInfo Zurich = TimeZoneInfo.FindSystemTimeZoneById("W. Europe Standard Time");

    [Fact]
    public void S11121_the_disc_is_the_item_bases_one_face_one_item_tall()
    {
        var sizing = MoonLayout.Sizing(new MoonConfig());
        var face = ItemLayout.Face(MoonLayout.Shape, 0, ItemLayout.ReadingWidth);

        Assert.True(sizing.KeepsHeight);
        Assert.Equal(face.Natural.Height, sizing.Natural.Height);
        Assert.Equal(sizing.Natural.Height, sizing.Max.Height);
        Assert.Equal(300, sizing.Natural.Width);
        Assert.InRange(sizing.Min.Width, 220, 300);
        Assert.True(MoonLayout.Shape.Reading);
        Assert.Equal(ItemBarAt.Value, MoonLayout.BarAt);
    }

    [Fact]
    public void S11120_the_disc_item_is_the_moon_its_phase_the_next_full_or_new_moon_and_how_much_is_lit()
    {
        // 2026-02-10 20:00 in Zurich: a waning moon a week before the new moon of 17 February.
        var moment = new DateTimeOffset(2026, 2, 10, 20, 0, 0, TimeSpan.FromHours(1));
        var moon = MoonPhase.At(moment);
        var item = MoonLayout.Item(Locale.En, moment, Zurich);

        // The kind's own name is the title (the owner's single readings), the phase leads the line before the next event.
        Assert.Equal("Moon", item.Title);
        Assert.Equal(MoonLayout.LeadKey, item.Lead!.Key);
        Assert.Equal(Glyphs.Moon, item.Lead.Glyph);
        Assert.StartsWith($"{MoonPhase.Label(Locale.En, moon.Name)} · {MoonPhase.Label(Locale.En, MoonPhaseName.NewMoon)} · ", item.Subtitle, StringComparison.Ordinal);
        Assert.Equal(ItemEndKind.Reading, item.End!.Kind);
        Assert.Equal(ItemEnd.Percent(Locale.En, moon.Illumination), item.End);
        Assert.Equal(moon.Illumination, item.Bar!.To, 9);
    }

    [Fact]
    public void S11120_the_line_names_the_event_on_its_day_where_the_observer_is()
    {
        // 23:30 UTC on 16 February is already the 17th in Zurich.
        var next = new MoonEvent(MoonPhaseName.FullMoon, new DateTimeOffset(2026, 2, 16, 23, 30, 0, TimeSpan.Zero));
        var day = LocaleFormat.Date(Locale.En, new DateOnly(2026, 2, 17), DateStyle.MonthDay);

        Assert.Equal($"{MoonPhase.Label(Locale.En, MoonPhaseName.FullMoon)} · {day}", MoonLayout.Next(Locale.En, next, Zurich));
    }
}
