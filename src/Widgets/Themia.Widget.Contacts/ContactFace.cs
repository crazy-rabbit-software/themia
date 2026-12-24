using System.Globalization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Contacts;

/// <summary>[S-21663] A way to reach a person: a number or an address, and whether the button beside it can use it.</summary>
/// <param name="Key">What its button does: <c>call:0</c>, <c>mail:0</c>, the first of each their own (<see cref="ContactFacts.Link"/>).</param>
public sealed record ContactWay(ContactLinkKind Kind, string Value, string Key, bool Works);

/// <summary>[S-21663] What the card says of the person, in words, before any size is known.</summary>
/// <param name="Why">Why there is no one ("No contacts found."); null with a person.</param>
/// <param name="Account">The account they are from; empty unless several are connected.</param>
public sealed record ContactFacts(string Name, string Job, string Company, IReadOnlyList<ContactWay> Phones, IReadOnlyList<ContactWay> Emails, string Account = "", string? Why = null)
{
    /// <summary>What is held could not be read again.</summary>
    public bool Stale { get; init; }

    public ContactMeeting? Meeting { get; init; }

    public ContactMail? Mail { get; init; }

    /// <summary>The first word of the name.</summary>
    public string First => Name.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries) is [var first, ..] ? first : Name;

    public string Initials => Why is null ? Formatting.Monogram(Name) : string.Empty;

    /// <summary>"Design lead · Lumen Labs"; the company leaves whole.</summary>
    public string Role => Job.Length > 0 && Company.Length > 0 ? $"{Job} · {Company}" : Job.Length > 0 ? Job : Company;

    /// <summary>[S-21663] <paramref name="person"/> in words, every number and address of theirs.</summary>
    public static ContactFacts Of(Contact person, string account = "")
    {
        ArgumentNullException.ThrowIfNull(person);
        static IReadOnlyList<ContactWay> Ways(ContactLinkKind kind, string key, IEnumerable<string?> values)
            => [.. values.Where(v => !string.IsNullOrWhiteSpace(v)).Select((v, i) => new ContactWay(kind, v!.Trim(), $"{key}:{i}", ContactLinks.Build(kind, v) is not null))];
        return new ContactFacts(
            person.Name.Trim(),
            person.JobTitle?.Trim() ?? string.Empty,
            person.Company?.Trim() ?? string.Empty,
            Ways(ContactLinkKind.Call, "call", [person.Phone, .. person.OtherPhones]),
            Ways(ContactLinkKind.Email, "mail", [person.Email, .. person.OtherEmails]),
            account);
    }

    /// <summary>[S-16973] Whether the one picked is in none of the address books any more: every source answered and none holds them.</summary>
    public static bool Gone(KitScreenKind screen, bool failed, string picked, bool found)
        => screen is KitScreenKind.Items or KitScreenKind.Empty && !failed && picked.Length > 0 && !found;

    /// <summary>[S-16973] No one to show yet: "--" and why (WR-10).</summary>
    public static ContactFacts Nobody(string why) => new("--", string.Empty, string.Empty, [], [], Why: why);

    /// <summary>What the button <paramref name="key"/> opens; null for none.</summary>
    public (ContactLinkKind Kind, string Value)? Link(string key)
        => Phones.Concat(Emails).FirstOrDefault(w => w.Works && w.Key == key) is { } way ? (way.Kind, way.Value) : null;

    /// <summary>The first number that can be called.</summary>
    public ContactWay? Call => Phones.FirstOrDefault(w => w.Works);

    /// <summary>The first address that can be written to.</summary>
    public ContactWay? Write => Emails.FirstOrDefault(w => w.Works);

    /// <summary>What stands for them in one line: their number, else their address.</summary>
    public string Reach => Phones.Count > 0 ? Phones[0].Value : Emails.Count > 0 ? Emails[0].Value : string.Empty;
}

/// <summary>
/// [S-21664] The one rule of the Contact's card: for its box, which parts of the person stand, where and on which step. One design; the box alone
/// chooses its form. Pure.
/// </summary>
public static class ContactFace
{
    private const double Picture = FamilyShape.IconLarge;

    /// <summary>Where the text beside the picture starts.</summary>
    private const double Beside = Picture + FamilySpace.S2;

    private const double Square = FamilyShape.SmallButton;

    /// <summary>[S-21665] From where a low card has the room of a number beside the picture, and from where of the two buttons as well.</summary>
    private const double Pictured = 180, Buttoned = 240;

    /// <summary>[S-21665] From where one line has their number beside a name of some length, and from where the two buttons as well; the least such a name keeps.</summary>
    private const double Numbered = 240, LineButtoned = 300, NameLeast = 96;

    /// <summary>[S-21666] From where the card has two halves: each as wide as what it says needs.</summary>
    private const double Halved = 700;

