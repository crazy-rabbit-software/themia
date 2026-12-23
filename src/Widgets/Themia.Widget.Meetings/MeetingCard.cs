using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Widget.Meetings;

/// <summary>[S-21900] What a Meeting's card has to say, in words already: what <see cref="MeetingCard"/> arranges.</summary>
/// <param name="When">How long until it ("In 18m"), or that it runs ("Now"): the card's figure.</param>
/// <param name="Name">Its subject.</param>
public sealed record MeetingSaid(string When, string Name)
{
    /// <summary>How long until it in one small line, the longest way first ("in 18m", "18m", "18"); the figure is what is read.</summary>
    public IReadOnlyList<FactValue> Short { get; init; } = [];

    /// <summary>When it starts, over <see cref="Short"/>'s longest in the small square ("11:00"; "Now" under way).</summary>
    public string Start { get; init; } = string.Empty;

    /// <summary>Its time, the longest way first ("11:00–11:45", "11:00").</summary>
    public IReadOnlyList<string> Spans { get; init; } = [];

    /// <summary>Where it is, the longest way first ("Room 4.12 · Microsoft Teams", "Room 4.12"); empty: nowhere, or left out.</summary>
    public IReadOnlyList<string> Places { get; init; } = [];

    /// <summary>The row of <see cref="Places"/>, null with none.</summary>
    public FactRow? Where { get; init; }

    /// <summary>The other rows of facts, in their order (who with, what comes after).</summary>
    public IReadOnlyList<FactRow> Facts { get; init; } = [];

    /// <summary>What a tall card of two halves says of the days under the track (today, tomorrow).</summary>
    public IReadOnlyList<FactRow> Days { get; init; } = [];

    /// <summary>Join's width and height; none without a link, and the texts take its room.</summary>
    public (double Width, double Height) Join { get; init; }

    /// <summary>The day track's height with its axis; 0: no track.</summary>
    public double Track { get; init; }

    /// <summary>How far one under way has run, 0..1; null while it has not begun.</summary>
    public double? Run { get; init; }

    /// <summary>Whether meetings follow it.</summary>
    public bool Then { get; init; }

    /// <summary>Whether the last sync failed over what is shown.</summary>
    public bool Stale { get; init; }

    /// <summary>[S-21913] No meeting: <see cref="When"/> is a sentence and <see cref="Name"/> a line under it, never the figure.</summary>
    public bool Quiet { get; init; }
}

/// <summary>[S-21900] A text and where it stands; an empty box is not drawn. <paramref name="Lines"/>: the most it may take.</summary>
public readonly record struct MeetingText(string Text, TypeStep Step, GraphBox Box, int Lines = 1)
{
    public bool Shown => Box.Width > 0;
}

/// <summary>[S-21900] The arrangement of a Meeting's card in one box: what is not in it has an empty box.</summary>
public sealed record MeetingPlan
{
    /// <summary>The card's figure, or in the small square its start.</summary>
    public MeetingText When { get; init; }

    /// <summary>One small line in the middle (alone, or under the start): which of <see cref="MeetingSaid.Short"/>; -1: none.</summary>
    public int Short { get; init; } = -1;

    public GraphBox ShortBox { get; init; }

    /// <summary>[S-21901] The meeting's glyph, in a card too small for any of its words.</summary>
    public GraphBox Icon { get; init; }

    /// <summary>Its time, with the place behind it where no row says that.</summary>
    public MeetingText Span { get; init; }

    public MeetingText Name { get; init; }

    /// <summary>The line at the foot of a narrow card: the place, before it the time where the figure left it no room.</summary>
    public MeetingText Foot { get; init; }

    public GraphBox Join { get; init; }

    public GraphBox Run { get; init; }

    /// <summary>The rows of facts, from edge to edge of their column: they keep their own sides.</summary>
    public GraphBox FactsBox { get; init; }

    public IReadOnlyList<FactRow> Facts { get; init; } = [];

    public GraphBox Track { get; init; }

    public GraphBox DaysBox { get; init; }

    public IReadOnlyList<FactRow> Days { get; init; } = [];

    /// <summary>The meetings after it, from edge to edge of their column.</summary>
    public GraphBox Then { get; init; }

    /// <summary>Whether their heading stands over them.</summary>
    public bool ThenHead { get; init; }

    /// <summary>Their rows' height.</summary>
    public double ThenRow { get; init; }

    public GraphBox Stale { get; init; }

