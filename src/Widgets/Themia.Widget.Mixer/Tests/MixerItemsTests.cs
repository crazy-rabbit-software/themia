using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Mixer.Tests;

/// <summary>[S-19760] [S-19761] [S-21020]..[S-21022] [S-11309] The mixer as a list: its densities' cards, an app's item, the card too small for the list.</summary>
public sealed class MixerItemsTests
{
    private static readonly MixerRow Spotify = new("s", "Spotify", @"C:\Spotify.exe", 0.62, false, true, false, 1);

    private static Item Of(MixerRow row, bool dimmed = false, bool icons = true, bool says = false, Action? mute = null)
        => MixerItems.Item(row, dimmed, icons, says, mute ?? (() => { }), _ => { }, _ => { });

    [Fact]
    public void S21022_compact_rows_by_default_or_regular_ones_their_rows_the_lists_heights()
    {
        Assert.Equal(ItemDensity.Compact, new MixerConfig().Density);
        Assert.Equal(ItemStyle.ColumnList, new MixerConfig().Arrangement);
        Assert.Equal(ItemStyle.List, new MixerConfig { Density = ItemDensity.Regular }.Arrangement);

        var thin = MixerLayout.Sizing(new MixerConfig());
        var row = MixerLayout.Sizing(new MixerConfig { Density = ItemDensity.Regular });

        // A new mixer of five apps is 300 x 180 with its title bar.
        Assert.Equal((300.0, 150.0), (thin.Natural.Width, thin.Natural.Height));
        Assert.Equal(300.0, row.Natural.Height);

        // [S-19744] Never narrower than an app's lead, the start of its name, the slider's least travel and the mute; no value.
        Assert.False(MixerItems.Shape.Subtitle);
        Assert.Equal(1, MixerItems.Shape.Controls);
        Assert.Empty(row.Problems());
        Assert.Empty(thin.Problems());

        // [S-20415] The head over them.
        var card = new MixerModule().Descriptor.Sizing(new MixerConfig());
        Assert.Equal(HeadLayout.NaturalBand + 150, card.Natural.Height);
    }

    [Fact]
    public void S20415_the_rolled_up_head_counts_the_apps_playing_each_once()
    {
        AudioSessionInfo[] sessions =
        [
            new("1", "browser", "Browser", null, 1, false, true, false),
            new("2", "browser", "Browser", null, 1, false, true, false),
            new("3", "player", "Player", null, 1, true, true, false),
            new("4", "chat", "Chat", null, 1, false, false, false),
            new("5", "system", "", null, 1, false, true, true),
        ];
        Assert.Equal(1, MixerItems.Playing(sessions));
        Assert.Equal(0, MixerItems.Playing([]));
    }

    [Fact]
    public void S20415_its_head_is_copied_and_repaired()
    {
        var config = new MixerConfig { Head = new HeadConfig { Place = (HeadPlace)9, RollUp = true, Title = "Mine" } };
        Assert.Single(config.Repair());
        var copy = Assert.IsType<MixerConfig>(config.Clone());
        Assert.Equal((HeadPlace.Top, true, "Mine"), (copy.Head.Place, copy.Head.RollUp, copy.Head.Title));
        Assert.NotSame(config.Head, copy.Head);
    }

    [Fact]
    public void S21022_the_density_is_copied_and_offers_no_lines()
    {
        var copy = (MixerConfig)new MixerConfig { Density = ItemDensity.Regular }.Clone();

        Assert.Equal(ItemDensity.Regular, copy.Density);
        Assert.False(((IKitRows)copy).OffersLines);
        Assert.Empty(WidgetStyles.For(new WidgetId("mixer")));
    }

