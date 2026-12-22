using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Meetings;

namespace Themia.Core.Model;

/// <summary>[S-16960] Which meeting the Meeting widget shows: the next one, or one the user picked.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MeetingPick>))]
public enum MeetingPick
{
    /// <summary>[S-4821] The one that matters now (under way, or the next; the next one 5 minutes before it starts).</summary>
    Next = 0,

    /// <summary>One upcoming meeting by its fingerprint; once it is over, the next one again.</summary>
    Chosen = 1,
}

/// <summary>[S-16962] Which meetings the Meetings list shows: those coming up, those past, or both.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MeetingWhen>))]
public enum MeetingWhen
{
    /// <summary>Those not over yet (one under way too), from now.</summary>
    Future = 0,

    /// <summary>Those over.</summary>
    Past = 1,

    /// <summary>Both.</summary>
    Both = 2,
}

/// <summary>[S-16962] The list's order by start.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<MeetingOrder>))]
public enum MeetingOrder
{
    /// <summary>The earliest start first.</summary>
    Soonest = 0,

    /// <summary>The latest start first.</summary>
    Latest = 1,
}

/// <summary>
/// [S-16960] What both meeting widgets share: the calendar accounts and calendars every calendar widget chooses ([S-562],
/// [S-567]; never birthdays: all-day, never a meeting), the item base's parts ([S-16950]) and the meeting's own details: its
/// place and its organiser in the note ([S-11407], [S-19012]). Every property is stored; copy each in <see cref="CopyMeetingTo"/>.
/// </summary>
public abstract class MeetingsBaseConfig : CalendarConfig, IItemParts, Themia.Sdk.Parts.IHasDetails<MeetingDetail>
{
    protected MeetingsBaseConfig()
    {
        ShowBirthdays = false;
    }

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    [JsonIgnore]
    public override string? SetupSentence => MeetingsStr.UpNext_Setup_Sentence.Text();

    /// <summary>What is coming up: the agenda's shape.</summary>
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Agenda;

    /// <summary>[S-11407] [S-19012] The details left out of its note: its place, who organised it. Both shown on a new card.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<MeetingDetail>))]
    public List<MeetingDetail> HiddenDetails { get; set; } = [];

    /// <summary>[S-16946] The parts left out: the lead and the bar by default (a meeting needs no icon, owner 2026-11-23).</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> HiddenParts { get; set; } = [ItemPart.Lead, ItemPart.Bar];

    /// <summary>[S-16950] The parts' order: a table's columns.</summary>
    [System.Text.Json.Serialization.JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<Themia.Sdk.Items.ItemPart>))]
    public List<ItemPart> PartOrder { get; set; } = [];

    protected override void RepairOwn(List<string> repairs)
    {
        if (ShowBirthdays)
        {
            repairs.Add($"{Kind}: a meeting never shows birthdays");
            ShowBirthdays = false;
        }

        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<ItemPart, ItemParts>(this, Kind.Value));
        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<MeetingDetail, MeetingDetails>(this, Kind.Value));
        PartOrder = ItemOrder.Repaired(PartOrder, Kind.Value, repairs);
        RepairMeeting(repairs);
    }

    /// <summary>The kind's own keys repaired.</summary>
    protected abstract void RepairMeeting(List<string> repairs);

    /// <summary>A copy of the shared keys onto <paramref name="copy"/>.</summary>
    protected T CopyMeetingTo<T>(T copy)
        where T : MeetingsBaseConfig
    {
        CopySharedTo(copy);
        copy.HiddenDetails = [.. HiddenDetails ?? []];
        copy.HiddenParts = [.. HiddenParts];
        copy.PartOrder = [.. PartOrder];
        return copy;
    }
}

/// <summary>[S-19012] A meeting's own details in its note, beside the item base's parts.</summary>
public enum MeetingDetail
{
    /// <summary>Where it is.</summary>
    Place = 0,

    /// <summary>Who organised it.</summary>
    Organizer = 1,
}

/// <summary>[S-19012] A meeting's detail table: both in the Details card.</summary>
public sealed class MeetingDetails : Themia.Sdk.Parts.IPartTable<MeetingDetail>
{
    private MeetingDetails()
    {
    }

    public static Themia.Sdk.Parts.PartGroup Group(MeetingDetail detail) => detail switch
    {
        MeetingDetail.Place => Themia.Sdk.Parts.PartGroup.Details,
        MeetingDetail.Organizer => Themia.Sdk.Parts.PartGroup.Details,
    };

    public static string Name(MeetingDetail detail) => detail switch
    {
        MeetingDetail.Place => MeetingsStr.NextMeeting_ShowPlace.Text(),
        MeetingDetail.Organizer => MeetingsStr.NextMeeting_ShowOrganizer.Text(),
    };
}

/// <summary>
/// [S-16960] The Meeting widget: one meeting on the item base's face, the next one or one the user picked (owner, 2026-11-23:
/// "there should also be a single meeting that you can place (you can choose it to show your next meeting for example)").
/// A placed Next meeting becomes it, showing the next meeting ([S-16964]).
/// </summary>
public sealed class MeetingConfig : MeetingsBaseConfig, Themia.Sdk.Bases.IItemBase
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): its end is the Join button.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    /// <summary>[S-18645] The item base its item is drawn in.</summary>
    public Themia.Sdk.Bases.ItemBase Base { get; set; }

    /// <summary>[S-16960] The next meeting, or the one picked.</summary>
    public MeetingPick Pick { get; set; } = MeetingPick.Next;

    /// <summary>[S-16960] The picked meeting's fingerprint (<see cref="MeetingItems.Id"/>); empty with the next one.</summary>
    public string Chosen { get; set; } = string.Empty;

    protected override void RepairMeeting(List<string> repairs)
    {
        if (Pick == MeetingPick.Chosen && string.IsNullOrWhiteSpace(Chosen))
        {
            repairs.Add("meeting: a picked meeting without its id; the next meeting");
            Pick = MeetingPick.Next;
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyMeetingTo(new MeetingConfig());
        copy.Pick = Pick;
        copy.Chosen = Chosen;
        copy.Base = Base;
        return copy;
    }
}

