using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>
/// [S-20952] One wording of a text, tried longest first and drawn only whole. <paramref name="Held"/> is the widest it can become ("Average
/// 100%" for "Average 5%"), so a changing figure never changes the wording. <paramref name="Span"/>: it says the span ("in the last hour"), which a card says once.
/// </summary>
public readonly record struct MeterWording(string Text, string Held, bool Span = false)
{
    /// <summary>[S-20956] It is over the span and does not say so ("11.3 GB read"): it stands only where a legend says it.</summary>
    public bool Timeless { get; init; }

    /// <summary>[S-20956] It is a peak of the graph (<see cref="MeterFacts.Plot"/>): where that stands with it, it stands without the span too.</summary>
    public bool OfGraph { get; init; }

    /// <summary>
    /// [S-20952] It stands only where no longer wording is whole, and with nothing beside it ("Memory 28%" for "2.3 of 8 GB memory"): it never makes
    /// room for another fact, so a larger card does not fall back to it.
    /// </summary>
    public bool LastResort { get; init; }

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

/// <summary>[S-20953] One of the cards' rows (<see cref="FactRow"/>) with what a meter adds: the program it is.</summary>
/// <param name="Fact">The row.</param>
/// <param name="App">The executable whose own icon leads it (empty: one not known); null: it is no program.</param>
public sealed record MeterRow(FactRow Fact, string? App = null)
{
    /// <summary>The widest its value can become (a rate's <see cref="MeterWords.RateHeld"/>), which its name is chosen beside; null: its digits at their widest.</summary>
    public string? Held { get; init; }

    /// <summary>
    /// [S-20960] What the headline's line says while this row and those before it stand: every part of the line no row says yet, and what
    /// may come in the place of those the rows took over. Null: as before this row.
    /// </summary>
    public IReadOnlyList<MeterWording>? Line { get; init; }

    internal string HeldValue => Held ?? (Fact.Values.Count > 0 ? FigureTemplate.Of(Fact.Values[0].Text) : string.Empty);

    /// <summary>A fact: its name in the secondary text, its value a figure with its unit; <paramref name="share"/>: its bar.</summary>
    public static MeterRow Of(string name, string value, string? brief = null, double? share = null)
        => new(new FactRow(name, FactValue.Figure(value)) { Share = share, Shorter = Shorter(brief) });

    /// <summary>A thing of its own (another drive, a connection): its name in the primary text.</summary>
    public static MeterRow Thing(string name, string value, string? brief = null, double? share = null)
        => new(new FactRow(name, FactValue.Figure(value)) { Main = true, Share = share, Shorter = Shorter(brief) });

    /// <summary>A program under its own icon, 16.</summary>
    public static MeterRow Program(string name, string value, string app, string? brief = null)
        => new(new FactRow(name, FactValue.Figure(value)) { Main = true, Led = true, Shorter = Shorter(brief) }, app);

    private static IReadOnlyList<string> Shorter(string? brief) => brief is null ? [] : [brief];
}

/// <summary>[S-20954] One direction of a kind that has two (read and write, down and up): a headline, a graph and rows of its own, never added to the other's.</summary>
/// <param name="Name">"Down".</param>
/// <param name="Mark">"↓", where the name has no room.</param>
/// <param name="Now">Its rate, to say which of the two is the busier.</param>
/// <param name="Figure">The rate.</param>
public sealed record MeterDirection(string Name, string Mark, double Now, MeterWord Figure)
{
    /// <summary>"Down, peak 8.9 MB/s in the last hour", as many wordings in each direction.</summary>
    public IReadOnlyList<MeterWording> Contexts { get; init; } = [];

    /// <summary>
    /// Its facts, the same ones in the same order in each direction, and the one with the shortest line first: they come one after another as the
    /// card grows, so the first always stands.
    /// </summary>
    public IReadOnlyList<MeterRow> Rows { get; init; } = [];

    /// <summary>The other things of its kind (the other drives, each connection).</summary>
    public IReadOnlyList<MeterRow> Others { get; init; } = [];

    public MeterPlot? Plot { get; init; }

    /// <summary>"Peak at 9:47"; empty: no peak is known, and none is marked.</summary>
    public MeterWording PeakAt { get; init; } = string.Empty;
}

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

    /// <summary>The figure's colour: primary, or what its pressure says (<see cref="MeterWarning"/>).</summary>
    public ColourRole Role { get; init; } = ColourRole.TextPrimary;

    /// <summary>The card's leading figure; null: <see cref="Figure"/>.</summary>
    public IReadOnlyList<MeterWord>? Lead { get; init; }

    /// <summary>The lead where the whole one has no room ("15 GB").</summary>
    public IReadOnlyList<MeterWord>? ShortLead { get; init; }

    /// <summary>The contexts that finish the short lead's sentence ("free, 52% used").</summary>
    public IReadOnlyList<MeterWording> ShortLeadContexts { get; init; } = [];

    /// <summary>Whether <see cref="Figure"/> stands at the lead's end as well (a memory's, a battery's and a drive's share).</summary>
    public bool FigureAtEnd { get; init; }

    /// <summary>[S-20960] What the share is ("used"): said after it or under it wherever the card says what is free too (<see cref="Lead"/>, <see cref="SmallContexts"/>).</summary>
    public string ShareName { get; init; } = string.Empty;

    /// <summary>The share a track shows; null: none.</summary>
    public double? Share { get; init; }

    /// <summary>What the figure means in the forms without a headline; tried before <see cref="Contexts"/>.</summary>
    public IReadOnlyList<MeterWording> SmallContexts { get; init; } = [];

    /// <summary>[S-20959] Whether <see cref="SmallContexts"/> hold a figure of their own (a time left, the room free): it stays where the name and the share's name give way.</summary>
    public bool SmallKeeps { get; init; }

    /// <summary>Whether in one line too short for all three the name goes before <see cref="SmallContexts"/>: the kind has no shorter name, and its two figures say what it is.</summary>
    public bool NameGives { get; init; }

    /// <summary>[S-21388] What it is in one word where the figure says nothing ("Offline" under "--"): the narrow form's, in the context's place; null: the figure speaks.</summary>
    public string? State { get; init; }

    /// <summary>What the lead means.</summary>
    public IReadOnlyList<MeterWording> Contexts { get; init; } = [];

    /// <summary>What is said in the place of <see cref="Contexts"/> while there is nothing to say of them ("Quiet for 3m"); the card is laid as if they stood there.</summary>
    public IReadOnlyList<MeterWording> Instead { get; init; } = [];

    /// <summary>The same beside a graph; null: <see cref="Contexts"/>.</summary>
    public IReadOnlyList<MeterWording>? BesideContexts { get; init; }

    /// <summary>The same over a legend; null: <see cref="Contexts"/>.</summary>
    public IReadOnlyList<MeterWording>? LegendContexts { get; init; }

    /// <summary>The same over the first of the <see cref="Rows"/>, as many as stand: the last <see cref="MeterRow.Line"/> among them, else the legend's.</summary>
    internal IReadOnlyList<MeterWording> Over(int rows) => Rows.Take(rows).LastOrDefault(r => r.Line is not null)?.Line ?? LegendContexts ?? Contexts;

    /// <summary>At the context's end ("Peak 74% in the last hour").</summary>
    public IReadOnlyList<MeterWording> Asides { get; init; } = [];

    /// <summary>Whether the aside stands over a legend too: it does not say the legend's peak.</summary>
    public bool AsideStays { get; init; }

    public MeterPlot? Plot { get; init; }

    /// <summary>"Last hour".</summary>
    public string LegendStart { get; init; } = string.Empty;

    /// <summary>"Peak 74% at 10:10", then its shorter wordings; empty: no peak is known, and none is marked.</summary>
    public IReadOnlyList<MeterWording> LegendEnds { get; init; } = [];

    /// <summary>Whether a row of 50 to 89 shows the track, not the graph (a battery).</summary>
    public bool TrackInRow { get; init; }

    /// <summary>Whether a track across the card stands in the graph's place (a drive, which has no history).</summary>
    public bool TrackInCard { get; init; }

    /// <summary>Its facts, the most telling first.</summary>
    public IReadOnlyList<MeterRow> Rows { get; init; } = [];

    /// <summary>[S-20969] The plate the card lies on where it has no ground of its own: a figure that warns never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Bare ? null : Role switch { ColourRole.Critical => ColourRole.CriticalGround, ColourRole.Caution => ColourRole.CautionGround, _ => null };

    /// <summary>
    /// [S-20968] Since when it is an old reading ("From 8:12 AM"): the source stopped answering, the figures are the last there were, dimmed. The
    /// title bar says it with the warning mark; without a bar the small words do. Null: a live one.
    /// </summary>
    public string? Stale { get; init; }

    /// <summary>[S-20968] The time of <see cref="Stale"/> alone ("8:12 AM"), where the whole has no room and no title bar says it.</summary>
    public string StaleShort { get; init; } = string.Empty;

    /// <summary>How many of <see cref="Rows"/> stand before any program.</summary>
    public int RowsFirst { get; init; }

    /// <summary>Whether two rows stand from 200 high in a kind without programs.</summary>
    public bool TwoRowsEarly { get; init; }

    /// <summary>What uses it most; the other drives.</summary>
    public IReadOnlyList<MeterRow> Programs { get; init; } = [];

    /// <summary>"Using it most".</summary>
    public IReadOnlyList<MeterWording> ProgramsTitles { get; init; } = [];

    /// <summary>Its two directions, in place of everything above but the titles; empty: one figure.</summary>
    public IReadOnlyList<MeterDirection> Directions { get; init; } = [];

    /// <summary>
    /// [S-20959] The kind made to stand beside this one (Upload beside Download), with the same facts in the same order: both take the form the wider
    /// of the two has room for, so they are one design in one box. Null: none.
    /// </summary>
    public MeterFacts? Twin { get; init; }

    /// <summary>"Other drives", "By connection".</summary>
    public string OthersTitle { get; init; } = string.Empty;

    /// <summary>[S-20967] Nothing is read (yet): the contexts say why, once, in the figure's place; the figure stands only where none is whole.</summary>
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
