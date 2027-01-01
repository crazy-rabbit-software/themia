using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20952] One wording of a text, tried longest first and drawn only whole. <paramref name="Held"/> is the widest it can become ("Average
/// 100%" for "Average 5%"), so a changing figure never changes the wording.
/// </summary>
public readonly record struct MeterWording(string Text, string Held)
{
    public static implicit operator MeterWording(string text) => FromString(text);

    public static MeterWording FromString(string text) => new(text, FigureTemplate.Of(text));
}

/// <summary>[S-20952] A figure and its unit, the space before the unit in it (" MB/s"). A time left is two of them.</summary>
/// <param name="Value">The figure.</param>
/// <param name="Unit">Its unit.</param>
/// <param name="Brief">The unit where the whole one has no room (" M"); null: there is no shorter one.</param>
/// <param name="Least">The whole figure in 20 DIP, where no unit stands ("0.3" of 286 KB/s); null: <paramref name="Value"/>.</param>
/// <param name="Held">The widest <paramref name="Value"/> can become ("888" of a rate or a share): the card is laid by it, so its form never follows the value. Null: its digits at their widest, for a figure that keeps their number.</param>
/// <param name="HeldUnit">The widest <paramref name="Unit"/> (" MB/s" for " KB/s"); null: the unit itself.</param>
public sealed record MeterWord(string Value, string Unit = "", string? Brief = null, string? Least = null, string? Held = null, string? HeldUnit = null)
{
    /// <summary>The widest <see cref="Least"/> can become; null: it says no more than <see cref="Held"/>.</summary>
    public string? LeastHeld { get; init; }

    /// <summary>With its brief unit; itself where it has none.</summary>
    public MeterWord Shortened => Brief is { } unit ? this with { Unit = unit, HeldUnit = HeldUnit is { } held && held.Length > unit.Length ? held[..unit.Length] : null } : this;

    /// <summary>A reading as it is written, split into its figure and its unit.</summary>
    public static MeterWord Of(string text)
    {
        var split = ReadoutRules.Split(text);
        return new(split.Value, split.Unit);
    }

    /// <summary>The figure of <paramref name="amount"/> with all <paramref name="sentence"/> says after it as its unit ("15" and " GB free"); the sentence whole where a language puts its words first.</summary>
    public static MeterWord In(string sentence, string amount)
    {
        ArgumentNullException.ThrowIfNull(sentence);
        var figure = Of(amount);
        return sentence.StartsWith(figure.Value, StringComparison.Ordinal) ? figure with { Unit = sentence[figure.Value.Length..] } : new(sentence);
    }
}

/// <summary>[S-20954] One direction of a kind that has two (read and write, down and up): a figure and a graph of its own, never added to the other's.</summary>
/// <param name="Name">"Down".</param>
/// <param name="Mark">"↓", where the name has no room.</param>
/// <param name="Now">Its rate, to say which of the two is the busier.</param>
/// <param name="Figure">The rate.</param>
public sealed record MeterDirection(string Name, string Mark, double Now, MeterWord Figure)
{
    /// <summary>What stands under the figure in place of the name (a moment pointed at); empty: the name.</summary>
    public IReadOnlyList<MeterWording> Contexts { get; init; } = [];

    /// <summary>"Down, peak 8.9 MB/s in the last hour", said on hover.</summary>
    public string Hover { get; init; } = string.Empty;

    public MeterPlot? Plot { get; init; }

    /// <summary>[S-24904] The mark where it is an arrow: part of the value in a title bar. A letter ("R") is the name cut short and no part of it.</summary>
    public string Arrow => Mark.Length > 0 && !char.IsLetter(Mark[0]) ? Mark : string.Empty;
}

/// <summary>[S-22630] A change, after the name.</summary>
/// <param name="Text">"+1.51%".</param>
/// <param name="Held">The widest it can become.</param>
/// <param name="Role">Its colour.</param>
public sealed record MeterChange(string Text, string Held, ColourRole Role);

/// <summary>
/// [S-20952] Everything a system meter's card can say, plain data its kind maps what it reads onto; <see cref="MeterLayout"/> alone decides
/// what of it a card of a size says, and where.
/// </summary>
/// <param name="Title">Its name, the title bar's.</param>
/// <param name="Figure">Its small forms' figure ("31%").</param>
public sealed record MeterFacts(string Title, MeterWord Figure)
{
    /// <summary>The name's shorter wordings, longest first ("Write (C:)", "Write").</summary>
    public IReadOnlyList<string> ShortTitles { get; init; } = [];

    /// <summary>[S-24905] What the figure means, where the kind has no readings by name (<see cref="Own"/>); empty: the card's own words on hover say it.</summary>
    public string Meaning { get; init; } = string.Empty;

    /// <summary>The figure's colour: primary, or what its pressure says (<see cref="MeterWarning"/>).</summary>
    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>[S-22709] What the gauge and the bar are filled in where they have no regions of their own colours.</summary>
    public ColourRole Fill { get; init; } = ColourRole.Accent;

    /// <summary>[S-20960] What the share is ("used"): said after the figure on a low card, never in the title bar ([S-24904]).</summary>
    public string ShareName { get; init; } = string.Empty;

    /// <summary>The share a track shows; null: none.</summary>
    public double? Share { get; init; }

    /// <summary>What the figure means, the line under it: the longest wording first.</summary>
    public IReadOnlyList<MeterWording> Contexts { get; init; } = [];

    /// <summary>What is said in the place of <see cref="Contexts"/> while there is nothing to say of them ("Quiet for 3m"); the card is laid as if they stood there.</summary>
    public IReadOnlyList<MeterWording> Instead { get; init; } = [];

    /// <summary>What the span did ("Peak 74% in the last hour"), said on hover alone: a larger card says no more than a small one (WR-180).</summary>
    public string Hover { get; init; } = string.Empty;

    public MeterPlot? Plot { get; init; }

    /// <summary>[S-22630] What it did, after the name in its own colour ("+1.51%"), the figure at the bar's end; null: nothing to say.</summary>
    public MeterChange? Change { get; init; }

    /// <summary>[S-23965] Whether the title bar's figure is the last to go: before it the age of an old reading, the chevron and the name leave (a price).</summary>
    public bool Lasts { get; init; }

    /// <summary>[S-22630] A smaller figure before the main one, where the title bar has room for all ("418.62", a share's price before what the holding is worth; [S-22724] "37 items" before a size; the day's "13° 6°"); null: none.</summary>
    public MeterWord? Detail { get; init; }

    /// <summary>[S-22631] A history that is over (a price's day), drawn in place of <see cref="Plot"/>; null: none.</summary>
    public MeterTrend? Trend { get; init; }

    /// <summary>[S-22950] A graph of its own kind, in place of all the others; null: none.</summary>
    public MeterPicture? Picture { get; init; }

    /// <summary>[S-22955] Its graph stands only under a title bar, on a card of 80 and more high: a smaller card says the value in words, as a fact without a graph does.</summary>
    public bool Worded { get; init; }

    /// <summary>
    /// [S-22609] The regions of the share that say something (from 70 % Caution, from 90 % Critical), the rest neutral; empty: none. Where the first
    /// has a colour ([S-24831], a battery's last fifth) all that is filled has the colour of the region the share is in.
    /// </summary>
    public IReadOnlyList<GaugeSegment> Regions { get; init; } = [];

    /// <summary>[S-22610] Each logical processor's load now, not a number where it is not known; empty: the graph is of the whole.</summary>
    public IReadOnlyList<double> Cores { get; init; } = [];

    /// <summary>[S-24834] Each logical processor's history, in the order of <see cref="Cores"/>; empty: only its load now is known.</summary>
    public IReadOnlyList<MeterPlot> CoreCourses { get; init; } = [];

    /// <summary>[S-24835] The metrics the user added to the card, each with its name, in rows of their own (<see cref="MeterRows"/>).</summary>
    public IReadOnlyList<MeterRow> Rows { get; init; } = [];

    /// <summary>[S-24888] What the title bar says beside the name, in order, null for the reading itself (<see cref="Figure"/>, <see cref="Directions"/>); by default that alone.</summary>
    public IReadOnlyList<MeterRow?> Answers { get; init; } = [null];

    /// <summary>[S-24890] The kind's own readings as lines, as its metrics are; of two directions a line each.</summary>
    public IReadOnlyList<MeterRow> Own { get; init; } = [];

    /// <summary>
    /// [S-24835] [S-24888] With the metrics <paramref name="config"/> has on the card and in the title bar, each made once: <paramref name="row"/> says
    /// one the kind offers, its own readings are the facts'.
    /// </summary>
    public MeterFacts With(MeterConfig config, Func<MeterMetric, MeterRow> row)
    {
        ArgumentNullException.ThrowIfNull(config);
        static MeterWording Said(MeterWord word) => new(word.Value + word.Unit, (word.Held ?? FigureTemplate.Of(word.Value)) + (word.HeldUnit ?? word.Unit));
        var both = !Bare && Directions.Count == config.Readings.Count && Directions.Count > 1;
        var own = config.Readings.Select((m, i) => both ? new MeterRow([m.Name.Text(), Directions[i].Mark], [Said(Directions[i].Figure)]) { Arrow = Directions[i].Arrow, Own = Directions[i].Figure } : new MeterRow([m.Name.Text()], [Said(Figure)])).ToList();
        var said = config.Said.ToDictionary(static m => m, row);
        for (var i = 0; i < own.Count; i++)
        {
            said[config.Readings[i]] = own[i];
        }

        // One reading needs no name beside the title that names it, and two in their own order are said as the kind says them.
        var head = config.InHead;
        IReadOnlyList<MeterRow?> answers = head.SequenceEqual(config.Readings) ? [null] : [.. head.Select(m => own is [var only] && ReferenceEquals(said[m], only) ? null : said[m]).Where(static r => r is null || !string.IsNullOrWhiteSpace(r.Figures[0].Text))];
        return this with { Own = own, Rows = [.. config.Shown.Select(m => said[m])], Answers = answers };
    }

    /// <summary>[S-24835] The metrics said on hover beside the reading: each that is on the card or in the title bar, once.</summary>
    public IReadOnlyList<MeterRow> Extra => [.. Rows.Union(Answers.OfType<MeterRow>()).Except(Own)];

    /// <summary>
    /// [S-24887] The lines of a card without a graph: the added metrics; the readings themselves where none was added, and before them where the
    /// title bar gave way for want of room and none of them is added: such a card never is without its reading.
    /// </summary>
    public IReadOnlyList<MeterRow> Listed(MeterRoom room)
        => Rows.Count == 0 ? Own : room is { Bar: <= 0, Named: true } && !Rows.Intersect(Own).Any() ? [.. Own, .. Rows] : Rows;

    /// <summary>[S-22605] Whether what it reads has no history (a drive): the bars from the start to <see cref="Share"/> are the filled ones.</summary>
    public bool Level { get; init; }

    /// <summary>[S-20969] The plate the card lies on where it has no ground of its own: a figure that warns never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Bare ? null : Role switch { ColourRole.Critical => ColourRole.CriticalGround, ColourRole.Caution => ColourRole.CautionGround, _ => null };

    /// <summary>
    /// [S-20968] Since when it is an old reading ("From 8:12 AM"): the source stopped answering, the figures are the last there were, dimmed. The
    /// title bar says it with the warning mark; without a bar the small words do. Null: a live one.
    /// </summary>
    public string? Stale { get; init; }

    /// <summary>[S-20968] The time of <see cref="Stale"/> alone ("8:12 AM"), where the whole has no room and no title bar says it.</summary>
    public string StaleShort { get; init; } = string.Empty;

    /// <summary>Its two directions, in place of everything above but the titles; empty: one figure.</summary>
    public IReadOnlyList<MeterDirection> Directions { get; init; } = [];

    /// <summary>[S-20967] Nothing is read (yet): the figure is "--" and the line under it says why.</summary>
    public bool Bare { get; init; }

    /// <summary>All of it in words, on hover.</summary>
    public string Tooltip { get; init; } = string.Empty;
}

/// <summary>[S-20955] The one part of a meter that warns: its figure.</summary>
public static class MeterWarning
{
    /// <summary>The figure's colour: the pressure's Caution or Critical, else the text's own; secondary without a reading. Unit, share, context and graph never warn.</summary>
    public static ColourRole Figure(MeterPressure pressure, bool available) => !available ? ColourRole.TextSecondary : pressure switch
    {
        MeterPressure.Critical => ColourRole.Critical,
        MeterPressure.Elevated => ColourRole.Caution,
        _ => ColourRole.TextPrimary,
    };
}