    /// <summary>The meeting itself: what lights under the pointer and opens on a click; the rest of the card opens nothing.</summary>
    public GraphBox Item { get; init; }

    /// <summary>Every box that is drawn, <see cref="Item"/> (the ground under them) left out.</summary>
    public IEnumerable<GraphBox> Boxes
        => new[] { When.Box, ShortBox, Icon, Span.Box, Name.Box, Foot.Box, Join, Run, FactsBox, Track, DaysBox, Then, Stale }.Where(b => b.Width > 0);
}

/// <summary>
/// [S-21900] The Meeting's arrangement by its box: how long until it first, its name and its time, then with the room its place, who with
/// and what comes after, the day, the meetings that follow. A larger card says more, never the same larger: the figure is a Title at most.
/// Pure: the widths of texts are asked of <c>wide</c>.
/// </summary>
public static class MeetingCard
{
    /// <summary>What stands between the figure and its time or name on one line.</summary>
    private const double Apart = 10;

    /// <summary>The least of a name worth standing beside the figure.</summary>
    private const double NameLeast = 40;

    /// <summary>The room kept clear under the last part.</summary>
    private const double Clear = FamilySpace.S1;

    /// <summary>Caption at 600: the figure of a line under 30 high.</summary>
    public static TypeStep CaptionStrong => FamilyType.Caption with { SemiBold = true };

    private static double Body => CardForms.Of(FamilyType.BodyLine);

    private static double Caption => CardForms.Of(FamilyType.CaptionLine);

    private static double Title => CardForms.Of(FamilyType.TitleLine);

    /// <summary>The narrowest card of each arrangement: the tile, the block, the whole line, the two halves.</summary>
    private static double Tile => CardForms.Narrow;

    private static double Block => CardForms.Of(180);

    private static double Whole => CardForms.Of(260);

    private static double Halves => CardForms.Of(560);

    public static MeetingPlan For(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, bool bare = false)
    {
        ArgumentNullException.ThrowIfNull(said);
        ArgumentNullException.ThrowIfNull(wide);
        var all = new GraphBox(0, 0, width, height);
        var side = CardForms.Side(bare);
        if (said.Quiet)
        {
            return Quiet(width, height, said, wide, width < Tile ? Math.Min(side, FamilySpace.S1) : side);
        }

        if (width < Tile)
        {
            return Small(width, height, said, wide) with { Item = all };
        }

        if (height < CardForms.Of(48))
        {
            return Line(width, height, said, wide, side) with { Item = all };
        }

        return width < Block ? Tiled(width, height, said, wide, side)
            : width < Whole ? Blocked(width, height, said, wide, side)
            : Lead(width, height, said, wide, side);
    }

    /// <summary>[S-21913] No meeting to show: the sentence, a line under it where there is room, at the top inset, in a low card in its middle; the short way where it does not fit.</summary>
    private static MeetingPlan Quiet(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side)
    {
        var room = width - (2 * side);
        var lines = wide(said.When, FamilyType.BodyStrong) <= room ? 1 : 2;
        if (width < Tile)
        {
            return Middle(width, height, said, wide, side);
        }

        if (height < lines * Body)
        {
            return lines == 1 && height >= Body
                ? new MeetingPlan { When = new(said.When, FamilyType.BodyStrong, new GraphBox(side, CardForms.Middle(height, Body), room, Body)) }
                : Middle(width, height, said, wide, side);
        }

        var under = said.Name.Length == 0 ? 0 : (int)Math.Min(wide(said.Name, FamilyType.Caption) <= room ? 1 : 2, Math.Floor((height - (lines * Body)) / Caption));
        var top = Math.Min(CardForms.Of(12), CardForms.Middle(height, (lines * Body) + (under * Caption)));
        return new MeetingPlan
        {
            When = new(said.When, FamilyType.BodyStrong, new GraphBox(side, top, room, lines * Body), lines),
            Foot = under > 0 ? new(said.Name, FamilyType.Caption, new GraphBox(side, top + (lines * Body), room, under * Caption), under) : default,
        };
    }

