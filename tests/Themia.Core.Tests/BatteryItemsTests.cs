using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-22120]..[S-22124] The item the lists of devices and their batteries share: what stands where in every list type and item size.</summary>
public sealed class BatteryItemsTests
{
    private static readonly ItemMeasure Measure = new((text, _) => text.Length * 6, step => step.LineHeight * 0.75);

    private static readonly BatteryFacts Pen = new("pen", "Surface Slim Pen 2", DeviceKind.Pen, "Pen", 18, true) { State = "Low", StateLong = "Low, under 20%", Connected = "Connected" };
    private static readonly BatteryFacts Mouse = new("mouse", "MX Master 3S", DeviceKind.Mouse, "Mouse", 64, false) { Connected = "Connected" };
    private static readonly BatteryFacts Quiet = new("quiet", "Old Speaker", DeviceKind.Audio, "Audio", null, false) { Connected = "Connected" };
    private static readonly BatteryFacts Phone = new("phone", "Pixel 8", DeviceKind.Phone, "Phone", 80, false) { Away = "Not connected", AwayShort = "Offline" };

    private static Item Of(BatteryFacts facts, ItemStyle style, params ItemPart[] hidden) => BatteryItems.Of(facts, style, hidden, Locale.En);

    private static ItemRowLay Lay(BatteryFacts facts, ItemDensity density, double width = 300, params ItemPart[] hidden)
    {
        var item = Of(facts, ItemDensities.Style(density), hidden);
        return ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), Measure, hidden);
    }

    private static string? At(ItemRowLay lay, ItemPieceAt at) => lay[at]?.Words.Text;

    [Fact]
    public void S22121_a_compact_item_says_low_before_its_type_beside_the_name()
    {
        Assert.Equal(("Low", "18%"), (At(Lay(Pen, ItemDensity.Compact, 380), ItemPieceAt.Also), At(Lay(Pen, ItemDensity.Compact, 380), ItemPieceAt.End)?.Replace(" ", "", StringComparison.Ordinal)));
        Assert.Equal("Mouse", At(Lay(Mouse, ItemDensity.Compact, 380), ItemPieceAt.Also));

        // By the width alone, however short the name is.
        Assert.Null(Lay(Mouse, ItemDensity.Compact, 379)[ItemPieceAt.Also]);
        Assert.Null(Lay(Pen, ItemDensity.Compact).Bar);
    }

    [Fact]
    public void S22121_a_dense_item_has_type_and_low_on_line_two_before_its_bar()
    {
        var lay = Lay(Pen, ItemDensity.Dense);
        Assert.Equal("Pen · Low", At(lay, ItemPieceAt.Second));
        Assert.Equal((60d, 288d), (lay.Bar!.Value.Width, lay.Bar.Value.X + lay.Bar.Value.Width));
        Assert.Equal("Mouse", At(Lay(Mouse, ItemDensity.Dense), ItemPieceAt.Second));
    }

    [Fact]
    public void S22121_a_regular_item_has_its_bar_between_the_name_and_type_with_the_state_at_the_right()
    {
        var lay = Lay(Pen, ItemDensity.Regular);
        Assert.Null(lay[ItemPieceAt.Second]);
        Assert.Equal(("Pen", "Low, under 20%"), (At(lay, ItemPieceAt.Third), At(lay, ItemPieceAt.ThirdEnd)));
        Assert.Equal(ColourRole.Critical, lay[ItemPieceAt.End]!.Words.Runs[0].Role);

        // Nothing to say of the mouse: its place at the right is empty, no "Connected" on every row.
        Assert.Null(Lay(Mouse, ItemDensity.Regular)[ItemPieceAt.ThirdEnd]);
    }

    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22121_under_240_wide_the_battery_stands_at_the_right_of_the_facts_under_the_name(ItemDensity density)
    {
        foreach (var width in new[] { 110d, 159, 200, 239 })
        {
            var lay = Lay(Pen, density, width);
            Assert.Null(lay.Lead);
            Assert.Null(lay.Bar);
            Assert.Equal(("18%", ColourRole.Critical), (At(lay, ItemPieceAt.End), lay[ItemPieceAt.End]!.Words.Runs[0].Role));
            Assert.True(lay[ItemPieceAt.End]!.Box.Y > lay[ItemPieceAt.Name]!.Box.Y);
            Assert.EndsWith("Low", lay.Pieces.Single(p => p.At is ItemPieceAt.Second or ItemPieceAt.Third).Words.Text, StringComparison.Ordinal);
        }
    }

    /// <summary>[S-22121] A device not connected says so in the narrowest list, once, and keeps its type where both have room.</summary>
    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22121_under_240_wide_not_connected_stands_on_the_line_under_the_name(ItemDensity density)
    {
        foreach (var hidden in new ItemPart[][] { [], [ItemPart.End] })
        {
            Assert.Equal([Phone.Name, "Not connected"], Lay(Phone, density, 110, hidden).Pieces.Select(p => p.Words.Text));
            Assert.Equal([Phone.Name, "Phone · Not connected"], Lay(Phone, density, 200, hidden).Pieces.Select(p => p.Words.Text));
        }

        Assert.Equal([Phone.Name, "Not connected"], Lay(Phone, density, 200, ItemPart.Subtitle).Pieces.Select(p => p.Words.Text));
    }

    /// <summary>[S-22120] A cell of every size says that a device is not connected where the others have their battery, in a word that fits.</summary>
    [Fact]
    public void S22120_a_cell_says_not_connected_in_one_word_at_every_size()
    {
        foreach (var style in new[] { ItemStyle.Grid, ItemStyle.RowList })
        {
            foreach (var size in Enum.GetValues<DesktopIconSize>())
            {
                foreach (var layout in BatteryItems.IconLayouts)
                {
                    var icon = ItemCells.Icons(size, layout, value: true).Icon!;
                    var lay = ItemRows.Cell(Of(Phone, style), icon, icon.Cell.Width, icon.Cell.Height, Measure);
                    Assert.Equal("Offline", At(lay, ItemPieceAt.End));
                    Assert.True(Measure.Of(lay[ItemPieceAt.End]!.Words, lay[ItemPieceAt.End]!.Step) <= lay[ItemPieceAt.End]!.Box.Width);
                }
            }

            // With the battery left out the words are a fact, whole or not there.
            Assert.Equal([("Not connected", true), ("Phone", false)], Of(Phone, style, ItemPart.End).Facts!.Select(f => (f.Text, f.Uncut)));
        }
    }

    [Theory]
    [InlineData(ItemDensity.Compact)]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22120_a_device_not_connected_is_quiet_says_so_and_has_neither_battery_nor_bar(ItemDensity density)
    {
        var item = Of(Phone, ItemDensities.Style(density));
        Assert.Equal((true, ColourRole.TextTertiary, (ItemBar?)null), (item.Muted, item.Lead!.Role, item.Bar));
        Assert.Equal("Not connected", At(Lay(Phone, density), ItemPieceAt.End));

        // It is said with the percentage left out, and with the details too.
        foreach (var hidden in new ItemPart[][] { [ItemPart.End], [ItemPart.End, ItemPart.Bar], [ItemPart.End, ItemPart.Subtitle], [ItemPart.Subtitle] })
        {
            Assert.Contains(Lay(Phone, density, BatteryItems.FactFrom, hidden).Pieces, p => p.Words.Text == "Not connected");
        }
    }

    [Fact]
    public void S22120_a_connected_device_without_a_battery_says_connected_in_its_place()
    {
        Assert.Equal("Connected", At(Lay(Quiet, ItemDensity.Dense), ItemPieceAt.End));
        Assert.Null(Of(Quiet, ItemStyle.DenseList).Bar);
        Assert.Null(Of(Quiet with { Connected = string.Empty }, ItemStyle.DenseList).End);
    }

    [Fact]
    public void S22120_the_details_left_out_leave_no_type_and_no_state()
        => Assert.DoesNotContain(Lay(Pen, ItemDensity.Regular, 300, ItemPart.Subtitle).Pieces, p => p.At is not (ItemPieceAt.Name or ItemPieceAt.End));

    [Fact]
    public void S22123_a_table_says_not_connected_in_the_states_column_and_a_battery_nobody_told_as_none()
    {
        string[] Cells(BatteryFacts facts) => [.. Of(facts, ItemStyle.Table).Cells.Select(c => c.Text)];
        Assert.Equal(["Low", "Pen"], Cells(Pen));
        Assert.Equal(["Connected", "Mouse"], Cells(Mouse));
        Assert.Equal(["Connected", "Audio"], Cells(Quiet));
        Assert.Equal(["Not connected", "Phone"], Cells(Phone));
        Assert.Equal(("--", "--", true), (Of(Quiet, ItemStyle.Table).End!.Value, Of(Phone, ItemStyle.Table).End!.Value, Of(Phone, ItemStyle.Table).Muted));

        // Without the state's column the words have the battery's.
        Assert.Equal("Not connected", Of(Phone, ItemStyle.Table, ItemPart.Subtitle).End!.Value);
        Assert.Equal([ItemPart.Title, ItemPart.End, ItemPart.Subtitle, ItemPart.Subtitle], BatteryItems.Fields("Device", Locale.En, ["Low"], ["Pen"]).Select(f => f.Part));
        Assert.Equal(["Device", "Battery", "Status", "Type"], BatteryItems.Fields("Device", Locale.En, ["Low"], ["Pen"]).Select(f => f.Title));
    }

    /// <summary>[S-22123] The battery stands from the narrowest table with the name cut for it; its bar, the state and the type come only beside a whole name.</summary>
    [Fact]
    public void S22123_a_name_gives_way_to_the_battery_and_to_nothing_else()
    {
        var fields = BatteryItems.Fields("Device", Locale.En, ["Low"], ["Pen"]);
        double[] wide = [150, 88, 78, 60];
        var before = 0;
        for (var inner = 136; inner <= 800; inner++)
        {
            // As the list hands it on: the figure without its bar 36.
            var columns = ItemTable.Choose([.. fields.Select((f, i) => (f.Part == ItemPart.End ? f with { Bare = 36 } : f, wide[i]))], f => fields.ToList().FindIndex(x => x.Part == f.Part && x.Cell == f.Cell), inner, lead: true);
            var texts = columns.Where(c => c.Part != ItemPart.Lead).ToList();
            Assert.Contains(texts, c => c.Part == ItemPart.End);
            Assert.True(texts[0].Width >= 150 || (texts.Count == 2 && texts[1].Barless), $"{inner}");
            Assert.True(texts.Count >= before, $"{inner}");
            before = texts.Count;
        }

        Assert.Equal(4, before);
    }

    [Fact]
    public void S22126_rolled_up_the_bar_says_the_open_ones_phrase_in_its_colour()
    {
        var run = Assert.Single(Assert.Single(BatteryItems.Rolled(ItemFact.Of("1 low", ColourRole.Critical))));
        Assert.Equal(("1 low", ColourRole.Critical), (run.Text, run.Role));
        Assert.Empty(BatteryItems.Rolled(null));
    }

    [Fact]
    public void S22120_a_cells_facts_are_the_state_then_the_type_and_none_repeats_the_name()
    {
        Assert.Equal(["Low", "Pen"], Of(Pen, ItemStyle.Grid).Facts!.Select(f => f.Text));
        Assert.Empty(Of(Mouse with { Name = "mouse" }, ItemStyle.Grid).Facts!);
    }

    [Fact]
    public void S22122_the_emptiest_first_then_without_a_battery_then_not_connected()
        => Assert.Equal(["pen", "mouse", "quiet", "phone"], BatteryItems.Order([Phone, Quiet, Mouse, Pen], f => f.Away.Length == 0, f => f.Percent).Select(f => f.Id));

    /// <summary>What a list whose first device is <paramref name="facts"/> says of it, read off the drawn texts of its small forms and of its first item.</summary>
    private static IEnumerable<string> Said(BatteryFacts facts, ItemStyle style, double width, double height)
    {
        var texts = Texts(facts, style, width, height).ToList();
        bool Says(string text) => text.Length > 0 && texts.Any(t => t.Contains(text, StringComparison.Ordinal));
        if (texts.Any(t => t == facts.Name || t == facts.Type || t.EndsWith('\u2026')))
        {
            yield return "which device";
        }

        if (facts.Percent is { } percent && Says(percent.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        {
            yield return "its battery";
        }

        if (Says(facts.State))
        {
            yield return "its state";
        }

        // The small forms say the type only in the name's place.
        if (HeadForms.IsList(width, height) && texts.SelectMany(t => t.Split(" · ")).Contains(facts.Type))
        {
            yield return "its type";
        }

        if (Says(facts.Away) || Says(facts.AwayShort) || Says(facts.Connected))
        {
            yield return "its connection";
        }
    }

    private static IEnumerable<string> Texts(BatteryFacts facts, ItemStyle style, double width, double height)
    {
        if (!HeadForms.IsList(width, height))
        {
            var face = BatteryFaces.Of([facts], style, [], null, "g", Locale.En);
            return ListFaces.Lay(face, width, height, Measure).Where(p => p.Words is not null).Select(p => Drawn(p.Words!, p.Box.Width, p.Step));
        }

        if (style is ItemStyle.Grid or ItemStyle.RowList)
        {
            // The first cell, as low as the card leaves it under the title bar.
            var icon = ItemCells.Icons(DesktopIconSize.Medium, DesktopIconLayout.Below, value: true).Icon!;
            return ItemRows.Cell(Of(facts, style), icon, Math.Min(icon.Cell.Width, width), Math.Min(icon.Cell.Height, height - HeadLayout.NaturalBand), Measure).Pieces.Select(p => Drawn(p.Words, p.Box.Width * p.Lines, p.Step));
        }

        var column = width / ItemLayout.Columns(width, ItemFlow.Across, BatteryItems.Shape([], style).ColumnLeast);
        var density = ItemDensities.Of(style);
        var item = Of(facts, style);
        return ItemRows.Lay(item, item.Lines!, density, column, ItemLayout.RowNatural(density), Measure).Pieces.Select(p => Drawn(p.Words, p.Box.Width, p.Step));

        static string Drawn(ItemFact words, double room, TypeStep step) => Measure.Of(words, step) <= room ? words.Text : words.Text[..Math.Max(0, (int)(room / 6) - 1)] + "\u2026";
    }

    /// <summary>
    /// [S-22121] A card that contains another says all it says of the first device: its small forms, its list, its columns, in every item size.
    /// </summary>
    [Theory]
    [InlineData(ItemStyle.ColumnList)]
    [InlineData(ItemStyle.DenseList)]
    [InlineData(ItemStyle.List)]
    [InlineData(ItemStyle.Grid)]
    [InlineData(ItemStyle.RowList)]
    public void S22121_a_larger_card_never_says_less_of_a_device(ItemStyle style)
    {
        foreach (var facts in States)
        {
            BoxWalk.Contain($"{facts.Id} {facts.Percent} {style}", (w, h) => Said(facts, style, w, h));
        }
    }

    /// <summary>[S-22121] A row's parts follow its width alone: a battery of one digit or three and a short or a long name show the same ones.</summary>
    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22121_neither_the_level_nor_the_names_length_changes_what_an_item_shows(ItemDensity density)
    {
        foreach (var facts in new[] { Pen, Mouse })
        {
            for (var width = 110; width <= 800; width += 10)
            {
                var parts = new[] { "K3", new string('a', 60) }.SelectMany(name => new[] { 8, 100 }.Select(percent => Parts(facts with { Name = name, Percent = percent }, width))).Distinct().ToList();
                Assert.True(parts.Count == 1, $"{facts.Id} {width}: {string.Join(" | ", parts)}");
            }
        }

        string Parts(BatteryFacts facts, double width)
        {
            var lay = Lay(facts, density, width);
            return string.Join(", ", lay.Pieces.Select(p => $"{p.At} {p.Words.Runs.Count}")) + (lay.Bar is null ? "" : ", bar") + (lay.Lead is null ? "" : ", lead");
        }
    }

    /// <summary>[S-22121] One device not connected takes no other device's battery away, from the narrowest list on.</summary>
    [Fact]
    public void S22121_a_device_not_connected_takes_no_battery_from_the_others()
    {
        var item = Of(Pen, ItemStyle.ColumnList);
        var widest = ItemRows.EndWide(Of(Phone, ItemStyle.ColumnList).End, Measure);
        for (var width = 110; width <= 800; width += 10)
        {
            Assert.Equal("18%", At(ItemRows.Lay(item, item.Lines!, ItemDensity.Compact, width, 30, Measure, held: widest), ItemPieceAt.End));
        }
    }

    /// <summary>[S-22121] The facts beside a battery keep their wording from "8%" to "100%".</summary>
    [Theory]
    [InlineData(ItemDensity.Dense)]
    [InlineData(ItemDensity.Regular)]
    public void S22121_the_facts_beside_a_battery_do_not_follow_its_digits(ItemDensity density)
    {
        foreach (var facts in new[] { Pen, States.Single(f => f.Id == "weak") })
        {
            for (var width = 110; width <= 800; width += 10)
            {
                Assert.Equal(Beside(facts with { Percent = 8 }, width), Beside(facts with { Percent = 100 }, width));
            }
        }

        string Beside(BatteryFacts facts, double width) => string.Join(" | ", Lay(facts, density, width).Pieces.Where(p => p.At != ItemPieceAt.End).Select(p => p.Words.Text));
    }

    private static IReadOnlyList<BatteryFacts> States { get; } =
    [
        Pen with { Connected = string.Empty },
        Pen with { Percent = 8, Connected = string.Empty },
        Mouse with { Connected = string.Empty },
        Mouse with { Percent = 100, Connected = string.Empty },
        new("weak", "Sony WH-1000XM5", DeviceKind.Audio, "Headphones", 64, false) { State = "Weak signal" },
        Quiet,
        Phone,
    ];

    [Fact]
    public void S22121_a_compact_item_says_its_fact_behind_a_name_of_up_to_32_letters()
        => Assert.Equal("Low", At(Lay(Pen with { Name = new string('a', 32) }, ItemDensity.Compact, BatteryItems.FactFrom), ItemPieceAt.Also));

    [Fact]
    public void S22125_a_compact_list_splits_only_where_each_column_says_the_fact_behind_the_name()
    {
        Assert.Equal((1, 2), (Columns(759, ItemStyle.ColumnList), Columns(760, ItemStyle.ColumnList)));
        Assert.Equal((1, 2), (Columns(599, ItemStyle.DenseList), Columns(600, ItemStyle.DenseList)));
        Assert.Equal([DesktopIconLayout.Below, DesktopIconLayout.Beside], BatteryItems.IconLayouts);
        static int Columns(double width, ItemStyle style) => ItemLayout.Columns(width, ItemFlow.Across, BatteryItems.Shape([], style).ColumnLeast);
    }
}
