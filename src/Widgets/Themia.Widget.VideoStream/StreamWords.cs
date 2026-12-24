using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Core.Settings;

namespace Themia.Widget.VideoStream;

/// <summary>[S-21346] What the stream is doing, as its card says it.</summary>
public enum StreamState
{
    /// <summary>No answer yet.</summary>
    Connecting,

    /// <summary>Its pictures come.</summary>
    Live,

    /// <summary>The user stopped it.</summary>
    Paused,

    /// <summary>It gave no picture and is tried again.</summary>
    Dropped,

    /// <summary>The address cannot be used, or answered with something that is no picture.</summary>
    Refused,
}

/// <summary>[S-21346] The mark before the state's words.</summary>
public enum StreamMark
{
    /// <summary>The accent's dot: live.</summary>
    Dot,

    /// <summary>The caution's glyph: no picture.</summary>
    Warning,

    /// <summary>The user stopped it.</summary>
    Pause,

    /// <summary>The camera, quiet: no answer yet.</summary>
    Waiting,
}

/// <summary>[S-21346] The one button beside the state.</summary>
public enum StreamButton
{
    None,
    Pause,
    Play,
    Refresh,
    Rotate,
}

/// <summary>[S-21346] The stream's state, its mark, its button and its words. Pure.</summary>
public static class StreamWords
{
    public static StreamState State(bool addressValid, bool paused, StreamPhase phase) => !addressValid ? StreamState.Refused
        : paused ? StreamState.Paused
        : phase switch
        {
            StreamPhase.Live => StreamState.Live,
            StreamPhase.Connecting => StreamState.Connecting,
            StreamPhase.Unsupported => StreamState.Refused,
            _ => StreamState.Dropped,
        };

    public static StreamMark Mark(StreamState state) => state switch
    {
        StreamState.Live => StreamMark.Dot,
        StreamState.Dropped or StreamState.Refused => StreamMark.Warning,
        StreamState.Paused => StreamMark.Pause,
        _ => StreamMark.Waiting,
    };

    /// <summary>The button the state asks for; an address that cannot be used has none, only the settings mend it.</summary>
    public static StreamButton Button(StreamState state, bool addressValid) => state switch
    {
        _ when !addressValid => StreamButton.None,
        StreamState.Paused => StreamButton.Play,
        StreamState.Dropped or StreamState.Refused => StreamButton.Refresh,
        StreamState.Live => StreamButton.Pause,
        _ => StreamButton.None,
    };

    /// <summary>
    /// [S-21346] The ways to say the state, the longest first. <paramref name="age"/>: how old the picture on the card is (null: none came);
    /// <paramref name="now"/>: the clock; <paramref name="every"/>: the seconds between two pictures (0: a stream held open).
    /// </summary>
    public static IReadOnlyList<string> Of(Locale locale, StreamState state, TimeSpan? age, DateTime now, int every)
    {
        switch (state)
        {
            case StreamState.Live:
                return every > VideoStreamRules.LiveRefreshSeconds && age is { } since
                    ? [Age(locale, since), Formatting.Duration(locale, since, 1)]
                    : [VideoStreamStr.WidgetsC_VideoStream_Status_Live.Text(locale)];
            case StreamState.Paused:
                var paused = VideoStreamStr.VideoStream_Paused.Text(locale);

                // A clock time says the day it is read on: an older picture's would mislead.
                return age is { } old && old < TimeSpan.FromDays(1)
                    ? [VideoStreamStr.VideoStream_PausedAt.Format(locale, ("time", LocaleFormat.Time(locale, now - old))), paused]
                    : [paused];
            case StreamState.Dropped when age is { } gone:
                var lasted = Formatting.Duration(locale, gone, 1);
                return
                [
                    VideoStreamStr.VideoStream_NoPicture.Format(locale, ("time", lasted)),
                    VideoStreamStr.VideoStream_NoPictureShort.Text(locale),
                    lasted,
                ];
            case StreamState.Dropped:
                return [VideoStreamStr.VideoStream_Reconnecting.Text(locale)];
            case StreamState.Connecting:
                return [VideoStreamStr.VideoStream_Connecting.Text(locale), .. Kept(locale, age)];
            default:
                return [VideoStreamStr.VideoStream_Refused.Text(locale), Strings.Get(locale, Str.Message_Refused), .. Kept(locale, age)];
        }
    }

    /// <summary>The age of the picture that stayed, the shortest thing to say beside the state's mark; none without one.</summary>
    private static IReadOnlyList<string> Kept(Locale locale, TimeSpan? age) => age is { } old ? [Formatting.Duration(locale, old, 1)] : [];

