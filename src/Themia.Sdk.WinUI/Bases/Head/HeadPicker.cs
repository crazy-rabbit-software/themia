using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-24560] The title bar's picker (owner, 2026-12-26: "for the task list you should also be able to select the tasklist on the
/// topright somewhere like the notes allows it. same should be implemented for scratchpad"): the chevron among the head's
/// buttons, one part of the notes, the tasks and the scratchpad. A click opens the menu of what the widget can show under it,
/// what it shows checked, with a search box where they are many ([S-24561]). Where the bar has no chevron standing (it is
/// hidden, or the card is too small for one) the same menu is a line of the card's ([S-24562]) and opens at the card.
/// </summary>
public sealed class HeadPicker
{
    private readonly FrameworkElement _card;
    private readonly string _glyph;
    private readonly Func<string> _tip;
    private readonly Func<IReadOnlyList<HeadChoice>> _choices;
    private readonly Action<bool> _keys;
    private readonly LineParts _tools;
    private readonly Border _button;

    /// <summary>The chevron in the full-screen toolbar, while the widget is full screen.</summary>
    private Border? _full;

    /// <param name="tools">The head's buttons: the chevron joins them, and the name is cut before they go.</param>
    /// <param name="card">The widget, which the menu opens at where no chevron stands.</param>
    /// <param name="glyph">The kind's glyph, on the card menu's line.</param>
    /// <param name="tip">"Choose a note": the chevron's tooltip and what a screen reader says, and the card menu's line.</param>
    /// <param name="choices">What there is to choose, read as the menu opens.</param>
    /// <param name="keys">Asks the surface for the keys while the menu's search box is there.</param>
    public HeadPicker(LineParts tools, FrameworkElement card, string glyph, Func<string> tip, Func<IReadOnlyList<HeadChoice>> choices, Action<bool> keys)
    {
        ArgumentNullException.ThrowIfNull(tools);
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(tip);
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentNullException.ThrowIfNull(keys);
        (_tools, _card, _glyph, _tip, _choices, _keys) = (tools, card, glyph, tip, choices, keys);
        _tools.NameGivesWayFirst = true;
        _button = _tools.Add(LinePartKind.Button, ToolLine.Button(Glyphs.ChevronDown, _tip(), Open));
    }

    /// <summary>Whether there is anything to choose from now: the chevron stands only then.</summary>
    public void Want(bool wanted) => _tools.Want(_button, wanted);

    /// <summary>The words again, in the language now current.</summary>
    public void Relabel()
    {
        ToolLine.Retip(_button, _tip());
        if (_full is { } full)
        {
            ToolLine.Retip(full, _tip());
        }
    }

    /// <summary>The same chevron for the widget's full-screen toolbar, where the menu then opens; <see cref="LeaveFull"/> as it goes.</summary>
    public Border Full() => _full = ToolLine.Tool(Family.Glyph(Glyphs.ChevronDown), FamilyShape.LineButton, _tip(), Open);

    public void LeaveFull() => _full = null;

    /// <summary>[S-24562] The card menu's line, only while no chevron stands on the card.</summary>
    public IReadOnlyList<WidgetAction> Actions => Stands ? [] : [new WidgetAction(_glyph, _tip(), Open, MenuSection.Open)];

    /// <summary>Open the menu: under the chevron that stands, else at the card.</summary>
    public void Open() => Show(_choices());

    /// <summary>Open the menu of <paramref name="lines"/>, <paramref name="typed"/> in its search box (a render's own).</summary>
    public void Show(IReadOnlyList<HeadChoice> lines, string typed = "")
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
        {
            return;
        }

        ItemMenuEntry[] entries = [.. lines.Select(Entry)];
        FrameworkElement at = _full ?? (Stands ? _button : _card);
        if (HeadChoices.Searches(lines))
        {
            ItemMenu.OpenSearched(at, entries, query => HeadChoices.Kept(lines, query), query => HeadChoices.First(lines, query), _keys, () => typed);
        }
        else
        {
            ItemMenu.Open(at, entries);
        }
    }

    private static ItemMenuEntry Entry(HeadChoice line) => line.Kind switch
    {
        HeadChoiceKind.Divider => ItemMenuEntry.Separator,
        HeadChoiceKind.Choice => new ItemMenuEntry(null, line.Text, line.Run, Checked: line.Shown, Detail: line.Detail),
        HeadChoiceKind.Make => new ItemMenuEntry(Glyphs.Add, line.Text, line.Run),

        // Said, not clicked: greyed, as a menu says what cannot be chosen.
        _ => new ItemMenuEntry(null, line.Text, static () => { }, Disabled: true),
    };

    /// <summary>Whether the chevron is seen on the card: in the bar, which is not hidden nor rolled up, and not folded away.</summary>
    private bool Stands
    {
        get
        {
            if (!(_button.ActualWidth > 0) || _button.XamlRoot is null)
            {
                return false;
            }

            for (DependencyObject? node = _button; node is not null && !ReferenceEquals(node, _card); node = VisualTreeHelper.GetParent(node))
            {
                if (node is UIElement { Visibility: Visibility.Collapsed })
                {
                    return false;
                }
            }

            return true;
        }
    }
}
