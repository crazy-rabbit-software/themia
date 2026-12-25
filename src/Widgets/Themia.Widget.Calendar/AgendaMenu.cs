using Themia.App.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Calendar;

/// <summary>[S-3652] [S-21898] The menu of an event in the agenda's list and among a search's finds: its actions (<see cref="AgendaSpec"/>), in the kit's order.</summary>
internal static class AgendaMenu
{
    /// <param name="actions">What the event offers.</param>
    /// <param name="run">Carries out the action of an id.</param>
    public static IReadOnlyList<ItemMenuEntry> Of(IReadOnlyList<KitAction> actions, Action<string?> run)
        => [.. KitMenu.Lines(actions).Select(line => ItemMenu.Entry(line, () => run(line.Action.Id)))];
}
