using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.WinUI;
using static Themia.App.Shell.RowFrame;
using I = Themia.Sdk.Kit.ShellMetrics.Inline;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-2308] [S-20121] A page's lookups (a language, a place, a symbol): the search box over its results, standing in the card
/// it opened in, and the questions out for them. One a page: what was found outlives a drawing.
/// </summary>
internal sealed class LookupField
{
    /// <summary>[S-2308] A lookup's last answer, by its row's key, with what it was asked for.</summary>
    private readonly LookupAnswers<SettingsSearchAnswer> _found = new();

    /// <summary>[S-16409] Each lookup's search box shown now, by its row's key: a box drawn over types nothing.</summary>
    private readonly Dictionary<string, SearchBox> _boxes = new(StringComparer.Ordinal);

    /// <summary>[S-16409] Each lookup's question out, by its row's key.</summary>
    private readonly Dictionary<string, CancellationTokenSource> _finding = new(StringComparer.Ordinal);

    /// <summary>[S-2361] How many answers each lookup has had, by its row's key: an answer draws its card anew.</summary>
    private readonly Dictionary<string, int> _answered = new(StringComparer.Ordinal);

    private readonly IInputPage _page;

    /// <summary>The lookups' searches still running (waiting for the typing to settle, or asked).</summary>
    private int _searches;

    /// <summary>The lookups' searches still waiting for the typing to settle (not asked yet).</summary>
    private int _typing;

    public LookupField(IInputPage page) => _page = page ?? throw new ArgumentNullException(nameof(page));

    /// <summary>[S-2361] How many answers each lookup has had, by its row's key: an answer draws its card anew.</summary>
    public IReadOnlyDictionary<string, int> Answered => _answered;

    /// <summary>
    /// [S-2308] [S-13606]..[S-13609] A lookup (a language, a place, a symbol, a currency, a zone, a device): the one
    /// search box over at most eight results and the one status line, the card the same height whatever is typed,
    /// so typing moves nothing. Its own options are filtered as typed; a lookup that asks (a place, a symbol) asks
    /// as typing settles, its fixed lines after the answers. Every result is the same option row, whatever the
    /// search: a radio row 36 tall, its words alone, the one in force dotted; the keys are <see cref="SearchKeys"/>'.
    /// </summary>
    public FrameworkElement Open(PageRow row, int level)
    {
        var typed = _page.Typed.GetValueOrDefault(row.Key) ?? string.Empty;
        var box = new SearchBox(row.Search?.Placeholder ?? row.Filter ?? Str.Menu_Filter.Text())
        {
            Text = typed,
            Key = row.Key + "#find",
            Said = row.Text,
        };

        List<PageRow> results;
        string? note = null;
        var asking = false;
        if (row.Search is { } search)
        {
            if (_found.For(row.Key, typed) is { } answer)
            {
                results = PageRows.Of(answer.Lines, row.Key + "/found");
                note = answer.Note;

                // [S-16720] A pick dots its row at once: the answer held is the one the page is drawn again from, and the
                // lookup's card is drawn again with it (a kept card [S-2361] would keep its rows as they were).
                for (var i = 0; i < results.Count; i++)
                {
                    if (answer.Lines[i] is SettingsRadio && results[i].Run is { } pick)
                    {
                        var at = i;
                        var key = row.Key;
                        results[i] = results[i] with
                        {
                            Run = () =>
                            {
                                if (_found.Change(key, typed, held => SearchPicks.Picked(held, at)))
                                {
                                    _answered[key] = _answered.GetValueOrDefault(key) + 1;
                                }

                                pick();
                                _page.Redraw();
                            },
                        };
                    }
                }
            }
            else
            {
                results = [];
                asking = true;
                if (_found.Wants(row.Key, typed))
                {
                    Find(row.Key, search, typed);
                }
            }
        }
        else
        {
            // [S-2352] A list of ticked lines filters its own toggles as an options' lookup filters its radios.
            results = [.. (row.Rows ?? []).Where(o => (o.Kind == SettingsRowKind.Radio || (row.Ticks && o.Kind == SettingsRowKind.Toggle)) && SettingsMenu.Matches(o.Text, o.Keywords, typed))];
        }

        // [S-2352] A list of ticked lines shows every match, its card as tall as all its lines whatever is typed (typing moves
        // nothing); a lookup its first eight.
        var shown = row.Ticks ? results : results.Take(I.Found).ToList();
#if DEBUG
        _shownFound[row.Key] = shown;
#endif
        var list = new StackPanel { Height = (row.Ticks ? Math.Max(1, row.Rows?.Count ?? 0) : I.Found) * I.Option };
        foreach (var result in shown)
        {
            var found = Found(result with { Level = level, Inside = true });
            if (found is RadioButton r)
            {
                r.GroupName = row.Key + "#found";
            }

            list.Children.Add(found);
        }

        var status = SearchBox.Status(LookupStatus.Line(typed, asking, results.Count, note));
        // [S-16409] Only the user's words, in the box shown now: a box drawn anew and the one it replaced raise their words
        // later, which taken as typing flipped what was typed between the two for ever, asking again on every flip.
        _boxes[row.Key] = box;
        box.Typed += text =>
        {
            if (LookupTyping.Types(ReferenceEquals(_boxes.GetValueOrDefault(row.Key), box), text, _page.Typed.GetValueOrDefault(row.Key)))
            {
                _page.Typed[row.Key] = text;
                _page.Redraw();
            }
        };
        box.Count = () => shown.Count;
        box.PickBest = () => Do(shown[0].Toggle is { } flip ? () => flip(!shown[0].On) : shown[0].Run);
        box.ToFirst = () => list.Children.OfType<Control>().FirstOrDefault()?.Focus(FocusState.Keyboard);
        box.Results(list, source => source is DependencyObject node && Ancestor(node, list) is { } child ? list.Children.IndexOf(child) : null);

        var stack = new StackPanel { Spacing = Fluent.Space2, Children = { Within(box, level), list, Within(status, level) } };
        if (row.Search is not null)
        {
            foreach (var fixedRow in row.Rows ?? [])
            {
                stack.Children.Add(_page.RowOf(fixedRow, level, first: false));
            }
        }

        return stack;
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
        button.Padding = new Thickness(P.FootPad(row.Level), 0, 0, 0);
        AutomationProperties.SetName(button, row.Text);
        button.Click += (_, _) => Do(row.Toggle is { } flip ? () => flip(!row.On) : null);
        return button;
    }

