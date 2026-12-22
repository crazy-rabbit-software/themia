namespace Themia.Core.Accounts;

/// <summary>
/// [S-20031] From which accounts a widget shows: every one there is (those added later too), or the ones named in
/// <see cref="Ids"/>; <see cref="Own"/> for a widget with a source of its own beside the accounts (the tasks' lists on this
/// PC). The one rule every account widget's Accounts block follows (WR-125). A choice is never empty: with nothing picked it
/// is every account again.
/// </summary>
/// <param name="Every">Every account, now and later; <paramref name="Ids"/> is empty then.</param>
/// <param name="Ids">The accounts named, those signed out or with the category off among them until the choice changes.</param>
/// <param name="Own">The widget's own source is shown too, or alone where no account is.</param>
public sealed record AccountChoice(bool Every, IReadOnlyList<string> Ids, bool Own = false)
{
    /// <summary>The choice a stored list of ids stands for: an empty one is every account.</summary>
    public static AccountChoice Of(IReadOnlyList<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return new(ids.Count == 0, ids);
    }

    /// <summary>Whether the account is among what is chosen.</summary>
    public bool Shows(string id) => Every || Ids.Contains(id, StringComparer.Ordinal);

    /// <summary>Whether two choices say the same, their ids in the same order.</summary>
    public bool Same(AccountChoice other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Every == other.Every && Own == other.Own && Ids.SequenceEqual(other.Ids, StringComparer.Ordinal);
    }

    /// <summary>
    /// "All accounts" flipped. Off starts from the accounts there are now (<paramref name="present"/>), so nothing
    /// disappears; where the widget's own source is on, that alone stays.
    /// </summary>
    public AccountChoice FlipEvery(IReadOnlyList<string> present)
    {
        ArgumentNullException.ThrowIfNull(present);
        return !Every ? this with { Every = true, Ids = [] } : this with { Every = !Own && present.Count == 0, Ids = Own ? [] : [.. present] };
    }

    /// <summary>
    /// One account flipped, in the accounts' order. A named account whose category is off (<paramref name="off"/>) stays
    /// named, one signed out is dropped. The last one flipped off gives every account again, unless the widget's own source
    /// is on.
    /// </summary>
    public AccountChoice Flip(string id, IReadOnlyList<string> present, IReadOnlyList<string> off)
    {
        ArgumentNullException.ThrowIfNull(present);
        ArgumentNullException.ThrowIfNull(off);
        var shown = present.Where(p => p == id ? !Shows(p) : Shows(p)).ToList();
        return shown.Count == 0 && !Own
            ? this with { Every = true, Ids = [] }
            : this with { Every = false, Ids = [.. shown, .. off.Where(o => !Every && Shows(o))] };
    }

    /// <summary>The widget's own source flipped: with no account chosen either, off is every account.</summary>
    public AccountChoice FlipOwn()
        => !Own ? this with { Own = true } : Every || Ids.Count > 0 ? this with { Own = false } : new(true, []);
}
