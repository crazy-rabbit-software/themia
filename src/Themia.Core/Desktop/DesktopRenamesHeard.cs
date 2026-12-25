namespace Themia.Core.Desktop;

/// <summary>
/// [S-23208] The desktop's renames (old and new key) waiting for a read of it. A read off the UI thread may have looked before
/// or after a rename that is heard while it runs, so such a rename goes with that read and with the next one: dropped after
/// the first, the icon would lose its place where that read still saw the old name. A rename a listing already shows done is
/// no rename to <see cref="DesktopReconcile.Plan"/>, so hearing it twice changes nothing. A rename Themia asks for itself goes
/// with every read from before it is asked for (<see cref="Expect"/>): a read may see the new name before anyone says so.
/// </summary>
public sealed class DesktopRenamesHeard
{
    private readonly List<(string Old, string New)> _heard = [];
    private readonly List<(string Old, string New)> _expected = [];
    private int _before;

    /// <summary>A rename was heard: Windows' notification, or Themia's own rename gone through.</summary>
    public void Add(string old, string now) => _heard.Add((old, now));

    /// <summary>Themia is about to rename an item itself: every read knows it till <see cref="Settle"/>.</summary>
    public void Expect(string old, string now) => _expected.Add((old, now));

    /// <summary>That rename is over: heard when it <paramref name="went"/> through, forgotten when it did not.</summary>
    public void Settle(string old, string now, bool went)
    {
        _expected.Remove((old, now));
        if (went)
        {
            Add(old, now);
        }
    }

    /// <summary>A read of the desktop starts: what was heard till now is settled by it.</summary>
    public void Begin() => _before = _heard.Count;

    /// <summary>The read is back: every rename for its listing, and only those heard while it ran kept for the next.</summary>
    public IReadOnlyList<(string Old, string New)> Take()
    {
        List<(string Old, string New)> all = [.. _heard, .. _expected];
        _heard.RemoveRange(0, _before);
        _before = 0;
        return all;
    }

    /// <summary>Nothing is followed any more.</summary>
    public void Clear()
    {
        _heard.Clear();
        _expected.Clear();
        _before = 0;
    }
}