    /// <summary>[S-21665] From where a card that could not be read again has the room of its mark, and the side of the desktop's least card.</summary>
    private const double MarkFrom = 60, LeastCard = 20;

    /// <summary>The least the rows' label column is wide.</summary>
    private const double LabelLeast = 52;

    private static double Caption => CardFace.Line(FamilyType.Caption);

    private static double Body => CardFace.Line(FamilyType.Body);

    /// <summary>The parts of <paramref name="facts"/> in a card <paramref name="width"/> by <paramref name="height"/>, texts measured by <paramref name="wide"/>.</summary>
    public static IReadOnlyList<CardPart> Fit(ContactFacts facts, double width, double height, bool bare, Func<string, TypeStep, double> wide)
    {
        ArgumentNullException.ThrowIfNull(facts);
        var face = new CardFace(wide);
        var side = CardForms.Side(bare);
        if (height < CardForms.Of(54) || width < CardForms.Of(40))
        {
            if (width < CardForms.Of(200))
            {
                Word(face, facts, width, height, bare);
            }
            else
            {
                Line(face, facts, width, height, side);
            }
        }
        else if (width < CardForms.Of(110))
        {
            Stamp(face, facts, width, height);
        }
        else if (height < CardForms.Of(100))
        {
            Strip(face, facts, width, height, side);
        }
        else if (width < CardForms.Of(200) && height < CardForms.Of(200))
        {
            Tile(face, facts, width, height, side);
        }
        else if (width < CardForms.Of(280) && height >= CardForms.Of(200))
        {
            Narrow(face, facts, width, height, side);
        }
        else if (width < CardForms.Of(280) || height < CardForms.Of(130))
        {
            Low(face, facts, width, height, side);
        }
        else
        {
            Card(face, facts, width, height, side);
        }

        return face.Parts;
    }

    // ---- small ------------------------------------------------------------------------------------------

    /// <summary>
    /// [S-21665] Under 54 high and 200 wide: their name in a word, the longest that is whole; else their initials with the least inset at each side,
    /// down to the least type; else the person's glyph. The mark of a card that could not be read again stands after it.
    /// </summary>
    private static void Word(CardFace face, ContactFacts facts, double width, double height, bool bare)
    {
        var strong = height < CardForms.Row ? CardFace.CaptionStrong : FamilyType.BodyStrong;
        var middle = width < CardForms.Of(80);
        var side = middle || bare ? 0 : width < CardForms.Narrow ? FamilySpace.S2 : FamilySpace.Inset;
        var mark = Marked(facts, width) ? FamilyShape.Icon + FamilySpace.S1 : 0;
        var room = width - (2 * (middle ? FamilySpace.LeastInset : side)) - mark;
        var step = FamilyType.Caption;
        string? said = null;
        foreach (var name in new[] { facts.Name, facts.First }.Where(_ => width >= CardForms.Of(40)))
        {
            if (said is null && Step(face, name, strong, room) is { } whole)
            {
                (said, step) = (name, whole);
            }
        }

        // The least card of the desktop is under 20 here only where a widget's scale draws it larger: its lengths go with it, so it looks alike at every scale.
        var share = Math.Min(1, Math.Min(width, height) / LeastCard);
        if (said is null)
        {
            var initials = facts.Why is null ? facts.Initials : facts.Name;
            var least = PressMeasures.StepOf(PressStep.Least);
            var within = width - (2 * Math.Max(side, FamilySpace.S1 * share)) - mark;
            foreach (var small in new[] { FamilyType.Caption, least with { FontSize = least.FontSize * share } })
            {
                if (said is null && initials.Length > 0 && face.Fits(initials, small, within))
                {
                    (said, step) = (initials, small);
                }
            }
        }

        var glyph = ScaleFloor.Glyph * share;
        var wide = said is null ? glyph : face.Wide(said, step);
        var x = !middle ? side : share < 1 ? (width - wide - mark) / 2 : CardForms.Middle(width, wide + mark);
        if (said is null)
        {
            face.Add(new CardGlyph(new GraphBox(x, share < 1 ? (height - glyph) / 2 : CardForms.Middle(height, glyph), glyph, glyph), Glyphs.Contact, Said(facts, width)));
        }
        else
        {
            face.Text(x, CardForms.Middle(height, CardFace.Line(step)), wide, said, step, Said(facts, width));
        }

        if (mark > 0)
        {
            Mark(face, x + wide + FamilySpace.S1, CardForms.Middle(height, FamilyShape.Icon));
        }
    }

