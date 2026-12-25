using System.Net;
using System.Text.RegularExpressions;
using Themia.Core.Mail;

namespace Themia.Core.Office;

/// <summary>
/// [S-23350] What the organiser wrote about an event, as plain text: the provider's description without its markup and without what a meeting
/// service adds to it (how to join, the meeting's number, its phone numbers), which Join says already. The services write that between lines of
/// signs, or from a sentence of their own to the end; a line of the user's before or behind it stays.
/// </summary>
public static partial class EventNotes
{
    /// <summary>The most of it that is kept: what a widget can hold.</summary>
    public const int Most = 600;

    /// <summary>The description <paramref name="raw"/>, as HTML or plain text, as its own words; null: nothing but what a service wrote, or nothing.</summary>
    public static string? Of(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var text = LinkBehind().Replace(raw, string.Empty);
        if (Markup().IsMatch(text))
        {
            // Where the markup ends its lines, the line ends in it are its own layout; Google writes markup with real ones.
            text = MimeText.StripHtml(LineEnd().IsMatch(text) ? LineEnd().Replace(text.ReplaceLineEndings(" "), "\n") : text);
        }
        else
        {
            text = WebUtility.HtmlDecode(text);
        }

        var kept = new List<string>();
        var service = false;       // inside what a service wrote
        string? until = null;      // the line of signs that ends it, as the one that opened it (Teams has a shorter one inside); null: it goes on to the end
        string? before = null;     // the line of signs just before this one
        foreach (var line in text.ReplaceLineEndings("\n").Split('\n').Select(l => Spaces().Replace(l, " ").Trim()).Where(l => l.Length > 0))
        {
            if (Rule().IsMatch(line))
            {
                var sign = line.Contains(MeetSigns, StringComparison.Ordinal) ? MeetSigns : line;
                if (service ? sign == until : sign == MeetSigns)
                {
                    (service, until) = (!service, sign);
                }

                before = sign;
                continue;
            }

            if (!service && Service().IsMatch(line))
            {
                (service, until) = (true, before);
            }

            before = null;
            if (!service && !Detail().IsMatch(line) && WithoutJoin(line) is { } words)
            {
                kept.Add(words);
            }
        }

        var notes = string.Join('\n', kept);
        if (notes.Length > Most)
        {
            var at = notes.LastIndexOfAny([' ', '\n'], Most - 1);
            notes = notes[..(at > 0 ? at : Most - 1)] + "\u2026";
        }

        return notes.Length > 0 ? notes : null;
    }

    /// <summary>The signs Google Meet frames its part with.</summary>
    private const string MeetSigns = "::~";

    /// <summary>A line without the meeting's link; null where little more than "Zoom link:" is left of it.</summary>
    private static string? WithoutJoin(string line)
    {
        if (MeetingLinks.FromText(line) is null)
        {
            return line;
        }

        var words = string.Join(' ', line.Split(' ').Where(w => MeetingLinks.FromText(w) is null)).Trim();
        return words.Split(' ').Length > 3 ? words : null;
    }

    /// <summary>A tag, not a "less than".</summary>
    [GeneratedRegex(@"</?[a-zA-Z][a-zA-Z0-9]*(\s[^<>]*)?/?>", RegexOptions.CultureInvariant)]
    private static partial Regex Markup();

    /// <summary>What ends a line of HTML.</summary>
    [GeneratedRegex(@"<br\s*/?>|</(p|div|li|tr|h[1-6])\s*>", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LineEnd();

    /// <summary>The address Outlook writes behind a link's words: "Agenda&lt;https://...&gt;".</summary>
    [GeneratedRegex(@"<(https?|mailto|tel):[^<>]*>", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex LinkBehind();

    [GeneratedRegex(@"[ \t\u00a0\u200b]+", RegexOptions.CultureInvariant)]
    private static partial Regex Spaces();

    /// <summary>A line of signs: Teams' underscores, Google Meet's "-::~:~::~", a mail's dashes.</summary>
    [GeneratedRegex(@"^[-_=*~:.\s]{3,}$", RegexOptions.CultureInvariant)]
    private static partial Regex Rule();

    /// <summary>Where what a service wrote begins.</summary>
    [GeneratedRegex(
        @"^(\W*Microsoft Teams\b.{0,24}$|Join (with|by|on|via|the) (Google Meet|Microsoft Teams|your computer|video|Webex|Zoom)\b|Join (from the )?(Zoom|Webex|Teams) |.+ is inviting you to a scheduled Zoom|Join Zoom Meeting|-+ ?Do not (delete|change)\b)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Service();

    /// <summary>A number or a code a service names on a line of its own.</summary>
    [GeneratedRegex(@"^(Meeting (ID|number)|Passcode|Password|Access code|One tap mobile|Phone conference ID)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Detail();
}
