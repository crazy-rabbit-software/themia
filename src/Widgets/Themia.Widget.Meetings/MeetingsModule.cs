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
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Widget.Meetings;

[assembly: ThemiaWidgetFamily]
[assembly: ThemiaWidget("meeting", typeof(MeetingModule))]
[assembly: ThemiaWidget("meetings", typeof(MeetingsModule))]

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-16960] The Meeting: one meeting on the item base's face, the next one or one picked, with Join. A placed Next meeting
/// becomes it in place ([S-16964]). SPEC.md beside this file.
/// </summary>
public sealed class MeetingModule : IWidgetModule
{
    /// <summary>[S-16960] The end's room: Join's button.</summary>
    internal const double EndWidth = 96;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("meeting"),
        ConfigType = typeof(MeetingConfig),
        CreateDefault = () => new MeetingConfig(),
        Json = MeetingsJsonContext.Default,
        Keywords = ["meeting", "next meeting", "join", "teams", "zoom", "google meet", "webex", "event", "calendar", "upcoming"],
        Providers = [HostProviders.Microsoft, HostProviders.Google, HostProviders.CalDav],
        Label = MeetingsStr.Meetings_Single_Label.Local(),
        Description = MeetingsStr.Meetings_Single_Desc.Local(),
        Glyph = Glyphs.Meeting,
        Sizing = c => Themia.Sdk.Bases.ItemBases.Face(((MeetingConfig)c).Base, ItemShape.Of(MeetingItems.Parts, ((MeetingConfig)c).HiddenParts, action: true), ItemLayout.WidestLine(["in 18 min · 11:00 AM – 11:45 AM", "Tomorrow · 9:30 AM – 10:00 AM"]), EndWidth),
        ShowsMessage = true, // [S-18674] its own view shows the message with Retry
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Both(LinkTopicId.HoveredEvent),
        Add = new(AddFolderId.CalendarMail, 0, 1),
        Merges = [new MergeFrom("nextMeeting") { Writes = """{ "pick": "Next" }""" }],
    };

    /// <summary>[S-16960] Which meeting, what it shows, then the calendars: all on its page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => MeetingsMenu.Lines(menu, (MeetingConfig)config, SettingsHost.Office);

    public FrameworkElement CreateView(IWidgetHost host) => new MeetingView(host);
}