    /// <summary>[S-21665] One line from 200 wide: their name, from 240 their number, from 300 the two buttons at the end. A long name is cut, the parts beside it stay.</summary>
    private static void Line(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var strip = height < CardForms.Row;
        var step = strip ? CardFace.CaptionStrong : FamilyType.BodyStrong;
        var end = width - side;
        if (!strip && width >= CardForms.Of(LineButtoned))
        {
            end = Squares(face, facts, end, CardForms.Middle(height, Square));
        }

        var reach = facts.Why ?? facts.Reach;
        var wide = face.Wide(reach, FamilyType.Caption);
        if (wide > 0 && width >= CardForms.Of(Numbered) && side + CardForms.Of(NameLeast) + FamilySpace.ColumnGap + wide <= end)
        {
            face.Text(end - wide, CardForms.Middle(height, Caption), wide, reach, FamilyType.Caption, ColourRole.TextSecondary, CardAlign.End);
            end -= wide + FamilySpace.ColumnGap;
        }

        Name(face, facts, side, CardForms.Middle(height, CardFace.Line(step)), end - side, step);
    }

    /// <summary>[S-21665] Under 110 wide: their picture over their name, their first name where it is not whole.</summary>
    private static void Stamp(CardFace face, ContactFacts facts, double width, double height)
    {
        var y = Math.Min(CardForms.Middle(height, Picture + FamilySpace.S1 + Caption), FamilySpace.S3);
        Disc(face, facts, CardForms.Middle(width, Picture), y);
        var mark = Marked(facts, width) ? FamilyShape.Icon + FamilySpace.S1 : 0;
        var room = width - (2 * FamilySpace.S1) - mark;
        var said = face.Fits(facts.Name, FamilyType.Caption, room) ? facts.Name : facts.First;
        y += Picture + FamilySpace.S1;
        if (mark == 0)
        {
            face.Text(FamilySpace.S1, y, room, said, FamilyType.Caption, Said(facts, width), CardAlign.Middle);
            return;
        }

        var wide = Math.Min(face.Wide(said, FamilyType.Caption), room);
        var x = CardForms.Middle(width, wide + mark);
        face.Text(x, y, wide, said, FamilyType.Caption);
        Mark(face, x + wide + FamilySpace.S1, y + CardForms.Middle(Caption, FamilyShape.Icon));
    }

    /// <summary>
    /// [S-21665] The natural card and every one as low: name, job and number, their picture before them from 180 wide and the two buttons at the end from
    /// 240: by the card's width alone, so a long name is cut and moves nothing. A number is whole or not there.
    /// </summary>
    private static void Strip(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var end = width - side;
        if (width >= CardForms.Of(Buttoned))
        {
            end = Squares(face, facts, end, CardForms.Middle(height, Square));
        }

        var pictured = width >= CardForms.Of(Pictured);
        if (pictured)
        {
            Disc(face, facts, side, CardForms.Middle(height, Picture));
        }

        var x = side + (pictured ? Beside : 0);
        var room = end - x;
        List<string> under = facts.Why is { } why ? [why] : [.. new[] { width < CardForms.Of(Buttoned) ? Job(facts) : Role(face, facts, room), Reach(face, facts, room) }.Where(t => t.Length > 0)];
        var y = CardForms.Middle(height, Body + (under.Count * Caption));
        Name(face, facts, x, y, room, FamilyType.BodyStrong);
        y += Body;
        foreach (var line in under)
        {
            face.Text(x, y, room, line, FamilyType.Caption, ColourRole.TextSecondary);
            y += Caption;
        }
    }

    /// <summary>[S-21665] From 110 by 100: their name and their job over two equal buttons, their number between where there is room.</summary>
    private static void Tile(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        // From 120 wide a number has its room: under 120 high its line stands closer to the edges, so the taller card keeps what the lower one says.
        var tight = height < CardForms.Of(120) && width >= CardForms.Of(120);
        var edge = tight ? FamilySpace.S2 : FamilySpace.S3;
        var y = edge;
        var room = width - (2 * side);
        Name(face, facts, side, y, room, FamilyType.BodyStrong);
        y += Body;
        var foot = height - edge - FamilyShape.Button;
        if (facts.Why is { } why)
        {
            Says(face, why, side, y, room, height - FamilySpace.S3 - y);
            return;
        }

        var buttons = facts.Call is not null || facts.Write is not null;
        var till = (buttons ? foot : height) - (tight ? FamilySpace.S1 : FamilySpace.S2);
        foreach (var line in new[] { Job(facts), facts.Reach }.Where(l => l.Length > 0))
        {
            if (y + Caption <= till && (line != facts.Reach || face.Fits(line, FamilyType.Caption, room)))
            {
                face.Text(side, y, room, line, FamilyType.Caption, ColourRole.TextSecondary);
                y += Caption;
            }
        }

        // The buttons follow the text at the gap: the room left over is at the foot.
        Wide(face, facts, side, Math.Min(foot, y + FamilySpace.S3), room, worded: false);
    }

