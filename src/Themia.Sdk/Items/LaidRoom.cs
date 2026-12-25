namespace Themia.Sdk.Items;

/// <summary>
/// [S-23860] The box a panel lays its parts in, the same in its measure and its arrange. Windows gives a panel two sizes in one pass: the one it is
/// measured in, cut to whole pixels, and the one it is arranged in, up to a pixel a panel larger, or another altogether. A panel that decides by
/// each what it shows writes one answer in its measure and another in its arrange; each write asks for a new pass, which does the same again, and
/// Windows gives up on the whole window ("Layout cycle detected"). So the measure lays the parts in the box the last arrange gave for the size it is
/// asked in, and the arrange finds everything as it is. A new size settles in one more pass. The panel's own answer to its parent stays a function of
/// what it was asked, never of this box.
/// </summary>
public sealed class LaidRoom
{
    private (double Width, double Height)? _asked;
    private (double Width, double Height)? _arranged;

    /// <summary>The box to measure the parts in where the panel is asked in <paramref name="width"/> × <paramref name="height"/>.</summary>
    public (double Width, double Height) Measured(double width, double height)
    {
        var same = _asked == (width, height);
        _asked = (width, height);
        return _arranged is { } box && (same || ItemShares.Settled(width, height, box.Width, box.Height)) ? box : (width, height);
    }

    /// <summary>The box the panel was arranged in, one of no height too: a list under a title bar that takes its card goes round as any other.</summary>
    public void Arranged(double width, double height) => _arranged = (width, height);
}
