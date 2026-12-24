using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Head;

/// <summary>
/// [S-18800] The head base, pure (owner, 2026-12-17, WR-108: "the contacts should have the same design as the fences, they
/// should have a header as the fences do, then there should be the search icon on the right which turns the header into the
/// search input"): one row on the card's top edge, the fence's title bar as it was built (<c>FenceGrid.TitleDip</c> grown to
/// whole grid cells, the title in Body Strong at the 12 side inset, a hairline at its foot), the kind's own parts after the
/// title and the search icon at its right end, the icon's glyph on the inset. Its height is one length on every kind that
/// has it (fence, folder, contacts, email, tasks) and counted in their sizing (<see cref="Over"/>).
/// </summary>
public static class HeadLayout
{
    /// <summary>[S-18800] The head's natural height, the fence's title bar as a sizing states it: grid-fitted, three cells.</summary>
    public const double Natural = 28;

    /// <summary>[S-18800] The inset of the title from the card's start edge, and of the search icon's glyph from its end edge.</summary>
    public const double Side = FamilySpace.Inset;

    /// <summary>
    /// [S-19904] The head's side inset: none over items that stand apart as cards of their own (<paramref name="apart"/>: a
    /// Transparent list's, WR-118), where the head has no card under it and stands in line with the items' cards; else
    /// <see cref="Side"/>.
    /// </summary>
    public static double SideInset(bool apart) => apart ? 0 : Side;

    /// <summary>[S-18800] The gap between the title and the kind's parts after it, and between two parts that are not both buttons.</summary>
    public const double PartGap = FamilySpace.S2;

    /// <summary>[S-18800] The head's height on <paramref name="grid"/>: its natural in whole cells (30 on the default grid of 10).</summary>
    public static double Height(ItemGrid grid) => grid.Whole(Natural);

    /// <summary>[S-20290] The head's band on <paramref name="grid"/> where it stands at <paramref name="place"/>: none while it is hidden.</summary>
    public static double Height(ItemGrid grid, HeadPlace place) => place == HeadPlace.Hidden ? 0 : Height(grid);

    /// <summary>
    /// [S-20167] Whether the hairline stands between the head and the body: on a card alone, beside an open body. A Transparent
    /// widget has no card to part (owner, 2026-12-22, WR-141: "the header in transparent mode should not have the underline"),
    /// a rolled-up one nothing to part it from.
    /// </summary>
    public static bool Divided(WidgetGround ground, bool rolledUp) => ground == WidgetGround.Card && !rolledUp;

    /// <summary>[S-18800] <see cref="Height"/> on the default grid: what a kind's sizing counts for its head before its card's grid is known.</summary>
    public static double NaturalBand => Height(ItemGrid.Default());

    /// <summary>
    /// [S-18801] The body's slot under the head: the card's area less the head's band on its grid (<see cref="Height"/>), what
    /// the body is planned on (a list's rows, its add row at the foot, its viewport); an area not measured yet as it is.
    /// </summary>
    public static WidgetArea Body(WidgetArea card, double scale = 0, HeadPlace place = HeadPlace.Top)
        => card.IsMeasured ? card with { Height = Math.Max(0, card.Height - Height(card.Grid(scale), place)) } : card;

    /// <summary>
    /// [S-21603] The room a block over the list takes in a body <paramref name="body"/> tall (the forecast's sentence, the bin's size: an answer that is
    /// none of the list's items): its own <paramref name="block"/> where one <paramref name="item"/> still stands whole under it, else none.
    /// </summary>
    public static double Block(double body, double block, double item)
        => double.IsFinite(body) && block > 0 && body + LayoutMath.Tolerance >= block + Math.Max(0, item) ? block : 0;

    /// <summary>
    /// [S-18800] How far the search icon reaches past the inset: a line button (24) holding a 16 glyph, the glyph on the
    /// inset, as a tool line's last button.
    /// </summary>
    public const double ButtonOverhang = (FamilyShape.LineButton - FamilyShape.Icon) / 2;

    /// <summary>
    /// [S-19904] How far the search icon reaches past the head's side inset: <see cref="ButtonOverhang"/> into the inset, or
    /// nothing where the head has none (<paramref name="apart"/>, <see cref="SideInset"/>): its button ends on the card's edge,
    /// never past it.
    /// </summary>
    public static double Overhang(bool apart) => apart ? 0 : ButtonOverhang;

    /// <summary>
    /// [S-18801] [S-21188] How far under its body's top a message stands: a state panel lifts its own by the inset, as a list on a card's top edge
    /// (<paramref name="lifted"/>), and gets it back; a message handed in itself fills the body and so stands in its middle.
    /// </summary>
    public static double MessageTop(bool lifted) => lifted ? FamilySpace.Inset : 0;

    /// <summary>
    /// [S-18800] The gap before the search icon: none after a button (buttons stand side by side, as on a tool line), the
    /// parts' gap less the button's own padding after anything else (a fence's chevron), so glyph to glyph is the parts' gap.
    /// </summary>
    public static double GapBeforeSearch(bool afterButton) => afterButton ? 0 : PartGap - ButtonOverhang;