/// <summary>
/// [S-16961] The Meetings: the meetings of the chosen calendars on the item base, coming up, past or both, with Join. A placed
/// After this becomes it in place ([S-16964]). SPEC.md beside this file.
/// </summary>
public sealed class MeetingsModule : IWidgetModule
{
    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("meetings"),
        ConfigType = typeof(MeetingsConfig),
        CreateDefault = () => new MeetingsConfig(),
        Json = MeetingsJsonContext.Default,
        Keywords = ["meetings", "up next", "after", "later", "agenda", "schedule", "calendar", "today", "past", "join"],
        Providers = [HostProviders.Microsoft, HostProviders.Google, HostProviders.CalDav],
        Label = MeetingsStr.Meetings_List_Label.Local(),
        Description = MeetingsStr.Meetings_List_Desc.Local(),
        Glyph = Glyphs.Calendar,
        Sizing = c => HeadLayout.Over(MeetingItems.Sizing((MeetingsConfig)c, Strings.Current), ((MeetingsConfig)c).Head),
        TransparentSizing = c => HeadLayout.Over(MeetingItems.Sizing((MeetingsConfig)c, Strings.Current, WidgetGround.Transparent), ((MeetingsConfig)c).Head),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Both(LinkTopicId.HoveredEvent),
        Add = new(AddFolderId.CalendarMail, 0, 2),
        Merges = [new MergeFrom("upNext") { Writes = """{ "afterNext": true, "style": "list", "density": "Compact" }""" }],
    };

    /// <summary>[S-16962] The calendars, then which meetings, their order and reach; every list's Layout tab.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config) => MeetingsMenu.Lines(menu, (MeetingsConfig)config, SettingsHost.Office);

    public FrameworkElement CreateView(IWidgetHost host) => new MeetingsView(host);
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
/// [S-16960]..[S-16962] The meeting widgets' lines: the calendar accounts and calendars every calendar widget chooses,
/// without their colours ([S-4826]); a Meeting's which meeting, a list's show, order, how far and the next one left out, and
/// on its Layout tab every list's lines ([S-20002]); the item base's parts, the place and the organiser its details' card
/// ([S-19012]).
/// </summary>
internal static class MeetingsMenu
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

        menu.Lines.Add(ItemMenuLines.Parts(menu, config, MeetingItems.Parts, p => MeetingItems.PartName(p, locale)));
        Themia.Sdk.WinUI.Parts.PartLines.Add<MeetingDetail, MeetingDetails>(menu, config);
        menu.Lines.Add(ItemMenuLines.Base(menu, config));
    }

    /// <summary>[S-16960] Which meeting: the next one, or one of the ones coming up that a meeting widget read last.</summary>
    private static SettingsLine Which(WidgetMenuLines menu, MeetingConfig config, Locale locale)
    {
        var now = DateTimeOffset.Now;
        var zone = TimeZoneInfo.Local;
        var options = new List<(string Value, string Text)> { (string.Empty, MeetingsStr.Meetings_Which_Next.Text()) };
        options.AddRange(MeetingItems.Upcoming(MeetingsSeen.Last, now).Take(20)
            .Select(m => (MeetingItems.Id(m), $"{(string.IsNullOrWhiteSpace(m.Subject) ? Str.Calendar_NoTitle.Text() : m.Subject)} · {NextMeetingRules.Start(locale, m, now, zone)}")));
        var held = config.Pick == MeetingPick.Chosen ? config.Chosen : string.Empty;
        if (!options.Any(o => o.Value == held))
        {
            options.Add((held, MeetingsStr.Meetings_Which_Gone.Text()));
        }

        return menu.Choice(Glyphs.Meeting, MeetingsStr.Meetings_Which.Text(), options, held, value =>
        {
            config.Pick = value.Length > 0 ? MeetingPick.Chosen : MeetingPick.Next;
            config.Chosen = value;
        });
    }

    public static void Lines(WidgetMenuLines menu, MeetingsConfig config, IOfficeSource? office)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        var locale = Strings.Current;
        menu.Lines.Add(OfficeMenuLines.CalendarAccounts(menu, config, office, colours: false));
        if (OfficeMenuLines.Feeds(config, office))
        {
            Reach(menu, config, locale);
        }

        // [S-20002] The Layout tab: every list's (root [S-19927]), then the meeting's own Details card.
        ListLayoutLines.Add(menu, config, MeetingItems.Parts, p => MeetingItems.PartName(p, locale));
        Themia.Sdk.WinUI.Parts.PartLines.Add<MeetingDetail, MeetingDetails>(menu, config);
    }

    /// <summary>[S-16962] Which of the calendars' meetings the list holds: what it shows, their order, how far, the next one left out.</summary>
    private static void Reach(WidgetMenuLines menu, MeetingsConfig config, Locale locale)
    {
        menu.Lines.Add(SettingsLine.Separator);
        menu.Lines.Add(menu.Choice(Glyphs.Calendar, MeetingsStr.Meetings_When.Text(),
        [
            (MeetingWhen.Future, MeetingsStr.Meetings_When_Future.Text()),
            (MeetingWhen.Past, MeetingsStr.Meetings_When_Past.Text()),
            (MeetingWhen.Both, MeetingsStr.Meetings_When_Both.Text()),
        ], config.When, value => config.When = value));
        menu.Lines.Add(menu.Choice(Glyphs.Sort, MeetingsStr.Meetings_Order.Text(),
        [
            (MeetingOrder.Soonest, MeetingsStr.Meetings_Order_Soonest.Text()),
            (MeetingOrder.Latest, MeetingsStr.Meetings_Order_Latest.Text()),
        ], config.Order, value => config.Order = value));
        // [S-20383] How far, from the shortest: the slider with the steps ([S-20122]).
        menu.Lines.Add(menu.Steps(Glyphs.Clock, MeetingsStr.Meetings_Span.Text(),
            [.. MeetingsConfig.Spans.Select(d => (d, d == 1 ? MeetingsStr.Meetings_Span_Today.Text() : MeetingsStr.Meetings_Span_Days.Format(("count", LocaleFormat.Integer(locale, d)))))],
            config.EffectiveDays, value => config.Days = value));
        if (config.When != MeetingWhen.Past)
        {
            menu.Lines.Add(menu.Toggle(Glyphs.Hide, MeetingsStr.Meetings_AfterNext.Text(), config.AfterNext, on => config.AfterNext = on));
        }
    }
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MeetingConfig))]
[JsonSerializable(typeof(MeetingsConfig))]
internal sealed partial class MeetingsJsonContext : JsonSerializerContext;
