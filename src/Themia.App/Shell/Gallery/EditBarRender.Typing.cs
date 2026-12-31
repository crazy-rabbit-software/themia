#if DEBUG
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23820] Debug only: typing on a settings page while everything round it changes. <c>Themia.exe --check typing
/// &lt;out.txt&gt;</c> opens a real <see cref="PageView"/> off-screen over every kind of text input (the place search among
/// them, its answers handed over late and in the wrong order), types a letter at a time where the keyboard stands, and
/// between the letters changes the state and draws the page again: every letter is there at the end, the box is the one
/// typing began in, and its caret and selection stand where they stood. No key is sent to Windows: a letter goes into
/// whatever box of the page holds the keyboard, and is lost, as a real one would be, where none does.
/// </summary>
internal static partial class EditBarRender
{
    private const string TypingScope = "typing";

    public static RenderCommand Typing { get; } = new(
        RenderVerb.Check,
        TypingScope,
        "<out.txt>",
        """
        every text input of a settings page typed into while the page is drawn again, the state changes and a search's
        answers arrive late and out of order: no letter lost, no box replaced, no caret moved, PASS or FAIL [S-23820]
        """,
        run => TypingAsync(run, run.PathArg(0)));

    private static async Task<int> TypingAsync(RenderRun run, string outPath)
    {
        var report = new CheckReport(TypingScope, outPath);
        var lookup = PlaceSearch.DebugLookup;
        try
        {
            using var harness = RenderHarness.Open(run);
            harness.PutDesignInForce();
            var root = new Grid();
            var window = harness.MakeWindow("Themia typing check", root);
            UiLanguage.ApplyLanguageOnly(root);
            window.Show(700, 1000);
            harness.UseServices(sampleMachine: true);

            await PlaceTypingAsync(report, root).ConfigureAwait(true);
            await InHandTypingAsync(report, root).ConfigureAwait(true);
            await BoxTypingAsync(report, root).ConfigureAwait(true);
            await PickerTypingAsync(report, root).ConfigureAwait(true);
            await PickerStandsAsync(report, root).ConfigureAwait(true);
            await RefusedTypingAsync(report, root).ConfigureAwait(true);
            await FormTypingAsync(report, root).ConfigureAwait(true);
            await InlineTypingAsync(report, root, harness).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }
        finally
        {
            PlaceSearch.DebugLookup = lookup;
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>A page over <paramref name="lines"/>, built again from them at every change as the state's are.</summary>
    private static PageView TypingPage(Grid root, Func<IReadOnlyList<SettingsLine>> lines)
    {
        var view = new PageView(() => new PageModel("typing", [new PageSection("s", null, PageRows.Of(lines(), "w"))]));
        root.Children.Clear();
        root.Children.Add(new ScrollViewer { Content = view });
        view.Show();
        root.UpdateLayout();
        return view;
    }

    /// <summary>The control of <paramref name="root"/> that holds the keyboard.</summary>
    private static DependencyObject? Typist(UIElement root) => FocusManager.GetFocusedElement(root.XamlRoot) as DependencyObject;

    /// <summary>A letter where the keyboard stands: over the selection, at the caret, as a key's.</summary>
    private static bool Letter(UIElement root, char letter)
    {
        switch (Typist(root))
        {
            case TextBox { IsReadOnly: false } box:
                var at = box.SelectionStart;
                box.Text = box.Text.Remove(at, box.SelectionLength).Insert(at, letter.ToString());
                box.SelectionStart = at + 1;
                return true;
            case PasswordBox secret:
                secret.Password += letter;
                return true;
            default:
                return false;
        }
    }

    /// <summary>The text control under <paramref name="tag"/>: the box itself, or the one inside a search box.</summary>
    private static Control? BoxAt(DependencyObject root, string tag)
    {
        if (root is TextBox or PasswordBox && ((FrameworkElement)root).Tag is string at && at == tag)
        {
            return (Control)root;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (BoxAt(VisualTreeHelper.GetChild(root, i), tag) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static string TextOf(Control? box) => box switch
    {
        TextBox text => text.Text,
        PasswordBox secret => secret.Password,
        _ => "(no box)",
    };

    /// <summary>
    /// Type <paramref name="words"/> into the box tagged <paramref name="tag"/>, everything round it changing between the letters
    /// (<paramref name="disturb"/>): the words are all there, in the box typing began in.
    /// </summary>
    private static async Task TypeAsync(CheckReport report, Grid root, string what, string tag, string words, Func<int, Task> disturb, bool all = true)
    {
        root.UpdateLayout();
        if (BoxAt(root, tag) is not { } box)
        {
            report.Fail($"{what}: no box {tag}");
            return;
        }

        box.Focus(FocusState.Programmatic);
        await Task.Delay(30).ConfigureAwait(true);
        if (all && box is TextBox whole)
        {
            whole.SelectAll();
        }

        var lost = 0;
        for (var i = 0; i < words.Length; i++)
        {
            lost += Letter(root, words[i]) ? 0 : 1;
            await disturb(i).ConfigureAwait(true);
        }

        await Task.Delay(400).ConfigureAwait(true);
        root.UpdateLayout();
        var now = BoxAt(root, tag);
        report.Expect(lost == 0, $"{what}: the box kept the keyboard ({lost} letters had nowhere to go)");
        report.Expect(TextOf(now) == words, $"{what}: typed '{words}', the box says '{TextOf(now)}'");
        report.Expect(ReferenceEquals(now, box) || Equals(now, box), $"{what}: the box typed in was never replaced");
        if (now is TextBox text)
        {
            report.Expect(text.SelectionStart == words.Length, $"{what}: the caret stands after the last letter ({text.SelectionStart} of {words.Length})");
        }
    }

    /// <summary>The place search of a widget about a place: its answers late and out of order, the config saved between the letters.</summary>
    private static async Task PlaceTypingAsync(CheckReport report, Grid root)
    {
        const string Words = "Winterthur";
        var asked = new List<(string Query, TaskCompletionSource<(PlaceOutcome, IReadOnlyList<PlaceMatch>, string?)> Answer)>();
        PlaceSearch.DebugLookup = (query, _) =>
        {
            var answer = new TaskCompletionSource<(PlaceOutcome, IReadOnlyList<PlaceMatch>, string?)>();
            asked.Add((query, answer));
            return answer.Task;
        };
        static (PlaceOutcome, IReadOnlyList<PlaceMatch>, string?) Found(string query)
            => (PlaceOutcome.Matches, PlaceQuery.Results([new PlaceCandidate(query, "Zurich", null, "Switzerland", 47.5, 8.72)], query), null);

        var config = ModuleCatalog.TryFind("weatherNow", out var kind) && kind.CreateDefault() is IPlaced placed ? placed : throw new InvalidOperationException("no weather widget");
        var saves = 0;
        PageView? view = null;
        var menu = new WidgetMenuLines(() => view?.Show());
        view = TypingPage(root, () => [.. WeatherPlaceRows.Lines(menu, config).Select(l => l is SettingsSearch s ? s with { Value = $"saved {saves}", Settle = TimeSpan.FromMilliseconds(20) } : l)]);
        var key = Lookup(view, config, menu);
        _ = view.DebugClick(key);
        await Task.Delay(100).ConfigureAwait(true);

        await TypeAsync(report, root, "the place search", key + "#find", Words, async i =>
        {
            // The search box says what is typed 150 ms after a letter: some letters come before that, some after.
            await Task.Delay(i % 3 == 0 ? 190 : 45).ConfigureAwait(true);
            saves++;
            view.Show();
            if (asked.Count > 1)
            {
                // The newer answer first, then the older one.
                asked[^1].Answer.TrySetResult(Found(asked[^1].Query));
                asked[^2].Answer.TrySetResult(Found(asked[^2].Query));
            }

            await Task.Delay(15).ConfigureAwait(true);
        }).ConfigureAwait(true);
        foreach (var (query, answer) in asked.AsEnumerable().Reverse())
        {
            answer.TrySetResult(Found(query));
        }

        await Task.Delay(100).ConfigureAwait(true);
        report.Expect(asked.Count > 0 && asked[^1].Query == Words, $"the place search: the last question is '{Words}' ({string.Join(", ", asked.Select(a => a.Query))})");
        report.Expect(view.DebugFound(key) is [{ } only] && only.StartsWith(Words, StringComparison.Ordinal), $"the place search: what is listed is the answer to '{Words}' ({string.Join(" | ", view.DebugFound(key))})");

        // [S-24101] While a question is out the rows that wait are there, and move unless Windows' animation effects are off.
        view.DebugType("Bern");
        var waiting = Waiting(view);
        await Task.Delay(500).ConfigureAwait(true);
        var before = waiting?.DebugSeen;
        await Task.Delay(300).ConfigureAwait(true);
        var after = Waiting(view)?.DebugSeen;
        report.Expect(before is { Rows: > 0.9 } && after is { Rows: > 0.9 } && (!Motion.SystemMotion.AnimationsEnabled || Math.Abs(before.Value.First - after.Value.First) > 0.02),
            $"[S-24101] the rows of a search under way are seen and breathe ({before} then {after})");
        asked[^1].Answer.TrySetResult(Found("Bern"));
        await Task.Delay(100).ConfigureAwait(true);
        report.Expect(Waiting(view) is null, "[S-24101] they go with the answer");
        view.DebugType(Words);
        await Task.Delay(60).ConfigureAwait(true);
        asked[^1].Answer.TrySetResult(Found(Words));
        await Task.Delay(100).ConfigureAwait(true);

        // The pick is the user's: it is taken, the page drawn with it.
        report.Expect(view.DebugPickFound(0) && config.HasLocation && config.PlaceName.StartsWith(Words, StringComparison.Ordinal), "the place search: the place picked is the widget's");
        view.Close();
    }

    /// <summary>[S-24510] A search whose answers are in hand (a rate's currencies): what is typed is answered at once, never "Searching…" for good.</summary>
    private static async Task InHandTypingAsync(CheckReport report, Grid root)
    {
        var config = ModuleCatalog.TryFind("stock", out var kind) && kind.CreateDefault() is IExchangePair pair ? pair : throw new InvalidOperationException("no stock widget");
        PageView? view = null;
        var menu = new WidgetMenuLines(() => view?.Show());
        IReadOnlyList<SettingsLine> Lines() => ExchangePairLines.Lines(menu, config, Glyphs.CurrencyExchange);
        var key = PageRows.Of(Lines(), "w")[0].Key;
        view = TypingPage(root, Lines);
        _ = view.DebugClick(key);
        await Task.Delay(100).ConfigureAwait(true);
        foreach (var words in new[] { "chf", string.Empty, "jp" })
        {
            view.DebugType(words);
            root.UpdateLayout();
            var found = view.DebugFound(key);
            report.Expect(found.Count > 0 && Waiting(view) is null, $"[S-24510] the currency search answers '{words}' at once ({found.Count} found)");
            report.Expect(view.DebugTiles(key).Count > 0 == (words.Length == 0), $"[S-24520] quick picks stand only while nothing is typed ('{words}': {view.DebugTiles(key).Count})");
        }

        // Emptied, the tiles are back; one picked holds at once, and picked again after another too.
        view.DebugType(string.Empty);
        root.UpdateLayout();
        foreach (var at in new[] { 2, 3, 2 })
        {
            var picked = view.DebugTiles(key)[at].Text;
            _ = view.DebugPickFound(view.DebugFound(key).Count + at);
            await Task.Delay(100).ConfigureAwait(true);
            root.UpdateLayout();
            var says = $"{ExchangePairs.EffectiveBase(config)}/{ExchangePairs.EffectiveQuote(config)}";
            report.Expect(says == picked && view.DebugTiles(key).Where(t => t.Holds).Select(t => t.Text).SequenceEqual([picked]), $"[S-24521] {picked} picked is what the pair says ({says}) and the one tile marked");
        }

        // The keyboard: down from the box to the line over the tiles, on to them, along, down and up them.
        (Windows.System.VirtualKey? Key, int At)[] walk =
        [
            (null, 0), (Windows.System.VirtualKey.Down, 1), (Windows.System.VirtualKey.Right, 2), (Windows.System.VirtualKey.Down, 5), (Windows.System.VirtualKey.Left, 4),
            (Windows.System.VirtualKey.End, 12), (Windows.System.VirtualKey.Down, 12), (Windows.System.VirtualKey.Home, 1), (Windows.System.VirtualKey.Up, 0),
        ];
        var went = walk.Select(step => view.DebugKey(key, step.Key)).ToList();
        report.Expect(went.SequenceEqual(walk.Select(step => (int?)step.At)), $"[S-24520] the arrows, Home and End go over the tiles ({string.Join(" ", went)})");

        await Task.Delay(50).ConfigureAwait(true);
        report.Expect(Waiting(view) is null, "[S-24510] and nothing waits after it");
        view.Close();
    }

    private static WaitingRows? Waiting(DependencyObject root)
    {
        if (root is WaitingRows rows)
        {
            return rows;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (Waiting(VisualTreeHelper.GetChild(root, i)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>The key of the location's row.</summary>
    private static string Lookup(PageView view, IPlaced config, WidgetMenuLines menu)
    {
        _ = view;
        return PageRows.Of(WeatherPlaceRows.Lines(menu, config), "w").First(r => r.Kind == SettingsRowKind.Lookup).Key;
    }

    /// <summary>The boxes that stand in their rows: a line of text, a number, a slider's number, a day, a time.</summary>
    private static async Task BoxTypingAsync(CheckReport report, Grid root)
    {
        var turns = 0;
        PageView? view = null;
        var menu = new WidgetMenuLines(() => { });
        var kept = string.Empty;
        IReadOnlyList<SettingsLine> Lines() =>
        [
            menu.Text(null, "Name", kept, typed => kept = typed, placeholder: $"hint {turns}"),
            menu.Number(null, "Shares", 1, 0, 99999 + turns, 1, n => ((int)n).ToString(System.Globalization.CultureInfo.InvariantCulture), _ => { }) with { Free = true },
            menu.Number(null, "Width", 1, 0, 99 + turns, 1, n => ((int)n).ToString(System.Globalization.CultureInfo.InvariantCulture), _ => { }),
            menu.Date(null, "Day", new DateOnly(2026, 12, 1 + (turns % 20)), _ => { }),
            menu.Time(null, "Hour", new TimeOnly(9, turns % 60), _ => { }),
        ];
        view = TypingPage(root, Lines);
        async Task Disturb(int i)
        {
            turns++;
            view.Show();
            await Task.Delay(i % 2 == 0 ? 5 : 40).ConfigureAwait(true);
        }

        var rows = PageRows.Of(Lines(), "w");
        foreach (var (row, words) in rows.Zip(["Kitchen and hall", "2345", "77", "24.12.2026", "18:45"]))
        {
            await TypeAsync(report, root, $"the {row.Text} box ({row.Kind})", row.Key + "#box", words, Disturb).ConfigureAwait(true);
        }

        // Leaving the box keeps what was typed and the row catches up with what changed meanwhile.
        if (BoxAt(root, rows[0].Key + "#box") is { } name)
        {
            name.Focus(FocusState.Programmatic);
            BoxAt(root, rows[1].Key + "#box")?.Focus(FocusState.Programmatic);
            await Task.Delay(100).ConfigureAwait(true);
            report.Expect(kept == "Kitchen and hall", $"the Name box: leaving it keeps what was typed ('{kept}')");
            report.Expect(BoxAt(root, rows[0].Key + "#box") is TextBox after && after.PlaceholderText == $"hint {turns}", "the Name box: once left, the row shows what changed meanwhile");
        }

        view.Close();
    }

    /// <summary>The boxes inside an opened picker: a colour's hex, an icon's search.</summary>
    private static async Task PickerTypingAsync(CheckReport report, Grid root)
    {
        var turns = 0;
        var menu = new WidgetMenuLines(() => { });
        IReadOnlyList<SettingsLine> Lines() =>
        [
            menu.Colour(ColourUse.Accent, "Colour", turns % 2 == 0 ? "#112233" : "#112244", _ => { }),
            menu.Icon("Icon", null, $"none {turns}", _ => { }),
        ];
        var rows = PageRows.Of(Lines(), "w");
        foreach (var (row, box, words) in new[] { (rows[0], "#hex", "#3A6EA5"), (rows[1], "#find", "calendar") })
        {
            var view = TypingPage(root, Lines);
            _ = view.DebugClick(row.Key);
            await Task.Delay(100).ConfigureAwait(true);
            await TypeAsync(report, root, $"the {row.Text} picker", row.Key + box, words, async i =>
            {
                turns++;
                view.Show();
                await Task.Delay(i % 2 == 0 ? 5 : 200).ConfigureAwait(true);
            }).ConfigureAwait(true);

            if (box == "#find")
            {
                // The keyboard on a result, the page drawn again: the search keeps its words.
                (Typist(root) as Control)?.Focus(FocusState.Programmatic);
                root.UpdateLayout();
                if (FocusManager.FindFirstFocusableElement(root) is Control head)
                {
                    head.Focus(FocusState.Programmatic);
                }

                turns++;
                view.Show();
                await Task.Delay(200).ConfigureAwait(true);
                root.UpdateLayout();
                report.Expect(TextOf(BoxAt(root, row.Key + box)) == words, $"the {row.Text} picker: drawn anew without the keys it keeps its search ('{TextOf(BoxAt(root, row.Key + box))}')");
            }

            view.Close();
        }
    }

    /// <summary>[S-24847] A pick in the open icon picker leaves it standing: the same grid where it was scrolled to, the pick marked, and a second pick taken.</summary>
    private static async Task PickerStandsAsync(CheckReport report, Grid root)
    {
        string? held = null;
        var menu = new WidgetMenuLines(() => { });
        IReadOnlyList<SettingsLine> Lines() => [menu.Icon("Icon", held, "None", glyph => held = glyph)];
        var row = PageRows.Of(Lines(), "w")[0];
        var view = TypingPage(root, Lines);
        _ = view.DebugClick(row.Key);
        await Task.Delay(300).ConfigureAwait(true);
        root.UpdateLayout();

        IconPicker Picker() => ListDrawCheck.All<IconPicker>(root).Single();
        ScrollViewer Scroller() => ListDrawCheck.All<ScrollViewer>(ListDrawCheck.All<GridView>(Picker()).Single()).First();
        var picker = Picker();
        Scroller().ChangeView(null, 600, null, disableAnimation: true);
        await Task.Delay(200).ConfigureAwait(true);
        var at = Scroller().VerticalOffset;
        foreach (var glyph in new[] { "\uE790", "\uE713", null })
        {
            picker.Choose(glyph);
            view.Show();
            await Task.Delay(200).ConfigureAwait(true);
            root.UpdateLayout();
            var chosen = ListDrawCheck.All<GridView>(Picker()).Single().SelectedItem;
            report.Expect(held == glyph, $"the open icon picker: a pick is taken ('{held}' for '{glyph}')");
            report.Expect(ReferenceEquals(picker, Picker()) && at > 0 && Math.Abs(Scroller().VerticalOffset - at) < 1, $"the open icon picker: a pick leaves its list where it was ({Scroller().VerticalOffset:0} of {at:0})");
            report.Expect(glyph is null ? chosen is not null and not string : chosen as string == glyph, "the open icon picker: what was picked is marked");
        }

        view.Close();
    }

    /// <summary>A text that cannot be kept stays in its box, with why under it.</summary>
    private static async Task RefusedTypingAsync(CheckReport report, Grid root)
    {
        var menu = new WidgetMenuLines(() => { });
        IReadOnlyList<SettingsLine> Lines() => [menu.Text(null, "Address", "https://a.example", _ => { }, refuse: typed => typed.StartsWith("https://", StringComparison.Ordinal) ? null : "Not an address")];
        var row = PageRows.Of(Lines(), "w")[0];
        var view = TypingPage(root, Lines);
        await TypeAsync(report, root, "a refused text", row.Key + "#box", "feed.example", _ => Task.Delay(5)).ConfigureAwait(true);
        root.Children.Add(new Button { Content = "elsewhere" });
        root.UpdateLayout();
        ((Control)root.Children[^1]).Focus(FocusState.Programmatic);
        await Task.Delay(150).ConfigureAwait(true);
        root.UpdateLayout();
        report.Expect(TextOf(BoxAt(root, row.Key + "#box")) == "feed.example", $"a refused text: it stays in its box, not taken back ('{TextOf(BoxAt(root, row.Key + "#box"))}')");
        view.Close();
    }

    /// <summary>[S-23821] A widget's own boxes: the add row's after Enter, a file's name while the folder is drawn again.</summary>
    private static async Task InlineTypingAsync(CheckReport report, Grid root, RenderHarness harness)
    {
        async Task<WidgetCard> CardAsync(string kind, string state)
        {
            var page = new Canvas { Width = 600, Height = 700 };
            root.Children.Clear();
            root.Children.Add(page);
            var cards = new List<WidgetCard>();
            var host = harness.CardHost();
            WidgetRender.Place(page, host, new WidgetId(kind), null, [new CheckedSize("natural", 360, 420)], cards);
            await RenderHarness.SettleAsync(page, kind).ConfigureAwait(true);
            if (cards[0].ShowsSetup)
            {
                cards[0].RunForPreview();
            }

            await ((IWidgetPreviewState)cards[0].View!).ShowPreviewStateAsync(state).ConfigureAwait(true);
            await RenderHarness.SettleAsync(page, kind).ConfigureAwait(true);
            return cards[0];
        }

        var tasks = await CardAsync("tasks", "adding").ConfigureAwait(true);
        var list = PartIn<Themia.Sdk.WinUI.Kit.KitList>(tasks);
        if (list is null || PartIn<Themia.Sdk.WinUI.Kit.InlineBox>(tasks) is not { } add)
        {
            report.Fail("the add row: no box");
            return;
        }

        add.Focus(FocusState.Programmatic);
        foreach (var letter in "Milk")
        {
            _ = Letter(root, letter);
        }

        list.DebugEnter();
        var lost = "Bread".Count(letter => !Letter(root, letter));
        await Task.Delay(100).ConfigureAwait(true);
        var next = PartIn<Themia.Sdk.WinUI.Kit.InlineBox>(tasks);
        report.Expect(lost == 0 && next?.Text == "Bread", $"the add row: typed on right after Enter, the box says '{next?.Text}' ({lost} letters lost)");

        var folder = await CardAsync("folder", "renaming").ConfigureAwait(true);
        if (PartIn<Themia.Sdk.WinUI.Kit.InlineBox>(folder) is not { } name)
        {
            report.Fail("a file's name: no box");
            return;
        }

        name.Text = "Half typed";
        // The sample folder is a real one of the render's own, which the widget watches.
        var added = System.IO.Path.Combine(Themia.Sdk.Samples.SampleFiles.Write("Documents", Themia.Sdk.Samples.SampleFiles.Documents)!, "Aaa typing check.txt");
        await File.WriteAllTextAsync(added, "x").ConfigureAwait(true);
        try
        {
            await Task.Delay(1500).ConfigureAwait(true);
        }
        finally
        {
            File.Delete(added);
        }

        folder.UpdateLayout();
        report.Expect(PartIn<Themia.Sdk.WinUI.Kit.InlineBox>(folder) is { Text: "Half typed" }, "a file's name: the folder drawn again leaves the box and what is typed in it");
    }

    private static T? PartIn<T>(DependencyObject root)
        where T : class
    {
        if (root is T found)
        {
            return found;
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            if (PartIn<T>(VisualTreeHelper.GetChild(root, i)) is { } inside)
            {
                return inside;
            }
        }

        return null;
    }

    /// <summary>An account's form: every letter goes to the form, which draws the page again with it.</summary>
    private static async Task FormTypingAsync(CheckReport report, Grid root)
    {
        var accounts = new RenderAccountsHost();
        var host = new RenderSettingsHost { Accounts = accounts };
        var view = new PageView(() => PageRows.Of(SettingsPages.Accounts(host)));
        host.Page = view;
        root.Children.Clear();
        root.Children.Add(new ScrollViewer { Content = view });
        view.Show();
        const string Form = SettingsMenu.Keys.AddAccount + "/imap";
        _ = view.Open(SettingsPages.PathTo(SettingsPages.Accounts(host), Form) ?? []);
        await Task.Delay(150).ConfigureAwait(true);
        await TypeAsync(report, root, "an account's address", Form + "/address#box", "alex@fabrikam.example", i => Task.Delay(i % 2 == 0 ? 5 : 40)).ConfigureAwait(true);
        await TypeAsync(report, root, "an account's password", Form + "/password#box", MadeUpPassword(), i => Task.Delay(i % 2 == 0 ? 5 : 40)).ConfigureAwait(true);
        report.Expect(accounts.Menu.Imap.Address == "alex@fabrikam.example" && accounts.Menu.Imap.Password() == MadeUpPassword(), "an account's form holds what was typed");
        view.Close();
    }
}
#endif
