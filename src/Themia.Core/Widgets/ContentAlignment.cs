using Themia.Core.Model;
using Themia.Sdk;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-6580]..[S-6585] Which widgets can align their content Left, Center or Right
/// (<see cref="WidgetInstance.Align"/>), what each does when nothing was chosen, and what a card
/// draws. Pure: the panel, load validation and the card all ask here.
/// <para>
/// Only a widget whose content is one block — a readout, a sentence, a face — has something to
/// align: a list, a grid, a chart or a mixer fills its card edge to edge, and a button tile is the
/// whole tile. Per style, too: some of the date's fill the card, so the same kind aligns in one style and not in another. Each such widget says so on its
/// config (<see cref="IContentAligned"/>); <c>ContentAlignmentTests</c> checks the views that take an
/// alignment against those configs, so the two cannot drift.
/// </para>
/// </summary>
public static class ContentAlignment
{
    /// <summary>[S-6581] The kinds with a style whose content can be aligned, in the enum's order.</summary>
    public static IEnumerable<WidgetId> All => ModuleCatalog.Widgets.Select(w => w.Id).Order().Where(Offers);

    /// <summary>[S-6581] Whether any style of <paramref name="kind"/> can be aligned.</summary>
    public static bool Offers(WidgetId kind) => typeof(IContentAligned).IsAssignableFrom(ModuleCatalog.Of(kind).ConfigType);

    /// <summary>
    /// [S-6581] Whether a widget of <paramref name="kind"/> in the style <paramref name="config"/>
    /// holds can be aligned now: every style of the clock, the quote and the
    /// weather summary, say, and those of the date that do not fill the card.
    /// </summary>
    public static bool Applies(WidgetId kind, WidgetConfig? config) => config is IContentAligned aligned ? aligned.AlignApplies : config is null && Offers(kind);

    /// <summary>Whether <paramref name="widget"/> can be aligned in the style it has now.</summary>
    public static bool Applies(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return Applies(widget.Kind, widget.Config);
    }

    /// <summary>
    /// [S-6582] Where the content sits when nothing was chosen: where each widget drew it before it
    /// had a choice, so nothing moves. Centred: the clock. Everything else reads from the start edge,
    /// the weather summary too, but for a narrow card of it ([S-25150]).
    /// </summary>
    public static ContentAlign Default(WidgetId kind, WidgetConfig? config)
        => (config ?? WidgetConfig.CreateDefault(kind)) is IContentAligned aligned ? aligned.DefaultAlign : ContentAlign.Left;

    /// <summary>
    /// [S-6583] Where the card draws <paramref name="widget"/>'s content: its own choice, or the
    /// kind's default when it has none, holds one outside the set, or cannot be aligned in its style.
    /// </summary>
    public static ContentAlign Shown(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return Chosen(widget) ?? Default(widget.Kind, widget.Config);
    }

    /// <summary>[S-25150] The person's own choice, where it is drawn; null: the kind's default stands.</summary>
    public static ContentAlign? Chosen(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        return widget.Align is { } own && Enum.IsDefined(own) && Applies(widget) ? own : null;
    }

    /// <summary>
    /// [S-6585] Repair a widget's stored alignment in place: a value outside the set, or one on a kind
    /// that never aligns, is dropped (the kind's default). Returns what was wrong, or null. A choice
    /// on a style that does not align is kept: switching back to an aligned style finds it.
    /// </summary>
    public static string? Repair(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);

        if (widget.Align is not { } own)
        {
            return null;
        }

        if (!Enum.IsDefined(own))
        {
            widget.Align = null;
            return $"alignment {(int)own} unknown; the kind's default";
        }

        if (!Offers(widget.Kind))
        {
            widget.Align = null;
            return $"{widget.Kind} has nothing to align; alignment dropped";
        }

        return null;
    }
}
