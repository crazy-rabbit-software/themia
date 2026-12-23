using Themia.Core.Widgets;

namespace Themia.Sdk.Items;

/// <summary>
/// [S-16939] What a list's item shows under the pointer (WR-92, owner 2026-12-14, asked whether hover should light only
/// items that do something on click: "Only where a click acts"). An item lights, and presses, only where a click on it
/// acts: the list opens it (its own <c>Opened</c>), or the click the list does not take falls through to the card, which
/// opens its source (the view's <c>IWidgetOpens</c>). An item a click does nothing on stays at rest, as does a list in a
/// state (its message is no thing to point at). Pure, so the rule is tested here; the list only paints what it says.
/// </summary>
public static class ItemPointer
{
    /// <summary>
    /// Whether a click on an item acts: the list lists items (<paramref name="listed"/>, not a state) and either opens one
    /// itself (<paramref name="opens"/>) or lets the click through to a card that opens something (<paramref name="cardOpens"/>).
    /// </summary>
    public static bool Acts(bool listed, bool opens, bool cardOpens) => listed && (opens || cardOpens);

    /// <summary>
    /// The state an item under the pointer is drawn in: hover, or pressed while <paramref name="pressed"/>, where a click
    /// on it <paramref name="acts"/>; at rest where it does not.
    /// </summary>
    public static ItemState Under(bool acts, bool pressed) => !acts ? ItemState.Rest : pressed ? ItemState.Pressed : ItemState.Hover;

    /// <summary>
    /// [S-20522] What an item is drawn in whenever it is drawn, a new read of a live list among them: what it shows under the
    /// pointer now (<paramref name="under"/>; rest where the pointer is not on it), selected where the keyboard cursor
    /// stands on it, both where both are.
    /// </summary>
    public static ItemState Drawn(ItemState under, bool cursor) => !cursor ? under : under switch
    {
        ItemState.Rest => ItemState.Selected,
        ItemState.Hover => ItemState.SelectedHover,
        _ => under,
    };

    /// <summary>
    /// [S-20520] Whether a point <paramref name="y"/> down a card that is one item is on that item: over its
    /// <paramref name="foot"/>. The room a taller card leaves under it (WR-153) is no part of it (WR-13), so nothing there
    /// lights or opens. Null: the card's face is the item, the whole card.
    /// </summary>
    public static bool On(double y, double? foot) => foot is not { } end || y < end;
}
