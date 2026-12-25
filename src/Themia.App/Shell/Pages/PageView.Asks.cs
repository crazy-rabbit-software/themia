using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.System;
using static Themia.App.Shell.RowFrame;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-2351] What a page asks, asked in place (owner, 2026-11-20: "fence name setting opens a new subpage where i can
/// enter the name, this should be a section not an own page. this type of settings component should not exist anywhere
/// in themia settings"): a line of text (Rename…, Add…, a path typed) opens as the one inner level of the card of what asks it, under a hairline on the secondary card fill as an
/// inline picker does: the field holding what it holds (selected), why it is refused under it, the accept in its own
/// words (greyed while refused). Enter gives it; Escape, a
/// press anywhere else on the page or the head again closes it, keeping nothing. One at a time per page
/// (<see cref="AskInPlace"/>, Core's rules). Never a page of its own. An "are you sure?" is Windows' dialog ([S-3727], <see cref="Confirm"/>).
/// </summary>
internal sealed partial class PageView
{
    /// <summary>[S-2351] A press away from the open section closed it at this drawing: it is drawn closed on the release, unless something drew since.</summary>
    private int? _closedAt;

    /// <summary>[S-2351] What a row's card asks now: the section's key, the row holding it and its field.</summary>
    private readonly record struct Asked(string Key, string Holder, PageEdit Edit);

    /// <summary>[S-3727] An "are you sure?" in Windows' dialog over the page's window; only its action does it. The page may have gone meanwhile: what it asked for is done all the same.</summary>
    private async void Confirm(PageQuestion question)
    {
        if (await ConfirmDialog.AskAsync(this, question.Question, question.Accept, question.Detail).ConfigureAwait(true))
        {
            Do(question.Done);
            if (IsLoaded)
            {
                Rebuild();
            }
        }
    }

    /// <summary>
    /// [S-2351] A click on what asks (an asking row's head): its section opens in its card (the
    /// one open on the page where the card stands on the page; any other section closes), or, open, closes keeping nothing.
    /// </summary>
    private void ToggleAsk(string key, string holder, bool inside)
    {
        var keys = FromKeys();
        _typed.Remove(key + "#ask");
        if (!_nav.ToggleAsk(key, holder, inside))
        {
            // [S-2361] Only the card that held it is drawn again, after the click.
            Redraw(() => Refocus(new FocusTag(holder + "#head", 0, keys)));
            return;
        }

        Ask(holder, keys);
    }

    /// <summary>
    /// [S-2351] A section just opened: [S-2361] its card drawn again (alone, after the event that asked), then scrolled into
    /// sight as little as it takes ([S-2347]), the keyboard in it, with its ring where the keys opened it (<paramref name="keys"/>).
    /// </summary>
    private void Ask(string holder, bool keys) => Redraw(() => Focused(holder, keys));

    /// <summary>
    /// [S-2351] The opened section's card, drawn: revealed, the keyboard in its field or on its answer. Opened from the keys,
    /// the answer takes the keyboard's focus and its ring: the posted drawing made a new control, which a programmatic focus
    /// would have drawn as the pointer left it (no ring), the head the keys pressed being gone with the card it stood in.
    /// </summary>
    private void Focused(string holder, bool keys)
    {
        Reveal(holder);
        if (AskedNow() is not { } asked)
        {
            return;
        }

        if (Tagged(this, asked.Key + "#field") is TextBox box)
        {
            box.Focus(keys ? FocusState.Keyboard : FocusState.Programmatic);
            box.SelectAll();
        }
    }

    /// <summary>[S-2351] Escape, Cancel: the open section closes, nothing kept, the keyboard back on its head. False where none was open.</summary>
    private bool CloseAsk()
    {
        var holder = AskedNow()?.Holder;
        var keys = FromKeys();
        if (!_nav.Asks.Cancel())
        {
            return false;
        }

        Redraw(() =>
        {
            if (holder is not null)
            {
                Refocus(new FocusTag(holder + "#head", 0, keys));
            }
        });

        return true;
    }

    /// <summary>[S-2351] Nothing asked any more (another card opened, a tab, the page going): closed without a drawing of its own.</summary>
    private void DropAsk()
    {
        _nav.Asks.Cancel();
    }

    /// <summary>[S-3549] A tool used (its click, its key on its row): one that asks first asks ([S-3727]); any other does its thing.</summary>
    private void UseTool(PageTool tool)
    {
        if (tool.Question is { } question)
        {
            Confirm(question);
        }
        else
        {
            Do(tool.Run);
        }
    }

    /// <summary>[S-2351] What <paramref name="row"/>'s card asks now, its line of text; null for nothing.</summary>
    private Asked? AskOf(PageRow row)
        => row is { Kind: SettingsRowKind.Ask, Edit: { } edit } && _nav.Asks.IsOpen(row.Key) ? new Asked(row.Key, row.Key, edit) : null;

    /// <summary>[S-2351] What is asked now, found on the page as built; null for nothing.</summary>
    private Asked? AskedNow() => _nav.Asks.Open is { } open && _model is not null && HolderOf(_model, open) is { } row ? AskOf(row) : null;

    /// <summary>[S-2351] The row that asks keyed <paramref name="key"/>, at any depth.</summary>
    private static PageRow? HolderOf(PageModel model, string key)
    {
        static PageRow? In(IReadOnlyList<PageRow> rows, string key)
        {
            foreach (var row in rows)
            {
                if (row.Key == key)
                {
                    return row;
                }

                if (row.Rows is { } inner && In(inner, key) is { } found)
                {
                    return found;
                }
            }

            return null;
        }

        return model.Sections.Select(s => In(s.Rows, key)).FirstOrDefault(r => r is not null);
    }

    /// <summary>
    /// [S-2351] A press on the page while a section is open: anywhere but in the card holding it, the section closes,
    /// nothing kept. Only the state changes here; whatever the press does draws the page (a head, a box), and a press that
    /// draws nothing has the page drawn on its release ([S-2346]: never inside the event that asked).
    /// </summary>
    private void PressedOnPage(object sender, PointerRoutedEventArgs e)
    {
        if (_nav.Asks.Open is not { } open || _model is null)
        {
            return;
        }

        var holder = HolderOf(_model, open) is { } row ? Tagged(this, row.Key + "#row") : null;
        var inside = holder is not null && e.OriginalSource is DependencyObject source && Under(source, holder);
        if (_nav.Asks.PressedOutside(inside))
        {
                _closedAt = Drawings;
        }
    }

    /// <summary>[S-2351] The press that closed a section let go: the page drawn once, after the event, where nothing drew it since.</summary>
    private void ReleasedOnPage(object sender, PointerRoutedEventArgs e)
    {
        if (_closedAt is not { } at)
        {
            return;
        }

        _closedAt = null;
        if (Drawings == at)
        {
            // [S-2361] Its card alone, drawn after this event.
            Redraw();
        }
    }

    /// <summary>Whether <paramref name="node"/> is <paramref name="root"/> or stands inside it.</summary>
    private static bool Under(DependencyObject node, DependencyObject root)
    {
        for (var at = node; at is not null; at = VisualTreeHelper.GetParent(at))
        {
            if (ReferenceEquals(at, root))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// [S-2351] The section as its card's inner level: under the card's hairline on the secondary card fill, its parts from
    /// where the name of the row that asks starts ([S-20120]) to 16 from the card's end; square at its foot inside a card.
    /// </summary>
    private Border AskSection(Asked asked, PageRow row)
    {
        var key = asked.Key;
        var part = AskField.Line(key, asked.Edit, row.Text, _typed.GetValueOrDefault(key + "#ask"), typed => _typed[key + "#ask"] = typed, typed => Give(key, asked.Edit, typed), () => CloseAsk());
        var section = Opened(Within(part, SettingsRows.Opened(row.Level)), inside: row.Inside);
        section.Tag = asked.Key + "#ask";
        return section;
    }

    /// <summary>[S-2351] What is typed given: kept, its section closed and the page drawn again; false where it is refused.</summary>
    private bool Give(string key, PageEdit edit, string typed)
    {
        var answer = _nav.Asks.Accept(key, typed, edit.AllowEmpty, edit.Refuse);
        if (!answer.Kept)
        {
            return false;
        }

        _typed.Remove(key + "#ask");
        var holder = _model is { } model ? HolderOf(model, key)?.Key : null;
        var keys = FromKeys();
        Do(() => edit.Commit(answer.Text));
        Rebuild(() =>
        {
            if (holder is not null)
            {
                Refocus(new FocusTag(holder + "#head", 0, keys));
            }
        });
        return true;
    }
}
