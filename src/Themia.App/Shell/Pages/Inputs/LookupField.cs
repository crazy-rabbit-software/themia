using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Shell;

/// <summary>
/// [S-2308] [S-20121] A page's lookups (a language, a place, a symbol): the search box over its results, standing in the card
/// it opened in, and the questions out for them. One a page: what was found outlives a drawing.
/// </summary>
internal sealed class LookupField
{
    /// <summary>[S-2308] A lookup's last answer, by its row's key, with what it was asked for.</summary>
    private readonly LookupAnswers<SettingsSearchAnswer> _found = new();

    /// <summary>[S-23820] What is typed in each lookup's box, by its row's key: it outlives a drawing, a card folded too.</summary>
    private readonly Dictionary<string, string> _typed = new(StringComparer.Ordinal);

    /// <summary>[S-16409] [S-23820] Each lookup as it stands on the page now, by its row's key: a box drawn over types nothing.</summary>
    private readonly Dictionary<string, Standing> _standing = new(StringComparer.Ordinal);

    /// <summary>[S-16409] Each lookup's question out, by its row's key.</summary>
    private readonly Dictionary<string, CancellationTokenSource> _finding = new(StringComparer.Ordinal);

    /// <summary>[S-24523] The lookups, by their row's key, whose last answer was in hand: asked again at every drawing, for nothing is waited for.</summary>
    private readonly HashSet<string> _inHand = new(StringComparer.Ordinal);

    private readonly IInputPage _page;

    /// <summary>The lookups' searches still running (waiting for the typing to settle, or asked).</summary>
    private int _searches;

    /// <summary>The lookups' searches still waiting for the typing to settle (not asked yet).</summary>
    private int _typing;

    public LookupField(IInputPage page) => _page = page ?? throw new ArgumentNullException(nameof(page));

    /// <summary>
    /// [S-2308] [S-13606]..[S-13609] A lookup (a language, a place, a symbol, a currency, a zone, a device): the one
    /// search box over at most eight results and the one status line, the card the same height whatever is typed,
    /// so typing moves nothing. Its own options are filtered as typed; a lookup that asks (a place, a symbol) asks
    /// as typing settles, its fixed lines after the answers. Every result is the same option row, whatever the
    /// search: a radio row 36 tall, its words alone, the one in force dotted; the keys are <see cref="SearchKeys"/>'.
    /// </summary>
    /// <remarks>
    /// [S-23820] Typing and answers change the results and the status line in place: the box typed in is never drawn again for them.
    /// </remarks>
    public FrameworkElement Open(PageRow row, int level)
    {
        // [S-23820] Drawn anew (a pick, a change of the state): the words go on as they stood in the box before, not as it last said them.
        if (_standing.TryGetValue(row.Key, out var before))
        {
            _typed[row.Key] = before.Box.Words;
        }

        // [S-24523] What one line's pick changed, the other line's answer says too (a pair's two sides).
        if (_inHand.Contains(row.Key))
        {
            _found.Forget(row.Key);
        }

        var box = new SearchBox(row.Search?.Placeholder ?? row.Filter ?? Str.Menu_Filter.Text())
        {
            Text = _typed.GetValueOrDefault(row.Key) ?? string.Empty,
            Key = row.Key + "#find",
            Said = row.Text,
        };

        // [S-2352] A list of ticked lines shows every match, its card as tall as all its lines whatever is typed (typing moves
        // nothing); a lookup its first eight.
        var list = new StackPanel { Height = (row.Ticks ? Math.Max(1, row.Rows?.Count ?? 0) : I.Found) * I.Option };
        var status = SearchBox.Status(string.Empty);

        // [S-24101] Its ring stands beside "Searching…", in a line as tall without it.
        var ring = new BusyMark(active: false) { Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetAccessibilityView(ring, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        status.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(status, 1);
        var foot = new Grid
        {
            MinHeight = Fluent.IconSize,
            ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) } },
            Children = { ring, status },
        };
        var standing = new Standing(row, level, box, list, status, ring);
        _standing[row.Key] = standing;

        // [S-16409] Only the user's words, in the box shown now: a box drawn over says nothing any more.
        box.Typed += text =>
        {
            if (LookupTyping.Types(ReferenceEquals(_standing.GetValueOrDefault(row.Key), standing), text, _typed.GetValueOrDefault(row.Key)))
            {
                _typed[row.Key] = text;
                Fill(standing);
            }
        };
        box.Count = () => standing.Shown.Count + standing.Tiles.Count;