    /// <summary>[S-21901] Under 100 wide: how long until it in the middle, its start over that where both stand whole.</summary>
    private static MeetingPlan Small(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide)
    {
        // In the least box the words stand inside the card's line and no more: "18′" is whole there.
        var inset = width < CardForms.Of(30) ? FamilyShape.Hairline : Math.Min(FamilySpace.S1, FamilySpace.CentredInsetAt(width));
        var room = width - (2 * inset);
        bool Fits(string text, TypeStep step) => wide(text, step) <= room;
        if (said.Short.Count > 0 && height >= Body + Caption + (2 * FamilySpace.LeastInset)
            && Fits(said.Start, FamilyType.BodyStrong) && Fits(said.Short[0].Text, FamilyType.Caption))
        {
            var top = CardForms.Middle(height, Body + Caption);
            return new MeetingPlan
            {
                When = new(said.Start, FamilyType.BodyStrong, new GraphBox(inset, top, room, Body)),
                Short = 0,
                ShortBox = new GraphBox(inset, top + Body, room, Caption),
            };
        }

        return Middle(width, height, said, wide, inset);
    }

    /// <summary>The longest short way that fits, alone in the middle; none does: the meeting's glyph, never a word cut.</summary>
    private static MeetingPlan Middle(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double inset)
    {
        var room = width - (2 * inset);
        var at = 0;
        while (at < said.Short.Count - 1 && wide(said.Short[at].Text, CaptionStrong) > room)
        {
            at++;
        }

        if (said.Short.Count == 0 || wide(said.Short[at].Text, CaptionStrong) > room)
        {
            var icon = Math.Min(FamilyShape.Icon, Math.Min(width, height));
            return new MeetingPlan { Icon = new GraphBox(CardForms.Middle(width, icon), CardForms.Middle(height, icon), icon, icon) };
        }

        var line = Math.Min(Caption, height);
        return new MeetingPlan { Short = at, ShortBox = new GraphBox(inset, CardForms.Middle(height, line), room, line) };
    }

    /// <summary>[S-21901] Under 48 high: the figure and the name on one line, its time at the end where all three stand whole.</summary>
    private static MeetingPlan Line(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side)
    {
        var tall = height >= CardForms.Row;
        var (strong, plain, line) = tall ? (FamilyType.BodyStrong, FamilyType.Body, Body) : (CaptionStrong, FamilyType.Caption, Caption);
        line = Math.Min(line, height);
        var when = wide(said.When, strong);
        var from = side + when + Apart;
        var room = width - side - from;
        var top = CardForms.Middle(height, line);

        // Judged on the Body line for both, so a card 30 high never drops what one 20 high says.
        var name = wide(said.Name, FamilyType.Body);
        var least = width - (2 * side) - wide(said.When, FamilyType.BodyStrong) - Apart;
        if (least < Math.Min(name, NameLeast))
        {
            return tall
                ? new MeetingPlan { When = new(said.When, strong, new GraphBox(side, top, width - (2 * side), line)) }
                : Middle(width, height, said, wide, Math.Min(side, FamilySpace.S1));
        }


        // At most what the card says once it is tall enough for Join, which takes some of the time's room: the place never comes and goes.
        var joined = said.Join.Width > 0 ? said.Join.Width + FamilySpace.S2 : 0;
        var most = Figure(said, 0, width - (2 * side) - joined, width - (2 * side), side, wide, place: true).Span.Text;
        var ways = most is null ? said.Spans : Lines(said).SkipWhile(t => t != most);
        var span = ways.FirstOrDefault(t => name + FamilySpace.ColumnGap + wide(t, FamilyType.Caption) <= least);
        var end = span is null ? 0 : wide(span, FamilyType.Caption);
        var low = Math.Min(Caption, height);
        return new MeetingPlan
        {
            When = new(said.When, strong, new GraphBox(side, top, when, line)),
            Name = new(said.Name, plain, new GraphBox(from, top, span is null ? room : room - FamilySpace.ColumnGap - end, line)),
            Span = span is null ? default : new(span, FamilyType.Caption, new GraphBox(width - side - end, CardForms.Middle(height, low), end, low)),
        };
    }

    /// <summary>Its time with its place behind it, the longest way first, then its time alone.</summary>
    private static IEnumerable<string> Lines(MeetingSaid said)
        => said.Spans.Take(1).SelectMany(s => said.Places.Select(p => $"{s} · {p}")).Concat(said.Spans);

