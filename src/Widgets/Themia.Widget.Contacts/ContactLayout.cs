using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.Contacts;

/// <summary>[S-23671] What stands at a place of the Contact's body.</summary>
public enum ContactSlot
{
    /// <summary>Who they are, where no title bar says it.</summary>
    Name,

    /// <summary>Their job and company, where no title bar says it.</summary>
    Role,

    /// <summary>A way to reach them, pressed anywhere on it.</summary>
    Tile,

    /// <summary>A sentence in the middle: what the card waits for, or that there is no way to reach them.</summary>
    Say,

    /// <summary>What a click on the least card does, as its icon.</summary>
    Glyph,
}

/// <summary>[S-23671] One part of the body: its box in whole DIPs, and what it says and how.</summary>
public sealed record ContactSpot(ContactSlot Slot, GraphBox Box)
{
    /// <summary>A text's words; a tile's number, address or verb, its lines apart, empty for its icon alone.</summary>
    public string Text { get; init; } = string.Empty;

    public TypeStep Step { get; init; } = FamilyType.Body;

    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    public ContactWay? Way { get; init; }

    public string Glyph { get; init; } = string.Empty;

    /// <summary>At its box's end.</summary>
    public bool AtEnd { get; init; }

    /// <summary>In its box's middle; a tile's icon over its words.</summary>
    public bool Middle { get; init; }

    /// <summary>What a tile keeps before its icon.</summary>
    public double Pad { get; init; }
}

/// <summary>
/// [S-23670] [S-23671] The Contact by the system widgets' rules, without a picture (owner, 2026-12-25: "for the contact widget i would like you do
/// design one without the initials / profile image"): the title bar says who they are and what they do, the body is the two ways to reach them as tiles
/// that fill it. Without a title bar the name is the body's first line. A larger card says no more, at the same text sizes. Pure.
/// </summary>
public static class ContactLayout
{
    /// <summary>A new card under its title bar: the two tiles, one line high each.</summary>
    public static readonly WidgetSizing Natural = WidgetSizing.Of(300, 100);

    private const double Gap = FamilySpace.S2, Icon = FamilyShape.Icon, IconGap = FamilySpace.S3;

    /// <summary>The least a tile is high with words on one line, and with its icon alone.</summary>
    private static double Line => CardForms.Of(28);

    private const double Bare = 24;

    /// <summary>[S-20827] What the mark of a failed sync takes of the card's end without a title bar; nothing on the least card, which has no mark.</summary>
    public static double MarkRoom(double width) => width >= 56 ? Icon + 2 : 0;

    /// <summary>What the title bar asks before it stands: under it the tiles have a line.</summary>
    public static HeadItem Least(double width, double height)
        => new(width >= CardForms.Of(100) && height >= CardForms.Of(90) ? 0 : double.PositiveInfinity, 0, Own: true);

