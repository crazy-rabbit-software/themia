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
        return (ScreenTimeAppsArrangement.Arrange(shown, width, body, bar, apart, density, ItemGrid.Default(), FaceChecks.Measure), body, bar);
    }

    private static readonly ItemMeasure Ruler = new(FaceChecks.Measure, step => step.LineHeight * 0.78);

    /// <summary>The shared list as it lays itself in the box it was given.</summary>
    private static ItemLay Lay(ScreenTimeAppsShown shown, ScreenTimeAppsList list, WidgetGround ground = WidgetGround.Card)
        => ItemLayout.Lay(list.Style, shown.Apps.Count, list.Box.Width, list.Box.Height, ground, ScreenTimeAppsItems.Shape(list.Style), ItemCells.Base, ItemGrid.Default(), titles: list.Style == ItemStyle.Table);

    /// <summary>An item as the shared list draws it there; a table's says name and time in its columns.</summary>
    private static ItemRowLay Row(ScreenTimeAppsShown shown, ScreenTimeAppsList list, int at = 0)
    {
        var item = ScreenTimeAppsItems.Of(shown, list)[at];
        var box = Lay(shown, list).Boxes[at];
        return ItemRows.Lay(item, item.Lines!, ItemDensities.Of(list.Style), box.Width, box.Height, Ruler);
    }

    /// <summary>The words the first app's name, time and the rest of it stand in.</summary>
    private static IReadOnlyList<string> Says(ScreenTimeAppsShown shown, ScreenTimeAppsFace face)
        => face.List is not { } list ? [.. face.Rows[0].Face.Texts.Select(t => t.Words)]
            : list.Style == ItemStyle.Table ? [shown.Apps[0].Name, shown.Apps[0].Times[0]]
            : [.. Row(shown, list).Pieces.Select(p => p.Words.Text)];

    /// <summary>The size of the time on a card that is the busiest app alone; null where it lists the apps, whose times are the list's.</summary>
    private static double? Letters(ScreenTimeAppsFace face)
        => face.Rows.Count == 1 && face.Cards.Count == 1 && face.Rows[0].Box == face.Cards[0]
            ? face.Rows[0].Face.Texts.Where(t => t.Says == FaceSay.Figure).Select(t => (double?)t.Step.FontSize).FirstOrDefault() : null;

    [Theory]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Compact, false)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Regular, false)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Compact, true)]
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
                foreach (var row in face.Rows)
                {
                    FaceChecks.Whole(row.Face, row.Box.Width, row.Box.Height, $"{at}, {row.Key}", FamilyShape.Icon, FamilyShape.IconLarge);
                    Assert.Contains(row.Face.Icons, i => i.App == row.Key);
                }

                Assert.True(face.List is null == (face.Rows.Count > 0), at);
                if (face.List is { } list)
                {
                    Assert.True(list.Box.Y + list.Box.Height <= body, at);

                    // The days stand under a list that shows every app whole.
                    foreach (var chart in face.Still.Charts)
                    {
                        Assert.True(list.Box.Y + list.Box.Height <= chart.Y && Lay(shown, list, apart ? WidgetGround.Transparent : WidgetGround.Card).LastFirst == 0, at);
                    }
                }
            });
        }
    }

    [Theory]
    [InlineData(ItemDensity.Compact)]
    [InlineData(ItemDensity.Regular)]
    public void S21162_a_larger_card_never_loses_a_name_or_a_time(ItemDensity density)
    {
        var shown = Shown();
        var lengths = FaceChecks.Lengths;
        var cards = lengths.Select(w => lengths.Select(h => Says(shown, Card(shown, w, h, density).Face)).ToList()).ToList();
        var letters = lengths.Select(w => lengths.Select(h => Letters(Card(shown, w, h, density).Face)).ToList()).ToList();
        var lost = new List<string>();
        for (var w = 0; w < lengths.Count; w++)
        {
            for (var h = 0; h < lengths.Count; h++)
            {
                foreach (var (w2, h2) in new[] { (w + 1, h), (w, h + 1) }.Where(p => p.Item1 < lengths.Count && p.Item2 < lengths.Count))
                {
                    if (letters[w2][h2] < letters[w][h])
                    {
                        lost.Add($"{lengths[w]}x{lengths[h]} -> {lengths[w2]}x{lengths[h2]}: {letters[w][h]} -> {letters[w2][h2]}");
                    }

                    foreach (var word in new[] { shown.Apps[0].Name, shown.Apps[0].Times[0] })
                    {
                        if (cards[w][h].Contains(word) && !cards[w2][h2].Contains(word))
                        {
                            lost.Add($"{lengths[w]}x{lengths[h]} -> {lengths[w2]}x{lengths[h2]}: {word}");
                        }
                    }
                }
            }
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    /// <summary>What a face says and where, its times and shares as a word each, so two times of different length compare alike.</summary>
    private static string Form(ScreenTimeAppsShown shown, ScreenTimeAppsFace face)
    {
        static string Kind(string words) => System.Text.RegularExpressions.Regex.Replace(words, "<?[0-9]+(h [0-9]+m|[hm%])", m => m.Value.Contains(' ', StringComparison.Ordinal) ? "whole" : "#");
        var still = face.Still.Texts.Concat(face.Rows.SelectMany(r => r.Face.Texts)).Select(t => $"{t.Says} {Kind(t.Words)} {t.Step.FontSize} {t.Box.Y}");
        var items = face.List is not { } list ? [] : list.Style == ItemStyle.Table ? [$"{list.Style}"]
            : Row(shown, list).Pieces.Select(p => $"{p.At} {Kind(p.Words.Text)} {p.Box.Y}").Prepend($"{list.Style} {list.LineBar} {list.Led}");
        return string.Join("; ", still.Concat(items));
    }

    [Theory]
    [InlineData(ScreenTimePeriod.Day, ItemDensity.Compact)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Compact)]
    [InlineData(ScreenTimePeriod.Week, ItemDensity.Regular)]
    public void S21162_a_cards_form_never_follows_the_time_it_shows(ScreenTimePeriod period, ItemDensity density)
    {
        ScreenTimeAppsShown Even(long seconds) => ScreenTimeAppsShown.Of(new EvenDays(seconds), period, null, null);
        var (some, most) = (Even((3 * 3600) + (12 * 60)), Even(ScreenTimeRules.FullDay));
        FaceChecks.Every((width, height) => Assert.Equal(Form(some, Card(some, width, height, density).Face), Form(most, Card(most, width, height, density).Face)));
        Assert.All(FaceChecks.Lengths, width => Assert.Equal(
            ScreenTimeAppsArrangement.Bar(some, width, 110, FaceChecks.Measure).Words?.Contains(','),
            ScreenTimeAppsArrangement.Bar(most, width, 110, FaceChecks.Measure).Words?.Contains(',')));
    }

    [Fact]
    public void S11510_S21162_a_new_card_is_ten_items_300_wide_under_its_title_bar()
    {
        var sizing = new ScreenTimeAppsModule().Descriptor.Sizing(new ScreenTimeAppsConfig());
        Assert.Equal((300d, 330d), (sizing.Natural.Width, sizing.Natural.Height));
        Assert.Empty(sizing.Problems());
        var face = Card(Shown(), 300, 330).Face;
        Assert.Equal((10, 0), (Lay(Shown(), face.List!).Boxes.Count, Lay(Shown(), face.List!).LastFirst));
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 239, ItemStyle.DenseList, 40)]
    [InlineData(ItemDensity.Regular, 239, ItemStyle.DenseList, 40)]
    [InlineData(ItemDensity.Compact, 240, ItemStyle.ColumnList, 30)]
    [InlineData(ItemDensity.Dense, 300, ItemStyle.ColumnList, 30)]
    [InlineData(ItemDensity.Compact, 390, ItemStyle.Table, 30)]
    [InlineData(ItemDensity.Compact, 600, ItemStyle.Table, 30)]
    [InlineData(ItemDensity.Regular, 240, ItemStyle.List, 60)]
    [InlineData(ItemDensity.Regular, 800, ItemStyle.List, 60)]
    public void S21163_an_items_height_is_the_densitys_and_a_narrow_cards_item_has_two_lines(ItemDensity density, double width, ItemStyle style, double height)
    {
        var list = Card(Shown(), width, 300, density).Face.List!;
        Assert.Equal((style, height), (list.Style, Lay(Shown(), list).Boxes[0].Height));
    }

    [Fact]
    public void S21163_the_compact_item_is_icon_name_bar_and_time()
    {
        var row = Row(Shown(), Card(Shown(), 300, 330).Face.List!);
        Assert.Equal(["Visual Studio Code", "7h 40m"], row.Pieces.Select(p => p.Words.Text));
        Assert.Equal((12d, 40d, 288d), (row.Lead!.Value.X, row.Bar!.Value.Width, row.Pieces[1].Box.X + row.Pieces[1].Box.Width));
        Assert.Null(Row(Shown(), Card(Shown(), 280, 330).Face.List!).Bar);
    }

    [Fact]
    public void S21163_under_240_wide_the_time_stands_under_the_name()
    {
        Assert.Equal(["Visual Studio Code", "33%", "7h 40m"], Says(Shown(), Card(Shown(), 200, 330).Face));
        Assert.Equal(["Visual Studio Code", "7h 40m"], Says(Shown(), Card(Shown(), 112, 330).Face));
    }

    [Fact]
    public void S21164_the_regular_item_says_the_share_and_today_under_its_bar()
    {
        var row = Row(Shown(), Card(Shown(), 300, 330, ItemDensity.Regular).Face.List!);
        Assert.Equal(["Visual Studio Code", "7h 40m", "33%", "47m today"], row.Pieces.Select(p => p.Words.Text));
        Assert.Equal((32d, 52d, 236d), (row.Lead!.Value.Width, row.Bar!.Value.X, row.Bar!.Value.Width));
        Assert.Contains("week before", Row(Shown(), Card(Shown(), 500, 330, ItemDensity.Regular).Face.List!)[ItemPieceAt.Third]!.Words.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void S3350_apps_without_a_picture_start_with_their_names()
    {
        var list = Card(Bare(), 300, 330).Face.List!;
        Assert.Equal(ItemLeadKind.None, ItemLeads.OfList(ScreenTimeAppsItems.Of(Bare(), list)));
        Assert.Equal(ItemLeadKind.Picture, ItemLeads.OfList(ScreenTimeAppsItems.Of(Shown(), list)));
    }

    [Fact]
    public void S21165_the_wide_form_has_a_column_for_every_fact_and_its_title()
    {
        Assert.Equal(["App", "7 days", "Today", "Share", "Week before"], ScreenTimeAppsItems.Fields(Shown()).Select(f => f.Title));
        Assert.Equal(["App", "Today", "Usually", "Share", "Week before"], ScreenTimeAppsItems.Fields(Shown(ScreenTimePeriod.Day)).Select(f => f.Title));
        Assert.Equal(["47m", "33%"], ScreenTimeAppsItems.Of(Shown(), Card(Shown(), 500, 300).Face.List!)[0].Cells.Take(2).Select(c => c.Text));
        Assert.Equal(ItemStyle.ColumnList, Card(Shown(), 400, 190).Face.List!.Style);

        // A day has no week before: an empty cell, and the list leaves an empty column out.
        Assert.All(ScreenTimeAppsItems.Of(Shown(ScreenTimePeriod.Day), Card(Shown(ScreenTimePeriod.Day), 500, 300).Face.List!), i => Assert.Empty(i.Cells[2].Text));
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 600, 1)]
    [InlineData(ItemDensity.Compact, 1400, 1)]
    [InlineData(ItemDensity.Regular, 999, 1)]
    [InlineData(ItemDensity.Regular, 1000, 2)]
    [InlineData(ItemDensity.Regular, 1500, 3)]
    public void S21165_only_regular_items_stand_in_columns_across_then_down(ItemDensity density, double width, int columns)
    {
        var lay = Lay(Shown(), Card(Shown(), width, 200, density).Face.List!);
        Assert.Equal((columns, (10 + columns - 1) / columns), (lay.Columns, lay.Lines));
    }

    /// <summary>No item says less in a wider list: a column more comes only where each still says all its item said (it came at 600 and took today and the share).</summary>
    [Theory]
    [InlineData(ItemDensity.Compact, 190)]
    [InlineData(ItemDensity.Compact, 400)]
    [InlineData(ItemDensity.Regular, 400)]
    public void S21165_a_wider_list_never_says_less_of_an_item(ItemDensity density, double height)
    {
        var shown = Shown();
        var fields = ScreenTimeAppsItems.Fields(shown).ToList();
        double Widest(ItemField field) => field.Part == ItemPart.Title ? shown.Apps.Max(a => FaceChecks.Measure(a.Name, FamilyType.Body))
            : Math.Max(FaceChecks.Measure(field.Title ?? "", FamilyType.Caption), FaceChecks.Measure(field.Hold, field.Part == ItemPart.End ? FamilyType.BodyStrong : FamilyType.Caption));
        var lost = new List<string>();
        var facts = 0;
        for (var width = 240; width <= 1600; width += 10)
        {
            var list = Card(shown, width, height, density).Face.List!;
            var said = list.Style == ItemStyle.Table
                ? ItemTable.Choose([.. fields.Select(f => (f, Widest(f)))], f => fields.IndexOf(f), width - 24, lead: true).Count
                : Row(shown, list).Pieces.Count;
            if (said < facts)
            {
                lost.Add($"{width}: {facts} -> {said}");
            }

            facts = said;
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost));
    }

    [Theory]
    [InlineData(300, 409, false)]
    [InlineData(300, 410, true)]
    [InlineData(800, 409, false)]
    [InlineData(800, 800, true)]
    public void S21167_the_days_stand_under_a_whole_list_with_80_left(double width, double height, bool days)
        => Assert.Equal(days, Card(Shown(), width, height).Face.Still.Charts.Count == 1);

    [Theory]
    [InlineData(990)]
    [InlineData(1000)]
    [InlineData(1500)]
    public void S21167_a_wider_list_in_columns_keeps_its_days(double width)
        => Assert.Single(Card(Shown(), width, 720, ItemDensity.Regular).Face.Still.Charts);

    /// <summary>The graph stopped at 170 and left 230 empty over it at 1000 x 720: it takes the room, and a larger card shows no fewer apps nor loses the days.</summary>
    [Theory]
    [InlineData(ItemDensity.Compact, false)]
    [InlineData(ItemDensity.Regular, false)]
    [InlineData(ItemDensity.Regular, true)]
    public void S21167_no_empty_band_stands_between_the_list_and_its_days(ItemDensity density, bool apart)
    {
        var shown = Shown();
        (int Apps, bool Days) At(double width, double height)
        {
            var (face, body, _) = Card(shown, width, height, density, apart: apart);
            var lay = Lay(shown, face.List!, apart ? WidgetGround.Transparent : WidgetGround.Card);
            var foot = face.List!.Box.Y + lay.Boxes.Max(b => b.Y + b.Height);
            if (face.Still.Charts.Count > 0)
            {
                var top = face.Still.Texts.Min(t => t.Box.Y);
                Assert.True(top - foot is >= 0 and <= 48, $"{width}x{height}: {top - foot} between the list and its days");
            }
            else
            {
                // The days need 80 under the last item's own gap.
                Assert.True(body - foot < 80 + lay.Gap, $"{width}x{height}: {body - foot} empty under the list");
            }

            return (lay.Boxes.Count(b => b.Y + b.Height <= face.List.Box.Height), face.Still.Charts.Count > 0);
        }

        for (var width = 600; width <= 1400; width += 10)
        {
            for (var height = 400; height <= 800; height += 10)
            {
                var (apps, days) = At(width, height);
                foreach (var (more, daysToo) in new[] { At(width + 10, height), At(width, height + 10) })
                {
                    Assert.True(more >= apps && (daysToo || !days), $"{width}x{height}: {apps} apps, days {days} -> {more}, {daysToo}");
                }
            }
        }
    }

    /// <summary>The Regular item cut a name that the two lines of a card 1 narrower had whole.</summary>
    [Fact]
    public void S21166_a_wider_card_never_cuts_a_name_a_narrower_one_has_whole()
    {
        foreach (var height in new[] { 60, 80, 90 })
        {
            foreach (var width in Enumerable.Range(20, 20).Select(i => i * 10))
            {
                var name = Card(Shown(), width, height).Face.Rows[0].Face.Texts.First(t => t.Says == FaceSay.Subject);
                Assert.True(FaceChecks.Measure(name.Words, name.Step) <= name.Box.Width + 0.5, $"{width}x{height}: {name.Words} in {name.Box.Width}");
            }
        }
    }

    /// <summary>The list's letters, and an app's icon, each took more from a name than the card had gained (99 to 100 wide, 109 to 110).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21166_from_60_to_200_wide_a_wider_card_never_shows_less_of_a_name(bool pictured)
    {
        var whole = pictured ? Shown() : Bare();
        var lost = new List<string>();
        foreach (var name in whole.Apps.Select(a => a.Name).OrderByDescending(n => FaceChecks.Measure(n, FamilyType.Body)).Take(3).ToList())
        {
            // That app the busiest, so that every form names it.
            var shown = whole with { Apps = [.. whole.Apps.OrderByDescending(a => a.Name == name)] };
            foreach (var height in new[] { 50, 60, 80, 99, 100, 120, 129, 130, 160, 200, 330, 600 })
            {
                var (most, at) = (0.0, 0);
                for (var width = 60; width <= 200; width++)
                {
                    var part = Part(shown, Card(shown, width, height).Face, name);
                    if (part < most - 0.001)
                    {
                        lost.Add($"{name}, {height} high, {at} -> {width}: {most:0.00} -> {part:0.00}");
                    }

                    (most, at) = (part, width);
                }

                Assert.Equal(1, most);
            }
        }

        Assert.True(lost.Count == 0, string.Join(" | ", lost.Take(30)));
    }

    /// <summary>At 100 x 80 the time hung at the right edge with nothing beside it, where at 99 it stood at the left.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void S21166_the_time_goes_to_the_right_only_where_the_period_arrives(bool pictured)
    {
        foreach (var period in Enum.GetValues<ScreenTimePeriod>())
        {
            var shown = pictured ? Shown(period) : Bare(period);
            foreach (var height in new[] { 60, 80, 100 })
            {
                var arrived = false;
                for (var width = 60; width <= 200; width++)
                {
                    var face = Card(shown, width, height).Face;
                    if (face.List is not null)
                    {
                        break;
                    }

                    var texts = face.Rows[0].Face.Texts;
                    var time = texts.Single(t => t.Says == FaceSay.Figure);
                    var beside = texts.Any(t => t.Says == FaceSay.Period && t.Box.Y < time.Box.Y + time.Box.Height && time.Box.Y < t.Box.Y + t.Box.Height);
                    var left = time.Align == FaceTextAlign.Start && time.Box.X <= FamilySpace.Inset;
                    Assert.True(left != beside, $"{period} {width}x{height}: the time at {time.Box.X}, the period beside it {beside}");
                    Assert.True(beside || !arrived, $"{period} {width}x{height}: the period left again");
                    arrived = beside;
                }
            }
        }
    }

    /// <summary>How much of a name a card shows: its part of the name's width in the letters it is set in; 1 whole, 0 not there.</summary>
    private static double Part(ScreenTimeAppsShown shown, ScreenTimeAppsFace face, string name)
    {
        var (step, room) = face.List is { } list
            ? Row(shown, list)[ItemPieceAt.Name] is { } piece ? (piece.Step, piece.Box.Width) : (FamilyType.Body, 0)
            : face.Rows[0].Face.Texts.Where(t => t.Words == name).Select(t => (t.Step, t.Box.Width * t.Lines)).FirstOrDefault((FamilyType.Body, 0));
        return Math.Min(1, room / FaceChecks.Measure(name, step));
    }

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
        Assert.Empty(Words(40, 20));
        Assert.Equal(["8h"], Words(60, 20));
        Assert.Equal(["7h 40m"], Words(90, 20));
        Assert.Equal(["7h 40m", "Visual Studio Code"], Words(200, 20));
        Assert.Equal(["7h 40m", "Visual Studio Code", "in 7 days"], Words(300, 30));
        Assert.Equal(["7h 40m", "Visual Studio Code", "47m today", "33% of 23h 8m in 7 days"], Words(340, 60));
        Assert.Equal(["7h 40m", "Visual Studio Code", "33% of 23h 8m in 7 days"], Words(300, 60));
        Assert.Equal(["7 days", "7h 40m", "Visual Studio Code"], Words(110, 100));
    }

    [Fact]
    public void S21162_the_title_bar_says_the_total_before_the_period_alone_and_a_day_has_its_steps()
    {
        Assert.Equal(("7 days, 23h 8m", false), ScreenTimeAppsArrangement.Bar(Shown(), 300, 110, FaceChecks.Measure));
        Assert.Equal(("7 days", false), ScreenTimeAppsArrangement.Bar(Shown(), 200, 110, FaceChecks.Measure));
        Assert.Equal((null, false), ScreenTimeAppsArrangement.Bar(Shown(), 160, 130, FaceChecks.Measure));
        Assert.Equal(("7d", false), ScreenTimeAppsArrangement.Bar(Shown(), 160, 106, FaceChecks.Measure));
        Assert.Equal(("30d", false), ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Month), 160, 106, FaceChecks.Measure));
        Assert.Equal(("Today", true), ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Day), 280, 110, FaceChecks.Measure));

        // Without the room for a date and its steps the day is still said.
        Assert.Equal(("Today", false), ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Day), 200, 110, FaceChecks.Measure));
        Assert.Equal(("Mon", false), ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Day, "2026-12-21"), 200, 110, FaceChecks.Measure));

        // Whichever day is shown: a step back never takes the steps away.
        string?[] days = [null, "2026-12-22", "2026-12-21", "2026-11-25"];
        Assert.All(FaceChecks.Lengths, width => Assert.Single(
            days.Select(d => ScreenTimeAppsArrangement.Bar(Shown(ScreenTimePeriod.Day, d), width, 110, FaceChecks.Measure)).Select(b => (b.Words is null, b.Steps)).Distinct()));
    }

    /// <summary>The graph's title is never cut: the app's name alone where it has no room, at 280 as at 800.</summary>
    [Fact]
    public void S21167_the_days_title_is_whole_or_the_apps_name()
    {
        var shown = Shown();
        string Title(double width) => Card(shown, width, 800).Face.Still.Texts.First(t => t.Words == shown.DaysTitle || t.Words == shown.DaysApp).Words;
        Assert.Equal(("Visual Studio Code", shown.DaysTitle), (Title(280), Title(400)));
        Assert.All(Enumerable.Range(280, 320), width =>
        {
            var said = Card(shown, width, 800).Face.Still.Texts.First(t => t.Words == shown.DaysTitle || t.Words == shown.DaysApp);
            Assert.True(Math.Ceiling(FaceChecks.Measure(said.Words, said.Step)) <= said.Box.Width + 0.5, $"{width}: {said.Words}");
        });
    }

    [Fact]
    public void S21168_transparent_each_item_stands_on_its_own_card_a_block_apart()
    {
        var face = Card(Shown(), 300, 330, apart: true).Face;
        Assert.Equal(40, Lay(Shown(), face.List!, WidgetGround.Transparent).Step);
        Assert.Empty(face.Cards);

        // The wide form's rows touch: one card.
        Assert.Single(Card(Shown(), 500, 330, apart: true).Face.Cards);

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
