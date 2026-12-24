using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Xunit;

namespace Themia.Widget.VideoStream.Tests;

/// <summary>[S-21345] Where the picture and its words stand, in every box.</summary>
public sealed class StreamArrangementTests
{
    private const double Wide = StreamArrangement.Usual;

    private static StreamFace Card(double width, double height) => StreamArrangement.For(width, height, StreamRoom.Card, Wide, StreamFit.Cover);

    private static StreamFace Under(double width, double height, StreamFit fit = StreamFit.Cover) => StreamArrangement.For(width, height, StreamRoom.UnderBar, Wide, fit);

    [Fact]
    public void S21345_a_new_card_is_300_by_200_with_its_bar_and_the_bar_less_without()
    {
        var config = new VideoStreamConfig();
        Assert.Equal(new SizeDip(300, 200), StreamArrangement.Sizing(config).Natural);
        config.Head.Place = HeadPlace.Hidden;
        Assert.Equal(new SizeDip(300, 170), StreamArrangement.Sizing(config).Natural);
        Assert.Equal(new GraphBox(0, 0, 300, 170), Under(300, 170).Picture);
    }

    [Theory]
    [InlineData(20, 20)]
    [InlineData(40, 20)]
    [InlineData(60, 60)]
    [InlineData(160, 60)]
    public void S21345_a_card_with_no_room_beside_the_picture_is_the_picture(double width, double height)
    {
        var face = Card(width, height);
        Assert.Equal(new GraphBox(0, 0, width, height), face.Picture);
        Assert.Equal((0, 0), (face.Name.Width, face.Said.Width));
        Assert.Equal(Math.Min(width, height) >= 40, face.Plated);
    }

    [Fact]
    public void S21345_a_low_card_has_the_whole_picture_and_the_words_beside_it()
    {
        var strip = Card(80, 20);
        Assert.Equal((36, 44), (strip.Picture.Width, strip.Said.Width));

        var line = Card(300, 30);
        Assert.Equal((53, 65, 0, 0), (line.Picture.Width, line.Name.X, line.State.Width, line.Button.Width));

        var row = Card(300, 60);
        Assert.Equal(107, row.Picture.Width);
        Assert.Equal(row.Name.Y + row.Name.Height, row.State.Y);
        Assert.Equal(12, StreamArrangement.For(300, 60, StreamRoom.Card, Wide, StreamFit.Cover, picture: false).Name.X);
        Assert.Equal((24, 292), (row.Button.Width, row.Button.X + row.Button.Width));
    }

    [Fact]
    public void S21345_a_larger_card_never_loses_the_name_nor_the_button()
    {
        foreach (var aspect in new[] { 0.5, 4.0 / 3, Wide, 2.4 })
        {
            for (var width = 20; width <= 800; width += 10)
            {
                for (var height = 20; height <= 800; height += 10)
                {
                    if (Named(width, height, aspect))
                    {
                        Assert.True(Named(width + 10, height, aspect) && Named(width, height + 10, aspect), $"{width}x{height}, a picture {aspect}");
                    }

                    if (Buttoned(width, height, aspect))
                    {
                        Assert.True(Buttoned(width + 10, height, aspect) && Buttoned(width, height + 10, aspect), $"{width}x{height}, a picture {aspect}");
                    }
                }
            }
        }

        static bool Buttoned(double width, double height, double aspect) => (width >= StreamArrangement.ButtonFrom && height >= StreamArrangement.BarFrom)
            || StreamArrangement.For(width, height, StreamRoom.Card, aspect, StreamFit.Cover).Button.Width > 0;

        // The bar has it from 100 wide and high.
        static bool Named(double width, double height, double aspect) => (width >= StreamArrangement.BarWide && height >= StreamArrangement.BarFrom)
            || StreamArrangement.For(width, height, StreamRoom.Card, aspect, StreamFit.Cover).Name.Width > 0;
    }

    [Fact]
    public void S21345_a_picture_seen_by_less_than_half_stands_whole_with_its_fact_beside_or_under_it()
    {
        var wide = Under(800, 170);
        Assert.Equal((302, 170, 302, 300), (wide.Picture.Width, wide.Picture.Height, wide.Facts.X, wide.Facts.Width));
        var tall = Under(200, 370);
        Assert.Equal((200, 112, 116), (tall.Picture.Width, tall.Picture.Height, tall.Facts.Y));

        Assert.Equal(new GraphBox(0, 0, 120, 68), Under(120, 210).Picture);

        // The user wants it whole: never cropped, and in the middle where no fact fits.
        var whole = Under(320, 170, StreamFit.Contain);
        Assert.Equal((9, 302, 0), (whole.Picture.X, whole.Picture.Width, whole.Facts.Width));
        Assert.Equal(new GraphBox(0, 0, 800, 170), Under(800, 170, StreamFit.Stretch).Picture);
    }

    [Fact]
    public void S21345_every_box_stands_in_the_card_in_whole_dips_and_nothing_on_the_picture_but_its_glyph()
    {
        foreach (var room in Enum.GetValues<StreamRoom>())
        {
            foreach (var fit in Enum.GetValues<StreamFit>())
            {
                foreach (var aspect in new[] { Wide, 4.0 / 3, 1, 9.0 / 16 })
                {
                    for (var width = 20; width <= 800; width += 13)
                    {
                        for (var height = 10; height <= 800; height += height < 110 ? 3 : 23)
                        {
                            var face = StreamArrangement.For(width, height, room, aspect, fit);
                            var at = $"{room} {fit} {aspect:0.00} {width}x{height}";
                            GraphBox[] beside = [face.Name, face.State, face.Said, face.Button, face.Facts];
                            foreach (var box in (GraphBox[])[face.Picture, face.Glyph, face.Sentence, .. beside])
                            {
                                Assert.True(box.X >= 0 && box.Y >= 0 && box.X + box.Width <= width && box.Y + box.Height <= height, $"{at}: {box}");
                                Assert.True(box.X == Math.Floor(box.X) && box.Width == Math.Floor(box.Width) && box.Y == Math.Floor(box.Y), $"{at}: {box}");
                            }

                            Assert.All(beside.Where(b => b.Width > 0), b => Assert.False(Meets(b, face.Picture), $"{at}: {b} on {face.Picture}"));
                            Assert.False(Meets(face.Name, face.State) || Meets(face.Name, face.Button) || Meets(face.State, face.Button), at);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void S21345_a_line_gives_the_state_its_longest_words_that_leave_the_name_whole()
    {
        var line = new GraphBox(65, 5, 223, 20);
        Assert.Equal(0, StreamArrangement.Split(line, 60, 16, [120, 50]).Said);
        Assert.Equal(1, StreamArrangement.Split(line, 100, 16, [120, 50]).Said);

        for (var name = 0; name <= 400; name += 7)
        {
            var split = StreamArrangement.Split(line, name, 16, [120, 50]);
            Assert.Equal(line.X + line.Width, split.Words.X + split.Words.Width);
            Assert.True(split.Name.X + split.Name.Width < split.Mark.X && split.Mark.X + split.Mark.Width <= split.Words.X);
            Assert.True(split.Said < 0 || split.Name.Width >= name, $"{name}: cut to {split.Name.Width}");
        }
    }

    private static bool Meets(GraphBox a, GraphBox b)
        => a.Width > 0 && b.Width > 0 && a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