    /// <summary>[S-21665] From 200 by 100, and up to 280 by 200: picture, name and job, then a line for their number and one for their address where both stand.</summary>
    private static void Low(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var y = FamilySpace.S3;
        var x = side + Beside;
        Disc(face, facts, side, y + CardForms.Middle(Body + Caption, Picture));
        var room = width - side - x;
        Name(face, facts, x, y, room, FamilyType.BodyStrong);
        if (facts.Why is { } why)
        {
            Says(face, why, x, y + Body, room, height - FamilySpace.S3 - y - Body);
            return;
        }

        face.Text(x, y + Body, room, Role(face, facts, room), FamilyType.Caption, ColourRole.TextSecondary);
        y += Body + Caption + FamilySpace.S1;
        List<ContactWay> ways = [.. facts.Phones.Take(1), .. facts.Emails.Take(1)];
        var row = CardForms.Row;
        if (ways.Count > 1 && y + (2 * row) + FamilySpace.S1 <= height)
        {
            foreach (var way in ways)
            {
                var end = width - side;
                if (way.Works)
                {
                    end -= Square;
                    face.Add(Small(way, end, y + CardForms.Middle(row, Square)));
                    end -= FamilySpace.ColumnGap;
                }

                face.Text(side, y + CardForms.Middle(row, Caption), end - side, way.Value, FamilyType.Caption);
                y += row;
            }

            return;
        }

        y += FamilySpace.S2;
        var line = Math.Max(FamilyShape.Button, Caption);
        if (y + line <= height)
        {
            var end = Squares(face, facts, width - side, y + CardForms.Middle(line, Square));
            face.Text(side, y + CardForms.Middle(line, Caption), end - side, Reach(face, facts, end - side), FamilyType.Caption);
        }
    }

    // ---- the card ---------------------------------------------------------------------------------------

    /// <summary>A row of the card: its label, what it draws right of it (with how many of its further lines), the heights those add one after another, where what it draws ends with so many of them, and whether they come before the further rows.</summary>
    private sealed record Row(string Label, Action<double, double, double, int> Draw, IReadOnlyList<double> More, Func<int, double> End, bool Early = false)
    {
        public double Height(int lines) => CardForms.Row + More.Take(lines).Sum();
    }