    /// <summary>The body's parts in <paramref name="room"/>, from the body's own top left, texts measured by <paramref name="measure"/>; <paramref name="mark"/>: what the mark in the card's corner takes of its first line's end.</summary>
    public static IReadOnlyList<ContactSpot> Fit(ContactFacts facts, MeterRoom room, Func<string, TypeStep, double> measure, double mark = 0)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(measure);
        var pen = new Pen(facts, room, measure, mark);
        pen.Draw();
        return pen.Spots;
    }

    private sealed class Pen
    {
        private readonly ContactFacts _facts;
        private readonly Func<string, TypeStep, double> _measure;
        private readonly MeterRoom _room;
        private readonly double _side, _end, _w, _h;

        /// <summary>The first line's width: beside it stands the mark in the corner, under it the tiles have it all.</summary>
        private readonly double _line;

        public Pen(ContactFacts facts, MeterRoom room, Func<string, TypeStep, double> measure, double mark)
        {
            (_facts, _room, _measure) = (facts, room, measure);
            (_side, _end) = MeterLayout.Edge(room);
            _side = room.Edgeless ? 0 : _side;
            (_w, _h) = (Math.Floor(room.Width - (2 * _side)), Math.Floor(room.Height - room.Bar - (2 * _end)));
            _line = _w - mark;
        }

        public List<ContactSpot> Spots { get; } = [];

        private static double High(TypeStep step) => Math.Ceiling(step.LineHeight);

        private static TypeStep Strong => FamilyType.BodyStrong;

        private static TypeStep Small => FamilyType.Caption with { SemiBold = true };

        private bool Fits(string text, TypeStep step, double width) => Math.Ceiling(_measure(text, step)) <= width;

        public void Draw()
        {
            if (_w <= 0 || _h <= 0)
            {
                return;
            }

            if (_facts.Why is { } why)
            {
                Say(why);
                return;
            }

            var named = High(Strong) + Gap;
            if (_room.Bar > 0)
            {
                if (_facts.Ways.Count == 0)
                {
                    Say(ContactsStr.Contacts_NoWays.Text());
                }
                else
                {
                    Tiles(0, _h);
                }
            }
            else if (_facts.Ways.Count > 0 && _w >= Bare && _h >= named + Line)
            {
                Named();
                Tiles(named, _h - named);
            }
            else if (_facts.Ways.Count == 0 && _w >= CardForms.Of(100) && _h >= named + High(FamilyType.Caption))
            {
                Named();
                Say(ContactsStr.Contacts_NoWays.Text(), named);
            }
            else
            {
                Low();
            }
        }

        // ---- the name ------------------------------------------------------------------------------------

        /// <summary>The body's first line: the name, their role at its end where it is whole beside it.</summary>
        private void Named()
        {
            var name = Math.Ceiling(_measure(_facts.Name, Strong));
            if (_facts.Roles.FirstOrDefault(r => Fits(r, FamilyType.Caption, _line - name - FamilySpace.ColumnGap)) is { } role)
            {
                var wide = Math.Ceiling(_measure(role, FamilyType.Caption));
                Text(ContactSlot.Role, _line - wide, (High(Strong) - High(FamilyType.Caption)) / 2, wide, FamilyType.Caption, role, ColourRole.TextSecondary, end: true);
                Text(ContactSlot.Name, 0, 0, _line - wide - FamilySpace.ColumnGap, Strong, _facts.Name);
                return;
            }

            var (said, step) = Called(_line);
            Text(ContactSlot.Name, 0, (High(Strong) - High(step)) / 2, _line, step, said);
        }

        /// <summary>What they are called in <paramref name="room"/>: the whole name, else the first, each a step smaller before it gives way; from 160 wide the whole name is cut instead.</summary>
        private (string Said, TypeStep Step) Called(double room)
        {
            foreach (var name in room >= CardForms.Of(160) ? [_facts.Name] : new[] { _facts.Name, _facts.First })
            {
                foreach (var step in new[] { Strong, Small })
                {
                    if (Fits(name, step, room))
                    {
                        return (name, step);
                    }
                }
            }

            return room >= CardForms.Of(160) ? (_facts.Name, Strong) : (_facts.First, Small);
        }

        /// <summary>A card too low for a line of tiles: the name over their role, the two tiles at the end where the text keeps its room; the least card a word or an icon.</summary>
        private void Low()
        {
            IReadOnlyList<ContactWay> ways = _facts.Ways;
            var role = High(Strong) + High(FamilyType.Caption) <= _h ? _facts.Roles : [];
            var side = Math.Min(_h, CardForms.Of(36));
            double Taken(double tile) => ways.Count * (tile + Gap);

            // Beside the whole name the tiles say the number and the address, where all of it is whole.
            var words = Math.Max(Math.Ceiling(_measure(_facts.Name, Strong)), role.Count == 0 ? 0 : Math.Ceiling(_measure(role[0], FamilyType.Caption)));
            var full = ways.Count == 0 ? 0 : ways.Max(w => Math.Ceiling(_measure(w.Value, FamilyType.Body))) + (2 * FamilySpace.S3) + Icon + IconGap;
            var tile = ways.Count == 0 || _h < CardForms.Of(20) ? 0
                : side >= Line && _line - Taken(full) >= Math.Max(words, CardForms.Of(120)) + FamilySpace.S4 ? full
                : _line - Taken(side) >= CardForms.Of(80) ? side : 0;
            var room = tile > 0 ? _line - Taken(tile) : _line;
            for (var i = 0; tile > 0 && i < ways.Count; i++)
            {
                var box = Box(_line - ((ways.Count - i) * tile) - ((ways.Count - i - 1) * Gap), (_h - side) / 2, tile, side);
                Spots.Add(Tile(ways[i], box, tile == full ? ways[i].Value : string.Empty, FamilyType.Body, tile != full, FamilySpace.S3));
            }

            var (said, step) = Called(room);
            if (!Fits(said, step, room) && room < CardForms.Of(80) || _h < High(step))
            {
                Least(said, step);
                return;
            }

            var under = role.FirstOrDefault(r => Fits(r, FamilyType.Caption, room));
            var y = (_h - High(step) - (under is null ? 0 : High(FamilyType.Caption))) / 2;
            Text(ContactSlot.Name, 0, y, room, step, said, middle: tile == 0 && under is null && _w < CardForms.Of(80));
            if (under is not null)
            {
                Text(ContactSlot.Role, 0, y + High(step), room, FamilyType.Caption, under, ColourRole.TextSecondary);
            }
        }

        /// <summary>No name is whole within the margins: over them where it is whole there, else the icon of what a click does, "--" with nothing to do.</summary>
        private void Least(string said, TypeStep step)
        {
            var way = _facts.Email is { Works: true } mail ? mail : _facts.Phone is { Works: true } phone ? phone : null;
            var (wide, high) = (_room.Width, _room.Height - _room.Bar);
            var whole = Fits(said, step, wide - (2 * FamilySpace.S1)) && high >= High(FamilyType.Caption);
            if (way is null || whole || _w >= CardForms.Of(80))
            {
                said = whole || _w >= CardForms.Of(80) ? said : MessageLayout.Unsaid;
                var line = Math.Min(high, High(step));
                Spots.Add(new ContactSpot(ContactSlot.Name, new GraphBox(1, Math.Floor((high - line) / 2), Math.Max(1, Math.Floor(wide - 2)), line)) { Text = said, Step = step, Middle = true });
                return;
            }

            var size = Math.Max(1, Math.Min(Icon, Math.Floor(Math.Min(wide, high)) - (2 * FamilySpace.S1)));
            Spots.Add(new ContactSpot(ContactSlot.Glyph, new GraphBox(Math.Floor((wide - size) / 2), Math.Floor((high - size) / 2), size, size)) { Way = way, Glyph = Mark(way) });
        }

        // ---- the tiles -----------------------------------------------------------------------------------

        /// <summary>
        /// [S-23671] The ways to reach them over the whole of what is left: one over the other, on a flat card beside each other. All of them say the same
        /// thing the same way: the number and the address whole, else what a press does, else the icon alone; only an address too long for its tile says what a press does beside a whole number.
        /// </summary>
        private void Tiles(double y, double high)
        {
            IReadOnlyList<ContactWay> ways = _facts.Ways;
            string[] values = [.. ways.Select(w => w.Value)], verbs = [.. ways.Select(Verb)];
            var n = ways.Count;
            (double W, double H) over = (_w, Math.Floor((high - ((n - 1) * Gap)) / n)), beside = (Math.Floor((_w - ((n - 1) * Gap)) / n), Math.Floor(high));
            var pad = _w < CardForms.Of(100) ? FamilySpace.S2 : FamilySpace.S3;

            // One of the two too long for any of it (an address) gives way by itself: the number beside it stays.
            string[] mixed = [.. ways.Select(w => Fits(w.Value, FamilyType.Body, over.W - (2 * pad) - Icon - IconGap) ? w.Value : Verb(w))];
            var flat = n > 1 && _w >= 4 * high;
            if (!(flat && Row(beside, values, FamilyType.Body)) && !Row(over, values, FamilyType.Body) && !Row(beside, values, FamilyType.Body)
                && !Row(over, values, FamilyType.Caption) && !Row(beside, values, FamilyType.Caption) && !Stack(over, values)
                && (mixed.SequenceEqual(verbs) || !Row(over, mixed, FamilyType.Body)) && !(high <= 2 * beside.W && Stack(beside, verbs)) && !Stack(over, verbs) && !Row(over, verbs, FamilyType.Body) && !Row(beside, verbs, FamilyType.Body))
            {
                Lay(beside.W >= Bare && (beside.H <= 2 * beside.W || over.H < Bare) ? beside : over, [.. ways.Select(_ => string.Empty)], FamilyType.Caption, middle: true);
            }

            bool Row((double W, double H) tile, string[] words, TypeStep step)
            {
                var fits = tile.H >= Line && words.All(t => Fits(t, step, tile.W - (2 * pad) - Icon - IconGap));
                if (fits)
                {
                    Lay(tile, words, step, middle: false);
                }

                return fits;
            }

            bool Stack((double W, double H) tile, string[] words)
            {
                var room = tile.W - (2 * FamilySpace.S1);
                string?[] said = [.. words.Select(t => Fits(t, FamilyType.Caption, room) ? t : Halve(t, room))];
                var lines = said.Any(t => t?.Contains('\n', StringComparison.Ordinal) == true) ? 2 : 1;
                var fits = tile.H >= Icon + FamilySpace.S1 + (lines * High(FamilyType.Caption)) + (2 * FamilySpace.S2) && said.All(t => t is not null);
                if (fits)
                {
                    Lay(tile, said!, FamilyType.Caption, middle: true);
                }

                return fits;
            }

            void Lay((double W, double H) tile, string[] words, TypeStep step, bool middle)
            {
                var across = n > 1 && tile == beside;
                for (var i = 0; i < n; i++)
                {
                    // The last one ends on the margin whatever the halving left over.
                    var at = i == n - 1 ? (across ? _w - tile.W : high - tile.H) : i * ((across ? tile.W : tile.H) + Gap);
                    Spots.Add(Tile(ways[i], Box(across ? at : 0, y + (across ? 0 : at), tile.W, tile.H), words[i], step, middle, pad));
                }
            }
        }

        private static ContactSpot Tile(ContactWay way, GraphBox box, string words, TypeStep step, bool middle, double pad)
            => new(ContactSlot.Tile, box) { Way = way, Glyph = Mark(way), Text = words, Step = step, Middle = middle, Pad = middle ? 0 : pad };

        private static string Mark(ContactWay way) => way.Kind == ContactLinkKind.Call ? Glyphs.Call : Glyphs.Mail;

        private static string Verb(ContactWay way) => way.Kind == ContactLinkKind.Call ? Str.CtxMenu_Call.Text() : ContactsStr.Contacts_Write.Text();

        /// <summary>A number or an address on two lines, broken after a blank or its "@" where the longer one is shortest; null where that is not whole in <paramref name="room"/> either.</summary>
        private string? Halve(string value, double room)
        {
            string? best = null;
            var least = room;
            for (var i = 1; i < value.Length; i++)
            {
                var (first, rest) = (value[..i].TrimEnd(), value[i..]);
                var longer = Math.Ceiling(Math.Max(_measure(first, FamilyType.Caption), _measure(rest, FamilyType.Caption)));
                if (value[i - 1] is ' ' or '@' && longer <= least)
                {
                    (best, least) = ($"{first}\n{rest}", longer);
                }
            }

            return best;
        }

        // ---- parts ---------------------------------------------------------------------------------------

        private void Say(string what, double top = 0)
        {
            var line = Math.Min(_h, High(FamilyType.Caption));
            Text(ContactSlot.Say, 0, top + ((_h - top - line) / 2), _w, FamilyType.Caption, what, ColourRole.TextSecondary, middle: true);
        }

        private void Text(ContactSlot slot, double x, double y, double width, TypeStep step, string text, ColourRole role = ColourRole.TextPrimary, bool end = false, bool middle = false)
            => Spots.Add(new ContactSpot(slot, Box(x, y, width, Math.Min(_h, High(step)))) { Text = text, Step = step, Role = role, AtEnd = end, Middle = middle });

        private GraphBox Box(double x, double y, double width, double height) => new(_side + Math.Floor(x), _end + Math.Max(0, Math.Floor(y)), Math.Max(1, Math.Floor(width)), Math.Floor(height));
    }
}
