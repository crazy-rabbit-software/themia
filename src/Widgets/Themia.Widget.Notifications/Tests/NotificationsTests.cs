using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.Notifications.Tests;

/// <summary>[S-16970] The notification list on the item base: a notification as an item, its order, its size and its page.</summary>
public sealed class NotificationsTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 12, 10, 42, 0, TimeSpan.Zero);

    private static NotificationItem At(uint id, string app, string appName, string title, int minutesAgo, string body = "")
        => new(id, app, appName, title, body, Now.AddMinutes(-minutesAgo));

    private static readonly NotificationItem[] Sample =
    [
        At(1, "chat", "Chat", "Ana", 3, "See you at 11.\nBring the sketches."),
        At(2, "mail", "Outlook", "Dana", 21),
        At(3, "chat", "Chat", "Team", 30),
        At(4, "mail", "", "", 40),
    ];

    [Fact]
    public void S16970_a_notification_is_an_item_its_apps_icon_title_body_and_age()
    {
        var item = Drawn(Sample[0]);

        Assert.Equal(("1", "Ana", "chat", "Chat"), (item.Id, item.Title, item.Lead!.Key, item.Note));
        Assert.Equal("See you at 11. Bring the sketches.", item.Subtitle);
        Assert.Equal(("Chat ·", "3m"), (item.Lines!.Before!.Text, item.End!.Value));
        Assert.Equal(NotificationsStr.Panels_Notifications_Open.Format(Locale.En, ("app", "Chat")), item.Tooltip);

        // A notification without a title is named after its app.
        Assert.Equal(NotificationRules.FallbackName("mail"), Drawn(Sample[3]).Title);
    }

    private static Item Drawn(NotificationItem notification, NotificationsConfig? config = null, bool iconless = false)
        => NotificationsSpec.Item(notification, config ?? new NotificationsConfig(), Now, Locale.En, iconless);

    [Fact]
    public void S22060_a_larger_item_size_says_more_of_the_message()
    {
        ItemLines Lines(ItemDensity density) => Drawn(Sample[0], new NotificationsConfig { Density = density }).Lines!;
        const string message = "See you at 11. Bring the sketches.";

        var compact = Lines(ItemDensity.Compact);
        Assert.Equal((message, true), (compact.Also!.Text, compact.Second is null));
        Assert.Equal((message, 1), (Lines(ItemDensity.Dense).Second!.Left.Single().Text, Lines(ItemDensity.Dense).Second!.Rows));
        Assert.Equal((message, 2), (Lines(ItemDensity.Regular).Second!.Left.Single().Text, Lines(ItemDensity.Regular).Second!.Rows));

        // Nothing to say has no line, in any size.
        Assert.All(ItemDensities.All, d => Assert.Null(Drawn(Sample[1], new NotificationsConfig { Density = d }).Lines!.Second));
    }

    [Fact]
    public void S22060_the_app_stands_before_the_age_and_is_named_once()
    {
        static (string? Before, string End) Says(Item item) => (item.Lines!.Before?.Text, item.End!.Value);
        Assert.Equal(("Outlook ·", "21m"), Says(Drawn(Sample[1])));

        // Named after its app, under its app's heading, or with the app left out: the age alone.
        Assert.Equal((null, "40m"), Says(Drawn(Sample[3])));
        Assert.Equal((null, "21m"), Says(Drawn(Sample[1], new NotificationsConfig { HiddenParts = [ItemPart.Note] })));
        var grouped = Drawn(Sample[1], new NotificationsConfig { ByApp = true });
        Assert.Equal(((null, "21m"), string.Empty, true), (Says(grouped), grouped.Note, grouped.Lines!.Wide!.Under is null));

        // A table has a column for each.
        var row = Drawn(Sample[1], new NotificationsConfig { Style = ItemStyle.Table });
        Assert.Equal(("Outlook", "21m"), (row.Note, row.End!.Value));
    }

    [Fact]
    public void S22061_in_a_wide_card_the_app_stands_under_the_title_and_the_message_beside_it()
    {
        var wide = Drawn(Sample[0]).Lines!.Wide!;
        Assert.Equal(("See you at 11. Bring the sketches.", "Chat"), (wide.Text.Text, wide.Under!.Text));

        // Without a message it keeps the wide form, so its title stands in the column of the others'.
        Assert.True(Drawn(Sample[1]).Lines!.Wide!.Text.IsEmpty);
    }

    /// <summary>One long name took the column that says what the item is about from every row, at the card's own natural width.</summary>
    [Theory]
    [InlineData(26, "in English")]
    [InlineData(44, "in German")]
    public void S22063_a_table_says_what_it_is_about_beside_the_longest_name(double end, string language)
    {
        var fields = NotificationsSpec.Fields;
        double Widest(ItemField field) => field switch
        {
            { Part: ItemPart.Title } => 260,
            { Part: ItemPart.End } => end,
            { Part: ItemPart.Note } => 90,
            _ => 400,
        };
        var before = 0;
        for (var width = 300.0; width <= 800; width += 10)
        {
            var columns = ItemTable.Choose([.. fields.Select(f => (f, Widest(f)))], f => fields.ToList().IndexOf(f), width - 24, lead: true);
            var says = columns.Where(c => c.Part != ItemPart.Lead).Select(c => c.Part).ToList();
            Assert.True(says.Contains(ItemPart.Title) && says.Contains(ItemPart.End) && says.Contains(ItemPart.Subtitle), $"{width} {language}: {string.Join(", ", says)}");
            Assert.True(columns.Single(c => c.Part == ItemPart.End).Width >= end, $"{width} {language}: the time is cut");
            Assert.True(columns.First(c => c.Part == ItemPart.Subtitle).Width >= 96, $"{width} {language}: the text is a stub");
            Assert.True(columns.Single(c => c.Part == ItemPart.Title).Width >= 60, $"{width} {language}: the name is a stub");
            Assert.True(says.Count >= before, $"{width} {language}: a column left");
            before = says.Count;
        }
    }

    [Fact]
    public void S22062_the_icon_stays_in_a_narrow_card_where_no_app_is_named()
    {
        foreach (var density in ItemDensities.All)
        {
            double Side(double width, bool byApp) => Drawn(Sample[0], new NotificationsConfig { Density = density, ByApp = byApp }).Lines! is var lines
                ? ItemLeads.SideAt(lines.Lead, density, width, lines.KeepsLead) : 0;
            Assert.Equal((0d, 16d, 16d), (Side(150, false), Side(160, false), Side(230, false)));
            Assert.Equal(0, Side(230, true));
        }
    }

    [Fact]
    public void S22061_a_wider_item_never_says_less()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        foreach (var density in ItemDensities.All)
        {
            var item = Drawn(Sample[0], new NotificationsConfig { Density = density });
            string[] said = [];
            for (var width = 110d; width <= 800; width += 10)
            {
                string[] now = [.. ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), measure).Pieces.Select(p => p.Words.Text.TrimEnd(' ', '·')).Where(t => t.Length > 0)];
                Assert.True(!said.Except(now).Any(), $"{density} at {width}: {string.Join(", ", said.Except(now))} left");
                Assert.Equal(now.Distinct().Count(), now.Length);
                said = now;
            }
        }
    }

    [Fact]
    public void S22061_what_an_item_says_never_follows_the_length_of_its_name_or_its_age()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        foreach (var density in ItemDensities.All)
        {
            var (brief, full) = (Drawn(Sample[0], new NotificationsConfig { Density = density }), Drawn(Sample[0] with { Title = "The whole onboarding team of Contoso", Arrived = Now.AddDays(-20) }, new NotificationsConfig { Density = density }));
            var held = Math.Max(ItemRows.EndWide(brief.End, measure), ItemRows.EndWide(full.End, measure));
            for (var width = 110d; width <= 800; width += 10)
            {
                // The text behind a name on one line is what the name leaves ([S-21592]).
                ItemPieceAt[] Parts(Item item) => [.. ItemRows.Lay(item, item.Lines!, density, width, ItemLayout.RowNatural(density), measure, held: held).Pieces.Select(p => p.At).Where(p => p != ItemPieceAt.Also).Order()];
                Assert.True(Parts(brief).SequenceEqual(Parts(full)), $"{density} at {width}: {string.Join(", ", Parts(brief))} against {string.Join(", ", Parts(full))}");
            }
        }
    }

    [Fact]
    public void S22062_a_list_whose_apps_have_no_icon_has_no_column_of_bells()
    {
        Assert.Equal(ItemLeadKind.Picture, ItemLeads.OfList(Sample.Select(n => Drawn(n))));
        Assert.Equal(ItemLeadKind.Picture, ItemLeads.OfList(Sample.Select(n => Drawn(n, iconless: n.AppId == "mail"))));
        Assert.Equal(ItemLeadKind.None, ItemLeads.OfList(Sample.Select(n => Drawn(n, iconless: true))));
    }

    [Fact]
    public void S22065_the_title_bar_says_how_many_there_are_and_nothing_where_there_is_none()
        => Assert.Equal(("10 new", string.Empty), (NotificationsSpec.Phrase(10), NotificationsSpec.Phrase(0)));

    [Fact]
    public void S22066_a_card_too_small_for_the_list_says_how_many_are_new_and_the_first()
    {
        var face = NotificationsSpec.Face([.. Sample.Select(n => Drawn(n))], new NotificationsConfig(), Locale.En);
        Assert.Equal(("4 new", "4", "new"), (face.Answer!.Said, face.Answer.Figure, face.Answer.Word));
        Assert.Equal(("Ana", "See you at 11. Bring the sketches."), (face.First!.Name, face.First.Second!.Text));
        Assert.Equal(3, face.Others.Count);

        var none = NotificationsSpec.Face([], new NotificationsConfig(), Locale.En);
        Assert.Equal(("0 new", true), (none.Answer!.Said, none.First is null));
    }

    [Fact]
    public void S22065_the_count_is_said_in_every_language_and_its_word_stands_alone()
    {
        foreach (var locale in LanguageResolver.All)
        {
            // None and one.
            foreach (var items in new Item[][] { [], [new Item("a", "Sam")] })
            {
                var answer = NotificationsSpec.Face(items, new NotificationsConfig(), locale).Answer!;
                Assert.True(answer.Said.Contains(answer.Figure, StringComparison.Ordinal) && answer.Word.Length > 0 && !answer.Word.Any(char.IsDigit) && !answer.Word.Contains('{'), $"{locale}: {answer.Said} / {answer.Word}");
                Assert.True(locale == Locale.En || answer.Word != "new", $"{locale} says it in English");
            }
        }
    }

    [Fact]
    public void S22060_a_compact_line_gives_its_room_to_the_message_before_the_app()
    {
        var measure = new ItemMeasure((text, step) => Math.Ceiling(text.Length * step.FontSize * 0.5), step => step.LineHeight * 0.75);
        var config = new NotificationsConfig { Density = ItemDensity.Compact };
        var item = NotificationsSpec.Item(new NotificationItem(1, "chat", "Contoso Chat", "Ana Silva", "See you at 11.", Now.AddMinutes(-3)), config, Now, Locale.En);
        ItemPieceAt[] Parts(double width) => [.. ItemRows.Lay(item, item.Lines!, ItemDensity.Compact, width, ItemLayout.RowNatural(ItemDensity.Compact), measure).Pieces.Select(p => p.At)];
        for (var width = 110d; width < ItemRows.WideFrom; width += 10)
        {
            Assert.True(!Parts(width).Contains(ItemPieceAt.Before) || Parts(width).Contains(ItemPieceAt.Also), $"the app alone at {width}");
        }

        var from = (3 * FamilySpace.Inset) + FamilyShape.Icon + FamilySpace.GlyphGap + ItemRows.NameWhole + measure.Of(item.Lines!.Before, FamilyType.Caption) + FamilySpace.S1 + ItemRows.EndWide(item.End, measure);
        Assert.DoesNotContain(ItemPieceAt.Before, Parts(from - 1));
        Assert.Contains(ItemPieceAt.Before, Parts(from));
    }

    [Fact]
    public void S22066_no_notification_is_a_count_where_its_sentence_has_no_room()
    {
        Assert.All(new[] { (20d, 20d), (80, 20), (40, 60), (60, 60), (100, 300) }, box => Assert.True(NotificationsSpec.CountsNone(box.Item1, box.Item2)));
        Assert.All(new[] { (110d, 60d), (200, 30), (300, 250) }, box => Assert.False(NotificationsSpec.CountsNone(box.Item1, box.Item2)));

        // [S-22523] Wherever else the sentence has no room, the same count.
        Assert.Equal(["0 new", "0"], NotificationsSpec.EmptyShorter(Locale.En).Select(w => w.Text()));
        Assert.All(LanguageResolver.All, locale => Assert.Equal(NotificationsSpec.Face([], new NotificationsConfig(), locale).Answer!.Said, NotificationsSpec.EmptyShorter(locale)[0].Text()));
    }

    [Fact]
    public void S22067_an_apps_heading_counts_its_notifications_and_the_rest_opens_in_place()
    {
        NotificationItem[] items = [.. Enumerable.Range(1, 5).Select(i => At((uint)i, "chat", "Chat", $"Chat {i}", i)), At(9, "mail", "Outlook", "Dana", 21)];
        HashSet<string> none = [];

        var folded = NotificationsSpec.Sections(items, none, 400, Locale.En);
        Assert.Equal([("Chat", "5", 3, "2 more"), ("Outlook", "1", 1, "")], folded.Select(s => (s.Heading, s.Count, s.Rows.Count, s.More)));
        Assert.Equal("Chat 1", folded[0].Rows[0].Title);

        var opened = NotificationsSpec.Sections(items, new HashSet<string> { "chat" }, 400, Locale.En);
        Assert.Equal((5, string.Empty), (opened[0].Rows.Count, opened[0].More));

        // Two apps need 140, of which the foot may cut 20: in a lower list each is one item until it is opened.
        Assert.All(NotificationsSpec.Sections(items, none, 120, Locale.En), s => Assert.NotEmpty(s.Rows));
        Assert.All(NotificationsSpec.Sections(items, none, 119, Locale.En), s => Assert.Equal((0, string.Empty), (s.Rows.Count, s.More)));
        Assert.Equal([5, 0], NotificationsSpec.Sections(items, new HashSet<string> { "chat" }, 119, Locale.En).Select(s => s.Rows.Count));
        Assert.Empty(NotificationsSpec.Sections([], none, 0, Locale.En));
    }

    [Fact]
    public void S22067_the_list_by_app_has_a_heading_over_each_apps_first_and_an_item_that_opens_the_rest()
    {
        NotificationItem[] items = [.. Enumerable.Range(1, 5).Select(i => At((uint)i, "chat", "Chat", $"Chat {i}", i)), At(9, "mail", "Outlook", "Dana", 21)];
        HashSet<string> none = [];
        IReadOnlyList<NotificationRow> Rows(double height, string query = "", IReadOnlySet<string>? open = null, bool byApp = true)
            => NotificationsSpec.Rows(items, byApp, open ?? none, height, query, Locale.En);

        var rows = Rows(400);
        Assert.Equal(["1", "2", "3", "more:chat", "9"], rows.Select(r => r.Kit.Id));
        Assert.Equal([new ItemHeading("Chat", End: "5"), null, null, null, new ItemHeading("Outlook", End: "1")], rows.Select(r => r.Heading));
        var more = NotificationsSpec.Opener(rows[3], new NotificationsConfig());
        Assert.Equal(("chat", "2 more", true), (rows[3].Opens, more.Title, more.Control));
        Assert.Equal(NotificationsSpec.ShowId, NotificationsSpec.Actions(rows[3].Kit, null).Single().Id);
        Assert.Equal(["1", "2", "3", "4", "5", "9"], Rows(400, open: new HashSet<string> { "chat" }).Select(r => r.Kit.Id));

        // Too low for them: an item for each app, with how many it has.
        var tight = Rows(100);
        Assert.Equal([("Chat", "5", "Chat 1"), ("Outlook", "1", "Dana")], tight.Select(r => NotificationsSpec.Opener(r, new NotificationsConfig())).Select(i => (i.Title, i.End!.Value, i.Lines!.Second!.Left.Single().Text)));
        Assert.Equal("Chat 1", NotificationsSpec.Opener(tight[0], new NotificationsConfig { Density = ItemDensity.Compact }).Lines!.Also!.Text);
        Assert.Equal(["1", "2", "3", "4", "5", "app:mail"], Rows(100, open: new HashSet<string> { "chat" }).Select(r => r.Kit.Id));

        // A search finds what a fold would hide, its heading over the first found.
        var searched = Rows(400, "chat 5");
        Assert.Equal(["5"], KitSearch.Found([.. searched.Select(r => r.Kit)], "chat 5").Select(k => k.Id));
        Assert.Equal(["5"], searched.Where(r => r.Heading is not null).Select(r => r.Kit.Id));
        Assert.Equal("1", searched.Single(r => r.Heading is not null).Heading!.End);

        // Newest first has no heading and folds nothing.
        Assert.All(Rows(100, byApp: false), r => Assert.Equal((null, true), (r.Heading, r.Notification is not null)));
    }

    [Fact]
    public void S22064_a_new_card_is_five_items_in_its_item_size_under_the_title_bar()
    {
        var config = new NotificationsConfig();
        Assert.Empty(config.HiddenParts);
        Assert.Equal((ItemStyle.List, ItemStyle.DenseList), (config.Style, ((IItemList)config).Arrangement));
        Assert.Equal(new SizeDip(300, 230), new NotificationsModule().Descriptor.Sizing(config).Natural);
        Assert.Equal(new SizeDip(300, 200), new NotificationsModule().Descriptor.Sizing(new NotificationsConfig { Head = new() { Place = HeadPlace.Hidden } }).Natural);
        Assert.Equal(new SizeDip(300, 180), NotificationsModule.Sizing(new NotificationsConfig { Density = ItemDensity.Compact }).Natural);
        Assert.Equal(new SizeDip(300, 330), NotificationsModule.Sizing(new NotificationsConfig { Density = ItemDensity.Regular }).Natural);

        var wild = new NotificationsConfig { Density = (ItemDensity)9 };
        Assert.NotEmpty(wild.Repair());
        Assert.Equal(ItemDensity.Dense, wild.Density);

        var copy = (NotificationsConfig)new NotificationsConfig { Style = ItemStyle.Table, Density = ItemDensity.Compact, ByApp = true }.Clone();
        Assert.Equal((ItemStyle.Table, ItemDensity.Compact, true), (copy.Style, copy.Density, copy.ByApp));
    }

    [Fact]
    public void S16970_S19997_the_page_is_grouped_by_app_the_layout_the_kinds_own_lines()
    {
        var config = new NotificationsConfig();
        var menu = Build(config);

        Assert.Equal(
            [NotificationsStr.Notifications_ByApp.Text()],
            menu.Lines.Select(l => l.IsSeparator ? string.Empty : l.Text));
        menu.Lines[0].Action!();
        Assert.True(config.ByApp);

        Assert.Equal([Str.Kit_Density.Text(), Str.Items_Parts.Text()], menu.StyleLines.Select(l => l.Text));
        Assert.Equal(["Icon", "Title", "Message", "App", "Time"], menu.StyleLines[1].Children!.Select(c => c.Text));

        config.Style = ItemStyle.Table;
        Assert.Equal([Str.Items_Columns.Text(), Str.Items_ColumnTitles.Text()], Build(config).StyleLines.Select(l => l.Text));
        Assert.Equal([NotificationsStr.Notifications_ByApp.Text()], Build(config).Lines.Select(l => l.Text));
    }

    [Theory]
    [InlineData(NotificationAccess.Denied, true, "Notification access is off for Themia", "No access", "Denied", "Off")]
    [InlineData(NotificationAccess.Unspecified, true, "Let Themia read your notifications", "No access", "Allow")]
    [InlineData(NotificationAccess.Unsupported, false, "This version of Windows has no notification list to read", "Not supported")]
    public void S22068_a_card_says_what_is_missing_at_every_size(NotificationAccess access, bool asks, params string[] ladder)
    {
        // "Nothing" and "Failed" stood in the small cards.
        var screen = KitScreen.Of(NotificationsSpec.Stated(access, Locale.En)!);
        Assert.Equal<IEnumerable<string>>(ladder, new[] { screen.Sentence }.Concat(screen.ShorterIn(Locale.En)));
        Assert.NotEqual(KitScreenKind.Problem, screen.Kind);
        Assert.Equal(asks, NotificationsSpec.AsksAccess(access));

        MessageText Wide(string text, double size) => new(Math.Ceiling(text.Length * size * 0.52), [.. text.Split(' ').Select(w => Math.Ceiling(w.Length * size * 0.52))], size * 0.26);
        var measured = new MessageMeasure([.. ladder.Select(w => new MessageWords(Wide(w, FamilyType.BodySize), Wide(w, FamilyType.CaptionSize)))], 0, asks ? [new MessageLabel(100, 85)] : []);
        foreach (var height in new[] { 20.0, 30, 60, 100, 130, 300 })
        {
            var (last, acted) = (int.MaxValue, false);
            for (var width = 20.0; width <= 800; width += 10)
            {
                var lay = MessageLayout.Lay(width, height, measured);
                var (wording, acts) = (lay.Wording, lay.Action.Width > 0);
                Assert.True(wording >= 0 || last == int.MaxValue, $"{access} {width}x{height} says less than the narrower card");

                // The sentence shortens once, for the button where that first fits (root [S-22522], [S-22526]).
                Assert.True(acts || !acted, $"{access} {width}x{height} loses the narrower card's button");
                Assert.True(wording < 0 || wording <= last || (acts && !acted), $"{access} {width}x{height} says it shorter than the narrower card");
                (last, acted) = (wording < 0 ? last : wording, acts);
            }

            Assert.True(last < ladder.Length, $"{access}: no words at any width {height} high");
        }
    }

    [Fact]
    public void S22068_the_missing_access_is_said_shorter_in_every_language()
    {
        foreach (var locale in Enum.GetValues<Locale>())
        {
            foreach (var access in new[] { NotificationAccess.Denied, NotificationAccess.Unspecified, NotificationAccess.Unsupported })
            {
                var stated = NotificationsSpec.Stated(access, locale)!;
                Assert.True(stated.Shorter[0].Length < stated.Sentence.Length, $"{locale} {access}: {stated.Shorter[0]}");
                Assert.DoesNotContain(Strings.Get(locale, Str.Message_Nothing), stated.Shorter);
                Assert.DoesNotContain(Strings.Get(locale, Str.Message_Failed), stated.Shorter);
            }
        }

        Assert.Null(NotificationsSpec.Stated(NotificationAccess.Pending, Locale.En));
        Assert.Null(NotificationsSpec.Stated(NotificationAccess.Allowed, Locale.En));
    }

    [Fact]
    public void S22063_S19996_the_kinds_are_list_and_table_and_a_density_is_no_kind()
    {
        Assert.Equal([(int)ItemStyle.List, (int)ItemStyle.Table], ((IStyled)new NotificationsConfig()).Styles.Select(s => s.Value));

        // [S-6004] A stored Dense list or Compact list (they were styles) is a List in a new list's density.
        foreach (var old in new[] { ItemStyle.DenseList, ItemStyle.ColumnList })
        {
            var stored = new NotificationsConfig { Style = old };
            Assert.NotNull(WidgetStyles.Repair(stored));
            Assert.Equal((ItemStyle.List, ItemDensity.Dense), (stored.Style, stored.Density));
        }

        // A stored Grid draws the List in its item size and stays in the file until the user picks.
        var grid = new NotificationsConfig { Style = ItemStyle.Grid, Density = ItemDensity.Compact };
        Assert.Null(WidgetStyles.Repair(grid));
        Assert.Equal((ItemStyle.Grid, ItemStyle.ColumnList), (grid.Style, ((IItemList)grid).Arrangement));
    }

    private static WidgetMenuLines Build(NotificationsConfig config)
    {
        var menu = new WidgetMenuLines(() => { });
        new NotificationsModule().MenuLines(menu, config);
        return menu;
    }
}
