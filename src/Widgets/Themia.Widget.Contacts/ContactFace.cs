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

    /// <summary>[S-16973] No one to show: "--" and why (WR-10).</summary>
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

    /// <summary>[S-21665] Under 54 high and 200 wide: their name in a word, the longest that is whole; their initials where none is.</summary>
    private static void Word(CardFace face, ContactFacts facts, double width, double height, bool bare)
    {
        var strong = height < CardForms.Row ? CardFace.CaptionStrong : FamilyType.BodyStrong;
        var middle = width < CardForms.Of(80);
        var side = middle || bare ? 0 : FamilySpace.S2;
        var room = width - (2 * (middle ? 2 : side));
        var step = FamilyType.Caption;
        string? said = null;
        foreach (var name in new[] { facts.Name, facts.First }.Where(_ => width >= CardForms.Of(40)))
        {
            if (said is null && Step(face, name, strong, room) is { } whole)
            {
                (said, step) = (name, whole);
            }
        }

        said ??= facts.Initials.Length > 0 ? facts.Initials : facts.Name;
        face.Text(side, CardForms.Middle(height, CardFace.Line(step)), width - (2 * side), said, step, align: middle ? CardAlign.Middle : CardAlign.Start);
    }

    /// <summary>[S-21665] One line from 200 wide: their name, their number and the two buttons at the end.</summary>
    private static void Line(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var strip = height < CardForms.Row;
        var step = strip ? CardFace.CaptionStrong : FamilyType.BodyStrong;
        var end = width - side;
        if (!strip)
        {
            end = Squares(face, facts, end, CardForms.Middle(height, Square));
        }

        step = Step(face, facts.Name, step, end - side) ?? step;
        var name = face.Wide(facts.Name, step);
        var reach = facts.Why ?? facts.Reach;
        var wide = face.Wide(reach, FamilyType.Caption);
        if (wide > 0 && side + name + FamilySpace.ColumnGap + wide <= end)
        {
            face.Text(end - wide, CardForms.Middle(height, Caption), wide, reach, FamilyType.Caption, ColourRole.TextSecondary, CardAlign.End);
        }

        face.Text(side, CardForms.Middle(height, CardFace.Line(step)), Math.Min(name, end - side), facts.Name, step);
    }

    /// <summary>[S-21665] Under 110 wide: their picture over their name, their first name where it is not whole.</summary>
    private static void Stamp(CardFace face, ContactFacts facts, double width, double height)
    {
        var y = Math.Min(CardForms.Middle(height, Picture + FamilySpace.S1 + Caption), FamilySpace.S3);
        Disc(face, facts, CardForms.Middle(width, Picture), y);
        var room = width - (2 * FamilySpace.S1);
        var said = new[] { facts.Name, facts.First }.FirstOrDefault(n => face.Fits(n, FamilyType.Caption, room))
            ?? (facts.Initials.Length == 0 ? facts.First : facts.Initials);
        face.Text(FamilySpace.S1, y + Picture + FamilySpace.S1, room, said, FamilyType.Caption, align: CardAlign.Middle);
    }

    /// <summary>[S-21665] The natural card and every one as low: their picture, three lines beside it, the two buttons at the end from 200 wide.</summary>
    private static void Strip(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        var end = width - side;
        if (width >= CardForms.Of(200))
        {
            end = Squares(face, facts, end, CardForms.Middle(height, Square));
        }

        // A card too narrow for both keeps the whole name, not the picture.
        var mark = facts.Stale ? FamilyShape.Icon + FamilySpace.S2 : 0;
        var pictured = Step(face, facts.Name, FamilyType.BodyStrong, end - side - Beside - mark) is not null
            || Step(face, facts.Name, FamilyType.BodyStrong, end - side - mark) is null;
        if (pictured)
        {
            Disc(face, facts, side, CardForms.Middle(height, Picture));
        }

        var x = side + (pictured ? Beside : 0);
        var room = end - x;
        List<string> under = facts.Why is { } why ? [why] : [.. new[] { Role(face, facts, room), facts.Reach }.Where(t => t.Length > 0)];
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
        var y = FamilySpace.S3;
        var room = width - (2 * side);
        Name(face, facts, side, y, room, FamilyType.BodyStrong);
        y += Body;
        var foot = height - FamilySpace.S3 - FamilyShape.Button;
        if (facts.Why is { } why)
        {
            Says(face, why, side, y, room, height - FamilySpace.S3 - y);
            return;
        }

        var buttons = facts.Call is not null || facts.Write is not null;
        var till = (buttons ? foot : height) - FamilySpace.S2;
        foreach (var line in new[] { facts.Job.Length > 0 ? facts.Job : facts.Company, facts.Reach }.Where(l => l.Length > 0))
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
            face.Text(side, y + CardForms.Middle(line, Caption), end - side, facts.Reach, FamilyType.Caption);
        }
    }

    // ---- the card ---------------------------------------------------------------------------------------

    /// <summary>A row of the card: its label, what it draws right of it, how high it is, how high at its fullest and whether that comes before the further rows.</summary>
    private sealed record Row(string Label, double Height, Action<double, double, double, bool> Draw, double Full = 0, bool Early = false);

    /// <summary>
    /// [S-21666] From 280 by 130: the head, then a row for every way to reach them and for what the desktop holds about them. A row that does not
    /// stand whole is not drawn; the first number, the first address, the meeting (then its place) and the last mail come before the account and every other number and address.
    /// From 560 wide with a meeting or a mail those two take the right half.
    /// </summary>
    private static void Card(CardFace face, ContactFacts facts, double width, double height, double side)
    {
        List<Row> about = [];
        if (facts.Meeting is { } meeting)
        {
            about.Add(new(ContactsStr.Contacts_Row_Meeting.Text(), CardForms.Row, (x, y, end, full) => Meeting(face, meeting, x, y + CardForms.Middle(CardForms.Row, Body), end, full), CardForms.Of(50), Early: true));
        }

        if (facts.Mail is { } mail)
        {
            about.Add(new(ContactsStr.Contacts_Row_Mail.Text(), CardForms.Row, (x, y, end, full) => Mail(face, mail, x, y + CardForms.Middle(CardForms.Row, Body), end, full), CardForms.Of(mail.Preview.Length > 0 ? 60 : 30)));
        }

        Row Way(ContactWay way, string label) => new(label, CardForms.Row, (x, y, end, _) =>
        {
            if (way.Works)
            {
                end -= Square;
                face.Add(Small(way, end, y + CardForms.Middle(CardForms.Row, Square)));
                end -= FamilySpace.ColumnGap;
            }

            Value(face, way.Value, x, y, end - x);
        });
        var phone = Strings.Get(Strings.Current, Str.Contacts_Col_Phone);
        var email = Strings.Get(Strings.Current, Str.Contacts_Col_Email);
        List<Row> phones = [.. facts.Phones.Select((w, i) => Way(w, i == 0 ? phone : string.Empty))];
        List<Row> emails = [.. facts.Emails.Select((w, i) => Way(w, i == 0 ? email : string.Empty))];
        List<Row> account = facts.Account.Length == 0 ? [] : [new(ContactsStr.Contacts_Row_Account.Text(), CardForms.Row,
            (x, y, end, _) => face.Text(x, y + CardForms.Middle(CardForms.Row, Caption), end - x, facts.Account, FamilyType.Caption, ColourRole.TextSecondary))];

        var halves = width >= CardForms.Of(560) && about.Count > 0;
        var half = halves ? Math.Floor(width / 2) : width;

        // Two halves keep their distance on a transparent card too, whose sides have none ([S-21000]).
        var between = halves ? FamilySpace.Inset : side;
        var label = phones.Concat(emails).Concat(account).Concat(about).Select(r => face.Wide(r.Label, FamilyType.Caption)).DefaultIfEmpty(0).Max();
        label = Math.Max(CardForms.Of(LabelLeast), label);

        // The head: its text 12 from the card's top edge, its picture on that text's middle.
        var title = CardFace.Line(FamilyType.Title);
        var x = side + Picture + FamilySpace.S3;
        var room = half - between - x;
        Disc(face, facts, side, FamilySpace.S3 + CardForms.Middle(title + Caption, Picture));
        var step = face.Fits(facts.Name, FamilyType.Title, room - (facts.Stale ? FamilyShape.Icon + FamilySpace.S2 : 0)) ? FamilyType.Title : FamilyType.BodyStrong;
        Name(face, facts, x, FamilySpace.S3 + (title - CardFace.Line(step)), room, step);
        if (facts.Why is { } why)
        {
            Says(face, why, x, FamilySpace.S3 + title, room, height - FamilySpace.S3 - title - FamilySpace.S3);
            return;
        }

        face.Text(x, FamilySpace.S3 + title, room, Role(face, facts, room), FamilyType.Caption, ColourRole.TextSecondary);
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
    /// The rows that stand whole from <paramref name="top"/> on, taken in one order until the next has no room: <paramref name="first"/>, the fullest of
    /// those that need it early, <paramref name="more"/>, then the other fullest; drawn in the order of <paramref name="shown"/>.
    /// </summary>
    private static void Rows(CardFace face, IReadOnlyList<Row> first, IReadOnlyList<Row> more, IReadOnlyList<Row> shown, double x, double end, double top, double height, double label)
    {
        var left = height - top;
        var taken = new HashSet<Row>(ReferenceEqualityComparer.Instance);
        var fuller = new HashSet<Row>(ReferenceEqualityComparer.Instance);
        IEnumerable<(Row Row, bool Full)> order =
        [
            .. first.Select(r => (r, false)), .. first.Where(r => r.Early).Select(r => (r, true)),
            .. more.Select(r => (r, false)), .. first.Where(r => !r.Early && r.Full > r.Height).Select(r => (r, true)),
        ];
        foreach (var (row, full) in order)
        {
            var needs = full ? row.Full - row.Height : row.Height;
            if (needs > left)
            {
                break;
            }

            (full ? fuller : taken).Add(row);
            left -= needs;
        }

        var y = top;
        foreach (var row in shown.Where(taken.Contains))
        {
            var most = fuller.Contains(row);
            face.Text(x, y + CardForms.Middle(CardForms.Row, Caption), label, row.Label, FamilyType.Caption, ColourRole.TextSecondary);
            row.Draw(x + label + FamilySpace.ColumnGap, y, end, most);
            y += most ? row.Full : row.Height;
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

        face.Text(x, y + Body, width - side - x, facts.Job.Length > 0 ? facts.Job : facts.Company, FamilyType.Caption, ColourRole.TextSecondary);
        y += Body + Caption + FamilySpace.S3;
        if (facts.Call is not null || facts.Write is not null)
        {
            y += Wide(face, facts, side, y, room, worded: true) + FamilySpace.S3 + FamilySpace.S1;
        }

        var block = Caption + Body + FamilySpace.S2;
        List<(string Label, double Height, Action<double>? Draw)> blocks = [];
        void Block(string label, string value)
        {
            // One too long for the card is not drawn, but keeps its room at the foot: a wider card that has it loses nothing after it.
            if (value.Length > 0)
            {
                Action<double>? draw = face.Fits(value, FamilyType.Caption, room) ? at => Value(face, value, side, at - CardForms.Middle(CardForms.Row, Body), room) : null;
                blocks.Add((label, block, draw));
            }
        }

        var phone = Strings.Get(Strings.Current, Str.Contacts_Col_Phone);
        var email = Strings.Get(Strings.Current, Str.Contacts_Col_Email);
        Block(phone, facts.Phones.Count > 0 ? facts.Phones[0].Value : string.Empty);
        Block(email, facts.Emails.Count > 0 ? facts.Emails[0].Value : string.Empty);
        if (facts.Meeting is { } meeting)
        {
            blocks.Add((ContactsStr.Contacts_Row_NextMeeting.Text(), block + Caption, at => Meeting(face, meeting, side, at, side + room, full: true)));
        }

        if (facts.Mail is { } mail)
        {
            blocks.Add((ContactsStr.Contacts_Row_MailAgo.Format(("age", mail.Age)), block, at => face.Text(side, at, room, mail.Subject, FamilyType.Body)));
        }

        Block(ContactsStr.Contacts_Row_Company.Text(), facts.Job.Length > 0 ? facts.Company : string.Empty);
        Block(ContactsStr.Contacts_Row_Account.Text(), facts.Account);
        foreach (var way in facts.Phones.Skip(1))
        {
            Block(phone, way.Value);
        }

        foreach (var way in facts.Emails.Skip(1))
        {
            Block(email, way.Value);
        }

        var left = height - y;
        foreach (var (label, high, draw) in blocks)
        {
            // The gap after the last one may reach the card's edge.
            left -= high;
            if (left < 0)
            {
                break;
            }

            if (draw is null)
            {
                continue;
            }

            face.Text(side, y, room, label, FamilyType.Caption, ColourRole.TextSecondary);
            draw(y + Caption);
            y += high;
        }
    }

    // ---- parts ------------------------------------------------------------------------------------------

    private static void Meeting(CardFace face, ContactMeeting meeting, double x, double y, double end, bool full)
    {
        // One line: its name, and how long until at the end, which stays whole. Two: its name over when and where.
        if (!full)
        {
            Told(face, meeting.Subject, meeting.In, x, y, end);
            return;
        }

        face.Text(x, y, end - x, meeting.Subject, FamilyType.Body);
        var where = meeting.Place.Length > 0 ? meeting.When + ScheduleWords.Dot + meeting.Place : meeting.When;
        var says = new[] { where, meeting.When }.FirstOrDefault(w => face.Fits(w, FamilyType.Caption, end - x)) ?? meeting.Clock;
        face.Text(x, y + Body, end - x, says, FamilyType.Caption, ColourRole.TextSecondary);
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
            face.Add(new CardGlyph(new GraphBox(x + wide + FamilySpace.S2, y + CardForms.Middle(line, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon), Glyphs.Warning, ColourRole.Caution));
        }
    }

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
