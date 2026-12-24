using Themia.Core.Localization;
using Themia.Sdk.Kit;
using Themia.Widget.Notes;

namespace Themia.Core.Notes;

/// <summary>
/// [S-21723] The words about a note that are not in it: how many of its tasks are left, and when it was last written. Never how long it is, nor
/// that it was saved. Pure.
/// </summary>
public static class NotePhrase
{
    /// <summary>The narrowest card whose bar says when the note was written too, and the one that says in words that it is not saved.</summary>
    public const double EditedFrom = 400, UnsavedFrom = 280;

    /// <summary>"3 left"; empty while no task is open.</summary>
    public static string Left(int open) => open > 0 ? NotesStr.Notes_Left.Plural(open) : string.Empty;

    /// <summary>What the bar of a card <paramref name="width"/> wide says, or nothing. Both times are local.</summary>
    /// <param name="written">When the note was last written; null: not known.</param>
    /// <param name="stands">Whether these words stand whole beside the name; when they do not, how long ago goes before what is left; asked of every wording an age can take.</param>
    public static string Bar(double width, int open, DateTimeOffset? written, DateTimeOffset now, bool unsaved, Func<string, bool> stands)
    {
        ArgumentNullException.ThrowIfNull(stands);
        if (unsaved)
        {
            var words = NotesStr.Notes_NotSavedTrying.Text();
            return width >= UnsavedFrom && stands(words) ? words : string.Empty;
        }

        var left = Left(open);
        var edited = width >= EditedFrom && written is { } at ? Edited(at, now) : string.Empty;
        if (left.Length == 0 || edited.Length == 0)
        {
            return left + edited;
        }

        // By every wording an age can take, not today's: the words do not come and go as the hours pass.
        return stands(left + Between + edited) && Ages.All(age => stands(left + Between + Edited(now - age, now))) ? left + Between + edited : left;
    }

    /// <summary>An age in each of its wordings, at its widest.</summary>
    private static readonly TimeSpan[] Ages = [TimeSpan.FromMinutes(59), TimeSpan.FromHours(23), TimeSpan.FromDays(1), TimeSpan.FromDays(28)];

    /// <summary>What stands between two things said on one line.</summary>
    public const string Between = " · ";

    /// <summary>"Edited 3 hours ago", "Edited yesterday", "Edited 3 days ago": in words, from yesterday on by the calendar's days.</summary>
    public static string Edited(DateTimeOffset written, DateTimeOffset now)
    {
        var days = DateOnly.FromDateTime(now.DateTime).DayNumber - DateOnly.FromDateTime(written.DateTime).DayNumber;
        var age = now - written;
        return days == 1 && age >= TimeSpan.FromHours(1) ? NotesStr.Notes_EditedYesterday.Text()
            : NotesStr.Notes_Edited.Format(("when", LocaleFormat.Relative(Strings.Current, days > 1 ? TimeSpan.FromDays(-days) : age > TimeSpan.Zero ? -age : TimeSpan.Zero)));
    }

    /// <summary>How long ago in a list, as every list says an age: "18m", "3h", "2d", then the day.</summary>
    public static string When(Locale locale, DateTimeOffset written, DateTimeOffset now) => KitText.Compact(locale, written, now);

    /// <summary>[S-1343] A note's stored seconds as a local time; null for a note never written or a value no clock gives.</summary>
    public static DateTimeOffset? Written(long seconds)
        => seconds > 0 && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds() ? DateTimeOffset.FromUnixTimeSeconds(seconds).ToLocalTime() : null;
}
