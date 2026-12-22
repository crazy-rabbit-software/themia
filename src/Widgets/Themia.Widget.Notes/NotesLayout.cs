using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Core.Model;

namespace Themia.Core.Notes;

/// <summary>
/// [S-1363] [S-14770] [S-20235] The note widget's body: the head, and under it the text alone, the inset its editor's own padding
/// on all four sides ([S-6703]), at every size. A larger tile gives the text more room, never a note list beside it (switching
/// notes is the head's, [S-1364]).
/// </summary>
public static class NotesLayout
{
    /// <summary>
    /// [S-11206] [S-20235] The note's sizes: the text's free range 160..600 × 80..600 (a new one 300 × 200) under the head's
    /// band. The text's least is the inset over and under a title's line and one line of text (12 + 28 + 20 + 12, in whole
    /// cells). The text wraps and scrolls; nothing else appears with the size. A hidden head leaves the text's own range.
    /// </summary>
    public static WidgetSizing Sizing(HeadConfig head) => HeadLayout.Over(WidgetSizing.Range(new(160, 80), new(300, 200), new(600, 600)), head);

    /// <summary>
    /// [S-14773] Whole lines at the foot (owner's rule for the note at its least: no line cut mid-height at the foot). The
    /// room the text's lines have under the top inset is <paramref name="room"/> (the card's height less the inset over and
    /// under them); <paramref name="bottoms"/> are where its lines end, from the first line's top, in order. What the foot
    /// takes besides its inset: the part of the room under the last line that ends inside it, so the line it would cut is
    /// not drawn; none where every line ends inside the room, or where not even the first does (it is drawn as it can be).
    /// </summary>
    public static double CutLine(double room, IReadOnlyList<double> bottoms)
    {
        ArgumentNullException.ThrowIfNull(bottoms);
        if (!double.IsFinite(room) || room <= 0 || bottoms.Count == 0 || bottoms[^1] <= room + 0.5)
        {
            return 0;
        }

        var whole = 0.0;
        foreach (var bottom in bottoms)
        {
            if (bottom > room + 0.5)
            {
                break;
            }

            whole = bottom;
        }

        return whole > 0 ? Math.Max(0, room - whole) : 0;
    }
}