    /// <summary>The child of <paramref name="parent"/> that <paramref name="node"/> stands in, or null.</summary>
    private static UIElement? Ancestor(DependencyObject node, Panel parent)
    {
        for (var at = node; at is not null; at = VisualTreeHelper.GetParent(at))
        {
            if (at is UIElement element && ReferenceEquals(VisualTreeHelper.GetParent(at), parent))
            {
                return element;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-3722] [S-13609] Ask a lookup's search for what is typed once it settles; the page is drawn again with its
    /// answer, unless something newer was typed since (<see cref="LookupAnswers{T}"/>: the latest wins).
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
            if (search.Settle > TimeSpan.Zero)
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

            var answer = await search.Find(typed, token).ConfigureAwait(true);
            if (token.IsCancellationRequested)
            {
                _found.Drop(key, typed);
            }
            else if (_found.Answered(key, typed, answer))
            {
                _answered[key] = _answered.GetValueOrDefault(key) + 1;
                _page.Redraw();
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
                _answered[key] = _answered.GetValueOrDefault(key) + 1;
                _page.Redraw();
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
        _boxes.Clear();
        Cancel();
    }

#if DEBUG
    /// <summary>[S-16720] Debug renders: each lookup's results as last drawn, by its row's key.</summary>
    private readonly Dictionary<string, List<PageRow>> _shownFound = new(StringComparer.Ordinal);

    /// <summary>
    /// [S-16720] Debug renders: the result at <paramref name="index"/> of the lookup at <paramref name="key"/> picked as a click on
    /// it picks it (its row's own action: the answer's dot moved and the page drawn again).
    /// </summary>
    internal bool DebugPick(string key, int index)
    {
        if (!_shownFound.TryGetValue(key, out var shown) || index < 0 || index >= shown.Count || shown[index].Run is not { } pick)
        {
            return false;
        }

        Do(pick);
        return true;
    }

    /// <summary>[S-15900] Debug renders: a lookup's search still running, which a render's settle waits for; null when none.</summary>
    internal string? DebugSearching => _searches > 0 ? "a lookup's search" : null;

    /// <summary>[S-15900] Debug renders: a lookup's search not asked yet (the typing settling); null once it is asked.</summary>
    internal string? DebugTyping => _typing > 0 ? "a lookup's typing settling" : null;
#endif
}
