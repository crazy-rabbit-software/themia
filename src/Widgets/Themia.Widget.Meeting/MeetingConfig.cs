using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Meeting;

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

/// <summary>[S-19012] An event's own details.</summary>
public enum MeetingDetail
{
    /// <summary>Where it is.</summary>
    Place = 0,

    /// <summary>Who organised it.</summary>
    Organizer = 1,

    /// <summary>[S-23350] What the organiser wrote about it.</summary>
    Notes = 2,
}

/// <summary>[S-19012] A meeting's detail table: its place in the Details card.</summary>
public sealed class MeetingDetails : Themia.Sdk.Parts.IPartTable<MeetingDetail>
{
    private MeetingDetails()
    {
    }

    public static Themia.Sdk.Parts.PartGroup Group(MeetingDetail detail) => detail switch
    {
        MeetingDetail.Place or MeetingDetail.Organizer or MeetingDetail.Notes => Themia.Sdk.Parts.PartGroup.Details,
    };

    public static string Name(MeetingDetail detail) => detail switch
    {
        MeetingDetail.Place => MeetingStr.NextMeeting_ShowPlace.Text(),
        MeetingDetail.Organizer => MeetingStr.Meeting_Detail_Organizer.Text(),
        MeetingDetail.Notes => MeetingStr.Meeting_Detail_Notes.Text(),
    };
}

/// <summary>
/// [S-16960] The Meeting widget: one meeting on a card of its own, the next one or one the user picked (owner, 2026-11-23:
/// "there should also be a single meeting that you can place (you can choose it to show your next meeting for example)").
/// A placed Next meeting becomes it, showing the next meeting ([S-16964]).
/// </summary>
public sealed class MeetingConfig : CalendarConfig, IHeaded, ILightsAlone, Themia.Sdk.Parts.IHasParts<MeetingDetail>, IShowsFormats
{
    /// <summary>[S-24370] When a meeting starts.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    public MeetingConfig()
    {
        // All-day, never a meeting.
        ShowBirthdays = false;
    }

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    [JsonIgnore]
    public override string? SetupSentence => MeetingStr.UpNext_Setup_Sentence.Text();

    /// <summary>What is coming up: the agenda's shape.</summary>
    [JsonIgnore]
    public override CalendarStyle Layout => CalendarStyle.Agenda;

    /// <summary>[S-22940] What its title bar remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-19012] The details left out: its place, who organised it, its notes. Shown on a new card.</summary>
    [JsonConverter(typeof(Themia.Sdk.Parts.PartsJsonConverter<MeetingDetail>))]
    public List<MeetingDetail> HiddenDetails { get; set; } = [];

    /// <summary>[S-19011] No item base, so the details are its parts, under the key a stored card has them in.</summary>
    List<MeetingDetail> Themia.Sdk.Parts.IHasParts<MeetingDetail>.HiddenParts
    {
        get => HiddenDetails;
        set => HiddenDetails = value;
    }

    /// <summary>[S-16960] The next meeting, or the one picked.</summary>
    public MeetingPick Pick { get; set; } = MeetingPick.Next;

    /// <summary>[S-16960] The picked meeting's fingerprint (<see cref="MeetingItems.Id"/>); empty with the next one.</summary>
    public string Chosen { get; set; } = string.Empty;

    /// <summary>Whether <paramref name="detail"/> is said.</summary>
    public bool Says(MeetingDetail detail) => !HiddenDetails.Contains(detail);

    protected override void RepairOwn(List<string> repairs)
    {
        repairs.AddRange(RollUps.Repair(this, $"{Kind}"));
        if (ShowBirthdays)
        {
            repairs.Add($"{Kind}: a meeting never shows birthdays");
            ShowBirthdays = false;
        }

        repairs.AddRange(Themia.Sdk.Parts.PartRules.Repair<MeetingDetail, MeetingDetails>(this, Kind.Value));
        if (Pick == MeetingPick.Chosen && string.IsNullOrWhiteSpace(Chosen))
        {
            repairs.Add("meeting: a picked meeting without its id; the next meeting");
            Pick = MeetingPick.Next;
        }
    }

    public override WidgetConfig Clone()
    {
        var copy = new MeetingConfig { Pick = Pick, Chosen = Chosen, Head = Head.Clone(), HiddenDetails = [.. HiddenDetails ?? []] };
        CopySharedTo(copy);
        return copy;
    }
}