    /// <summary>
    /// [S-18801] A new card with the head over its body: <paramref name="body"/>'s (the body standing on the card's top edge) with
    /// the head's band added to its height. [S-20290] A head at the foot takes the same band, a hidden one none.
    /// </summary>
    public static WidgetSizing Over(WidgetSizing body, HeadConfig head)
    {
        ArgumentNullException.ThrowIfNull(body);
        return head?.Place == HeadPlace.Hidden ? body : WidgetSizing.Of(body.Natural.Width, body.Natural.Height + NaturalBand);
    }

    /// <summary>The most characters a head's own title holds (a fence's, a list's).</summary>
    public const int MaxTitle = 80;

    /// <summary>
    /// [S-18802] A title as typed into the head's rename box, cleaned: no control character, trimmed, at most
    /// <see cref="MaxTitle"/> characters; the kind's own default (<paramref name="byDefault"/>) or nothing is empty, so the head
    /// shows its default again (and follows its language).
    /// </summary>
    public static string CleanTitle(string? typed, string byDefault)
    {
        var clean = new string([.. (typed ?? string.Empty).Where(c => !char.IsControl(c))]).Trim();
        if (clean.Length > MaxTitle)
        {
            clean = clean[..MaxTitle].TrimEnd();
        }

        return string.Equals(clean, byDefault, StringComparison.Ordinal) ? string.Empty : clean;
    }

    /// <summary>[S-18802] The title a head shows: its own when it has one, else the kind's default.</summary>
    public static string Title(string? own, string byDefault) => string.IsNullOrWhiteSpace(own) ? byDefault : own;
}

/// <summary>
/// [S-18803] The head's search, as a state (owner, 2026-12-17: "the search icon on the right which turns the header into the
/// search input"): closed, the title stands; open, the input stands in the title's place in the same row and the items
/// follow its words as typed. The button opens it and, a cross while it is open ([S-20110]), closes it; Escape closes it; a box left empty (its focus lost)
/// closes it. Closing always empties it, so the kind shows everything again. Each step says whether anything changed.
/// </summary>
public sealed class HeadSearch
{
    /// <summary>Whether the input stands in the title's place.</summary>
    public bool Open { get; private set; }

    /// <summary>What is typed in the input (empty while closed).</summary>
    public string Query { get; private set; } = string.Empty;

    /// <summary>
    /// [S-20110] What the head's button shows: the magnifier while the title stands, the cross while the input does (owner,
    /// 2026-12-22: "the search icon should change its appearance when searching, then it should become the cross to clear /
    /// cancel search").
    /// </summary>
    public string Glyph => Open ? Glyphs.Dismiss : Glyphs.Search;

    /// <summary>Whether the search was open as the button went down.</summary>
    private bool _downOpen;

    /// <summary>
    /// [S-20111] The button went down. An empty input loses the keys to that same press and closes (<see cref="Left"/>)
    /// before the tap arrives, so the tap means what the button showed when it was pressed.
    /// </summary>
    public void Down() => _downOpen = Open;

    /// <summary>[S-18803] [S-20111] The button's tap: the magnifier opens the search, the cross ends (and empties) it.</summary>
    public bool Press()
    {
        var cross = Open || _downOpen;
        _downOpen = false;
        return cross ? Close() : OpenIt();
    }

    /// <summary>[S-18803] Escape in the input: the title back, the search emptied.</summary>
    public bool Escape() => Close();

    /// <summary>[S-18803] The input's words changed: the items follow them.</summary>
    public bool Typed(string? text)
    {
        var words = text ?? string.Empty;
        if (!Open || string.Equals(words, Query, StringComparison.Ordinal))
        {
            return false;
        }

        Query = words;
        return true;
    }

    /// <summary>[S-18803] The input lost the keys: left empty, the title comes back; with words it stays open.</summary>
    public bool Left(string? text) => Open && string.IsNullOrEmpty(text) && Close();

    /// <summary>Open with nothing typed.</summary>
    public bool OpenIt()
    {
        if (Open)
        {
            return false;
        }

        Open = true;
        Query = string.Empty;
        return true;
    }

    /// <summary>Close and empty.</summary>
    public bool Close()
    {
        if (!Open && Query.Length == 0)
        {
            return false;
        }

        Open = false;
        Query = string.Empty;
        return true;
    }

    /// <summary>
    /// [S-18804] Whether an item whose words are <paramref name="fields"/> matches <paramref name="query"/>: every word of the
    /// query (split on white space) is found in one of them, case ignored. An empty query matches everything.
    /// </summary>
    public static bool Matches(string? query, params string?[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        var words = (query ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.All(word => fields.Any(field => field is not null && field.Contains(word, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>[S-18804] The <paramref name="items"/> whose words match <paramref name="query"/>, in their order.</summary>
    public static IReadOnlyList<T> Filter<T>(IReadOnlyList<T> items, string? query, Func<T, string?[]> fields)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(fields);
        return string.IsNullOrWhiteSpace(query) ? items : [.. items.Where(item => Matches(query, fields(item)))];
    }
}