    /// <summary>
    /// [S-21666] From 280 by 130: the head, then a row for every way to reach them and for what the desktop holds about them. A row that does not
    /// stand whole is not drawn; the first number, the first address, the meeting (then its place) and the last mail come before the account and every other number and address.
    /// From 700 wide with a meeting or a mail those two take the right half.
    /// </summary>
    private static void Card(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var phone = Strings.Get(Strings.Current, Str.Contacts_Col_Phone);
        var email = Strings.Get(Strings.Current, Str.Contacts_Col_Email);
        var (said, wrote, from) = (ContactsStr.Contacts_Row_Meeting.Text(), ContactsStr.Contacts_Row_Mail.Text(), ContactsStr.Contacts_Row_Account.Text());
        var firm = ContactsStr.Contacts_Row_Company.Text();
        var halves = width >= CardForms.Of(Halved) && (facts.Meeting is not null || facts.Mail is not null);
        var half = halves ? Math.Floor(width / 2) : width;

        // Two halves keep their distance on a transparent card too, whose sides have none ([S-21000]).
        var between = halves ? FamilySpace.Inset : side;

        // The head: its text 12 from the card's top edge, its picture on that text's middle. A company it has no room for is a row.
        var title = CardFace.Line(FamilyType.Title);
        var x = side + Picture + FamilySpace.S3;
        var room = half - between - x;
        var role = Role(face, facts, room);
        var apart = role != facts.Role;
        string[] labels = [facts.Phones.Count > 0 ? phone : "", facts.Emails.Count > 0 ? email : "", facts.Account.Length > 0 ? from : "", apart ? firm : "", facts.Meeting is null ? "" : said, facts.Mail is null ? "" : wrote];
        var label = Math.Max(CardForms.Of(LabelLeast), labels.Max(l => face.Wide(l, FamilyType.Caption)));

        var line = CardForms.Middle(CardForms.Row, Body) + Body;
        List<Row> about = [];
        if (facts.Meeting is { } meeting)
        {
            var column = width - side - (halves ? half + between : side) - label - FamilySpace.ColumnGap;
            double[] under = Placed(face, meeting, column) ? [CardForms.Of(20), Caption] : [CardForms.Of(20)];
            about.Add(new(said, (x, y, end, lines) => Meeting(face, meeting, x, y + CardForms.Middle(CardForms.Row, Body), end, lines), under, lines => line + (lines * Caption), Early: true));
        }

        if (facts.Mail is { } mail)
        {
            about.Add(new(wrote, (x, y, end, lines) => Mail(face, mail, x, y + CardForms.Middle(CardForms.Row, Body), end, lines > 0), mail.Preview.Length > 0 ? [CardForms.Of(30)] : [], lines => line + (2 * lines * Caption)));
        }

        Row Way(ContactWay way, string label) => new(label, (x, y, end, _) =>
        {
            if (way.Works)
            {
                end -= Square;
                face.Add(Small(way, end, y + CardForms.Middle(CardForms.Row, Square)));
                end -= FamilySpace.ColumnGap;
            }

            Value(face, way.Value, x, y, end - x);
        }, [], _ => way.Works ? CardForms.Middle(CardForms.Row, Square) + Square : line);
        List<Row> phones = [.. facts.Phones.Select((w, i) => Way(w, i == 0 ? phone : string.Empty))];
        List<Row> emails = [.. facts.Emails.Select((w, i) => Way(w, i == 0 ? email : string.Empty))];
        Row Quiet(string label, string value) => new(label, (x, y, end, _) => face.Text(x, y + CardForms.Middle(CardForms.Row, Caption), end - x, value, FamilyType.Caption, ColourRole.TextSecondary), [], _ => line);
        List<Row> account = [];
        if (apart)
        {
            account.Add(Quiet(firm, facts.Company));
        }

        if (facts.Account.Length > 0)
        {
            account.Add(Quiet(from, facts.Account));
        }

        Disc(face, facts, side, FamilySpace.S3 + CardForms.Middle(title + Caption, Picture));
        var step = face.Fits(facts.Name, FamilyType.Title, room - (facts.Stale ? FamilyShape.Icon + FamilySpace.S2 : 0)) ? FamilyType.Title : FamilyType.BodyStrong;
        Name(face, facts, x, FamilySpace.S3 + (title - CardFace.Line(step)), room, step);
        if (facts.Why is { } why)
        {
            Says(face, why, x, FamilySpace.S3 + title, room, height - FamilySpace.S3 - title - FamilySpace.S3);
            return;
        }

        face.Text(x, FamilySpace.S3 + title, room, role, FamilyType.Caption, ColourRole.TextSecondary);
        var top = FamilySpace.S3 + title + Caption + FamilySpace.S1;

        List<Row> first = [.. phones.Take(1), .. emails.Take(1), .. halves ? [] : about];
        List<Row> more = [.. account, .. phones.Skip(1), .. emails.Skip(1)];
        List<Row> shown = [.. phones, .. emails, .. account, .. halves ? [] : about];
        Rows(face, first, more, shown, side, half - between, top, height, label);
        if (halves)
        {
            Rows(face, about, [], about, half + between, width - side, FamilySpace.S2, height, label);
        }
    }

    /// <summary>
    /// The rows that stand whole from <paramref name="top"/> to the card's inset at its foot, taken in one order until the next has no room: <paramref name="first"/>, the fullest of
    /// those that need it early, <paramref name="more"/>, then the other fullest; drawn in the order of <paramref name="shown"/>.
    /// </summary>
    private static void Rows(CardFace face, IReadOnlyList<Row> first, IReadOnlyList<Row> more, IReadOnlyList<Row> shown, double x, double end, double top, double height, double label)
    {
        var taken = new Dictionary<Row, int>(ReferenceEqualityComparer.Instance);

        // Each row by itself is 0 further lines; then those it has, one after another.
        static IEnumerable<(Row Row, int Lines)> Further(IEnumerable<Row> rows) => rows.SelectMany(r => r.More.Select((_, i) => (r, i + 1)));
        IEnumerable<(Row Row, int Lines)> order =
        [
            .. first.Select(r => (r, 0)), .. Further(first.Where(r => r.Early)),
            .. more.Select(r => (r, 0)), .. Further(first.Where(r => !r.Early)),
        ];
        foreach (var (row, lines) in order)
        {
            var kept = new Dictionary<Row, int>(taken, ReferenceEqualityComparer.Instance) { [row] = lines };
            List<Row> stand = [.. shown.Where(kept.ContainsKey)];
            var last = stand[^1];
            if (top + stand.SkipLast(1).Sum(r => r.Height(kept[r])) + last.End(kept[last]) > height - FamilySpace.Inset)
            {
                break;
            }

            taken = kept;
        }

        var y = top;
        foreach (var row in shown.Where(taken.ContainsKey))
        {
            var most = taken[row];
            face.Text(x, y + CardForms.Middle(CardForms.Row, Caption), label, row.Label, FamilyType.Caption, ColourRole.TextSecondary);
            row.Draw(x + label + FamilySpace.ColumnGap, y, end, most);
            y += row.Height(most);
        }
    }