/// <summary>
/// [S-16961] [S-16962] The Meetings list: the meetings of the chosen accounts and calendars on the item base (owner, 2026-11-23: "a
/// list of meetings that you can also filter by account, order, have them show past meetings, have them show future meetings,
/// etc. same component as the bluetooth one as well. also with spacing capability"): those coming up, past or both, how far
/// (today to two weeks), soonest or latest first, the next one left out where it stands under a Meeting; every item list's
/// layout (<see cref="IItemListLayout"/>, [S-20000]): the kind of list, a List's density and the parts. It lists
/// every meeting of its time; its card decides how many are seen (root [S-19929]), a new one three. A placed After this becomes it, coming up, the next one left out ([S-16964]).
/// </summary>
public sealed class MeetingsConfig : MeetingsBaseConfig, IKitConfig, IItemListLayout, IHeaded
{
    /// <summary>[S-18649] Its tiles carry no reading (WR-51): their end is the Join button.</summary>
    Themia.Sdk.Kit.ReadoutText? Themia.Sdk.Bases.ITileValue.TileWidest(Themia.Core.Localization.Locale locale) => null;

    private static readonly IReadOnlyList<StyleOption> ListKinds = ItemStyles.Of(ItemStyle.List, ItemStyle.Grid, ItemStyle.Table);

    /// <summary>[S-16962] The days it reaches, today counting as one: the choices.</summary>
    public static IReadOnlyList<int> Spans { get; } = [1, 2, 7, 14];

    /// <summary>[S-16962] A new list's reach: two weeks, as far as the calendars' window goes ([S-4820]).</summary>
    public const int DefaultDays = 14;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-16962] Coming up, past or both.</summary>
    public MeetingWhen When { get; set; } = MeetingWhen.Future;

    /// <summary>[S-16962] Soonest or latest first.</summary>
    public MeetingOrder Order { get; set; } = MeetingOrder.Soonest;

    /// <summary>[S-16962] How far it reaches, in days from today (back for the past ones): one of <see cref="Spans"/>.</summary>
    public int Days { get; set; } = DefaultDays;

    /// <summary>[S-16962] The next meeting left out (it stands in a Meeting over the list): After this's own rule ([S-11408]).</summary>
    public bool AfterNext { get; set; }

    /// <summary>[S-20000] The kind of list: List (a new one), Grid or Table. How compact a List is is <see cref="Density"/>, never a style of its own.</summary>
    public ItemStyle Style { get; set; } = ItemStyle.List;

    /// <summary>[S-20001] A List's density: Regular on a new one, the rows a List has always drawn; Compact is what the Column list was.</summary>
    public ItemDensity Density { get; set; } = ItemDensity.Regular;

    /// <summary>[S-19925] The shared layout's item style; no kind of this list stands icon cells (<see cref="IListIcons.OffersIcons"/>).</summary>
    public DesktopIconLayout IconLayout { get; set; } = DesktopIconLayout.Below;

    /// <summary>[S-19925] The shared layout's item size, as <see cref="IconLayout"/>.</summary>
    public DesktopIconSize IconSize { get; set; } = DesktopIconSize.Medium;

    /// <summary>[S-16952] A table's column titles.</summary>
    public bool ColumnTitles { get; set; } = true;

    /// <summary>[S-20000] No Horizontal list: it draws desktop icon cells only, and a meeting is text and a time, not an icon with a name.</summary>
    IReadOnlyList<StyleOption> IItemListLayout.Kinds => ListKinds;

    /// <summary>[S-20000] A Grid's meetings are the item base's tiles, never icon cells.</summary>
    bool IListIcons.OffersIcons => false;

    /// <summary>[S-19929] A new card stands three meetings.</summary>
    int IKitRows.Rows => ItemLayout.DefaultRows;

    /// <summary>[S-7050] It reads the calendar accounts; the calendar's own setup rule stands ([S-1862]).</summary>
    [JsonIgnore]
    FeatureId? IKitConfig.Needs => HostFeatures.Calendar;

    /// <summary>[S-7050] Nothing to type in: the accounts decide what it reads.</summary>
    [JsonIgnore]
    bool IKitConfig.Configured => true;

    [JsonIgnore]
    IReadOnlyList<string> IKitConfig.AccountIds => [.. AccountIds];

    [JsonIgnore]
    KitShow IKitConfig.Shows => KitShow.When;

    /// <summary>[S-16962] The reach held to the choices.</summary>
    [JsonIgnore]
    public int EffectiveDays => Spans.Contains(Days) ? Days : DefaultDays;

    protected override void RepairMeeting(List<string> repairs)
    {
        repairs.AddRange(ListLayouts.Repair(this, "meetings", ItemDensity.Regular));
        if (!Spans.Contains(Days))
        {
            repairs.Add($"meetings: {Days} days is not offered; {DefaultDays}");
            Days = DefaultDays;
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = CopyMeetingTo(new MeetingsConfig());
        copy.When = When;
        copy.Order = Order;
        copy.Days = Days;
        copy.AfterNext = AfterNext;
        copy.Style = Style;
        copy.Density = Density;
        copy.IconLayout = IconLayout;
        copy.IconSize = IconSize;
        copy.ColumnTitles = ColumnTitles;
        copy.Head = Head.Clone();
        return copy;
    }
}
