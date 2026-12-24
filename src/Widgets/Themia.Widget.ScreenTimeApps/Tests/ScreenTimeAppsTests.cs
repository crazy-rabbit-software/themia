using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.ScreenTime.Tests;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>[S-3350] [S-21160]..[S-21168] What the app list says in every box, and where.</summary>
public sealed class ScreenTimeAppsTests
{
    private static ScreenTimeAppsShown Shown(ScreenTimePeriod period = ScreenTimePeriod.Week, string? pinned = null, string? picked = null)
    {
        var shown = Bare(period, pinned, picked);
        return shown with { Apps = [.. shown.Apps.Select(a => a with { Path = $"C:\\Apps\\{a.Key}.exe" })] };
    }

    /// <summary>The same history where no app has a picture.</summary>
    private static ScreenTimeAppsShown Bare(ScreenTimePeriod period = ScreenTimePeriod.Week, string? pinned = null, string? picked = null)
        => ScreenTimeAppsShown.Of(FaceChecks.Sample(), period, pinned, picked);

    /// <summary>The list in a card of this size, its title bar where one stands.</summary>
    private static (ScreenTimeAppsFace Face, double Height, bool Bar) Card(ScreenTimeAppsShown shown, double width, double height, ItemDensity density = ItemDensity.Compact, bool hidden = false, bool apart = false)
    {
        var bar = !hidden && HeadForms.Fit(width, height, HeadLayout.NaturalBand, 110, ScreenTimeAppsArrangement.Least) == HeadForm.Bar;
        var body = height - (bar ? HeadLayout.NaturalBand : 0);
        return (ScreenTimeAppsArrangement.Arrange(shown, width, body, bar, apart, density, FaceChecks.Measure), body, bar);
    }

    private static int Whole(ScreenTimeAppsFace face) => face.Rows.Count(r => r.Box.Y + r.Box.Height <= face.Viewport + 0.01);