    /// <summary>[S-21666] Under 280 wide from 200 high: the head, two equal buttons in words, then a label over its value, one block after another.</summary>
    private static void Narrow(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var y = FamilySpace.S3;
        var room = width - (2 * side);
        var pictured = width >= CardForms.Of(160);
        var x = pictured ? side + Beside : side;
        if (pictured)
        {
            Disc(face, facts, side, y + CardForms.Middle(Body + Caption, Picture));
        }

        Name(face, facts, x, y, width - side - x, FamilyType.BodyStrong);
        if (facts.Why is { } why)
        {
            Says(face, why, x, y + Body, width - side - x, height - FamilySpace.S3 - y - Body);
            return;
        }

        var role = Role(face, facts, width - side - x);
        face.Text(x, y + Body, width - side - x, role, FamilyType.Caption, ColourRole.TextSecondary);
        y += Body + Caption + FamilySpace.S3;
        if (facts.Call is not null || facts.Write is not null)
        {
            y += Wide(face, facts, side, y, room, worded: true) + FamilySpace.S3 + FamilySpace.S1;
        }

        var block = Caption + Body + FamilySpace.S2;
        List<(string Label, string Age, double Height, Action<double> Draw)> blocks = [];
        void Block(string label, string value)
        {
            if (value.Length == 0)
            {
                return;
            }

            if (face.Fits(value, FamilyType.Caption, room))
            {
                blocks.Add((label, string.Empty, block, at => Value(face, value, side, at - CardForms.Middle(CardForms.Row, Body), room)));
            }
            else if (Halve(face, value, room) is { } parts)
            {
                // Too long for one line: whole on two.
                blocks.Add((label, string.Empty, block - Body + (2 * Caption), at =>
                {
                    face.Text(side, at, room, parts.First, FamilyType.Caption);
                    face.Text(side, at + Caption, room, parts.Second, FamilyType.Caption);
                }));
            }
        }

        var phone = Strings.Get(Strings.Current, Str.Contacts_Col_Phone);
        var email = Strings.Get(Strings.Current, Str.Contacts_Col_Email);
        Block(phone, facts.Phones.Count > 0 ? facts.Phones[0].Value : string.Empty);
        Block(email, facts.Emails.Count > 0 ? facts.Emails[0].Value : string.Empty);
        if (facts.Meeting is { } meeting)
        {
            var lines = Placed(face, meeting, room) ? 2 : 1;
            blocks.Add((ContactsStr.Contacts_Row_NextMeeting.Text(), string.Empty, block + (lines * Caption), at => Meeting(face, meeting, side, at, side + room, lines)));
        }

        if (facts.Mail is { } mail)
        {
            blocks.Add((ContactsStr.Contacts_Row_Mail.Text(), mail.Age, block, at => face.Text(side, at, room, mail.Subject, FamilyType.Body)));
        }

        Block(ContactsStr.Contacts_Row_Company.Text(), role == facts.Role ? string.Empty : facts.Company);
        Block(ContactsStr.Contacts_Row_Account.Text(), facts.Account);
        foreach (var way in facts.Phones.Skip(1))
        {
            Block(phone, way.Value);
        }

        foreach (var way in facts.Emails.Skip(1))
        {
            Block(email, way.Value);
        }

        // The gap after the last one is part of the inset at the card's foot.
        var left = height - (FamilySpace.Inset - FamilySpace.S2) - y;
        foreach (var (label, age, high, draw) in blocks)
        {
            left -= high;
            if (left < 0)
            {
                break;
            }

            var old = face.Wide(age, FamilyType.Caption);
            face.Text(side + room - old, y, old, age, FamilyType.Caption, ColourRole.TextSecondary, CardAlign.End);
            face.Text(side, y, room - (old > 0 ? old + FamilySpace.S2 : 0), label, FamilyType.Caption, ColourRole.TextSecondary);
            draw(y + Caption);
            y += high;
        }
    }

    // ---- parts ------------------------------------------------------------------------------------------

    /// <summary>Whether where it is needs a line of its own under when it is in <paramref name="room"/>.</summary>
    private static bool Placed(CardFace face, ContactMeeting meeting, double room)
        => meeting.Place.Length > 0 && !face.Fits(meeting.When + ScheduleWords.Dot + meeting.Place, FamilyType.Caption, room);

    /// <summary>The first thing a place names ("Room 4.12" of "Room 4.12 · Microsoft Teams"): what a line without the room for all of it says.</summary>
    private static string First(string place) => place.Split(['·', ',', ';'], 2, StringSplitOptions.TrimEntries)[0];

