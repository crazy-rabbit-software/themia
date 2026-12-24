using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Widget.Contacts;

/// <summary>
/// [S-16972] [S-16973] The people on the item base (owner, 2026-11-23: "same should be done for email and contacts too"): a person
/// as an item, their monogram the lead ([S-586]), their name, their role under it, their address the note, their number at
/// the end. Pure.
/// </summary>
public static class ContactItems
{
    /// <summary>[S-16972] The parts a person has, in their own order.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Lead, ItemPart.Title, ItemPart.Subtitle, ItemPart.Note, ItemPart.End];

    /// <summary>
    /// [S-16972] A person as an item: their monogram (the people glyph where they have no name), their name, their role ("Engineer
    /// · Contoso") under it, their address the note, their number at the end, everything they have in the tooltip.
    /// </summary>
    public static Item Item(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        var role = ContactRules.Role(contact);
        var tooltip = string.Join(Environment.NewLine, new[] { contact.Name, role, contact.Email, contact.Phone }.Where(t => !string.IsNullOrWhiteSpace(t)));
        return new Item(
            contact.Id,
            contact.Name,
            new ItemLead(Glyphs.Contact, Monogram: Formatting.Monogram(contact.Name)),
            role,
            string.IsNullOrWhiteSpace(contact.Phone) ? null : ItemEnd.Text(contact.Phone.Trim()),
            Note: contact.Email?.Trim() ?? string.Empty,
            Tooltip: tooltip);
    }

    /// <summary>
    /// [S-16972] A person as an item of the list, saying what the config's item size, cell or table has room for (the scheme of 2026-12-23; owner: "for the
    /// contact ones for example there is just not enough information density in them"): their number at the end of line 1 in every size;
    /// Compact their company behind the name; Dense their job and company, else the one that stands whole, else neither, with their address at the right;
    /// Regular their address on a line of its own. Where the widest number leaves no room for a name (under 270 or so) what is written or called stands under it.
    /// </summary>
    public static Item Item(Contact contact, IItemListLayout config)
    {
        ArgumentNullException.ThrowIfNull(contact);
        ArgumentNullException.ThrowIfNull(config);
        var hidden = config.HiddenParts;
        var item = Item(contact);
        var job = hidden.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(contact.JobTitle);
        var company = hidden.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(contact.Company);
        var mail = hidden.Contains(ItemPart.Note) ? null : ItemFact.Of(contact.Email);
        var phone = hidden.Contains(ItemPart.End) || ItemFact.Of(contact.Phone) is not { } number ? null : number with { Uncut = true };
        var both = job is null || company is null ? null : ItemFact.Join(job.Text, company.Text);
        ItemFact[] work = [.. new[] { both, company, job }.OfType<ItemFact>()];

        // Beside an address a company stands whole or not at all; alone on its line it is cut.
        ItemFact[] beside = mail is null ? work : [.. work.Select(w => w with { Uncut = true })];

        // [S-21604] A cell: whom they are with, else what they do; the largest says both and how to reach them.
        ItemFact?[] facts = config.IconSize == DesktopIconSize.Large ? [job, company, phone, mail] : [company, job, phone, mail];
        return item with
        {
            Lines = Lines(ItemDensities.Of(config.Arrangement)),
            Facts = [.. facts.OfType<ItemFact>()],
            Cells = config.Style == ItemStyle.Table ? [new ItemCell(contact.Company?.Trim() ?? string.Empty), new ItemCell(contact.JobTitle?.Trim() ?? string.Empty)] : [],
        };

        ItemLines Lines(ItemDensity density) => density switch
        {
            ItemDensity.Compact => new ItemLines { Lead = ItemLeadKind.Person, Also = company, AlsoFrom = CompanyFrom },
            ItemDensity.Dense => new ItemLines
            {
                Lead = ItemLeadKind.Person,
                Second = Line(new ItemLine(beside, mail)),
                Slim = new ItemLines { SaysEnd = true, Second = Line(new ItemLine(phone is null ? One(mail ?? company ?? job) : [phone, .. One(company ?? job)])) },
            },
            _ => new ItemLines
            {
                Lead = ItemLeadKind.Person,
                Second = Line(new ItemLine(work)),
                Third = Line(new ItemLine(mail)),
                Slim = new ItemLines { SaysEnd = true, Second = Line(new ItemLine(company ?? job)), Third = Line(new ItemLine(phone ?? mail)) },
            },
        };

        static ItemFact[] One(ItemFact? fact) => fact is null ? [] : [fact];
        static ItemLine? Line(ItemLine line) => line.IsEmpty ? null : line;
    }

