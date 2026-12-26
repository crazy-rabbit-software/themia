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
    /// [S-16972] What the people of a list have between them: an item's lines are laid by it and the width, never by what one person lacks, so a line says one
    /// thing all the way down.
    /// </summary>
    /// <param name="Number">The longest number, whose room every number's place is held to; empty: nobody has one.</param>
    public sealed record Common(string Number, bool Work, bool Company, bool Mail)
    {
        public static Common Of(IReadOnlyCollection<Contact> people)
        {
            ArgumentNullException.ThrowIfNull(people);
            return new Common(
                people.Select(p => p.Phone?.Trim() ?? string.Empty).MaxBy(n => n.Length) ?? string.Empty,
                people.Any(p => !string.IsNullOrWhiteSpace(p.JobTitle) || !string.IsNullOrWhiteSpace(p.Company)),
                people.Any(p => !string.IsNullOrWhiteSpace(p.Company)),
                people.Any(p => !string.IsNullOrWhiteSpace(p.Email)));
        }
    }

    /// <summary>
    /// [S-16972] A person as an item of the list, saying what the config's item size, cell or table has room for (the scheme of 2026-12-23; owner: "for the
    /// contact ones for example there is just not enough information density in them"): their number at the end of line 1 in every size;
    /// Compact their company behind the name; Dense their address under it, from <see cref="WorkFrom"/> at the right of their job and company;
    /// Regular job and company, then the address. Where the widest number leaves no room for a name (under 270 or so) it stands under it. What a person lacks
    /// is no line of theirs: no word of another kind stands in for it.
    /// </summary>
    /// <param name="list">What the list's people have; null: this person alone.</param>
    public static Item Item(Contact contact, IItemListLayout config, Common? list = null)
    {
        ArgumentNullException.ThrowIfNull(contact);
        ArgumentNullException.ThrowIfNull(config);
        var all = Shown(list ?? Common.Of([contact]), config);
        var hidden = config.HiddenParts;
        var item = Item(contact);
        var job = all.Work ? ItemFact.Of(contact.JobTitle) : null;
        var company = all.Work ? ItemFact.Of(contact.Company) : null;
        var work = all.Work ? ItemFact.Join(contact.JobTitle, contact.Company) : null;
        var mail = all.Mail ? ItemFact.Of(contact.Email) : null;
        var phone = Phone(contact, all);

        // [S-21604] A cell: whom they are with, else what they do; the largest says both and how to reach them, an address whole or not at all.
        var address = mail is null ? null : mail with { Uncut = true };
        ItemFact?[] facts = config.IconSize == DesktopIconSize.Large ? [job, company, phone, address] : [company, job, phone, address];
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
                Second = all.Mail
                    ? new ItemLine(work, mail) { LeftFrom = all.Work ? WorkFrom : double.PositiveInfinity }
                    : Place(work, all.Work),
                Slim = new ItemLines { SaysEnd = true, Second = all.Number.Length > 0 ? Place(phone, true) : all.Mail ? Place(mail, true) : Place(work, all.Work) },
            },
            _ => new ItemLines
            {
                Lead = ItemLeadKind.Person,
                Second = Place(work, all.Work),
                Third = Place(mail, all.Mail),
                Slim = new ItemLines
                {
                    SaysEnd = true,
                    Second = Place(all.Company ? company : job, all.Work),
                    Third = all.Number.Length > 0 ? Place(phone, true) : Place(mail, all.Mail),
                },
            },
        };

        static ItemLine? Place(ItemFact? fact, bool said) => said ? new ItemLine(fact) : null;
    }

    /// <summary>What of <paramref name="list"/> the user has not left out.</summary>
    private static Common Shown(Common list, IItemListLayout config)
    {
        var work = !config.HiddenParts.Contains(ItemPart.Subtitle);
        return new Common(
            config.HiddenParts.Contains(ItemPart.End) ? string.Empty : list.Number,
            work && list.Work,
            work && list.Company,
            list.Mail && !config.HiddenParts.Contains(ItemPart.Note));
    }

    /// <summary>A number to call: never cut, its place held to the list's longest.</summary>
    private static ItemFact? Phone(Contact contact, Common list)
        => list.Number.Length > 0 && ItemFact.Of(contact.Phone) is { } number ? number with { Uncut = true, Hold = list.Number } : null;

    /// <summary>
    /// [S-16972] What a card too small for the list says (root [S-22110]): there is no count worth one, so the first person by what the list's
    /// items say, then the names after them; the monogram where no name fits.
    /// It says of them what the item of a list <paramref name="width"/> wide says, so a higher card never says less.
    /// </summary>
    public static ListFace Face(IReadOnlyList<Contact> people, IItemListLayout config, double width, ItemMeasure measure)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(config);
        var density = ItemDensities.Of(config.Arrangement);
        var list = Common.Of(people);
        return new ListFace
        {
            First = people.Count == 0 ? null : First(people[0], Shown(list, config)),
            Others = [.. people.Skip(1).Select(p => p.Name)],

            // The next people are names, as close as a Compact list's: one stands under the first in every type and item size.
            Row = ItemLayout.RowNatural(ItemDensity.Compact),
            Glyph = Glyphs.Contact,
            Across = config.Arrangement == ItemStyle.RowList,
        };

        ListFaceItem First(Contact person, Common shown)
        {
            var item = Item(person, config, list);
            var lines = item.Lines!;
            var ends = shown.Number.Length == 0 ? 0 : measure.Wide(shown.Number, FamilyType.Caption);
            var narrow = ItemRows.IsNarrow(config.HiddenParts.Contains(ItemPart.Lead) ? lines with { Lead = ItemLeadKind.None } : lines, density, width, ends);
            var words = new ListFaceItem(person.Name)
            {
                Short = [person.Name.Split(' ')[0], Formatting.Monogram(person.Name)],
                Lead = narrow || config.HiddenParts.Contains(ItemPart.Lead) ? ItemLeadKind.None : ItemLeadKind.Person,
            };
            var phone = Phone(person, shown);
            return config.Arrangement switch
            {
                // A cell says its first fact; a Small one below its picture and a picture alone say none, nor a number.
                ItemStyle.Grid or ItemStyle.RowList => words with
                {
                    Second = config.IconLayout == DesktopIconLayout.IconOnly || (config.IconLayout == DesktopIconLayout.Below && config.IconSize == DesktopIconSize.Small) ? null : item.Facts?.FirstOrDefault(),
                },
                ItemStyle.Table or ItemStyle.ColumnList => words with { Lead = ItemLeadKind.None, End = narrow ? null : phone },
                _ => words with { End = narrow ? null : phone, Second = Under(narrow ? lines.Slim! : lines) },
            };
        }

        // One line of the list's under the name: what every width of it says.
        static ItemFact? Under(ItemLines lines) => lines.Second is not { } line ? null : line.Right ?? line.Left.FirstOrDefault();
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

    /// <summary>[S-21614] What a name keeps in a table before its number stands beside it: most stand whole, and a card 240 wide has both.</summary>
    private const double NameLeast = 88;

    /// <summary>[S-24470] What the numbers' column is as wide as, whoever is listed: a number with its country, area and extension, grouped.</summary>
    private const string WidestNumber = "+88 888 888 88 88";

    /// <summary>
    /// [S-21606] What a table can say of a person, in the order it matters: the name, the number, whom they are with, the address, what they do. The company and
    /// the role are the one part the user leaves out. The company, the address and the role are cut where they are longer ([S-24470]).
    /// </summary>
    public static IReadOnlyList<ItemField> Fields(Locale locale) =>
    [
        new(ItemPart.Title) { Least = NameLeast },
        new(ItemPart.End, Right: true) { Others = [WidestNumber] },
        new(ItemPart.Subtitle, 0, ContactsStr.Contacts_Part_Company.Text(locale)) { Least = 72 },
        new(ItemPart.Note) { Least = 120 },
        new(ItemPart.Subtitle, 1, ContactsStr.Contacts_Part_Role.Text(locale)) { Least = 72 },
    ];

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