        // [S-24520] Enter takes the best of what was typed: over quick picks nothing was, so it takes none.
        box.PickBest = () => Do(standing.Tiles.Count > 0 ? null : standing.Shown[0].Toggle is { } flip ? () => flip(!standing.Shown[0].On) : standing.Shown[0].Run);
        box.ToFirst = () => standing.Parts.FirstOrDefault()?.Focus(FocusState.Keyboard);
        box.Results(list, source => PartOf(standing, source) is { } at ? standing.FirstRow(at) ? 0 : at : null);
        list.PreviewKeyDown += (_, e) =>
        {
            if (!e.Handled && PartOf(standing, e.OriginalSource) is { } at)
            {
                e.Handled = TileKey(standing, at, e.Key);
            }
        };
        Fill(standing);

        var stack = new StackPanel { Spacing = Fluent.Space2, Children = { Within(box, level), list, Within(foot, level) } };
        if (row.Search is not null)
        {
            foreach (var fixedRow in row.Rows ?? [])
            {
                stack.Children.Add(_page.RowOf(fixedRow, level, first: false));
            }
        }

        return stack;
    }

    /// <summary>[S-23820] The results and the status line for what is typed now, in place, asked for where they are not known yet.</summary>
    private void Fill(Standing standing)
    {
        var row = standing.Row;
        var typed = _typed.GetValueOrDefault(row.Key) ?? string.Empty;
        List<PageRow> results;
        List<PageRow> tiles = [];
        string? note = null;
        var asking = false;
        if (row.Search is { } search)
        {
            // [S-24510] Asked first, then read: an answer in hand (the currencies, the time zones) is there before the question returns,
            // and is what is shown, never the waiting for it.
            if (_found.Wants(row.Key, typed))
            {
                standing.Asks = true;
                Find(row.Key, search, typed);
                standing.Asks = false;
            }

            if (_found.For(row.Key, typed) is { } answer)
            {
                results = Answers(row.Key, typed, answer);
                tiles = results[answer.Lines.Count..];
                results.RemoveRange(answer.Lines.Count, tiles.Count);
                note = answer.Note;
            }
            else
            {
                results = [];
                asking = true;
            }
        }
        else
        {
            // [S-2352] A list of ticked lines filters its own toggles as an options' lookup filters its radios.
            results = [.. (row.Rows ?? []).Where(o => (o.Kind == SettingsRowKind.Radio || (row.Ticks && o.Kind == SettingsRowKind.Toggle)) && SettingsMenu.Matches(o.Text, o.Keywords, typed))];
        }

        standing.Shown = row.Ticks ? results : [.. results.Take(I.Found)];
        standing.Status.Text = LookupStatus.Line(typed, asking, tiles.Count > 0 ? 0 : results.Count, note);
        standing.Ring.IsActive = asking;
        standing.Ring.Visibility = asking ? Visibility.Visible : Visibility.Collapsed;
        standing.Status.Margin = new Thickness(asking ? Fluent.Space2 : 0, 0, 0, 0);

        // The keyboard on a result stays at its place in the list, or goes back to the box where that result is gone.
        var list = standing.List;
        var on = list.XamlRoot is { } root && FocusManager.GetFocusedElement(root) is { } focused ? PartOf(standing, focused) ?? -1 : -1;

        // [S-24101] Rows that wait go on waiting: another letter does not start them again.
        if (asking && list.Children is [WaitingRows])
        {
            return;
        }

        list.Children.Clear();
        standing.Parts.Clear();
        standing.Tiles = tiles;
        if (asking)
        {
            list.Children.Add(new WaitingRows(ChoiceField.OptionMargin(row with { Level = standing.Level, Inside = true })));
        }

        foreach (var result in standing.Shown)
        {
            var found = Found(result with { Level = standing.Level, Inside = true });
            if (found is RadioButton r)
            {
                r.GroupName = row.Key + "#found";
            }

            list.Children.Add(found);
            if (found is Control part)
            {
                standing.Parts.Add(part);
            }
        }

        if (tiles.Count > 0)
        {
            list.Children.Add(Tiles(standing));
        }

        if (on >= 0)
        {
            list.UpdateLayout();
            if (on >= standing.Parts.Count || !standing.Parts[on].Focus(FocusState.Programmatic))
            {
                standing.Box.FocusEnd();
            }
        }
    }

    /// <summary>[S-24520] The quick picks under the lines: tiles of one size, as many across as the card's level leaves room for.</summary>
    private static Grid Tiles(Standing standing)
    {
        // The room, less the hairlines of the cards it stands in.
        var room = P.WordsRoom(standing.Level) - (4 * FamilyShape.Hairline);
        standing.Columns = QuickTiles.Columns(room, I.QuickLeast, P.StyleGap);

        // As wide as the room, stated: measured without a bound, a long name would widen the whole page.
        var grid = Within(new Grid { ColumnSpacing = P.StyleGap, RowSpacing = P.StyleGap, Width = room }, standing.Level);
        for (var c = 0; c < standing.Columns; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        standing.Tiles = [.. standing.Tiles.Take(QuickTiles.Shown(standing.Tiles.Count, standing.Columns))];
        for (var i = 0; i < standing.Tiles.Count; i++)
        {
            if (i % standing.Columns == 0)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            var tile = ChoiceTile.Quick(standing.Tiles[i]);
            Grid.SetColumn(tile, i % standing.Columns);
            Grid.SetRow(tile, i / standing.Columns);
            grid.Children.Add(tile);
            standing.Parts.Add(tile);
        }

        if (standing.Shown.Count > 0)
        {
            grid.Margin = grid.Margin with { Top = Fluent.Space2 };
        }

        return grid;
    }

    /// <summary>[S-24520] The arrows, Home and End on the tiles, and from the line over them down to them.</summary>
    private static bool TileKey(Standing standing, int at, Windows.System.VirtualKey pressed)
    {
        if (standing.Tiles.Count == 0)
        {
            return false;
        }

        var over = standing.Parts.Count - standing.Tiles.Count;
        if (at < over)
        {
            return pressed == Windows.System.VirtualKey.Down && at == over - 1 && standing.Parts[over].Focus(FocusState.Keyboard);
        }

        // In a language read from the right the next tile stands to the left.
        var turned = standing.List.FlowDirection == FlowDirection.RightToLeft;
        WidgetKey? key = pressed switch
        {
            Windows.System.VirtualKey.Left => turned ? WidgetKey.Right : WidgetKey.Left,
            Windows.System.VirtualKey.Right => turned ? WidgetKey.Left : WidgetKey.Right,
            Windows.System.VirtualKey.Up => WidgetKey.Up,
            Windows.System.VirtualKey.Down => WidgetKey.Down,
            Windows.System.VirtualKey.Home => WidgetKey.Home,
            Windows.System.VirtualKey.End => WidgetKey.End,
            _ => null,
        };
        return key is { } move && QuickTiles.Next(move, at - over, standing.Tiles.Count, standing.Columns) is { } to && over + to >= 0 && standing.Parts[over + to].Focus(FocusState.Keyboard);
    }

    /// <summary>Which of the lookup's results and tiles <paramref name="source"/> is or stands in; null for none.</summary>
    private static int? PartOf(Standing standing, object source)
    {
        for (var node = source as DependencyObject; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is Control part && standing.Parts.IndexOf(part) is var at and >= 0)
            {
                return at;
            }
        }

        return null;
    }

    /// <summary>An answer's lines and tiles as results. [S-16720] A pick dots its row at once: the answer held is the one the results are drawn again from.</summary>
    private List<PageRow> Answers(string key, string typed, SettingsSearchAnswer answer)
    {
        IReadOnlyList<SettingsLine> lines = [.. answer.Lines, .. answer.Tiles];
        var results = PageRows.Of(lines, key + "/found");
        for (var i = 0; i < results.Count; i++)
        {
            if (lines[i] is SettingsRadio && results[i].Run is { } pick)
            {
                var at = i;
                results[i] = results[i] with
                {
                    Run = () =>
                    {
                        var moved = _found.Change(key, typed, held => SearchPicks.Picked(held, at));
                        pick();
                        if (moved)
                        {
                            // [S-2346] After the event: the row clicked is one of those drawn again.
                            _page.Redraw(() => FillAt(key));
                        }
                    },
                };
            }
        }

        return results;
    }

    /// <summary>The lookup at <paramref name="key"/> drawn from its answers now, where it stands on the page.</summary>
    private void FillAt(string key)
    {
        if (_standing.TryGetValue(key, out var standing) && !standing.Asks)
        {
            Fill(standing);
        }
    }

    /// <summary>[S-23820] A lookup standing on the page: its row, its box, its results and its status line.</summary>
    private sealed class Standing(PageRow row, int level, SearchBox box, StackPanel list, TextBlock status, BusyMark ring)
    {
        public PageRow Row { get; } = row;

        public int Level { get; } = level;

        public SearchBox Box { get; } = box;

        public StackPanel List { get; } = list;

        public TextBlock Status { get; } = status;

        public BusyMark Ring { get; } = ring;

        /// <summary>[S-24510] Its question is going out now: an answer that comes with it is drawn by what asked.</summary>
        public bool Asks { get; set; }

        /// <summary>The results listed now.</summary>
        public IReadOnlyList<PageRow> Shown { get; set; } = [];

        /// <summary>[S-24520] The quick picks shown under them now, and how many stand across.</summary>
        public IReadOnlyList<PageRow> Tiles { get; set; } = [];

        public int Columns { get; set; } = 1;

        /// <summary>What the keyboard goes through: every result, then every tile.</summary>
        public List<Control> Parts { get; } = [];

        /// <summary>Whether nothing of the lookup stands over the part at <paramref name="at"/>: Up goes back to the box.</summary>
        public bool FirstRow(int at) => at == 0 || (Parts.Count == Tiles.Count && at < Columns);
    }

    /// <summary>
    /// [S-13606] One result of a lookup, whatever its search made it: the option row (radio, 36, its words alone, the
    /// one in force dotted); a line that is not a pick (a note) stands as its own row.
    /// </summary>
    private FrameworkElement Found(PageRow result) => result.Kind switch
    {
        SettingsRowKind.Radio => ChoiceField.Option(result with { Icon = null }),
        SettingsRowKind.Toggle => TickRow(result),
        SettingsRowKind.Action or SettingsRowKind.Item => ChoiceField.Option(result with { Kind = SettingsRowKind.Radio, Icon = null, Holds = false }),
        _ => _page.RowOf(result, result.Level, first: false),
    };

    /// <summary>
    /// [S-2352] [S-12952] One ticked line of a list of them: a plain line 36 tall, its check in the icon slot while on and that
    /// slot empty while off (never a switch or a box of its own), then its words; a click flips it and the list stays open.
    /// </summary>
    private static Button TickRow(PageRow row)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Fluent.Space2 };
        var slot = new Grid { Width = P.IconSlot, Height = P.IconSlot };
        if (Themia.Core.Shell.MenuMarks.Slot(row.On, choice: false, null) is { } mark)
        {
            slot.Children.Add(IconSlot(new FontIcon { Glyph = mark }));
        }

        content.Children.Add(slot);
        content.Children.Add(BodyText(row.Text));
        var button = Plain(new Button
        {
            Content = content,
            MinHeight = I.Option,
            Margin = new Thickness(P.FootAt(row.Level), 0, P.EndInset, 0),
            IsEnabled = !row.Disabled,
            Tag = row.Key + "#head",
        });
        button.HorizontalContentAlignment = HorizontalAlignment.Left;
        button.VerticalContentAlignment = VerticalAlignment.Center;

        // [S-20640] After Plain, which clears the padding: its check starts where a radio's circle does, its ground a button's room before it.
        button.Padding = new Thickness(P.FootPad, 0, 0, 0);
        AutomationProperties.SetName(button, row.Text);
        button.Click += (_, _) => Do(row.Toggle is { } flip ? () => flip(!row.On) : null);
        return button;
    }

    /// <summary>
    /// [S-3722] [S-13609] Ask a lookup's search for what is typed once it settles; the lookup shows its
    /// answer ([S-23820]: in place), unless something newer was typed since (<see cref="LookupAnswers{T}"/>: the latest wins).
    /// </summary>
    private async void Find(string key, SettingsSearch search, string typed)
    {
        // [S-16409] One question out per lookup: a lookup's newer question cancels its own older one, never another lookup's.
        if (_finding.Remove(key, out var older))
        {
            older.Cancel();
            older.Dispose();
        }

        var source = new CancellationTokenSource();
        _finding[key] = source;
        var token = source.Token;
        _found.Asking(key, typed);
        _searches++;
        try
        {
            // [S-24520] Nothing typed has nothing to settle.
            if (search.Settle > TimeSpan.Zero && !string.IsNullOrWhiteSpace(typed))
            {
                _typing++;
                try
                {
                    await Task.Delay(search.Settle, token).ConfigureAwait(true);
                }
                finally
                {
                    _typing--;
                }
            }

            var asked = search.Find(typed, token);
            _ = asked.IsCompletedSuccessfully ? _inHand.Add(key) : _inHand.Remove(key);
            var answer = await asked.ConfigureAwait(true);
            if (token.IsCancellationRequested)
            {
                _found.Drop(key, typed);
            }
            else if (_found.Answered(key, typed, answer))
            {
                FillAt(key);
            }
        }
        catch (OperationCanceledException)
        {
            // ignore: a newer search took its place. [S-16409] Unless the page cut it short (another lookup asked, the page
            // went): then the question is forgotten, so the lookup asks it again when it is drawn, never "Searching…" for good.
            _found.Drop(key, typed);
        }
        catch (Exception ex)
        {
            Log.Error("pages", "a page's lookup failed", ex);
            if (_found.Answered(key, typed, new SettingsSearchAnswer([], Str.Common_NoResults.Text())))
            {
                FillAt(key);
            }
        }
        finally
        {
            _searches--;
            if (_finding.TryGetValue(key, out var mine) && ReferenceEquals(mine, source))
            {
                _finding.Remove(key);
                source.Dispose();
            }
        }
    }

    /// <summary>The questions out are cancelled (the page went).</summary>
    public void Cancel()
    {
        foreach (var source in _finding.Values)
        {
            source.Cancel();
            source.Dispose();
        }

        _finding.Clear();
    }

    /// <summary>The page goes: its boxes type nothing any more, its questions are cancelled.</summary>
    public void Close()
    {
        _standing.Clear();
        _typed.Clear();
        Cancel();
    }

