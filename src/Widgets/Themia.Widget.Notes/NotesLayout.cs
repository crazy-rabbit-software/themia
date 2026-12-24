using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Core.Model;

namespace Themia.Core.Notes;

/// <summary>
/// [S-1363] [S-21710] The note widget's body: the head, and under it the text alone, the inset the text's own ([S-6703]). A larger card
/// gives the text more room, never a note list beside it (switching notes is the head's, [S-1364]).
/// </summary>
public static class NotesLayout
{
    /// <summary>
    /// [S-21710] A new note is 300 × 200 of text under the head's band: 300 × 230, or its text alone where the head is hidden. What a card of
    /// any other size shows is <see cref="NoteForms"/>'.
    /// </summary>
    public static WidgetSizing Sizing(HeadConfig head) => HeadLayout.Over(WidgetSizing.Of(300, 200), head);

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

    /// <summary>
    /// [S-21722] The text to write in opens with the clicked line where it stood, so what the reading view leaves out over it (the name again,
    /// blank lines) is scrolled away: <paramref name="lead"/> of it. A text of <paramref name="content"/> that is no longer than its room
    /// cannot scroll, so the foot takes what is missing: this much of <paramref name="room"/>, all empty.
    /// </summary>
    public static double LeadFoot(double room, double content, double lead)
        => lead > 0 && content > lead && double.IsFinite(room) ? Math.Max(0, room - (content - lead)) : 0;
}