    /// <summary>A meeting on a line and <paramref name="lines"/> under it: its name with how long until it at the end, which stays whole; then its name over when and where, where on the last of three where both are not whole on one.</summary>
    private static void Meeting(CardFace face, ContactMeeting meeting, double x, double y, double end, int lines)
    {
        if (lines == 0)
        {
            Told(face, meeting.Subject, meeting.In, x, y, end);
            return;
        }

        face.Text(x, y, end - x, meeting.Subject, FamilyType.Body);
        var where = meeting.Place.Length > 0 ? meeting.When + ScheduleWords.Dot + meeting.Place : meeting.When;
        var apart = lines > 1;
        var says = new[] { where, meeting.When + ScheduleWords.Dot + First(meeting.Place), meeting.When }.Skip(apart ? 2 : 0).FirstOrDefault(w => face.Fits(w, FamilyType.Caption, end - x)) ?? meeting.Clock;
        face.Text(x, y + Body, end - x, says, FamilyType.Caption, ColourRole.TextSecondary);
        if (apart)
        {
            face.Text(x, y + Body + Caption, end - x, meeting.Place, FamilyType.Caption, ColourRole.TextSecondary);
        }
    }

    /// <summary>A name on a line, the only part of it that is ever cut, and the time it is about at the end.</summary>
    private static void Told(CardFace face, string name, string time, double x, double y, double end)
    {
        var wide = face.Wide(time, FamilyType.Caption);
        face.Text(end - wide, y + CardForms.Middle(Body, Caption), wide, time, FamilyType.Caption, ColourRole.TextSecondary, CardAlign.End);
        face.Text(x, y, end - x - (wide > 0 ? wide + FamilySpace.ColumnGap : 0), name, FamilyType.Body);
    }

    private static void Mail(CardFace face, ContactMail mail, double x, double y, double end, bool full)
    {
        Told(face, mail.Subject, mail.Age, x, y, end);
        if (full && mail.Preview.Length > 0)
        {
            face.Add(new CardText(new GraphBox(x, y + Body, end - x, 2 * Caption), [new CardRun(mail.Preview, FamilyType.Caption, ColourRole.TextSecondary)], Lines: 2));
        }
    }

    /// <summary>A value on a row at <paramref name="y"/>: Body, Caption where it is not whole on that.</summary>
    private static void Value(CardFace face, string value, double x, double y, double room)
    {
        var step = face.Fits(value, FamilyType.Body, room) ? FamilyType.Body : FamilyType.Caption;
        face.Text(x, y + CardForms.Middle(CardForms.Row, CardFace.Line(step)), room, value, step);
    }

    /// <summary>A number or an address on two lines, broken after a blank or its "@" where the longer one is shortest; null where that is not whole in <paramref name="room"/> either.</summary>
    private static (string First, string Second)? Halve(CardFace face, string value, double room)
    {
        (string First, string Second)? best = null;
        var least = room;
        for (var i = 1; i < value.Length; i++)
        {
            var (first, rest) = (value[..i].TrimEnd(), value[i..]);
            var longer = Math.Max(face.Wide(first, FamilyType.Caption), face.Wide(rest, FamilyType.Caption));
            if (value[i - 1] is ' ' or '@' && longer <= least)
            {
                (best, least) = ((first, rest), longer);
            }
        }

        return best;
    }

    /// <summary>What stands for them in one line, where it is whole: a number or an address is never cut.</summary>
    private static string Reach(CardFace face, ContactFacts facts, double room) => face.Fits(facts.Reach, FamilyType.Caption, room) ? facts.Reach : string.Empty;

    private static void Disc(CardFace face, ContactFacts facts, double x, double y)
        => face.Add(new CardDisc(new GraphBox(x, y, Picture, Picture), facts.Initials, Glyphs.Contact));

    /// <summary>The step <paramref name="name"/> is whole on in <paramref name="room"/>: the one asked for, else Caption in the strong weight; null for neither.</summary>
    private static TypeStep? Step(CardFace face, string name, TypeStep step, double room)
        => face.Fits(name, step, room) ? step : face.Fits(name, CardFace.CaptionStrong, room) ? CardFace.CaptionStrong : null;

    /// <summary>Their name, and after it the mark of a card whose contacts could not be read again.</summary>
    private static void Name(CardFace face, ContactFacts facts, double x, double y, double room, TypeStep step)
    {
        var left = room - (facts.Stale ? FamilyShape.Icon + FamilySpace.S2 : 0);
        var line = CardFace.Line(step);
        step = Step(face, facts.Name, step, left) ?? step;
        var wide = Math.Min(face.Wide(facts.Name, step), left);
        face.Text(x, y + CardForms.Middle(line, CardFace.Line(step)), wide, facts.Name, step);
        if (facts.Stale)
        {
            Mark(face, x + wide + FamilySpace.S2, y + CardForms.Middle(line, FamilyShape.Icon));
        }
    }