    /// <summary>[S-21902] 100 to 179 wide: the figure over the name, from 90 high its time between them, then Join and the meetings after it.</summary>
    private static MeetingPlan Tiled(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side)
    {
        var room = width - (2 * side);
        var strong = FamilyType.BodyStrong;
        var caption = FamilyType.Caption;
        if (height < CardForms.Of(90))
        {
            var two = height >= Body + (2 * Caption) + Clear && wide(said.Name, caption) > room ? 2 : 1;
            var top = CardForms.Middle(height, Body + (two * Caption));
            return new MeetingPlan
            {
                When = new(said.When, strong, new GraphBox(side, top, room, Body)),
                Name = new(said.Name, caption, new GraphBox(side, top + Body, room, two * Caption), two),
                Item = new GraphBox(0, 0, width, height),
            };
        }

        double at = CardForms.Of(8), span = at + Body, name = span + Caption;
        var folds = Folds(said.Name, caption, wide, room, 3);
        var lines = (int)Math.Clamp(Math.Floor((height - name - Clear) / Caption), 1, folds);
        var foot = name + (lines * Caption);
        var stale = said.Stale;
        var plan = new MeetingPlan
        {
            When = new(said.When, strong, new GraphBox(side, at, room - (stale ? FamilyShape.Icon + FamilySpace.S1 : 0), Body)),
            Stale = stale ? new GraphBox(width - side - FamilyShape.Icon, at + CardForms.Middle(Body, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon) : default,
            Span = First(said.Spans, caption, wide, new GraphBox(side, span, room, Caption)),
            Name = new(said.Name, caption, new GraphBox(side, name, room, lines * Caption), lines),
        };
        var next = name + (folds * Caption) + FamilySpace.S2;
        if (said.Join.Width > 0)
        {
            if (height < next + said.Join.Height + Clear)
            {
                return plan with { Item = new GraphBox(0, 0, width, height) };
            }

            plan = plan with { Join = new GraphBox(side, next, said.Join.Width, said.Join.Height) };
            next += said.Join.Height;
            foot = next;
            next += Apart;
        }

        // Whether they stand is the card's size alone: a wider one, where the name folds once less, has rows of facts first.
        var stands = height - next - ((3 - folds) * Caption) >= CardForms.Of(100);
        return After(plan, said with { Then = said.Then && stands }, new GraphBox(0, next, width, height - next), foot, height, CardForms.Of(60), CardForms.Of(100));
    }

    /// <summary>[S-21903] 180 to 259 wide: the figure, the name on two lines, a line at the foot beside Join; tall enough, the rows of facts under them.</summary>
    private static MeetingPlan Blocked(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side)
    {
        var room = width - (2 * side);
        var all = new GraphBox(0, 0, width, height);
        var (joinWide, joinHigh) = said.Join;
        var caption = FamilyType.Caption;
        if (height < CardForms.Of(80))
        {
            return Head(width, height, said, wide, side, 1, place: true, low: true) with { Item = all };
        }

        var folds = Folds(said.Name, FamilyType.Body, wide, room, 2);
        var top = CardForms.Of(60) + (folds * Body);
        var facts = top + (joinWide > 0 ? joinHigh + FamilySpace.S2 : 0);
        if (height < facts + CardForms.Row + Clear)
        {
            var at = FamilySpace.S1;
            var name = at + Title;
            var lines = height >= CardForms.Of(100) ? folds : 1;
            var high = Math.Max(CardForms.Of(24), joinHigh);
            var foot = name + (lines * Body);
            foot += Math.Clamp(height - foot - high - FamilySpace.S1, 0, FamilySpace.S1);
            var line = Figure(said, at, room, room, side, wide);
            var spare = room - (joinWide > 0 ? joinWide + FamilySpace.S2 : 0);
            var under = line.Span.Shown ? said.Places : [.. Lines(said)];
            return line with
            {
                Name = new(said.Name, FamilyType.Body, new GraphBox(side, name, room, lines * Body), lines),
                Foot = under.Count == 0 ? default : First(under, caption, wide, new GraphBox(side, foot + CardForms.Middle(high, Caption), spare, Caption)),
                Join = joinWide > 0 ? new GraphBox(width - side - joinWide, foot + CardForms.Middle(high, joinHigh), joinWide, joinHigh) : default,
                Item = all,
            };
        }

        double figure = CardForms.Of(8), span = figure + Title, second = CardForms.Of(54);
        IReadOnlyList<FactRow> rows = [.. said.Where is { } where ? new[] { where } : [], .. said.Facts];
        var count = FactRows.Count(rows.Count, height - facts - Clear);
        var end = facts + (count * CardForms.Row);
        var plan = new MeetingPlan
        {
            When = new(said.When, FamilyType.Title, new GraphBox(side, figure, room, Title)),
            Stale = said.Stale ? new GraphBox(side, span, FamilyShape.Icon, FamilyShape.Icon) : default,
            Span = First(said.Spans, caption, wide, Past(new GraphBox(side, span, room, Caption), said.Stale)),
            Name = new(said.Name, FamilyType.Body, new GraphBox(side, second, room, folds * Body), folds),
            Join = joinWide > 0 ? new GraphBox(side, top, joinWide, joinHigh) : default,
            Facts = [.. rows.Take(count)],
            FactsBox = new GraphBox(0, facts, count > 0 ? width : 0, count * CardForms.Row),
        };
        return count < rows.Count ? plan with { Item = all } : After(plan, said, new GraphBox(0, end + Clear, width, height - end - Clear), end, height, CardForms.Of(60), CardForms.Of(94));
    }

    /// <summary>[S-21904] From 260 wide: the figure and its time on one line over the name, Join beside them; then the rows, the day, the meetings after it.</summary>
    private static MeetingPlan Lead(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side)
    {
        // Two halves only where the left one says as much as the whole card did.
        var halved = width >= Halves && height >= CardForms.Of(62) + (2 * CardForms.Row) + Clear;
        var half = Math.Min(CardForms.Of(340), Math.Floor(width / 2));

        // On a transparent card the halves keep no sides that would hold them apart: the left one ends that much earlier.
        var column = !halved ? width : side > 0 ? half : half - (2 * FamilySpace.Inset);
        var running = said.Run is not null;
        var joined = said.Join.Width > 0 ? said.Join.Width + FamilySpace.S2 : 0;
        var two = height >= CardForms.Of(100) && wide(said.Name, FamilyType.Body) > column - (2 * side) - joined;
        var from = CardForms.Of(62) + (two ? Body : 0) + (running ? CardForms.Of(2) : 0);

        // The place has a row of its own once there are two; with one row its time names it, where it fits there, and the row says something else.
        var room = two || wide(said.Name, FamilyType.Body) <= column - (2 * side) - joined ? FactRows.Count(int.MaxValue, height - from - Clear) : 0;
        var named = Head(column, height, said, wide, side, two ? 2 : 1, place: true, low: room == 0);
        var beside = said.Places.Any(p => named.Span.Text?.EndsWith(p, StringComparison.Ordinal) == true);
        var own = said.Where is not null && (room >= 2 || said.Facts.Count == 0 || !beside);
        IReadOnlyList<FactRow> rows = own ? [said.Where!, .. said.Facts] : said.Facts;
        var count = Math.Min(rows.Count, room);
        var whole = count == rows.Count && (own || said.Where is null);
        var plan = !own || count == 0 ? named : Head(column, height, said, wide, side, two ? 2 : 1, place: false, low: false);
        var last = plan.Name.Box.Y + plan.Name.Box.Height + CardForms.Of(2);
        if (count == 0 && !beside && said.Places.Count > 0 && height >= last + Caption + (running ? CardForms.Of(9) : Clear))
        {
            plan = plan with { Foot = First(said.Places, FamilyType.Caption, wide, new GraphBox(side, last, column - (2 * side), Caption)) };
        }

        var foot = from + (count * CardForms.Row);
        var y = foot;
        plan = plan with
        {
            Facts = [.. rows.Take(count)],
            FactsBox = new GraphBox(0, from, count > 0 ? column : 0, count * CardForms.Row),
        };
        if (whole && said.Track > 0)
        {
            whole = height >= y + Apart + said.Track + Clear;
            if (whole)
            {
                plan = plan with { Track = new GraphBox(side, y + Apart, column - (2 * side), said.Track) };
                y += Apart + said.Track;
            }
        }

        if (!halved)
        {
            return whole ? After(plan, said, new GraphBox(0, y, width, height - y), foot, height, CardForms.Of(height >= CardForms.Of(360) ? 40 : 30), CardForms.Of(90)) : plan with { Item = new GraphBox(0, 0, width, height) };
        }

        var days = whole ? FactRows.Count(said.Days.Count, height - y - (2 * Clear)) : 0;
        var top = CardForms.Of(2);
        return plan with
        {
            Item = new GraphBox(0, 0, column, whole ? foot : height),
            Days = [.. said.Days.Take(days)],
            DaysBox = new GraphBox(0, y + Clear, days > 0 ? column : 0, days * CardForms.Row),
            Then = said.Then ? new GraphBox(half, top, width - half, height - top) : default,
            ThenHead = said.Then,
            ThenRow = CardForms.Of(40),
        };
    }

    /// <summary>The figure and its time over the name, Join at the end in their middle; under way the thin bar under the name, in a <paramref name="low"/> card at its foot.</summary>
    private static MeetingPlan Head(double width, double height, MeetingSaid said, Func<string, TypeStep, double> wide, double side, int lines, bool place, bool low)
    {
        var running = said.Run is not null && width >= Whole && height >= CardForms.Of(60);
        var y = running && low ? CardForms.Of(3) : Math.Min(CardForms.Of(6), CardForms.Middle(height, Title + Body));
        var (joinWide, joinHigh) = said.Join;
        var room = width - (2 * side) - (joinWide > 0 ? joinWide + FamilySpace.S2 : 0);
        var line = Figure(said, y, room, width - (2 * side), side, wide, place);
        return line with
        {
            Name = new(said.Name, FamilyType.Body, new GraphBox(side, y + Title, room, lines * Body), lines),
            Join = joinWide > 0 ? new GraphBox(width - side - joinWide, y + CardForms.Middle(Title + Body, joinHigh), joinWide, joinHigh) : default,
            Run = running ? new GraphBox(side, low ? height - CardForms.Of(7) : y + Title + (lines * Body) + FamilySpace.S1, width - (2 * side), FamilyShape.Track) : default,
        };
    }

    /// <summary>The figure at <paramref name="y"/> and, on its base line, the longest way to say its time that fits whole beside it.</summary>
    private static MeetingPlan Figure(MeetingSaid said, double y, double room, double most, double side, Func<string, TypeStep, double> wide, bool place = false)
    {
        var when = Math.Min(wide(said.When, FamilyType.Title), Math.Min(room, most));
        var from = side + when + Apart;
        var mark = said.Stale && when + Apart + FamilyShape.Icon <= room;
        var left = room - when - Apart - (mark ? FamilyShape.Icon + FamilySpace.S1 : 0);
        var span = (place ? Lines(said) : said.Spans).FirstOrDefault(t => wide(t, FamilyType.Caption) <= left);

        // Caption's base line on the Title's: the line boxes differ by 12, their descents by 3.
        var top = y + CardForms.Of(9);
        return new MeetingPlan
        {
            When = new(said.When, FamilyType.Title, new GraphBox(side, y, when, Title)),
            Stale = mark ? new GraphBox(from, top, FamilyShape.Icon, FamilyShape.Icon) : default,
            Span = span is null ? default : new(span, FamilyType.Caption, new GraphBox(from + (mark ? FamilyShape.Icon + FamilySpace.S1 : 0), top, wide(span, FamilyType.Caption), Caption)),
        };
    }

    /// <summary>
    /// [S-21905] The meetings after it in what is left under the card's own parts, in rows <paramref name="row"/> high: none in less than one, their
    /// heading only from <paramref name="headed"/>. A tile, whose rows of facts these are, has them with their heading or not at all.
    /// </summary>
    private static MeetingPlan After(MeetingPlan plan, MeetingSaid said, GraphBox left, double foot, double height, double row, double headed)
    {
        var shown = said.Then && left.Height >= (left.Width < Block ? headed : row + Clear);
        return plan with
        {
            Item = new GraphBox(0, 0, left.Width, shown || plan.Track.Width > 0 ? foot : height),
            Then = shown ? left : default,
            ThenHead = shown && left.Height >= headed,
            ThenRow = row,
        };
    }

    /// <summary>The first of <paramref name="ways"/> that fits <paramref name="box"/> whole, else the shortest, cut.</summary>
    private static MeetingText First(IReadOnlyList<string> ways, TypeStep step, Func<string, TypeStep, double> wide, GraphBox box)
        => ways.Count == 0 ? default : new(ways.FirstOrDefault(t => wide(t, step) <= box.Width) ?? ways[^1], step, box);

    /// <summary>How many lines <paramref name="text"/> folds into, <paramref name="most"/> at most: what follows it stands under its last.</summary>
    private static int Folds(string text, TypeStep step, Func<string, TypeStep, double> wide, double room, int most)
    {
        var (lines, line) = (1, string.Empty);
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (wide(longer, step) <= room)
            {
                line = longer;
                continue;
            }

            // A word wider than the line is broken over as many as it needs.
            lines += (line.Length == 0 ? 0 : 1) + (int)Math.Floor(wide(word, step) / Math.Max(1, room));
            line = word;
            if (lines >= most)
            {
                return most;
            }
        }

        return lines;
    }

    private static GraphBox Past(GraphBox box, bool mark)
        => mark ? box with { X = box.X + FamilyShape.Icon + FamilySpace.S1, Width = box.Width - FamilyShape.Icon - FamilySpace.S1 } : box;
}
