using Themia.Core.Diagnostics;
using Themia.Core.Model;

namespace Themia.App.Services;

/// <summary>
/// [S-24990]..[S-24997] Copy style, the format painter: one widget's style taken (<see cref="CopiedStyle"/>), then given to every
/// widget clicked, on any display and in any view, until it is stopped. One for the app, as the clipboard is; kept for the
/// session alone, never saved.
/// </summary>
internal sealed partial class AppHost
{
    /// <summary>The widget the style was taken from, as it was then: a later change of it, or its end, changes nothing here.</summary>
    private WidgetInstance? _style;

    /// <summary>[S-24994] A style was taken in this session: Paste style can give it.</summary>
    public bool HoldsStyle => _style is not null;

    /// <summary>[S-24995] A click on a widget gives it the style now.</summary>
    public bool Painting { get; private set; }

    /// <summary>[S-24995] Painting began or ended: every display's bar and cards say so.</summary>
    public event Action? PaintingChanged;

    /// <summary>[S-24994] Take the style of the one widget selected and begin painting with it. Nothing with none or several selected.</summary>
    public void CopyStyle()
    {
        if (!_editMode || Selection.Count != 1 || Find(Selection.Primary) is not var (_, widget))
        {
            return;
        }

        CancelPlacement();
        _style = new WidgetInstance(widget.Clone());
        Painting = true;
        PaintingChanged?.Invoke();
        Log.Info(Scope, $"copying the style of a {widget.Kind}");
    }

    /// <summary>[S-24997] End painting; the style stays held for Paste style. Safe to call when nothing is being painted.</summary>
    public void StopPainting()
    {
        if (Painting)
        {
            Painting = false;
            PaintingChanged?.Invoke();
        }
    }

    /// <summary>[S-24994] Give the style held to the selection, in one undo step.</summary>
    public void PasteStyle() => GiveStyle([.. Selection.Ids]);

    /// <summary>
    /// [S-24996] Give the style held to the widgets of <paramref name="ids"/>: one change, one undo step, and none at all where every one
    /// of them has it already.
    /// </summary>
    public void GiveStyle(IReadOnlyList<string> ids)
    {
        if (_style is not { } style)
        {
            return;
        }

        var wanting = ids.Select(id => Find(id)?.Widget).OfType<ViewWidget>().Select(w => new WidgetInstance(w)).Where(w => CopiedStyle.Changes(style, w)).ToList();
        if (wanting.Count > 0)
        {
            Mutate(_ => wanting.ForEach(w => CopiedStyle.Apply(style, w)));
        }
    }
}
