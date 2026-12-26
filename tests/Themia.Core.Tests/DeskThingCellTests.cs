using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21770]..[S-21773] The cell of a desktop icon that stands for a live thing: the places and the words that fit them.</summary>
public sealed class DeskThingCellTests
{
    private static DesktopLook Cell(DesktopIconSize size, DesktopIconLayout layout) => new(size, layout);

    private static DesktopLook Row(ItemDensity density) => new(DesktopIconSize.Medium, DesktopIconLayout.Below, ItemStyle.List, density);

    /// <summary>A character is six wide: the forms' lengths decide.</summary>
    private static double Six(string text) => text.Length * 6;

    private static double Six(DeskThingWord word) => Six(word.Measure) * (word.Small ? 0.75 : 1);

    private static readonly DeskThingWord[] Free = [new("419 GB free of 931 GB") { OwnLine = true }, new("419 GB free")];

    [Theory]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Below, 60, 90, 40, 56, 52)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Below, 80, 100, 56, 72, 72)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Below, 130, 150, 104, 120, 122)]
    [InlineData(DesktopIconSize.Small, DesktopIconLayout.Beside, 160, 40, 4, 20, 112)]
    [InlineData(DesktopIconSize.Medium, DesktopIconLayout.Beside, 200, 60, 14, 30, 136)]
    [InlineData(DesktopIconSize.Large, DesktopIconLayout.Beside, 280, 110, 39, 55, 168)]
    public void S23770_the_answer_is_the_names_second_line_and_has_all_of_it(DesktopIconSize size, DesktopIconLayout layout, double width, double height, double name, double answer, double room)
    {
        var places = DeskThingCell.Of(Cell(size, layout), width, height, level: true);

        Assert.Equal((name, answer, room), (places.Name.Y, places.Answer!.Value.Y, places.Answer.Value.Width));
        Assert.Null(places.Level);
    }

    [Fact]
    public void S23770_icon_only_is_the_tile_alone()
    {
        var places = DeskThingCell.Of(Cell(DesktopIconSize.Medium, DesktopIconLayout.IconOnly), 70, 70, level: true);

        Assert.Null(places.Answer);
        Assert.Null(places.Level);
    }

    [Theory]
    [InlineData(ItemDensity.Compact, 30, 5, 7, 13)]
    [InlineData(ItemDensity.Dense, 40, 2, 22, 28)]
    [InlineData(ItemDensity.Regular, 60, 12, 32, 38)]
    public void S21774_a_lists_row_has_the_level_at_its_right(ItemDensity density, double height, double name, double answer, double level)
    {
        var places = DeskThingCell.Of(Row(density), 400, height, level: true);

        Assert.Equal((name, answer), (places.Name.Y, places.Answer!.Value.Y));
        Assert.Equal(new DipRect(328, level, 60, 4), places.Level);
        Assert.Equal(316, places.Answer.Value.Right);
    }

    private static readonly DeskThingWord[] Full = [new("Only 84 GB free"), new("84 GB free")];

    private static readonly DeskThingWord[] Low = [new("Battery low, 18%", "Battery low, 100%"), new("Low, 18%", "Low, 100%"), new("18%", "100%")];

    /// <summary>About as wide as the app's font draws them: a caption's letter 6.1, a body's 7.1.</summary>
    private static double Body(string text) => text.Length * 7.1;

    private static double Caption(DeskThingWord word) => word.Measure.Length * 6.1 * (word.Small ? 0.75 : 1);

    private static (DeskThingPlaces Places, string Name, DeskThingWord? Answer) Drawn(ItemDensity density, double width, string name, DeskThingWord[] words)
        => DeskThingCell.Draw(Row(density), width, density switch { ItemDensity.Compact => 30, ItemDensity.Dense => 40, _ => 60 }, level: true, [name], words, Body, Caption);

    [Theory]
    [InlineData(ItemDensity.Compact, 360)]
    [InlineData(ItemDensity.Dense, 240)]
    [InlineData(ItemDensity.Regular, 240)]
    public void S21774_a_row_draws_its_level_from_its_least_width_on(ItemDensity density, double from)
    {
        DeskThingWord[] words = [new("80%", "100%")];
        Assert.Null(Drawn(density, from - 1, "Mouse", words).Places.Level);
        Assert.NotNull(Drawn(density, from, "Mouse", words).Places.Level);
    }

    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S21774_the_level_waits_for_the_words_a_narrower_row_said(ItemDensity density)
    {
        foreach (var width in new[] { 230, 240 })
        {
            Assert.Equal("419 GB free of 931 GB", Drawn(density, width, "System (C:)", Free).Answer!.Value.Text);
        }

        Assert.Null(Drawn(density, 240, "System (C:)", Free).Places.Level);
        Assert.NotNull(Drawn(density, 280, "System (C:)", Free).Places.Level);
    }

    [Fact]
    public void S21774_a_long_name_keeps_the_answer_the_narrower_row_had()
    {
        // Name, 12 and answer are 302.3 by these letters: 350 wide has 302 for them, 351 the first that holds them, 360 the first with a level.
        Assert.Equal("84 GB free", Drawn(ItemDensity.Compact, 350, "Seagate Expansion Drive (G:)", Full).Answer!.Value.Text);
        foreach (var width in new[] { 351, 360 })
        {
            var (places, name, answer) = Drawn(ItemDensity.Compact, width, "Seagate Expansion Drive (G:)", Full);
            Assert.Equal(("Seagate Expansion Drive (G:)", "Only 84 GB free"), (name, answer!.Value.Text));
            Assert.Null(places.Level);
        }
    }

    [Fact]
    public void S21774_a_wider_row_never_says_less()
    {
        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            foreach (var name in new[] { "E:", "System (C:)", "Seagate Expansion Drive (G:)", "Noise cancelling headphones of the meeting room" })
            {
                foreach (var words in new[] { Free, Full, Low })
                {
                    var (last, whole, level) = (words.Length, false, false);
                    for (var width = 100; width <= 600; width++)
                    {
                        var (places, _, answer) = Drawn(density, width, name, words);
                        var at = answer is { Small: false } said ? Array.IndexOf(words, said) : words.Length;
                        var stands = answer is { } drawn && Body(name) <= (density == ItemDensity.Compact ? DeskThingCell.Share(places, Caption(drawn)) : places.Name.Width);
                        Assert.True(at <= last, $"{density} {name} {width}: {(answer is { } now ? now.Text : "nothing")}");
                        Assert.True(stands || !whole, $"{density} {name} {width}: the name is cut again");
                        Assert.True(places.Level is not null || !level, $"{density} {name} {width}: the level is gone again");
                        (last, whole, level) = (at, stands, places.Level is not null);
                    }
                }
            }
        }
    }

    [Fact]
    public void S21770_nothing_moves_as_the_thing_goes_away()
    {
        foreach (var size in Enum.GetValues<DesktopIconSize>())
        {
            foreach (var layout in Enum.GetValues<DesktopIconLayout>())
            {
                var look = Cell(size, layout);
                var box = look.CellOf(2);
                var (here, away) = (DeskThingCell.Of(look, box.Width, box.Height, level: true), DeskThingCell.Of(look, box.Width, box.Height, level: false));

                Assert.Equal(here.Name, away.Name);
                Assert.Equal(here.Answer, away.Answer);
            }
        }

        // A row of a list: the answer's end stays too.
        Assert.Equal(DeskThingCell.Of(Row(ItemDensity.Compact), 400, 30, level: true).Answer, DeskThingCell.Of(Row(ItemDensity.Compact), 400, 30, level: false).Answer);
    }

    [Theory]
    [InlineData(50, "419 GB free", true)]
    [InlineData(49, null)]
    [InlineData(68, "419 GB free")]
    [InlineData(122, "419 GB free")]
    [InlineData(132, "419 GB free of 931 GB")]
    public void S21765_the_longest_wording_that_fits_whole_is_drawn_else_the_shortest_small(double room, string? drawn, bool small = false)
    {
        var places = new DeskThingPlaces(new(0, 0, 200, 16), new(0, 16, room, 16), null);
        var (name, answer) = DeskThingCell.Say(Cell(DesktopIconSize.Medium, DesktopIconLayout.Below), places, ["System (C:)"], Free, Six, Six);

        Assert.Equal(("System (C:)", drawn, small), (name, answer?.Text, answer?.Small == true));
    }

    [Theory]
    [InlineData(160, "System (C:)", "419 GB free")]
    [InlineData(144, "System (C:)", "419 GB free")]
    [InlineData(132, "System C:", "419 GB free")]
    public void S21774_in_a_one_line_row_the_answer_gives_way_to_the_whole_name(double room, string name, string answer)
    {
        // Never the wording with the size, however wide the row is: it reads as a sentence of its own.
        var names = new[] { "System (C:)", "System C:", "C: System" };
        var places = new DeskThingPlaces(new(0, 0, room, 20), new(0, 0, room, 16), null);
        var said = DeskThingCell.Say(Row(ItemDensity.Compact), places, names, Free, Six, Six);

        Assert.Equal((name, answer), (said.Name, said.Answer!.Value.Text));
        places = new(new(0, 0, 900, 20), new(0, 0, 900, 16), null);
        Assert.Equal("419 GB free", DeskThingCell.Say(Row(ItemDensity.Compact), places, names, Free, Six, Six).Answer!.Value.Text);
    }

    [Theory]
    [InlineData(0.05, 32, true, 8.0 / 32)]
    [InlineData(0.18, 48, true, 0.18)]
    [InlineData(0.02, 18, true, 1.0 / 3)]
    [InlineData(0.05, 32, false, 0.05)]
    [InlineData(0.95, 32, true, 0.95)]
    public void S21771_a_level_that_warns_is_never_a_stub(double share, double width, bool warns, double fill)
        => Assert.Equal(fill, DeskThingCell.Fill(share, width, warns), 6);

    [Fact]
    public void S24022_a_small_icon_says_the_amount_alone_where_its_word_does_not_fit_and_a_row_never_does()
    {
        DeskThingWord[] words = [.. Free, new("419 GB") { Bare = true }];
        var small = Cell(DesktopIconSize.Small, DesktopIconLayout.Below);
        var box = small.CellOf(2);
        Assert.Equal("419 GB", DeskThingCell.Draw(small, box.Width, box.Height, level: true, ["System (C:)"], words, Six, w => w.Text.Length * 8).Answer?.Text);
        foreach (var density in Enum.GetValues<ItemDensity>())
        {
            for (var width = 60.0; width < 500; width += 20)
            {
                Assert.NotEqual("419 GB", DeskThingCell.Draw(Row(density), width, 44, level: true, ["System (C:)"], words, Six, Caption).Answer?.Text);
            }
        }
    }

    [Fact]
    public void S21765_a_larger_icon_size_never_says_less()
    {
        foreach (var layout in new[] { DesktopIconLayout.Below, DesktopIconLayout.Beside })
        {
            foreach (var words in new[] { Free, Full, Low })
            {
                var last = words.Length + 1;
                foreach (var size in new[] { DesktopIconSize.Small, DesktopIconSize.Medium, DesktopIconSize.Large })
                {
                    var look = Cell(size, layout);
                    var box = look.CellOf(2);
                    var said = DeskThingCell.Draw(look, box.Width, box.Height, level: true, ["System (C:)"], words, Six, Caption).Answer;
                    var at = said is not { } word ? words.Length + 1 : word.Small ? words.Length : Array.IndexOf(words, word);
                    Assert.True(at <= last, $"{layout} {size}: {said?.Text}");
                    Assert.NotNull(said);
                    last = at;
                }
            }
        }
    }

    [Fact]
    public void S21770_a_thing_with_no_answer_yet_draws_its_name_alone()
    {
        var places = DeskThingCell.Of(Cell(DesktopIconSize.Medium, DesktopIconLayout.Below), 80, 100, level: false);
        Assert.Null(DeskThingCell.Say(Cell(DesktopIconSize.Medium, DesktopIconLayout.Below), places, ["E:"], [], Six, Six).Answer);
    }

    [Fact]
    public void S24104_a_thing_with_nothing_to_say_has_its_name_alone_and_one_asked_or_away_keeps_its_line()
    {
        // The power icons' names stood a line too high beside their tiles, over an answer that is not there.
        static DeskThingFace Face(PowerLook look) => DeskThings.Power(Locale.En, DeskThings.Of(Locale.En, PowerAction.Lock), look, PowerOutcome.Ok);
        Assert.True(DeskThingCell.NameAlone(44, Face(PowerLook.Rest)));
        Assert.False(DeskThingCell.NameAlone(44, Face(PowerLook.Armed)));
        Assert.False(DeskThingCell.NameAlone(44, Face(PowerLook.Unavailable)));
        Assert.False(DeskThingCell.NameAlone(44, DeskThings.Unplaced(Locale.En, DeskThings.WeatherHere(Locale.En), Themia.Core.Model.DeviceLocationState.Locating)));
    }
}
