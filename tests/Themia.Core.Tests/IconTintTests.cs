using System.Text.Json;
using Themia.Core.Desktop;
using Themia.Core.Model;
using Themia.Core.Storage;
using Themia.Core.Widgets;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25015]..[S-25018] The one tone file icons are drawn in.</summary>
public sealed class IconTintTests
{
    private static readonly IconTint Teal = new(new RgbColor(0, 153, 188), 1);

    private static byte[] Pixel(byte r, byte g, byte b, byte a = 255) => [(byte)(b * a / 255), (byte)(g * a / 255), (byte)(r * a / 255), a];

    private static int Bright(byte[] bgra) => IconTint.Brightness(bgra[2], bgra[1], bgra[0]);

    /// <summary>A dark part stays dark and a light one light, whatever the colour: also black, white and a colour as light as the icon.</summary>
    [Theory]
    [InlineData(0, 153, 188)]
    [InlineData(0, 0, 0)]
    [InlineData(255, 255, 255)]
    [InlineData(255, 185, 0)]
    [InlineData(20, 20, 90)]
    public void S25015_every_pixel_keeps_its_brightness_and_its_transparency(byte r, byte g, byte b)
    {
        var tint = new IconTint(new RgbColor(r, g, b), 1);
        foreach (var alpha in new byte[] { 255, 128, 40 })
        {
            for (var level = 0; level <= 255; level += 15)
            {
                var was = Pixel((byte)level, (byte)(255 - level), (byte)(level / 2), alpha);
                var now = tint.Apply(was);
                Assert.Equal(alpha, now[3]);
                Assert.InRange(Bright(now) - Bright(was), -3, 3);
                Assert.All(now[..3], channel => Assert.True(channel <= alpha, "premultiplied"));
            }
        }
    }

    [Fact]
    public void S25015_two_colours_as_bright_become_one_tone_and_none_at_all_leaves_them()
    {
        var (red, green) = (Pixel(200, 30, 30), Pixel(40, 78, 30));
        Assert.InRange(Bright(red) - Bright(green), -3, 3);
        var (a, b) = (Teal.Apply(red), Teal.Apply(green));
        Assert.All(Enumerable.Range(0, 3), i => Assert.InRange(a[i] - b[i], -4, 4));

        Assert.Equal(red, (Teal with { Strength = 0 }).Apply(red));
        var half = (Teal with { Strength = 0.5 }).Apply(red);
        Assert.InRange(half[2], a[2] + 1, red[2] - 1);
    }

    [Fact]
    public void S25015_what_is_clear_stays_clear()
        => Assert.Equal(new byte[8], Teal.Apply(new byte[8]));

    /// <summary>A sync engine's mark is told by its colour: green for here, blue for online.</summary>
    [Fact]
    public void S25017_the_mark_over_an_icon_keeps_its_colours()
    {
        byte[] plain = [.. Pixel(240, 200, 60), .. Pixel(240, 200, 60), .. Pixel(0, 0, 0, 0)];
        byte[] marked = [.. Pixel(240, 200, 60), .. Pixel(16, 124, 16), .. Pixel(16, 124, 16)];
        var mark = IconTint.MarkOf(marked, plain);
        Assert.Equal([0, 1, 1], mark);

        var tinted = Teal.Apply(marked, mark);
        Assert.NotEqual(marked[..4], tinted[..4]);
        Assert.Equal(marked[4..], tinted[4..]);
        Assert.Null(IconTint.MarkOf(plain, plain));
    }

    [Fact]
    public void S25015_a_mark_of_another_size_is_refused()
        => Assert.Throws<ArgumentException>(() => Teal.Apply(new byte[8], new byte[3]));

    [Fact]
    public void S25016_a_widgets_own_tone_goes_before_the_apps_and_none_is_a_choice()
    {
        var app = FillChoice.Of("#0099BC", 0.5);
        Assert.Null(IconTint.Of(new FillChoice(), null, dark: true));
        Assert.Equal(new IconTint(new RgbColor(0, 0x99, 0xBC), 0.5), IconTint.Of(app, new FillChoice(), dark: true));
        Assert.Equal(IconTint.Of(app, null, dark: true), IconTint.Of(app, null, dark: false));
        Assert.Null(IconTint.Of(app, FillChoice.Transparent(), dark: true));
        Assert.Equal(new IconTint(new RgbColor(0xCA, 0x50, 0x10), 1), IconTint.Of(app, FillChoice.Of("#CA5010", 1), dark: true));
    }

    [Fact]
    public void S25016_a_fences_tone_reaches_the_icons_it_holds()
    {
        var design = new DesignState { IconTint = FillChoice.Of("#0099BC", 1) };
        var fence = new WidgetInstance { Id = "fence", Config = new FenceFake() };
        Assert.Equal(Teal, ItemLook.OnFence(design, fence, dark: true).Tint);
        fence.IconTint = FillChoice.Of("#CA5010", 0.7);
        Assert.Equal(new IconTint(new RgbColor(0xCA, 0x50, 0x10), 0.7), ItemLook.OnFence(design, fence, dark: true).Tint);
        fence.IconTint = FillChoice.Transparent();
        Assert.Null(ItemLook.OnFence(design, fence, dark: true).Tint);
    }

    /// <summary>An old file has none, and a file without a tint says nothing of it.</summary>
    [Fact]
    public void S25018_it_is_stored_only_when_set_and_a_broken_one_is_off()
    {
        Assert.DoesNotContain("iconTint", JsonSerializer.Serialize(new DesignState(), StateJson.Options), StringComparison.Ordinal);
        var design = new DesignState { IconTint = FillChoice.Of("#0099BC", 0.4) };
        var read = JsonSerializer.Deserialize<DesignState>(JsonSerializer.Serialize(design, StateJson.Options), StateJson.Options)!;
        Assert.True(read.IconTint.SameAs(design.IconTint));
        Assert.True(design.Clone().IconTint.SameAs(design.IconTint));

        read.IconTint = FillChoice.Of(new ColourPair("bluish", "bluish"), 7);
        Assert.NotEmpty(read.Repair());
        Assert.Null(IconTint.Of(read.IconTint, null, dark: true));
    }

    [Fact]
    public void S25015_a_style_leaves_it_as_it_is()
    {
        var design = new DesignState { IconTint = FillChoice.Of("#0099BC", 1) };
        foreach (var preset in DesignPresets.All)
        {
            DesignPresets.Apply(design, preset.Id);
            Assert.Equal(FillKind.Colour, design.IconTint.Kind);
        }
    }

    [Fact]
    public void S25017_find_icon_names_the_widget_each_icon_is()
    {
        var view = ViewState.Create("v");
        view.Add(new WidgetInstance { Id = "w7", Config = new DeskIconFake { Item = "a.txt" } });
        Assert.Equal("w7", Assert.Single(DesktopFind.All(new AppState { Views = [view] }, c => c.Item)).WidgetId);
    }
}