    [Theory]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Compact, false)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Regular, false)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Compact, true)]
    [InlineData(ScreenTimePeriod.Day, ItemDensity.Compact, false)]
    [InlineData(ScreenTimePeriod.Day, ItemDensity.Regular, true)]
    [InlineData(ScreenTimePeriod.Month, ItemDensity.Compact, false)]
    public void S21162_every_box_is_whole_and_nothing_stands_over_another(ScreenTimePeriod period, ItemDensity density, bool apart)
    {
        var shown = Shown(period);
        foreach (var hidden in new[] { false, true })
        {
            FaceChecks.Every((width, height) =>
            {
                var (face, body, _) = Card(shown, width, height, density, hidden, apart);
                var at = $"{period} {density} {width}x{height}{(hidden ? " no bar" : string.Empty)}";
                FaceChecks.Whole(face.Still, width, body, at, FamilyShape.Icon);
                Assert.Equal(shown.Apps.Count > 1 && face.Rows.Count > 1 ? shown.Apps.Count : 1, face.Rows.Count);
                Assert.True(face.Top + face.Viewport <= body, at);
                foreach (var row in face.Rows.Take(3))
                {
                    FaceChecks.Whole(row.Face, row.Box.Width, row.Box.Height, $"{at}, {row.Key}", FamilyShape.Icon, FamilyShape.IconLarge);
                    Assert.Contains(row.Face.Icons, i => i.App == row.Key);
                }

                Assert.True(face.Rows.Select(r => r.Box.Height).Distinct().Count() == 1, at);

                // What stands under the list stands under all of it.
                foreach (var chart in face.Still.Charts)
                {
                    Assert.True(face.LastFirst == 0 && face.Top + face.Rows[^1].Box.Y + face.Rows[^1].Box.Height <= chart.Y, at);
                }
            });
        }
    }

    [Fact]
    public void S21162_a_larger_card_never_shows_fewer_apps_nor_loses_a_name()
    {
        var shown = Shown();
        var lengths = FaceChecks.Lengths;
        var cards = lengths.Select(w => lengths.Select(h => Card(shown, w, h)).ToList()).ToList();
        static bool Named((ScreenTimeAppsFace Face, double Height, bool Bar) card) => card.Face.Rows[0].Face.Texts.Any(t => t.Says is FaceSay.App or FaceSay.Subject);
        static bool Timed((ScreenTimeAppsFace Face, double Height, bool Bar) card) => card.Face.Rows[0].Face.Texts.Any(t => t.Says == FaceSay.Figure);
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                foreach (var (w2, h2) in new[] { (w + 1, h), (w, h + 1) }.Where(p => p.Item1 < lengths.Count && p.Item2 < lengths.Count))
                {
                    var (less, more) = (cards[w][h], cards[w2][h2]);
                    if (Whole(more.Face) < Math.Min(Whole(less.Face), 1) || (Named(less) && !Named(more)) || (Timed(less) && !Timed(more)))
                    {
                        lost.Add($"{lengths[w]}x{lengths[h]} -> {lengths[w2]}x{lengths[h2]}");
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    [Fact]
    public void S11510_S21162_a_new_card_is_ten_items_300_wide_under_its_title_bar()
    {
        var sizing = new ScreenTimeAppsModule().Descriptor.Sizing(new ScreenTimeAppsConfig());
        Assert.Equal((300d, 330d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Empty(sizing.Problems());
        Assert.Equal((10, 0), (Whole(Card(Shown(), 300, 330).Face), Card(Shown(), 300, 330).Face.LastFirst));
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 30)]
    [InlineData(ItemDensity.Regular, 60)]
    public void S21163_an_items_height_is_the_densitys_at_every_size(ItemDensity density, double height)
    {
        foreach (var width in FaceChecks.Lengths.Where(l => l >= 160))
        {
            Assert.Equal(height, Card(Shown(), width, 300, density).Face.Rows[0].Box.Height);
        }
    }

    [Fact]
    public void S21162_the_list_holds_every_app_and_scrolls_by_whole_items_to_the_last()
    {
        var face = Card(Shown(), 300, 200).Face;
        Assert.Equal(Shown().Apps.Count, face.Rows.Count);

        // 170 under the bar: five whole and a third of the sixth.
        Assert.Equal((5, 5), (Whole(face), face.LastFirst));
        Assert.Equal(30, face.Offset(1));
        Assert.Equal(300 - 170, face.Offset(face.LastFirst));
        Assert.Equal((1, 0), face.Wheel(0, 0, -120));

        // The cursor brings its item in and moves the list no further than that takes.
        Assert.Equal((0, 1, 5), (face.Reveal(4, 0), face.Reveal(5, 0), face.Reveal(9, 0)));
        Assert.Equal(2, face.Reveal(2, 5));
    }

    [Fact]
    public void S21164_the_regular_item_stands_as_every_lists()
    {
        var row = Card(Shown(), 300, 330, ItemDensity.Regular).Face.Rows[0].Face;
        Assert.Equal((12d, 14d, 32d), (row.Icons[0].Box.X, row.Icons[0].Box.Y, row.Icons[0].Box.Width));
        Assert.Equal([("Visual Studio Code", 52d, 4d), ("33%", 52, 40)], row.Texts.Where(t => t.Align == FaceAlign.Start).Select(t => (t.Words, t.Box.X, t.Box.Y)));
        Assert.Equal([("7h 40m", 4d, 288d), ("47m today", 40, 288)], row.Texts.Where(t => t.Align == FaceAlign.End).Select(t => (t.Words, t.Box.Y, t.Box.X + t.Box.Width)));
        Assert.Equal((52d, 30d, 236d, 4d), (row.Fills[0].Box.X, row.Fills[0].Box.Y, row.Fills[0].Box.Width, row.Fills[0].Box.Height));
        Assert.Equal((78d, 1d), (row.Fills[1].Box.Width, row.Fills[1].Opacity));
        Assert.Equal(ScreenTimeBars.Faint, Card(Shown(), 300, 330, ItemDensity.Regular).Face.Rows[1].Face.Fills[1].Opacity);
    }

    [Theory]
    [InlineData(ItemDensity.Compact)]
    [InlineData(ItemDensity.Regular)]
    public void S3350_apps_without_a_picture_start_with_their_names(ItemDensity density)
    {
        foreach (var width in FaceChecks.Lengths.Where(l => l >= 160))
        {
            var (face, body, _) = Card(Bare(), width, 300, density);
            Assert.Equal(12, face.TextStart);
            foreach (var row in face.Rows)
            {
                Assert.Empty(row.Face.Icons);
                Assert.Contains(row.Face.Texts, t => t.Says == FaceSay.App && t.Box.X == 12);
                FaceChecks.Whole(row.Face, row.Box.Width, row.Box.Height, $"{width}, {row.Key}");
            }

            FaceChecks.Whole(face.Still, width, body, $"{width}");
        }
    }

    [Fact]
    public void S21165_columns_come_with_the_width_and_the_height_and_carry_their_titles()
    {
        static IEnumerable<string> Titles(ScreenTimeAppsFace face) => face.Still.Texts.Select(t => t.Words);
        Assert.Empty(Titles(Card(Shown(), 380, 300).Face));
        Assert.Empty(Titles(Card(Shown(), 400, 190).Face));
        Assert.Equal(["App", "7 days", "Share", "Today"], Titles(Card(Shown(), 400, 200).Face));
        Assert.Equal(["App", "7 days", "Share", "Today", "Week before"], Titles(Card(Shown(), 590, 300).Face));
        Assert.Equal(["App", "Today", "Share", "Usually"], Titles(Card(Shown(ScreenTimePeriod.Day), 590, 300).Face));

        // Each value ends under its title's end.
        var face = Card(Shown(), 590, 300).Face;
        double[] ends = [.. face.Still.Texts.Skip(1).Select(t => t.Box.X + t.Box.Width).Order()];
        double[] values = [.. face.Rows[0].Face.Texts.Where(t => t.Align == FaceAlign.End).Select(t => t.Box.X + t.Box.Width).Order()];
        Assert.Equal(ends, values);
    }

    [Theory]
    [InlineData(599, 1)]
    [InlineData(600, 2)]
    [InlineData(899, 2)]
    [InlineData(900, 3)]
    public void S21165_from_600_wide_the_items_stand_in_columns_across_then_down(double width, int columns)
    {
        var face = Card(Shown(), width, 200).Face;
        Assert.Equal(columns, face.Columns);
        Assert.Equal(Math.Floor(width / columns), face.Rows[0].Box.Width);
        Assert.Equal(columns > 1 ? 0 : 30, face.Rows[1].Box.Y);
        Assert.Equal((10 + columns - 1) / columns, face.Lines);
    }

    [Theory]
    [InlineData(300, 409, false)]
    [InlineData(300, 410, true)]
    [InlineData(800, 800, false)]
    public void S21167_the_days_stand_under_a_whole_list_of_one_column_with_80_left(double width, double height, bool days)
        => Assert.Equal(days, Card(Shown(), width, height).Face.Still.Charts.Count == 1);

    [Fact]
    public void S21167_the_days_are_the_picked_apps_else_the_busiest_ones_and_a_day_has_none()
    {
        Assert.Equal("Visual Studio Code, day by day", Shown().DaysTitle);
        Assert.Equal("Microsoft Edge, day by day", Shown(picked: "edge").DaysTitle);
        Assert.Null(Shown(ScreenTimePeriod.Day).Days);
        Assert.Empty(Card(Shown(ScreenTimePeriod.Day), 300, 800).Face.Still.Charts);
    }

    [Fact]
    public void S21166_small_cards_go_from_the_icon_to_the_name_and_its_period()
    {
        static IEnumerable<string> Words(double w, double h) => Card(Shown(), w, h).Face.Rows[0].Face.Texts.Select(t => t.Words);
        Assert.Empty(Words(20, 20));
        Assert.Equal(["7h"], Words(40, 20));
        Assert.Equal(["7h 40m"], Words(80, 20));
        Assert.Equal(["7h 40m", "Visual Studio Code"], Words(200, 20));
        Assert.Equal(["7h 40m", "Visual Studio Code", "in 7 days"], Words(300, 30));
        Assert.Equal(["7h 40m", "Visual Studio Code", "47m today", "33% of 23h 8m in 7 days"], Words(300, 60));
        Assert.Equal(["7 days", "7h 40m", "Visual Studio Code"], Words(110, 100));
    }

    [Fact]
    public void S21162_the_title_bar_says_the_total_before_the_period_alone_and_a_day_has_its_steps()
    {
        Assert.Equal(("7 days, 23h 8m", false), ScreenTimeAppsArrangement.Bar(Shown(), 300, 110, FaceChecks.Measure));
        Assert.Equal(("7 days", false), ScreenTimeAppsArrangement.Bar(Shown(), 200, 110, FaceChecks.Measure));
        Assert.Equal((null, false), ScreenTimeAppsArrangement.Bar(Shown(), 160, 130, FaceChecks.Measure));
        Assert.Equal(("Today", true), ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Day), 260, 110, FaceChecks.Measure));
    }

    [Fact]
    public void S21168_transparent_each_item_stands_on_its_own_card_a_block_apart()
    {
        var face = Card(Shown(), 300, 330, apart: true).Face;
        Assert.True(face.Apart);
        Assert.Equal((40d, 30d), (face.Step, face.Rows[0].Box.Height));
        Assert.Empty(face.Cards);

        // A card that is one thing stands on one.
        Assert.Single(Card(Shown(), 110, 100, apart: true).Face.Cards);
    }

    [Fact]
    public void S21161_without_apps_the_card_says_why()
    {
        var off = ScreenTimeAppsShown.Off(ScreenTimePeriod.Week);
        FaceChecks.Every((width, height) =>
        {
            var (face, body, _) = Card(off, width, height);
            Assert.Empty(face.Rows);
            FaceChecks.Whole(face.Still, width, body, $"off {width}x{height}");
        });

        var said = Assert.Single(Card(off, 300, 330).Face.Still.Texts);
        Assert.Equal(("Recorded while Themia runs", 12d, 12d), (said.Words, said.Box.X, said.Box.Y));

        // Every app hidden: the period had no activity, and its day can still be stepped.
        var hidden = new ScreenTimeAppsMenuTests.Tracker(ScreenTimePreferences.From(Shown(ScreenTimePeriod.Month).Apps.Select(a => a.Key)));
        var none = ScreenTimeAppsShown.Of(hidden, ScreenTimePeriod.Day, null, null);
        Assert.Equal((true, "Today"), (none.Steps, none.Period));
        Assert.NotNull(none.Reason);
    }

    [Fact]
    public void S20414_its_head_is_copied_and_repaired()
    {
        var config = new ScreenTimeAppsConfig { Head = new HeadConfig { Place = (HeadPlace)9, RollUp = true, Title = "Mine" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<ScreenTimeAppsConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, true, "Mine"), (copy.Head.Place, copy.Head.RollUp, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }
}
