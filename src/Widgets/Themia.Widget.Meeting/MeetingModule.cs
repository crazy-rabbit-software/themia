using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services.Accounts;
using Themia.App.Services.Office;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Meeting;

[assembly: ThemiaWidget("meeting", typeof(MeetingModule))]

namespace Themia.Widget.Meeting;

/// <summary>
/// [S-16960] Next event: one event on a card of its own, the next one or one picked, with Join. A placed Next meeting
/// becomes it in place ([S-16964]). SPEC.md beside this file.
/// </summary>
public sealed class MeetingModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("meeting"),
        ConfigType = typeof(MeetingConfig),
        CreateDefault = () => new MeetingConfig(),
        Json = MeetingJsonContext.Default,
        Keywords = ["meeting", "next meeting", "next event", "appointment", "join", "teams", "zoom", "google meet", "webex", "event", "calendar", "upcoming"],
        Providers = [HostProviders.Microsoft, HostProviders.Google, HostProviders.CalDav],
        Label = MeetingStr.Meetings_Single_Label.Local(),
        Description = MeetingStr.Meetings_Single_Desc.Local(),
        Glyph = Glyphs.Meeting,
        Sizing = c => HeadLayout.Over(MeetingLayout.Natural, ((MeetingConfig)c).Head),
        Traits = WidgetTraits.HasItems,
        Colours = static _ => [CommonSlots.Events],
        Links = LinkUse.Both(LinkTopicId.HoveredEvent, LinkTopicId.HoveredDate, LinkTopicId.HoveredPerson),
        Add = new(AddFolderId.CalendarMail, 0, 1),
        Merges = [new MergeFrom("nextMeeting") { Writes = """{ "pick": "Next" }""" }],
    };

    /// <summary>[S-16960] Which meeting, what it shows, then the calendars: all on its page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => MeetingMenu.Lines(menu, (MeetingConfig)config, SettingsHost.Office);

    public FrameworkElement CreateView(IWidgetHost host) => new MeetingView(host);
}

/// <summary>
/// [S-16960] The meetings the meeting views read last (none in a render): what a Meeting's page offers to pick from, as the
/// drive list is the drives' page's.
/// </summary>
internal static class MeetingsSeen
{
    private static IReadOnlyList<CalendarEvent> _last = [];

    public static IReadOnlyList<CalendarEvent> Last
    {
        get => Volatile.Read(ref _last);
        set => Volatile.Write(ref _last, value ?? []);
    }
}

/// <summary>
/// [S-16960] The Meeting's lines: the calendar accounts and calendars every calendar widget chooses, without their colours ([S-4826]), which meeting,
/// and its place in the details' card ([S-19012]).
/// </summary>
internal static class MeetingMenu
{
    public static void Lines(WidgetMenuLines menu, MeetingConfig config, IOfficeSource? office)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        var locale = Strings.Current;
        menu.Lines.Add(OfficeMenuLines.CalendarAccounts(menu, config, office, colours: false));
        menu.Lines.Add(SettingsLine.Separator);
        if (OfficeMenuLines.Feeds(config, office))
        {
            menu.Lines.Add(Which(menu, config, locale));
        }

        Themia.Sdk.WinUI.Parts.PartLines.Add<MeetingDetail, MeetingDetails>(menu, config);
    }

    /// <summary>[S-16960] Which meeting: the next one, or one of the ones coming up that a meeting widget read last.</summary>
    private static SettingsLine Which(WidgetMenuLines menu, MeetingConfig config, Locale locale)
    {
        var now = DateTimeOffset.Now;
        var zone = TimeZoneInfo.Local;
        var options = new List<(string Value, string Text)> { (string.Empty, MeetingStr.Meetings_Which_Next.Text()) };
        options.AddRange(MeetingItems.Upcoming(MeetingsSeen.Last, now, zone).Take(20)
            .Select(m => (MeetingItems.Id(m), $"{(string.IsNullOrWhiteSpace(m.Subject) ? Str.Calendar_NoTitle.Text() : m.Subject)} · {MeetingItems.When(locale, m, now, zone)}")));
        var held = config.Pick == MeetingPick.Chosen ? config.Chosen : string.Empty;
        if (!options.Any(o => o.Value == held))
        {
            options.Add((held, MeetingStr.Meetings_Which_Gone.Text()));
        }

        return menu.Choice(Glyphs.Meeting, MeetingStr.Meetings_Which.Text(), options, held, value =>
        {
            config.Pick = value.Length > 0 ? MeetingPick.Chosen : MeetingPick.Next;
            config.Chosen = value;
        }, found: true);
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MeetingConfig))]
internal sealed partial class MeetingJsonContext : JsonSerializerContext;