#if DEBUG
    /// <summary>Debug renders: <paramref name="text"/> typed into the lookup at <paramref name="key"/>.</summary>
    internal void DebugType(string key, string text)
    {
        _typed[key] = text;
        if (_standing.TryGetValue(key, out var standing))
        {
            standing.Box.Text = text;
            Fill(standing);
        }
    }

    /// <summary>
    /// [S-16720] Debug renders: the result at <paramref name="index"/> of the lookup at <paramref name="key"/> picked as a click on
    /// it picks it (its row's own action: the answer's dot moved and the page drawn again).
    /// </summary>
    internal bool DebugPick(string key, int index)
    {
        if (!_standing.TryGetValue(key, out var standing) || index < 0 || standing.Shown.Concat(standing.Tiles).ElementAtOrDefault(index)?.Run is not { } pick)
        {
            return false;
        }

        Do(pick);
        return true;
    }

    /// <summary>[S-24520] Debug checks: the quick picks the lookup at <paramref name="key"/> shows now, their words and which holds.</summary>
    internal IReadOnlyList<(string Text, bool Holds)> DebugTiles(string key) => [.. (_standing.GetValueOrDefault(key)?.Tiles ?? []).Select(r => (r.Text, r.Holds))];

    /// <summary>[S-24520] Debug checks: <paramref name="pressed"/> on the part of the lookup that has the keyboard (the first where none has), and which part has it then.</summary>
    internal int? DebugKey(string key, Windows.System.VirtualKey? pressed)
    {
        var standing = _standing[key];
        if (pressed is not { } down)
        {
            standing.Box.ToFirst?.Invoke();
        }
        else if (PartOf(standing, FocusManager.GetFocusedElement(standing.List.XamlRoot)) is { } at)
        {
            _ = TileKey(standing, at, down);
        }

        return PartOf(standing, FocusManager.GetFocusedElement(standing.List.XamlRoot));
    }

    /// <summary>[S-23820] Debug checks: the words of the results the lookup at <paramref name="key"/> lists now.</summary>
    internal IReadOnlyList<string> DebugFound(string key) => [.. (_standing.GetValueOrDefault(key)?.Shown ?? []).Select(r => r.Text)];

    /// <summary>[S-15900] Debug renders: a lookup's search still running, which a render's settle waits for; null when none.</summary>
    internal string? DebugSearching => _searches > 0 ? "a lookup's search" : null;

    /// <summary>[S-15900] Debug renders: a lookup's search not asked yet (the typing settling); null once it is asked.</summary>
    internal string? DebugTyping => _typing > 0 ? "a lookup's typing settling" : null;
#endif
}
