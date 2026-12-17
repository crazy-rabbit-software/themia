namespace Themia.Sdk.Items;

/// <summary>
/// [S-16639] Which of a list's items are still to draw. A list is handed every item of its read (the process list every
/// process of the PC, hundreds) and its card holds a handful of them ([S-14410]). Drawing them all on every read was most
/// of the app's processor time at rest (measured 2026-12-17: 300 item views shown, inked and measured every second for
/// the five the card held). So a read makes every item due, and an item is drawn when its place is in the card: at the
/// read for the ones the card holds, and as a scroll or a resize brings another in. Pure, so the rule is tested here; the
/// list draws what it is handed and nothing else.
/// </summary>
public sealed class ItemDue
{
    private bool[] _due = [];

    /// <summary>How many items are still due.</summary>
    public int Count { get; private set; }

    /// <summary>A read of <paramref name="count"/> items: every one is due again.</summary>
    public void Reset(int count)
    {
        count = Math.Max(0, count);
        if (_due.Length != count)
        {
            _due = new bool[count];
        }

        Array.Fill(_due, true);
        Count = count;
    }

    /// <summary>
    /// The items of <paramref name="placed"/> (the ones the card holds, by their index) that are still due, in that order:
    /// they are drawn now, so due no longer. An index the read does not have is none of them.
    /// </summary>
    public IReadOnlyList<int> Take(IEnumerable<int> placed)
    {
        ArgumentNullException.ThrowIfNull(placed);
        List<int>? taken = null;
        foreach (var index in placed)
        {
            if (index >= 0 && index < _due.Length && _due[index])
            {
                _due[index] = false;
                Count--;
                (taken ??= []).Add(index);
            }
        }

        return taken ?? (IReadOnlyList<int>)[];
    }
}