    /// <summary>
    /// [S-16972] What a card too small for the list says (root [S-22110]): there is no count worth one, so the first person, whom they are with and their
    /// number, by what the list's items say, then the names after them; the monogram where no name fits.
    /// It says of them what the item of a list <paramref name="width"/> wide says, so a higher card never says less.
    /// </summary>
    public static ListFace Face(IReadOnlyList<Contact> people, IItemListLayout config, double width, ItemMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(config);
        var density = ItemDensities.Of(config.Arrangement);
        var ends = config.HiddenParts.Contains(ItemPart.End) ? 0 : people.Select(p => ItemRows.EndWide(Item(p).End, measure)).DefaultIfEmpty().Max();
        return new ListFace
        {
            First = people.Count == 0 ? null : First(people[0]),
            Others = [.. people.Skip(1).Select(p => p.Name)],
            Row = ItemLayout.RowNatural(density),
            Glyph = Glyphs.Contact,
        };

        ListFaceItem First(Contact person)
        {
            var lines = Item(person, config).Lines!;
            var narrow = ItemRows.IsNarrow(config.HiddenParts.Contains(ItemPart.Lead) ? lines with { Lead = ItemLeadKind.None } : lines, density, width, ends);
            var phone = config.HiddenParts.Contains(ItemPart.End) ? null : ItemFact.Of(person.Phone);
            var work = config.HiddenParts.Contains(ItemPart.Subtitle) ? null : ItemFact.Of(person.Company) ?? ItemFact.Of(person.JobTitle);

            // A narrow Dense item says the number under the name where it stands whole.
            var number = narrow && density == ItemDensity.Dense && phone is not null && measure.Of(phone, FamilyType.Caption) <= FamilySpace.Within(width);
            return new ListFaceItem(person.Name)
            {
                Short = [person.Name.Split(' ')[0], Formatting.Monogram(person.Name)],
                End = narrow ? null : phone,
                Second = density == ItemDensity.Compact ? null : number ? phone : work,
                Lead = narrow || density == ItemDensity.Compact || config.HiddenParts.Contains(ItemPart.Lead) ? ItemLeadKind.None : ItemLeadKind.Person,
            };
        }
    }

    /// <summary>The width a Compact item says the company from, beside a name and a number.</summary>
    private const double CompanyFrom = 380;

    /// <summary>[S-16972] From where a Dense item says the job and the company beside the address.</summary>
    private const double WorkFrom = 420;

    /// <summary>[S-16972] The least width of a column of people: where an item of <paramref name="density"/> says all it can (root [S-21600]).</summary>
    public static double ColumnLeast(ItemDensity density) => density switch
    {
        ItemDensity.Compact => CompanyFrom,
        ItemDensity.Dense => WorkFrom,
        _ => ItemLayout.ColumnLeast,
    };

    /// <summary>
    /// [S-21606] What a table can say of a person, in the order it matters: the name, how to reach them, whom they are with, what they do. The company and
    /// the role are the one part the user leaves out.
    /// </summary>
    public static IReadOnlyList<ItemField> Fields(Locale locale) =>
    [
        new(ItemPart.Title),
        new(ItemPart.End, Right: true),
        new(ItemPart.Note),
        new(ItemPart.Subtitle, 0, ContactsStr.Contacts_Part_Company.Text(locale)),
        new(ItemPart.Subtitle, 1, ContactsStr.Contacts_Part_Role.Text(locale)),
    ];

    /// <summary>[S-16973] A Contact whose person is no longer there, or not read yet: "--" and why (WR-10).</summary>
    public static Item Nobody(string why) => new(string.Empty, "--", new ItemLead(Glyphs.Contact), why, Tooltip: why, Muted: true);

    /// <summary>[S-16972] A person's words for their parts: Name, Role, Email, Phone.</summary>
    public static string PartName(ItemPart part, Locale locale) => part switch
    {
        ItemPart.Title => Strings.Get(locale, Str.Contacts_Col_Name),
        ItemPart.Subtitle => ContactsStr.Contacts_Part_Role.Text(locale),
        ItemPart.Note => Strings.Get(locale, Str.Contacts_Col_Email),
        ItemPart.End => Strings.Get(locale, Str.Contacts_Col_Phone),
        _ => Strings.Get(locale, Str.Items_Part_Lead),
    };
}

/// <summary>[S-16973] The people the contacts views read last (none in a render): what a Contact's page offers to pick from.</summary>
internal static class ContactsSeen
{
    private static IReadOnlyList<Contact> _last = [];

    public static IReadOnlyList<Contact> Last
    {
        get => Volatile.Read(ref _last);
        set => Volatile.Write(ref _last, value ?? []);
    }
}
