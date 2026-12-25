using Themia.Sdk.Bases.Picture;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22843] A picture in its card: framed under a title bar, else to the edges.</summary>
public sealed class PictureFrameTests
{
    [Fact]
    public void S22843_under_a_title_bar_a_picture_is_framed_with_its_own_corners()
    {
        var frame = PictureFrame.In(300, 200, 30);
        Assert.Equal((12.0, 12.0, true), (frame.Side, frame.End, frame.Framed));
        Assert.Equal(FamilyShape.Radius, frame.Radius);
    }

    [Fact]
    public void S22843_on_a_transparent_card_it_reaches_the_sides_as_its_title_bar_does()
        => Assert.Equal((0.0, 12.0, true), (PictureFrame.In(300, 200, 30, bare: true).Side, PictureFrame.In(300, 200, 30, bare: true).End, PictureFrame.In(300, 200, 30, bare: true).Framed));

    [Fact]
    public void S22843_without_a_title_bar_it_fills_the_card_in_the_cards_corners()
        => Assert.Equal((0.0, 0.0, null), (PictureFrame.In(300, 200, 0).Side, PictureFrame.In(300, 200, 0).End, PictureFrame.In(300, 200, 0).Radius));
}