    [Fact]
    public void S2771_an_app_is_its_icon_its_name_its_slider_and_its_mute_button_and_no_number()
    {
        var muted = 0;
        var item = Of(Spotify, mute: () => muted++);

        Assert.Equal("Spotify", item.Title);
        Assert.Equal(@"C:\Spotify.exe", item.Lead!.Key);
        Assert.Null(item.Lead.Press);
        Assert.Null(item.End);
        Assert.Equal(62, item.Slider!.Percent);
        Assert.Empty(item.Subtitle);
        Assert.False(item.Muted);

        // The mute: one icon button at the item's end, its glyph the level's band.
        var button = Assert.Single(item.Controls);
        Assert.Equal((Glyphs.Volume2, Str.Mixer_Mute.Text()), (button.Glyph, button.Name));
        Assert.True(button.Quiet);
        button.Run();
        Assert.Equal(1, muted);

        // [S-21021] No picture in the whole list (App icons off): no lead at all.
        Assert.Null(Of(Spotify, icons: false).Lead);
    }

    [Fact]
    public void S21021_muted_the_mute_is_crossed_out_the_slider_at_the_level_it_goes_back_to_and_the_icon_stays()
    {
        var item = Of(Spotify with { Muted = true });

        Assert.Equal(Glyphs.Apps, item.Lead!.Glyph);
        Assert.Equal(@"C:\Spotify.exe", item.Lead.Key);
        Assert.Equal((62, ColourRole.TextTertiary), (item.Slider!.Percent, item.Slider.Role));
        Assert.True(item.Muted);
        Assert.Equal((Glyphs.Mute, Str.Mixer_Unmute.Text()), (item.Controls[0].Glyph, item.Controls[0].Name));
        Assert.Null(item.End);
    }

    [Fact]
    public void S19761_a_quiet_app_is_secondary_and_says_so_and_a_nameless_one_is_unknown()
    {
        var quiet = Of(Spotify with { Active = false }, dimmed: true);
        Assert.True(quiet.Muted);
        Assert.Contains("Spotify", quiet.Tooltip, StringComparison.Ordinal);

        Assert.Equal(MixerStr.Mixer_UnknownApp.Text(), Of(Spotify with { Name = "" }).Title);
        Assert.Equal(MixerStr.Mixer_SystemSounds.Text(), Of(Spotify with { IsSystem = true }).Title);
        Assert.Null(Of(Spotify with { IsSystem = true }).Lead!.Key);
    }

    [Fact]
    public void S19761_its_menu_is_mute_then_reset()
    {
        Assert.Equal(2, MixerItems.Menu(Spotify, () => { }, () => { }).Count);
        Assert.Equal(Str.Mixer_Unmute.Text(), MixerItems.Menu(Spotify with { Muted = true }, () => { }, () => { })[0].Text);
    }

    [Fact]
    public void S11309_the_quiet_apps_fill_the_rows_left_and_none_while_nothing_plays()
    {
        Assert.Equal(2, MixerLayout.Quiet(4, 2, 5));
        Assert.Equal(1, MixerLayout.Quiet(4, 2, 1));
        Assert.Equal(0, MixerLayout.Quiet(4, 6, 3));
        Assert.Equal(0, MixerLayout.Quiet(4, 0, 3));
    }