    /// <summary>[S-21345] The shortest words of every state a picture can stand in: beside room for the widest of them the name stands in all.</summary>
    public static IReadOnlyList<string> Least(Locale locale) =>
    [
        VideoStreamStr.WidgetsC_VideoStream_Status_Live.Text(locale),
        VideoStreamStr.VideoStream_Paused.Text(locale),
        Formatting.Duration(locale, TimeSpan.FromMinutes(59), 1),
        Formatting.Duration(locale, TimeSpan.FromSeconds(59), 1),
    ];

    /// <summary>[S-21345] The buttons over the picture, the context menu's: Pause or Resume, Rotate, Refresh.</summary>
    public static IReadOnlyList<StreamButton> Over(StreamState state)
        => [state == StreamState.Paused ? StreamButton.Play : StreamButton.Pause, StreamButton.Rotate, StreamButton.Refresh];

    /// <summary>[S-21346] The longest of <see cref="Of"/> with an age of two figures in it: the room the state is held, so what stands beside it stays as an age grows.</summary>
    public static string Held(Locale locale, StreamState state, TimeSpan? age, DateTime now, int every)
        => Of(locale, state, state != StreamState.Paused && age < TimeSpan.FromHours(1) ? TimeSpan.FromMinutes(59) : age, now, every)[0];

    /// <summary>[S-21346] How old a picture is: "now", "4 s ago", from a minute on as the app says any age ("2 min. ago").</summary>
    public static string Age(Locale locale, TimeSpan age)
        => age >= TimeSpan.FromSeconds(1) && age < TimeSpan.FromMinutes(1)
            ? VideoStreamStr.WidgetsC_VideoStream_Age_Seconds.Format(locale, ("value", (long)age.TotalSeconds))
            : LocaleFormat.Relative(locale, -age, RelativeStyle.Short);

    /// <summary>
    /// [S-21346] Why there is no picture. What the connection said stands as it is unless it holds anything like an address (a host with its
    /// dots or its port, <paramref name="host"/> itself, any
    /// host the guard refused): that is never drawn, the plain sentence stands for it.
    /// </summary>
    public static string Refusal(Locale locale, string? detail, string? host = null)
    {
        var said = (detail ?? string.Empty).Trim();
        var refused = Str.Shell_Net_HostRefused.Format(("host", "\n")).Split('\n');
        if ((!string.IsNullOrEmpty(host) && said.Contains(host, StringComparison.OrdinalIgnoreCase))
            || (said.StartsWith(refused[0], StringComparison.Ordinal) && said.EndsWith(refused[^1], StringComparison.Ordinal)))
        {
            said = string.Empty;
        }

        for (var i = 1; i < said.Length - 1; i++)
        {
            if (said[i] is '.' or ':' && !char.IsWhiteSpace(said[i - 1]) && !char.IsWhiteSpace(said[i + 1]))
            {
                said = string.Empty;
            }
        }

        return said.Length > 0 ? said : VideoStreamStr.VideoStream_Refused.Text(locale);
    }

    /// <summary>
    /// [S-21348] What a card without a picture says in its place, the longest wording first; empty where one stands, however old.
    /// <paramref name="problem"/>: what is wrong with an address that cannot be used; <paramref name="detail"/>: what the connection said,
    /// never an address (<see cref="Refusal"/>).
    /// </summary>
    public static IReadOnlyList<string> Why(Locale locale, StreamState state, bool picture, string? problem = null, string? detail = null, string? host = null)
    {
        if (picture)
        {
            return [];
        }

        switch (state)
        {
            case StreamState.Refused when problem is not null:
                return [problem, Strings.Get(locale, Str.Message_NotSetUp)];
            case StreamState.Refused when Refusal(locale, detail, host) is var said && said != VideoStreamStr.VideoStream_Refused.Text(locale):
                return [said, VideoStreamStr.VideoStream_Unavailable.Text(locale), VideoStreamStr.VideoStream_NoStream.Text(locale)];
            case StreamState.Dropped:
                return [VideoStreamStr.VideoStream_Reconnecting.Text(locale), VideoStreamStr.VideoStream_NoStream.Text(locale)];
            case StreamState.Live:
                return Of(locale, StreamState.Connecting, null, default, 0);
            default:
                return Of(locale, state, null, default, 0);
        }
    }

    /// <summary>[S-1313] How often a picture <paramref name="age"/> old is said again: each second in its first minute, then four times a minute.</summary>
    public static TimeSpan Tick(TimeSpan age) => age < TimeSpan.FromMinutes(1) ? TimeSpan.FromSeconds(1) : TimeSpan.FromSeconds(15);
}
