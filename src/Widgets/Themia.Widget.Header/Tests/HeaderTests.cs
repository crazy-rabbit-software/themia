using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Header.Tests;

/// <summary>[S-9600]..[S-9603] The Header widget's rules.</summary>
public sealed class HeaderTests
{
    private static WidgetDescriptor Kind => ModuleCatalog.Of(new WidgetId("header"));

    [Fact]
    public void S9600_a_clone_keeps_title_glyph_and_caption()
    {
        var config = new HeaderConfig { Text = "Weather", Glyph = "", Caption = "Zürich" };
        var copy = Assert.IsType<HeaderConfig>(config.Clone());
        Assert.NotSame(config, copy);
        Assert.Equal((config.Text, config.Glyph, config.Caption), (copy.Text, copy.Glyph, copy.Caption));
    }

    [Fact]
    public void S9600_repair_keeps_one_short_line_and_drops_a_glyph_that_is_not_one()
    {
        var config = new HeaderConfig { Text = " My\r\nday ", Caption = new string('x', 120), Glyph = "AB" };
        Assert.Equal(3, config.Repair().Count);
        Assert.Equal("My day", config.Text);
        Assert.Equal(HeaderText.MostText, config.Caption.Length);
        Assert.Equal(string.Empty, config.Glyph);

        var fine = new HeaderConfig { Text = "This PC", Glyph = "" };
        Assert.Empty(fine.Repair());
    }

    [Fact]
    public void S9601_a_thin_strip_as_a_cards_header_was_and_one_caption_line_taller_with_one()
    {
        var plain = Kind.SizingOf(new HeaderConfig { Text = "Weather" });
        Assert.Equal(FamilySpace.Inset + FamilySpace.HeaderLine + FamilySpace.HeaderGap, plain.Natural.Height);
        Assert.Equal(36, plain.Natural.Height);
        Assert.Equal((HeaderText.Narrowest, HeaderText.NaturalWidth), (plain.Min.Width, plain.Natural.Width));

        var captioned = Kind.SizingOf(new HeaderConfig { Text = "Weather", Caption = "Zürich" });
        Assert.Equal(plain.Natural.Height + FamilyType.Caption.LineHeight, captioned.Natural.Height);
    }

    [Fact]
    public void S9602_title_and_caption_are_typed_in_place_S9604_and_the_place_is_its_location_alone()
    {
        var saves = 0;
        var header = new HeaderConfig { Text = "Weather" };
        var menu = new Themia.Sdk.WinUI.WidgetMenuLines(() => saves++);
        new HeaderModule().MenuLines(menu, header);

        // Title, Caption, Icon; then the Location alone: no Show the place, no Use my location (owner, 2026-11-19).
        var lines = menu.Lines.Where(l => !l.IsSeparator).ToList();
        Assert.Equal(4, lines.Count);
        var title = lines[0].Field!;
        var caption = lines[1].Field!;
        Assert.NotNull(lines[2].Icon);
        Assert.NotNull(lines[3].Search);
        Assert.Equal(SharedSettings.Place.Key, lines[3].Shares);
        Assert.True(menu.Lines[3].IsSeparator);

        Assert.Equal("Weather", title.Initial);
        title.Done(" Weather now ");
        caption.Done("Zürich");
        title.Done("Weather");
        Assert.Equal(("Weather now", "Zürich"), (header.Text, header.Caption));
        Assert.Equal(2, saves);
        Assert.DoesNotContain(menu.Lines, l => l.Asks);
    }

    [Fact]
    public void S9600_it_aligns_its_block_and_starts_on_a_card_like_any_widget()
    {
        Assert.IsAssignableFrom<IContentAligned>(new HeaderConfig());
        Assert.Equal(WidgetTraits.HasItems, Kind.Traits);
        Assert.False(HeaderText.IsGlyph("ab"));
        Assert.True(HeaderText.IsGlyph(string.Empty));
        Assert.True(HeaderText.IsGlyph(""));
    }
    [Fact]
    public void S9601_its_face_is_the_text_bases_on_the_headers_type()
    {
        var face = HeaderText.Face(new HeaderConfig { Text = "My day", Glyph = "\uE787", Caption = "Tuesday" });
        Assert.Equal(FamilyType.BodyStrong, face.Type!.Step);
        Assert.Equal(ColourRole.TextSecondary, face.Type.Level);
        Assert.Equal(FamilyShape.Icon, face.Type.LeadSize);
        Assert.Equal((FamilyType.Caption, ColourRole.TextTertiary), (face.Type.UnderStep, face.Type.UnderLevel));
        Assert.Equal((1, true, "\uE787", true, true), (face.Lines, face.Lead, face.Glyph, face.Under, face.Keeps));

        // [S-14307] The band over and under its line: what the 36 strip leaves round its 14 title, 11.
        Assert.Equal(11, face.Band);

        // No icon: no lead; no caption: no line under (the strip one line shorter).
        var bare = HeaderText.Face(new HeaderConfig { Text = "Inbox" });
        Assert.Equal((false, false), (bare.Lead, bare.Under));
    }

    [Fact]
    public void S9604_it_shows_its_title_with_the_places_city_and_its_caption_under_it()
    {
        Assert.Equal("Title", HeaderText.Shown(new HeaderConfig(), "Title").Text);

        var placed = new HeaderConfig { Text = "Weather", Caption = "Today", Latitude = 47.37, Longitude = 8.54, PlaceName = "Zürich, Zurich, Switzerland" };
        var shown = HeaderText.Shown(placed, "Title");
        Assert.Equal(("Weather · Zürich", "Today"), (shown.Text, shown.Under));
    }
}
