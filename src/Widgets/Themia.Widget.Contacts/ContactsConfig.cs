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
    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    string? ISetupRule.SetupSentence => ContactsStr.Contacts_Setup_Sentence.Text();

    /// <summary>[S-2608] What the background sync keeps fresh for it.</summary>
    public void AddInterests(InterestsBuilder interests) => interests.Of<ContactsInterest>().Add(new ContactsInterest([.. AccountIds]));

    /// <summary>[S-6906] It waits for setup while this holds.</summary>
    public bool NeedsSetup(FeatureSet signedIn) => !signedIn.Has(HostFeatures.Contacts);

    /// <summary>[S-15785] It says so in its own state's line over its items kept empty, as the calendar does: no card line over it.</summary>
    bool ISetupRule.SetsUpInPlace => true;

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

    /// <summary>[S-16946] The parts left out: the number (it is on the menu) by default.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [ItemPart.End];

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
/// [S-580] [S-16972] The Contacts list on the item base: which accounts, how many people, the search box over them (owner,
/// 2026-11-23: "contacts has the search box that should be kept"), the item base's arrangement, gap, rows and parts.
/// </summary>
public sealed class ContactsConfig : ContactsBaseConfig, IItemList, IStyled, IListDensity, Themia.Sdk.Parts.IHasDetails<ContactsDetail>
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-11406] A new contacts list's rows.</summary>
    public const int DefaultRows = 5;

    /// <summary>[S-11406] How many people a new card stands; more scroll inside them.</summary>
    public int Rows { get; set; } = DefaultRows;

    /// <summary>[S-11406] [S-19014] The details left out: the search box over the people (left out: the card menu's Search opens it).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<ContactsDetail>))]
    public List<ContactsDetail> HiddenDetails { get; set; } = [];

    /// <summary>[S-19014] The search box stands over the people (its detail shown).</summary>
    [JsonIgnore]
    public bool StandsSearch => Themia.Sdk.Parts.PartRules.Shows(this, ContactsDetail.Search);

    /// <summary>[S-583] How many people to list: at least five, in steps of five, no upper bound.</summary>
    public int Count { get; set; } = 20;

    /// <summary>[S-16940] [S-17470] The item base's arrangement, the Dense list first.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.DenseList;

    /// <summary>[S-16673] The grid blocks between two people.</summary>
    public int Gap { get; set; }

    /// <summary>[S-16952] A table's column titles.</summary>
    public bool ColumnTitles { get; set; } = true;

    [JsonIgnore]
    public int EffectiveCount => Math.Max(5, Count);

    [JsonIgnore]
    ItemStyle IItemList.Arrangement => Style;

    /// <summary>[S-17330] Its density is its arrangement: List Regular, Dense list Dense, Column list Compact; offered in those three only.</summary>
    ItemDensity IListDensity.Density
    {
        get => ItemDensities.Of(Style);
        set => Style = ItemDensities.Style(value);
    }

    bool IListDensity.OffersDensity => ItemDensities.IsRow(Style);

    /// <summary>[S-3590] The style picker sets it (Dense list, List, Compact list): no Density line.</summary>
    bool IListDensity.HeldByStyle => true;

    IReadOnlyList<StyleOption> IStyled.Styles => ItemStyles.Lists;

    int IStyled.StyleValue
    {
        get => (int)Style;
        set => Style = (ItemStyle)value;
    }

    /// <summary>[S-16972] One face a person: no lines to choose.</summary>
    [JsonIgnore]
    bool IKitRows.OffersLines => false;

    [JsonIgnore]
    public int Lines
    {
        get => 1;
        set
        {
            // ignore: an item has its one face; the menu offers no lines.
        }
    }

    /// <summary>[S-563] Bring every value back inside its range.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = RepairShared("contacts");
        if (Count != EffectiveCount)
        {
            repairs.Add($"contacts widget count {Count} was below five");
            Count = EffectiveCount;
        }

        repairs.AddRange(ItemOrder.Repair(this, "contacts"));
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ContactsDetail, ContactsDetails>(this, "contacts"));
        return repairs;
    }

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactsConfig());
        copy.Rows = Rows;
        copy.HiddenDetails = [.. HiddenDetails ?? []];
        copy.Count = Count;
        copy.Style = Style;
        copy.Gap = Gap;
        copy.ColumnTitles = ColumnTitles;
        return copy;
    }
}

/// <summary>[S-19014] The Contacts list's own pieces beside the item base's parts.</summary>
public enum ContactsDetail
{
    /// <summary>The search box standing over the people.</summary>
    Search = 0,
}

/// <summary>[S-19014] The Contacts list's detail table: the standing search box is a control.</summary>
public sealed class ContactsDetails : Themia.Sdk.Parts.IPartTable<ContactsDetail>
{
    private ContactsDetails()
    {
    }

    public static Themia.Sdk.Parts.PartGroup Group(ContactsDetail detail) => detail switch
    {
        ContactsDetail.Search => Themia.Sdk.Parts.PartGroup.Controls,
    };

    public static string Name(ContactsDetail detail) => detail switch
    {
        ContactsDetail.Search => ContactsStr.Contacts_SearchBox.Text(),
    };
}

/// <summary>
/// [S-16973] The Contact widget: one person the user picked (owner, 2026-11-23: "contact should get a single too"), on the item
/// base's face. Empty: none picked yet (the face says so).
/// </summary>
public sealed class ContactConfig : ContactsBaseConfig, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): a phone number is a text at the end.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-16973] The person's id in their address book; empty for none.</summary>
    public string Person { get; set; } = string.Empty;

    public override IReadOnlyList<string> Repair() => RepairShared("contact");

    public override WidgetConfig Clone()
    {
        var copy = CopySharedTo(new ContactConfig());
        copy.Person = Person;
        copy.Base = Base;
        return copy;
    }
}
