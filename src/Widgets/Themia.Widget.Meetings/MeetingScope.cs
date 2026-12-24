using Themia.App.Services.Office;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Sdk.Schedule;

namespace Themia.Widget.Meetings;

/// <summary>[S-21870] What the meeting widgets say a meeting with: the moment, the zone, the language, its calendar's colour and name.</summary>
internal static class MeetingScope
{
    public static EventScope Of(MeetingFeed feed, MeetingsBaseConfig config, DateTimeOffset now)
    {
        var colours = CalendarRules.ShowColors(feed.Targets, config.CalendarColors);
        return new EventScope(
            now,
            TimeZoneInfo.Local,
            Strings.Current,
            item => colours ? CalendarRules.ResolveColor(CalendarRules.ColorKey(item.AccountId, item.CalendarId), item.SourceIndex, config.CalendarColors) : null,
            item => feed.Labels.GetValueOrDefault(item.AccountId));
    }
}
