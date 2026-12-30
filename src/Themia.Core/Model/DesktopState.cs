namespace Themia.Core.Model;

/// <summary>
/// [S-5522] What the desktop layer remembers across runs: the keys of every desktop item the
/// reconcile has seen, so a file that arrived while Themia was not running still lands
/// where it was dropped ([S-5520], [S-5591]).
/// </summary>
public sealed class DesktopState
{
    /// <summary>The known items' keys ([S-5510]), distinct ignoring case.</summary>
    public List<string> Known { get; set; } = [];

    /// <summary>
    /// [S-5596] What the desktop's icons were last sorted by (Sort by ›): the line that carries
    /// Explorer's dot. Name in a new state, the order new items are laid out in ([S-5521]).
    /// </summary>
    public Themia.Core.Desktop.DesktopSortBy Sort { get; set; }

    /// <summary>[S-5596] Bring a read desktop memory back inside its invariants: a number that names no sort is the order new items are laid out in.</summary>
    public IReadOnlyList<string> Repair()
    {
        if (Enum.IsDefined(Sort))
        {
            return [];
        }

        Sort = Themia.Core.Desktop.DesktopSortBy.Name;
        return ["unknown desktop sort; by name"];
    }
}
