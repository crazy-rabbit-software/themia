using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Office;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Contacts;

namespace Themia.Core.Model;

/// <summary>
/// [S-580] [S-16972] What both contacts widgets share: which accounts they read (empty: every contacts account), their setup
/// rule and the item base's parts ([S-16950]). Data comes from Themia's own accounts.
/// </summary>
public abstract class ContactsBaseConfig : WidgetConfig, ISetupRule, IInterests, IChoosesAccounts, IItemParts
{
    /// <summary>[S-1862] What its Set up says it waits for.</summary>
    string? ISetupRule.SetupSentence => SetupLine;

    /// <summary>The sentence of its kind; never a public property, which the state file would store ([S-44]).</summary>
    protected virtual string? SetupLine => ContactsStr.Contacts_Setup_Sentence.Text();

    /// <summary>[S-20660] None: contacts are asked at a fixed interval ([S-3782]).</summary>
    CadenceUse? IInterests.Cadence => null;

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests) => interests.Of<ContactsInterest>().Add(new ContactsInterest([.. AccountIds]));

    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public virtual bool NeedsSetup(FeatureSet signedIn) => !signedIn.Has(HostFeatures.Contacts);

    /// <summary>[S-1881] Whether its view says so itself; by default the card's Set up message stands in place of the face.</summary>
    bool ISetupRule.SetsUpInPlace => InPlace;

    /// <summary>Whether its kind's view says so itself; not a public property, for the same reason ([S-44]).</summary>
    protected virtual bool InPlace => false;

    /// <summary>The accounts to show; empty means every contacts account.</summary>
    [JsonConverter(typeof(LenientIdListConverter))]
    public List<string> AccountIds { get; set; } = [];

    /// <summary>[S-11752] The contacts accounts it reads, under the shape every account widget shares.</summary>
    FeatureId IChoosesAccounts.AccountFeature => HostFeatures.Contacts;

    IReadOnlyList<string> IChoosesAccounts.ChosenAccounts
    {
        get => AccountIds;
        set => AccountIds = [.. value];
    }

    /// <summary>[S-16946] The parts left out: none on a list, the number (it is on the menu) on a single Contact.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [];

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    /// <summary>[S-563] The shared keys brought back inside their range; a note each.</summary>
    protected List<string> RepairShared(string kind)
    {
        var repairs = new List<string>();
        var ids = (AccountIds ?? []).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal).ToList();
        if (AccountIds is null || ids.Count != AccountIds.Count)
        {
            repairs.Add($"{kind} widget had blank or repeated account ids");
        }

        AccountIds = ids;
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(this, kind));
        PartOrder = ItemOrder.Repaired(PartOrder, kind, repairs);
        return repairs;
    }

    /// <summary>The shared keys copied onto <paramref name="copy"/>.</summary>
    protected T CopySharedTo<T>(T copy)
        where T : ContactsBaseConfig
    {
        copy.AccountIds = [.. AccountIds];
        copy.HiddenParts = [.. HiddenParts];
        copy.PartOrder = [.. PartOrder];
        return copy;
    }
}

/// <summary>
/// [S-580] [S-16972] The Contacts list on the item base: which accounts, the head's title ([S-18830]), the kind of list
/// ([S-19910]: List, Horizontal list, Grid, Table) and what an item of that kind looks like (a list's density, a grid's item
/// style and item size, a table's columns) and the parts: every item list's layout (<see cref="IItemListLayout"/>).
/// It lists every person; its card decides how many are seen ([S-19929]), a new one five.
/// </summary>
public sealed class ContactsConfig : ContactsBaseConfig, IItemListLayout, IHeaded
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-15785] The list says so in its own state under its head, as the calendar does: no message of the card's over it.</summary>
    protected override bool InPlace => true;

    /// <summary>[S-18830] The head's title as the user renamed it; empty: the kind's own word (root [S-18802]).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>
    /// [S-19910] The kind of list (owner, 2026-12-22, WR-117: "first you should select what kind of list: e.g. List, Grid,
    /// Table"): all four, List first. How compact a List is is <see cref="Density"/>, never a style of its own.
    /// </summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>
    /// [S-19911] A List's density, its own line under the kind (WR-114: "how compact a style is should be its own menu under
    /// the style if applicable"): Dense on a new list, as the Dense list was its first style.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Dense;

    /// <summary>[S-19912] A Grid's and a Horizontal list's item style, the desktop's icon layouts (WR-117: "the item style, like Icon only"): the name below the icon on a new one.</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19913] Their item size, the desktop's choice (WR-116: "including the size selector"; WR-119): Medium on a new one.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-16952] A table's column titles.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-563] Bring every value back inside its range.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = RepairShared("contacts");

        // [S-19928] Its layout: the density, the item style and size, the parts.
        repairs.AddRange(ListLayouts.Repair(this, "contacts"));
        var title = Themia.Sdk.Bases.Head.HeadLayout.CleanTitle(Title, string.Empty);
        if (title != Title)
        {
            repairs.Add("contacts widget title was not a kept title");
            Title = title;
        }
        return repairs;
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactsConfig());
        copy.Title = Title;
        copy.Head = Head.Clone();
        copy.Style = Style;
        copy.Density = Density;
        copy.IconLayout = IconLayout;
        copy.IconSize = IconSize;
        copy.ColumnTitles = ColumnTitles;
        return copy;
    }
}

/// <summary>
/// [S-16973] The Contact widget: one person the user picked (owner, 2026-11-23: "contact should get a single too"), on the item
/// base's face. Empty: none picked yet, so it waits to be set up ([S-20521]).
/// </summary>
public sealed class ContactConfig : ContactsBaseConfig, Themia.Sdk.Bases.IItemBase
{
    public ContactConfig() => HiddenParts = [ItemPart.End];

    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-16973] The person's id in their address book; empty for none.</summary>
    public string Person { get; set; } = string.Empty;

    /// <summary>[S-20521] It waits for a person as well as for an account that brings people (WR-44, WR-47).</summary>
    public override bool NeedsSetup(FeatureSet signedIn) => Person.Length == 0 || base.NeedsSetup(signedIn);

    /// <summary>[S-20521] What is missing first: the person, else the account.</summary>
    protected override string? SetupLine => Person.Length == 0 ? ContactsStr.Contacts_Setup_Person.Text() : base.SetupLine;

    public override IReadOnlyList<string> Repair() => RepairShared("contact");

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactConfig());
        copy.Person = Person;
        copy.Base = Base;
        return copy;
    }
}