    /// <summary>[S-21665] Whether the mark of a card that could not be read again stands on it: it does from 60 wide.</summary>
    private static bool Marked(ContactFacts facts, double width) => facts.Stale && width >= CardForms.Of(MarkFrom);

    /// <summary>What a small card says them in: dimmed where they could not be read again and the mark has no room.</summary>
    private static ColourRole Said(ContactFacts facts, double width) => facts.Stale && !Marked(facts, width) ? ColourRole.TextSecondary : ColourRole.TextPrimary;

    private static void Mark(CardFace face, double x, double y) => face.Add(new CardGlyph(new GraphBox(x, y, FamilyShape.Icon, FamilyShape.Icon), Glyphs.Warning, ColourRole.Caution));

    /// <summary>Their job; without one their company.</summary>
    private static string Job(ContactFacts facts) => facts.Job.Length > 0 ? facts.Job : facts.Company;

    /// <summary>Their job and company; the job alone where both are not whole.</summary>
    private static string Role(CardFace face, ContactFacts facts, double room)
        => face.Fits(facts.Role, FamilyType.Caption, room) || facts.Job.Length == 0 ? facts.Role : facts.Job;

    /// <summary>Why there is no one, on as many lines as it needs and there are.</summary>
    private static void Says(CardFace face, string why, double x, double y, double room, double height)
    {
        var needs = face.Fits(why, FamilyType.Caption, room) ? 1 : Math.Ceiling(face.Wide(why, FamilyType.Caption) / (room * 0.8));
        var lines = (int)Math.Min(needs, Math.Max(1, Math.Floor(height / Caption)));
        face.Add(new CardText(new GraphBox(x, y, room, lines * Caption), [new CardRun(why, FamilyType.Caption, ColourRole.TextSecondary)], Lines: lines, Cut: needs > lines));
    }

    private static CardButton Small(ContactWay way, double x, double y) => new(new GraphBox(x, y, Square, Square), way.Key, Glyph(way), Label(way));

    private static string Glyph(ContactWay way) => way.Kind == ContactLinkKind.Call ? Glyphs.Call : Glyphs.Mail;

    private static string Label(ContactWay way) => way.Kind == ContactLinkKind.Call ? ContactsStr.CtxMenu_Call.Text() : ContactsStr.CtxMenu_SendEmail.Text();

    /// <summary>[S-21663] The two squares ending at <paramref name="end"/>, call before write, one absent where its fact is; returns where the text before them ends.</summary>
    private static double Squares(CardFace face, ContactFacts facts, double end, double y)
    {
        var drawn = false;
        foreach (var way in new[] { facts.Write, facts.Call }.OfType<ContactWay>())
        {
            end -= Square + (drawn ? FamilySpace.S2 : 0);
            face.Add(Small(way, end, y));
            drawn = true;
        }

        return drawn ? end - FamilySpace.ColumnGap : end;
    }

    /// <summary>
    /// [S-21663] The same two as wide as each other over <paramref name="room"/>; in words (<paramref name="worded"/>) one under the other where both
    /// words are not whole side by side, so a card that grows never goes back to the marks. Returns how high they stand.
    /// </summary>
    private static double Wide(CardFace face, ContactFacts facts, double x, double y, double room, bool worded)
    {
        ContactWay[] ways = [.. new[] { facts.Call, facts.Write }.OfType<ContactWay>()];
        if (ways.Length == 0)
        {
            return 0;
        }

        var wide = Math.Floor((room - ((ways.Length - 1) * FamilySpace.S2)) / ways.Length);
        string Word(ContactWay way) => way.Kind == ContactLinkKind.Call ? ContactsStr.CtxMenu_Call.Text() : ContactsStr.Contacts_Write.Text();
        var words = worded && ways.All(w => face.Fits(Word(w), FamilyType.Body, wide - (2 * FamilySpace.S1)));
        if (worded && !words && ways.All(w => face.Fits(Word(w), FamilyType.Body, room - (2 * FamilySpace.S1))))
        {
            for (var i = 0; i < ways.Length; i++)
            {
                face.Add(new CardButton(new GraphBox(x, y + (i * (FamilyShape.Button + FamilySpace.S2)), room, FamilyShape.Button), ways[i].Key, Glyph(ways[i]), Word(ways[i]), true));
            }

            return (ways.Length * (FamilyShape.Button + FamilySpace.S2)) - FamilySpace.S2;
        }

        for (var i = 0; i < ways.Length; i++)
        {
            // The last one ends on the inset whatever the halving left over.
            var left = i == ways.Length - 1 ? x + room - wide : x;
            face.Add(new CardButton(new GraphBox(left, y, wide, FamilyShape.Button), ways[i].Key, Glyph(ways[i]), words ? Word(ways[i]) : Label(ways[i]), words));
        }

        return FamilyShape.Button;
    }
}
