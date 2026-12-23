using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Clock.Tests;

/// <summary>
/// [S-6741]..[S-6744] The clock's faces on the family's steps: the one-readout step (no Size, [S-2449] retired),
/// every part its config asks for in a new card.
/// </summary>
public sealed class ClockFaceTests
{
    /// <summary>Every clock a config can make: each style, seconds, 12- or 24-hour time, with or without the line under.</summary>
    private static IEnumerable<(ClockConfig Config, string Meridiem)> Clocks()
    {
        foreach (var style in Enum.GetValues<ClockStyle>())
        {
            foreach (var seconds in new[] { false, true })
            {
                foreach (var offset in new[] { ClockOffsetMode.None, ClockOffsetMode.Utc })
                {
                    foreach (var meridiem in new[] { string.Empty, "AM" })
                    {
                        yield return (new ClockConfig { Style = style, HiddenParts = seconds ? [] : [Themia.Core.Model.ClockPart.Seconds], OffsetMode = offset }, meridiem);
                    }
                }
            }
        }
    }

    [Fact]
    public void S6741_the_line_under_holds_the_city_and_the_offset_as_its_room_does_never_a_date()
    {
        // [S-12805] The date is the Date widget's: the clock's line says where (a world clock) and the offset.
        // [S-12833] Judged by the line as drawn (the view's measure), here 6 DIP a letter.
        static double Drawn(string text) => 6 * text.Length;
        Assert.Equal("Tokyo · UTC+9", ClockFace.Under(1000, Drawn, "Tokyo", "UTC+9"));
        Assert.Equal("Tokyo · UTC+9", ClockFace.Under(78, Drawn, "Tokyo", "UTC+9"));
        Assert.Equal("Tokyo", ClockFace.Under(77, Drawn, "Tokyo", "UTC+9"));
        Assert.Equal("UTC+9", ClockFace.Under(1000, Drawn, null, "UTC+9"));
        Assert.Null(ClockFace.Under(100, Drawn, null, null));
    }

    [Fact]
    public void S6011_the_clock_has_no_date_style_and_no_date_line()
    {
        Assert.DoesNotContain("Date", Enum.GetNames<ClockStyle>());
        Assert.DoesNotContain("Date", Enum.GetNames<ClockSetting>());
        Assert.Null(typeof(ClockConfig).GetProperty("ShowDate"));

        // A plain clock has no line under its face: its natural box is the face's step alone in the inset ([S-15801]: its ink).
        var plain = ClockFace.Sizing(new ClockConfig(), string.Empty).Natural;
        var ink = LineInk.Of(ClockFace.Step);
        Assert.Equal(Math.Ceiling(ClockFace.Step.LineHeight - ink.Over - ink.Under) + 24 + LayoutMath.Slack, plain.Height);
    }

    [Fact]
    public void S15801_a_new_clock_has_no_space_over_and_under_its_face_but_the_inset()
    {
        // Owner, 2026-11-19: "the clock widget has too big of a space at the top and bottom". At 256x118 the digits' ink
        // stood 32 under the card's top and 31 over its foot: the 68 line's leading (92 over 48 of figures) in the box.
        foreach (var (config, meridiem) in Clocks().Where(c => c.Config.Style != ClockStyle.Analog))
        {
            var sizing = ClockFace.Sizing(config, meridiem);
            if (config.Style == ClockStyle.Word)
            {
                continue;
            }

            // What the form it takes there needs is the card's inset box: the same ink.
            var line = config.OffsetMode == ClockOffsetMode.None || config.Style == ClockStyle.Minimal ? 0 : 40;
            var figure = new ClockFigure(config.Style, config.DrawsSeconds, meridiem, line);
            var fit = ClockForms.Fit(figure, sizing.Natural.Width, sizing.Natural.Height, FormGrowth.InsetAt);
            var need = ClockForms.Need(figure, fit.Form);
            Assert.InRange(sizing.Natural.Height - (2 * FamilySpace.Inset) - need.Height, -0.5, LayoutMath.Slack + 1);
        }
    }

    [Fact]
    public void S15800_a_stacked_clocks_lines_are_set_solid_and_stand_together()
    {
        // At 160x210 the "10" and the "42" stood 48 apart, 85 % of a figure: the 68 step's line is 92.
        var solid = ClockFace.Solid(ClockFace.Step);
        Assert.Equal(ClockFace.Step.FontSize, solid.LineHeight);
        var cap = ClockFace.Step.FontSize * LineInk.FaceCap;
        Assert.True((solid.LineHeight - cap) / cap < 0.5);

    }

    [Fact]
    public void S15802_a_zone_this_windows_lacks_keeps_the_face_on_local_time_and_says_why_under_it()
    {
        var en = Themia.Core.Localization.Locale.En;
        var missing = new ClockConfig { TimeZoneId = "Etc/Nowhere" };
        Assert.False(missing.IsWorldClock);
        Assert.True(missing.ZoneMissing);
        Assert.Equal(ClockStr.Clock_ZoneMissing.Text(en), ClockFormatter.Lead(missing, en));

        // Its line under is part of the face, so the card has room for it.
        var plain = ClockFace.Sizing(new ClockConfig(), string.Empty).Natural;
        Assert.True(ClockFace.Sizing(missing, string.Empty).Natural.Height > plain.Height);

        // The machine's own zone and a world clock say nothing of the kind.
        Assert.False(new ClockConfig().ZoneMissing);
        Assert.Null(ClockFormatter.Lead(new ClockConfig(), en));
        Assert.Equal("Tokyo", ClockFormatter.Lead(new ClockConfig { TimeZoneId = "Asia/Tokyo" }, en));
    }
}