    [Fact]
    public void S20025_the_rows_are_the_cards_no_setting_holds_them()
    {
        IKitRows rows = new MixerConfig();
        Assert.Equal(5, rows.Rows);
        Assert.DoesNotContain("\"rows\"", System.Text.Json.JsonSerializer.Serialize((MixerConfig)rows), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("""{"kind":"mixer"}""", ItemDensity.Compact)]
    [InlineData("""{"kind":"mixer","style":"thin"}""", ItemDensity.Compact)]
    [InlineData("""{"kind":"mixer","style":"row"}""", ItemDensity.Regular)]
    [InlineData("""{"kind":"mixer","style":"strips"}""", ItemDensity.Compact)]
    public void S21022_a_saved_mixer_keeps_how_much_its_items_show(string json, ItemDensity density)
    {
        var config = Assert.IsType<MixerConfig>(ConfigJson.Read("mixer", json));
        config.Repair();
        Assert.Equal(density, config.Density);
    }

    [Theory]
    [InlineData(false, 300, false, true)]
    [InlineData(true, 260, false, true)]
    [InlineData(true, 200, false, false)]
    [InlineData(true, 200, true, true)]
    public void S21021_an_item_says_what_its_app_does_where_there_is_room(bool regular, double width, bool silent, bool says)
        => Assert.Equal(says, MixerItems.Says(Spotify with { Active = !silent }, regular, width));

    [Fact]
    public void S21021_the_word_is_the_items_end_and_an_app_that_is_heard_is_primary()
    {
        Assert.Equal((Str.WidgetsB_Mixer_Detail_Playing.Text(), false), (Of(Spotify, says: true).End!.Value, Of(Spotify, says: true).Muted));
        Assert.Equal((Str.WidgetsB_Mixer_Detail_Silent.Text(), true), (Of(Spotify with { Active = false }, says: true).End!.Value, Of(Spotify with { Active = false }).Muted));
    }

    private static MixerSmallPlan Small(double width, double height, int heard = 3, bool pictures = true) => MixerCard.Small(width, height, PlacedParts.Wide, "Mixer", heard, pictures);

    private static string Words(MixerSmallPlan plan) => string.Join('|', plan.Texts.Select(t => t.Says.Text));

    [Theory]
    [InlineData(20, 20, "", 1)]
    [InlineData(40, 20, "", 2)]
    [InlineData(80, 20, "3 playing", 0)]
    [InlineData(60, 60, "3|playing", 0)]
    [InlineData(20, 80, "", 1)]
    [InlineData(130, 30, "Mixer|3 playing", 0)]
    [InlineData(300, 30, "Mixer|3 playing", 3)]
    public void S21020_a_card_too_small_for_the_list_says_how_many_apps_play(double width, double height, string words, int icons)
        => Assert.Equal((words, icons), (Words(Small(width, height)), Small(width, height).Icons.Count));

    [Theory]
    [InlineData(20, 20, "")]
    [InlineData(80, 20, "No sound")]
    [InlineData(60, 60, "No sound")]
    [InlineData(130, 30, "Mixer|No sound")]
    [InlineData(300, 30, "Mixer|No app is playing")]
    public void S21020_and_that_none_does(double width, double height, string words)
    {
        var plan = Small(width, height, 0);
        Assert.Equal((words, 0), (Words(plan), plan.Icons.Count));
        Assert.Equal(words.Length == 0, plan.Glyph.Width > 0);
    }

    [Theory]
    [InlineData(AudioStatus.NoDevice, "No output device", "No output")]
    [InlineData(AudioStatus.DeviceMissing, "Speakers is not connected", "Not connected")]
    [InlineData(AudioStatus.Unavailable, "Sound is not available", "Not available")]
    public void S19762_no_device_is_the_message_base_with_its_own_words_never_cut_and_never_fewer_in_a_larger_card(AudioStatus status, string whole, string shorter)
    {
        var state = MixerItems.State(status, "Speakers")!;
        Assert.Equal([whole, shorter], state.Wordings);
        Assert.Equal("Mixer: " + whole, state.Said(Locale.En, "Mixer")[0]);

        static MessageText Text(string words, TypeStep step) => new(PlacedParts.Wide(words, step), [.. words.Split(' ').Select(w => PlacedParts.Wide(w, step))], PlacedParts.Wide(" ", step));
        foreach (var subject in new[] { null, "Mixer" })
        {
            var measure = new MessageMeasure([.. state.Wordings.Select(w => new MessageWords(Text(w, FamilyType.Body), Text(w, FamilyType.Caption)))])
            {
                Name = state.Name(subject) is { } name ? Text(name, FamilyType.Caption) : null,
                Pictured = state.Kind == StatusKind.Problem,
            };
            BoxWalk.Contain($"{status}, {subject}", (w, h) =>
            {
                var lay = MessageLayout.Lay(w, h, measure);
                Assert.True(lay.Block.X >= 0 && lay.Block.Y >= 0 && lay.Block.Right <= w && lay.Block.Bottom <= h, $"{w} x {h}: {lay}");
                return Enumerable.Range(0, lay.Says + 1).Select(n => "level " + n);
            });

            // The body under the title bar of a card 110 wide, and the low cards that said an empty mixer's words.
            Assert.All(new[] { (110.0, 70.0), (100, 30), (300, 30) }, box => Assert.True(MessageLayout.Lay(box.Item1, box.Item2, measure).Wording >= 0));
        }
    }

    [Fact]
    public void S19762_nothing_to_list_is_the_message_base_too()
        => Assert.Equal((StatusKind.Empty, "No app is playing audio|No app is playing|No sound"), (MixerItems.Empty().Kind, string.Join('|', MixerItems.Empty().Wordings)));

    [Fact]
    public void S21021_an_app_at_0_percent_plays_and_is_drawn_as_muted()
    {
        var item = Of(Spotify with { Level = 0 }, says: true);
        Assert.Equal((true, ColourRole.TextTertiary, "Playing"), (item.Muted, item.Slider!.Role, item.End!.Value));
        Assert.Equal(["Spotify", "Edge"], PlayingApps.Heard([Spotify with { Name = "Edge", Level = 0 }, Spotify]).Select(r => r.Name));
    }

    [Fact]
    public void S19762_with_a_device_there_is_no_message() => Assert.Null(MixerItems.State(AudioStatus.Ready, "Speakers"));

    [Theory]
    [InlineData(20, 20, "", true)]
    [InlineData(40, 20, "3", true)]
    [InlineData(60, 20, "3 playing", false)]
    [InlineData(48, 48, "3|playing", false)]
    [InlineData(57, 57, "3|playing", false)]
    [InlineData(300, 30, "Mixer|3 playing", false)]
    public void S21020_without_a_picture_the_count_is_said_with_what_it_counts_or_after_the_mixers_glyph(double width, double height, string words, bool glyph)
    {
        var plan = Small(width, height, pictures: false);
        Assert.Equal((words, glyph, 0), (Words(plan), plan.Glyph.Width > 0, plan.Icons.Count));
    }

    [Fact]
    public void S21020_a_number_never_stands_without_its_subject()
    {
        foreach (var heard in new[] { 1, 3, 12 })
        {
            foreach (var (width, height) in PlacedParts.Boxes().Where(b => MixerCard.IsSmall(b.Width, b.Height)))
            {
                var plan = Small(width, height, heard, pictures: false);
                Assert.True(plan.Glyph.Width > 0 || Words(plan).Contains("playing", StringComparison.Ordinal), $"{width}x{height}: {Words(plan)}");
                Assert.All(plan.Texts.Where(t => t.Across == TextSide.Centre), t => Assert.True(PlacedParts.Wide(t.Says.Text, t.Step) <= width - 4, $"{width}x{height}: {t.Says.Text} is at the edge"));
            }
        }
    }

    [Fact]
    public void S21020_the_low_line_keeps_the_name_with_no_sound_and_the_inset_of_its_plate()
    {
        Assert.Equal("Mixer|No sound", Words(Small(120, 30, 0)));
        foreach (var heard in new[] { 0, 3 })
        {
            for (var width = 100.0; width <= 800; width += 10)
            {
                var plan = Small(width, 30, heard);
                if (plan.Texts.Count == 2)
                {
                    Assert.True(plan.Texts[0].Box.X >= 4 && plan.Texts[1].Box.X + plan.Texts[1].Box.Width <= width - 4, $"{width} wide");
                    Assert.Equal(width >= 200 ? 12 : plan.Texts[0].Box.X, plan.Texts[0].Box.X);
                }
            }
        }
    }

    [Fact]
    public void S21020_a_card_at_a_scale_of_105_keeps_its_title_bar_and_its_app()
    {
        Assert.False(MixerCard.IsSmall(Math.Floor(300 / 1.05), 60 / 1.05));
        Assert.True(MixerCard.IsSmall(300, 50));
        Assert.Single(ItemLayout.Lay(ItemStyle.ColumnList, 1, 285, 27, WidgetGround.Card, MixerItems.Shape, ItemCells.Base, ItemGrid.Default()).Boxes);
    }

    [Fact]
    public void S21021_a_column_still_has_room_for_the_word_so_a_wider_card_never_says_less()
    {
        Assert.Equal([1, 1, 2, 3], new[] { 600.0, 759, 760, 1140 }.Select(w => ItemLayout.Columns(w, least: MixerItems.Shape.ColumnLeast)));
        Assert.Equal((ItemLeadKind.Picture, true), (Of(Spotify).Lines!.Lead, Of(Spotify).Lines!.KeepsLead));
        Assert.Equal(ItemLeadKind.None, Of(Spotify, icons: false).Lines!.Lead);
    }

    [Theory]
    [InlineData(20, 1)]
    [InlineData(57, 1)]
    [InlineData(60, 2)]
    [InlineData(69, 2)]
    public void S21021_a_low_card_has_the_lines_that_stand_whole(double height, int lines) => Assert.Equal(lines, MixerLayout.Whole(height));

    [Fact]
    public void S21021_the_apps_run_down_the_columns_and_all_of_them_stand_where_they_have_the_room()
    {
        static List<ItemPlace> Boxes(int apps, double width, double height)
            => [.. ItemLayout.Lay(ItemStyle.ColumnList, apps, width, height, WidgetGround.Card, MixerItems.Shape, ItemCells.Base, ItemGrid.Default()).Boxes.OrderBy(b => b.Index)];

        // Five programs in two columns: the three that are heard under each other, then the others.
        Assert.Equal([(0, true, 0.0), (1, true, 30), (2, true, 60), (3, false, 0), (4, false, 30)], Boxes(5, 760, 170).Select(b => (b.Index, b.X == 0, b.Y)));

        for (var apps = 1; apps <= 12; apps++)
        {
            for (var width = 100.0; width <= 1200; width += 10)
            {
                var columns = ItemLayout.Columns(width, least: MixerItems.Shape.ColumnLeast);
                var boxes = Boxes(apps, width, (apps + columns - 1) / columns * MixerLayout.Line);
                Assert.True(Enumerable.Range(0, apps).SequenceEqual(boxes.Select(b => b.Index)), $"{apps} apps, {width} wide: {string.Join(" ", boxes)}");
                Assert.All(boxes.Zip(boxes.Skip(1)), p => Assert.True(p.Second.X == p.First.X ? p.Second.Y > p.First.Y : p.Second.X > p.First.X && p.Second.Y == 0, $"{apps} apps, {width} wide: {p}"));
            }
        }
    }

    [Theory]
    [InlineData(ItemStyle.ColumnList, WidgetGround.Card)]
    [InlineData(ItemStyle.List, WidgetGround.Card)]
    [InlineData(ItemStyle.ColumnList, WidgetGround.Transparent)]
    public void S21021_a_larger_card_never_drops_an_app_that_a_smaller_one_showed(ItemStyle style, WidgetGround ground)
    {
        // Eight apps in their order, the first five heard; a card under 100 high keeps to those, as MixerView does. From there Regular draws the
        // rows that were chosen, twice as high as the lines before: the one step where fewer stand.
        for (var width = 760.0; width <= 1200; width += 20)
        {
            HashSet<int> before = [];
            for (var height = 60.0; height <= 700; height += 10)
            {
                var (body, columns) = (height - HeadLayout.NaturalBand, ItemLayout.Columns(width, least: MixerItems.Shape.ColumnLeast));
                var low = MixerCard.OnlyHeard(height);
                var (drawn, apps) = low ? (ItemStyle.ColumnList, Math.Min(5, MixerLayout.Whole(body) * columns)) : (style, 8);
                var shape = MixerItems.Draw(true, MixerItems.Flow(drawn, apps, width, body, ground)).Shape;
                HashSet<int> whole = [.. ItemLayout.Lay(drawn, apps, width, body, ground, shape, ItemCells.Base, ItemGrid.Default()).Boxes.Where(b => b.Y + b.Height <= body).Select(b => b.Index)];
                Assert.True(before.IsSubsetOf(whole) || (low != MixerCard.OnlyHeard(height - 10) && style == ItemStyle.List), $"{width}x{height}: {string.Join(",", before)} then {string.Join(",", whole)}");
                before = whole;
            }
        }
    }

    [Fact]
    public void S21021_the_title_bar_always_says_how_many_play()
    {
        Assert.Equal("3 playing", MixerCard.Trail(300, "Mixer", 3, PlacedParts.Wide));
        Assert.Equal("3", MixerCard.Trail(110, "Mixer", 3, PlacedParts.Wide));
        Assert.Equal("3", MixerCard.Trail(200, "The mixer in the living room", 3, PlacedParts.Wide));
        Assert.Equal(string.Empty, MixerCard.Trail(300, "Mixer", 0, PlacedParts.Wide));

        // A line that has the words beside the name keeps them once it is high enough for the title bar.
        foreach (var heard in new[] { 1, 3, 12 })
        {
            for (var width = 100.0; width <= 800; width += 10)
            {
                if (Words(Small(width, 30, heard)) == "Mixer|" + MixerCard.Says(heard))
                {
                    Assert.Equal(MixerCard.Says(heard), MixerCard.Trail(width, "Mixer", heard, PlacedParts.Wide));
                }
            }
        }
    }

    [Fact]
    public void S21021_a_name_that_does_not_fit_goes_without_the_publishers_word()
    {
        static double Wide(string text, TypeStep step) => text.Length * step.FontSize / 2;
        Assert.Equal("Microsoft Edge", MixerItems.Title("Microsoft Edge", 400, false, Wide));
        Assert.Equal(["Edge", "Teams"], new[] { "Microsoft Edge", "Microsoft Teams" }.Select(n => MixerItems.Title(n, 150, true, Wide)));
        Assert.Equal("Discord", MixerItems.Title("Discord", 110, true, Wide));

        // A Regular item: the line over the slider, which the word at its end shares.
        Assert.Equal("Edge", MixerItems.Title("Microsoft Edge", 150, false, Wide, regular: true));
        Assert.Equal("Microsoft Edge", MixerItems.Title("Microsoft Edge", 180, false, Wide, regular: true));
        Assert.Equal("Edge", MixerItems.Title("Microsoft Edge", 180, false, Wide, regular: true, says: "Muted"));
        Assert.Equal("Edge", MixerItems.Title("Microsoft Edge", 180, true, Wide, regular: true));
    }

    [Fact]
    public void S21020_the_small_cards_parts_stay_inside_on_whole_dips()
    {
        foreach (var heard in new[] { 0, 1, 3, 12 })
        {
            foreach (var (width, height) in PlacedParts.Boxes().Where(b => MixerCard.IsSmall(b.Width, b.Height)))
            {
                var plan = Small(width, height, heard);
                var boxes = plan.Texts.Select(t => t.Box).Concat(plan.Icons).Append(plan.Glyph).Where(b => b.Width > 0).ToList();
                Assert.NotEmpty(boxes);
                foreach (var b in boxes)
                {
                    Assert.True(b.X >= 0 && b.Y >= 0 && b.X + b.Width <= width && b.Y + b.Height <= height, $"{width}x{height} {heard}: {b}");
                    Assert.Equal((Math.Floor(b.X), Math.Floor(b.Y)), (b.X, b.Y));
                }
            }
        }
    }

    [Fact]
    public void S21020_a_card_that_contains_another_never_says_less()
    {
        foreach (var pictures in new[] { false, true })
        {
            foreach (var heard in new[] { 0, 1, 3, 12 })
            {
                BoxWalk.Contain($"{heard} heard, pictures {pictures}", (w, h) => Facts(w, h, heard, pictures));
            }
        }
    }

    /// <summary>What the mixer says in a box, read from what it draws: apps are heard or none is, how many, that they play, whose card it is. An icon alone says that an app is heard; the list says the rest.</summary>
    private static IEnumerable<string> Facts(double width, double height, int heard, bool pictures)
    {
        if (!MixerCard.IsSmall(width, height))
        {
            var trail = MixerCard.Trail(width, "Mixer", heard, PlacedParts.Wide);
            return heard == 0 ? ["heard or none", "name"] : ["heard or none", "name", .. trail.Contains(heard.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal) ? new[] { "how many", "playing" } : []];
        }

        var plan = MixerCard.Small(width, height, PlacedParts.Wide, "Mixer", heard, pictures);
        var words = Words(plan);
        List<string> facts = [];
        if (words.Contains("Mixer", StringComparison.Ordinal))
        {
            facts.Add("name");
        }

        if (heard > 0 && words.Contains(heard.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal))
        {
            facts.Add("how many");
        }

        if (heard > 0 && words.Contains("playing", StringComparison.Ordinal))
        {
            facts.Add("playing");
        }

        if (plan.Icons.Count > 0 || plan.Glyph.Width > 0 || words.Length > 0)
        {
            facts.Add("heard or none");
        }

        return facts;
    }

    [Fact]
    public void S21023_the_apps_that_are_heard_come_first_each_part_by_name_the_system_sounds_last()
    {
        MixerRow[] rows =
        [
            Spotify with { Key = "sys", Name = "", IsSystem = true },
            Spotify with { Key = "steam", Name = "Steam", Muted = true },
            Spotify,
            Spotify with { Key = "discord", Name = "Discord", Active = false },
            Spotify with { Key = "edge", Name = "Edge" },
        ];
        Assert.Equal(["edge", "s", "steam", "discord", "sys"], MixerLayout.Ordered(rows, []).Select(r => r.Key));

        // One that plays at 0 % is not heard first, but before a muted one.
        Assert.Equal(["s", "app", "edge", "steam", "discord", "sys"], MixerLayout.Ordered([.. rows.Select(r => r.Key == "edge" ? r with { Level = 0 } : r), Spotify with { Key = "app", Name = "App", Level = 0 }], []).Select(r => r.Key));

        // A higher card shows more of the same order, so no app that is heard is lost to it.
        Assert.All(MixerLayout.Ordered(rows, []).Take(2), r => Assert.True(PlayingApps.IsHeard(r)));
    }

    [Fact]
    public void S21023_under_a_hand_the_rows_stand_still_and_a_new_one_comes_after_them()
    {
        MixerRow[] rows = [Spotify, Spotify with { Key = "edge", Name = "Edge", Muted = true }, Spotify with { Key = "chat", Name = "Chat" }];
        Assert.Equal(["edge", "s", "chat"], MixerLayout.Ordered(rows, ["edge", "gone", "s"]).Select(r => r.Key));
        Assert.Equal(["chat", "s", "edge"], MixerLayout.Ordered(rows, []).Select(r => r.Key));
    }

    [Theory]
    [InlineData(99, true)]
    [InlineData(100, false)]
    public void S21021_a_card_under_100_high_keeps_to_the_apps_that_are_heard(double height, bool heard) => Assert.Equal(heard, MixerCard.OnlyHeard(height));

    [Theory]
    [InlineData(0, false)]
    [InlineData(100, true)]
    [InlineData(149, true)]
    [InlineData(150, false)]
    public void S21021_a_card_under_150_wide_draws_compact_lines(double width, bool lines) => Assert.Equal(lines, MixerCard.OnlyLines(width));
}
