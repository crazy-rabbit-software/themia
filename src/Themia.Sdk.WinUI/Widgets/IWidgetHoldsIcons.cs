namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-20220] A view the desktop's own icons stand on in cells of its body (the fence): what it draws under them follows a move
/// still held.
/// </summary>
public interface IWidgetHoldsIcons
{
    /// <summary>The body shows <paramref name="count"/> items now, as a move held over it or out of it would leave it; null: its own again. Never stored.</summary>
    void PreviewCount(int? count);

    /// <summary>[S-20461] Lit as a drop target, or no more: an icon held on its title bar, rolled up, is let go into it.</summary>
    void PreviewTaken(bool taken);

    /// <summary>[S-20462] An icon a move carries is over the rolled-up widget, or no more: it opens as for the pointer alone, where it does.</summary>
    void HoverHeld(bool inside);
}
