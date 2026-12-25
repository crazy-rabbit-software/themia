using System.Globalization;
using System.Text;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Facts;

/// <summary>[S-21960] How a one-fact card is typed and what it may show: one of three.</summary>
public enum FactClass
{
    /// <summary>A reading that moves: natural 300 x 60.</summary>
    Live,

    /// <summary>Fixed for the day (a time, a date, a single pollen): 300 x 30, typed as a live one.</summary>
    Moment,

    /// <summary>What nobody waits to see change (a count, a size, a maker): 300 x 30, its name quiet, its figure Body; never a picture or a graph.</summary>
    Constant,
}

/// <summary>[S-21977] What comes from a feed that only a large enough box asks.</summary>
[Flags]
public enum FactAwaits
{
    None = 0,
    Causes = 1,

    /// <summary>The fact's own graph.</summary>
    Graph = 2,

    /// <summary>A graph of something else (<see cref="FactGraph.Other"/>).</summary>
    OtherGraph = 4,
}

/// <summary>[S-21963] What a figure is, for its step.</summary>
public enum FigureKind
{
    /// <summary>A number, a time of day, a length of time: Big 28 on a large card.</summary>
    Number,

    /// <summary>Two numbers of one step, the second quiet ("13° 6°"): one part, the second number (with its space) in the unit's place.</summary>
    Pair,

    /// <summary>A word, a date, an address: never over Title.</summary>
    Text,
}

/// <summary>[S-21961] A phrase and its shorter wordings, the longest first. It is said whole or not at all.</summary>
public sealed class FactWords
{
    public FactWords(params IReadOnlyList<string> ways) => Ways = [.. ways.Where(w => !string.IsNullOrEmpty(w))];

    public IReadOnlyList<string> Ways { get; }

    /// <summary>It keeps its first letter at the start of a line too ("of 931 GB", a unit).</summary>
    public bool AsIs { get; init; }

    /// <summary>[S-21964] It shares its line with no other piece: joined by a comma the two would read as one sentence.</summary>
    public bool Alone { get; init; }

    /// <summary>
    /// [S-21976] The same phrase with the widest values it can have ("until Wednesday evening"), each in as many wordings, the longest first: the
    /// plan gives the phrase their room and writes the present one. None: the phrase is as wide as it is.
    /// </summary>
    public IReadOnlyList<FactWords> Held { get; init; } = [];

    public static implicit operator FactWords(string words) => new(words);

    public override string ToString() => string.Join('|', Ways);
}

/// <summary>[S-21963] A figure's number and the unit set after it, with the space between them.</summary>
public readonly record struct FigurePart(string Number, string Unit = "");

/// <summary>[S-21963] One wording of a figure: its numbers, each with its unit ("2d 5h", "419 GB of 931 GB").</summary>
public sealed record FactFigure(params IReadOnlyList<FigurePart> Parts)
{
    /// <summary>Whether it says its limit itself ("of 931 GB"): the card then does not say it again.</summary>
    public bool Limited { get; init; }

    /// <summary>
    /// [S-21963] On a short figure: the card's own figure in another notation, the days to go for the date they lead to. It gives way to that figure
    /// from where it fits, whose digits are not weighed against its own. Never on another quantity (a share for an amount).
    /// </summary>
    public bool StandIn { get; init; }

    /// <summary>[S-21976] The figure with the widest values it can have ("888 MB/s"): the plan gives it their room and writes the present one. None: it is as wide as it is.</summary>
    public IReadOnlyList<FactFigure> Held { get; init; } = [];

    public string Text => string.Concat(Parts.Select(p => p.Number + p.Unit));

    /// <summary>Two figures are one where they are written alike: the list of parts is compared by its parts.</summary>
    public bool Equals(FactFigure? other) => other is not null && Limited == other.Limited && Parts.SequenceEqual(other.Parts);

    public override int GetHashCode() => Text.GetHashCode(StringComparison.Ordinal);

    /// <summary>Whether it says <paramref name="words"/> itself, as whole words: "Fair 25" says "Fair".</summary>
    internal bool Says(string words) => Says(Text, words);

    /// <summary>Whether <paramref name="text"/> holds <paramref name="words"/> as whole words; no words are said by none.</summary>
    internal static bool Says(string text, string words)
    {
        if (words.Length == 0)
        {
            return false;
        }

        for (var at = text.IndexOf(words, StringComparison.CurrentCultureIgnoreCase); at >= 0; at = text.IndexOf(words, at + 1, StringComparison.CurrentCultureIgnoreCase))
        {
            var end = at + words.Length;
            if ((at == 0 || !char.IsLetterOrDigit(text[at - 1])) && (end >= text.Length || !char.IsLetterOrDigit(text[end])))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// [S-21979] Whether two of a card's wordings give one quantity, whatever its value: "200 MB" and "0.2 of 32 GB", "310" and "Hazardous 310", "78%" and
    /// "On battery". A share is never an amount, also where they have the same digits ("50%" for "50 of 100 GB").
    /// </summary>
    internal static bool Alike(FactFigure one, FactFigure other) => Share(one) == Share(other) || !(Share(one) ? other : one).Text.Any(char.IsDigit);

    private static bool Share(FactFigure figure) => figure.Text.AsSpan().IndexOfAny('%', '\u066A') >= 0;

    public static FactFigure Of(string number, string unit = "") => new(new FigurePart(number, unit));

    /// <summary>[S-21963] A length of time, a clock time and a part of a whole, each as the app writes it everywhere.</summary>
    public static FactFigure Of(TimeSpan length) => Read(Formatting.Duration(Strings.Current, length));

    public static FactFigure Of(TimeOnly time) => Read(LocaleFormat.Time(Strings.Current, time));

    public static FactFigure Percent(double fraction) => Read(Formatting.Percent(Strings.Current, fraction));

    /// <summary>The number alone of a one-part figure; null where it has no unit or more parts.</summary>
    internal FactFigure? Bare => Parts is [{ Unit.Length: > 0 } only] ? Of(only.Number) with { Held = [.. Held.Select(h => h.Bare).OfType<FactFigure>()] } : null;

    /// <summary>
    /// A formatted reading as a figure: every run of digits a number, the rest up to the next its unit ("4:38 PM", "3h 41m", "1,013 hPa").
    /// A text that starts with no digit ("Li-ion", "--") is all number.
    /// </summary>
    public static FactFigure Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var start = text.Length > 1 && text[0] is '-' or '−' or '+' ? 1 : 0;
        if (text.Length <= start || !char.IsDigit(text[start]))
        {
            return Of(text);
        }

        var parts = new List<FigurePart>();
        var (number, unit) = (new StringBuilder(), new StringBuilder());
        for (var i = 0; i < text.Length; i++)
        {
            var figure = i < start || char.IsDigit(text[i]) || (unit.Length == 0 && Inside(text, i));
            if (figure && unit.Length > 0)
            {
                parts.Add(new FigurePart(number.ToString(), unit.ToString()));
                number.Clear();
                unit.Clear();
            }

            (figure ? number : unit).Append(text[i]);
        }

        parts.Add(new FigurePart(number.ToString(), unit.ToString()));
        return new FactFigure(parts);
    }

    /// <summary>A mark numbers are written with, between two digits.</summary>
    private static bool Inside(string text, int at)
        => at > 0 && at < text.Length - 1 && char.IsDigit(text[at - 1]) && char.IsDigit(text[at + 1])
            && text[at] is '.' or ',' or ':' or '/' or '’' or '\'' or '٫' or '٬' or '\u00A0' or '\u202F';
}

/// <summary>[S-21968] A fact's place on the one table of levels (<see cref="FactLevels"/>): its word, where the table has one, and the colour past a level.</summary>
public sealed record FactLevel(string? Word, ColourRole? Colour = null)
{
    /// <summary>A shorter word for the same level, where the table has one ("Risky").</summary>
    public string? Short { get; init; }

    /// <summary>[S-21976] The other words the same reading can get: they all have the widest one's room.</summary>
    public IReadOnlyList<FactWords> Held { get; init; } = [];

    /// <summary>The word in its wordings, the longest first; null: the level has a colour alone.</summary>
    public FactWords? Said => Word is { } word ? new FactWords(word, Short is { } brief && brief != word ? brief : string.Empty) { Held = Held } : null;
}

/// <summary>[S-21966] The mark before a row: 16, where it is the row's data.</summary>
public abstract record FactLead;

/// <summary>A glyph (an hour's sky).</summary>
public sealed record FactGlyphLead(string Glyph) : FactLead;

/// <summary>A moon at its phase, 0..1 from new to new.</summary>
public sealed record FactMoonLead(double Phase, bool Southern) : FactLead;

/// <summary>A program's icon, by its file; null: the glyph of any program.</summary>
public sealed record FactAppLead(string? File) : FactLead;

/// <summary>[S-21966] A day's stretch on the week's: its low and high as words, and where they stand, 0..1.</summary>
public sealed record FactRange(string Low, string High, double From, double To)
{
    /// <summary>The day in words, and what stands before its low (a chance of rain), each on a row wide enough for it.</summary>
    public string? Said { get; init; }

    public string? Chance { get; init; }
}

/// <summary>[S-21966] A partner fact: the shared row, and what this card's rows have besides.</summary>
public sealed record FactLine(Cards.FactRow Row)
{
    public FactLead? Lead { get; init; }

    public FactRange? Range { get; init; }

    /// <summary>It stands though the card says the same figure already: another fact that reads alike.</summary>
    public bool Keeps { get; init; }

    /// <summary>[S-21966] Its name is a name of its own (a program's) and may end in an ellipsis: the first of a ranked list is never the one left out.</summary>
    public bool Cuts { get; init; }

    /// <summary>[S-21976] The widest its value can be ("100%"): its name leaves that room. None: the value is as wide as it is.</summary>
    public string? Held { get; init; }

    /// <summary>[S-21976] The widest each of its names can be, the longest name's first ("Wednesday", "Wed"). None: a name is as wide as it is.</summary>
    public IReadOnlyList<string> HeldNames { get; init; } = [];

    /// <summary>A figure with its unit under <paramref name="name"/>; <paramref name="shorter"/>: shorter names, the longest first. The rows shown take a shorter one all together when one of them needs it.</summary>
    public static FactLine Of(string name, string value, params IReadOnlyList<string> shorter)
        => new(new Cards.FactRow(name, Cards.FactValue.Figure(value)) { Shorter = shorter });

    /// <summary>The same for a length of time, a clock time and a part of a whole, worded as everywhere in the app.</summary>
    public static FactLine Of(string name, TimeSpan length, params IReadOnlyList<string> shorter) => Of(name, Formatting.Duration(Strings.Current, length), shorter);

    public static FactLine Of(string name, TimeOnly time, params IReadOnlyList<string> shorter) => Of(name, LocaleFormat.Time(Strings.Current, time), shorter);

    public static FactLine Percent(string name, double fraction, params IReadOnlyList<string> shorter) => Of(name, Formatting.Percent(Strings.Current, fraction), shorter);
}

/// <summary>[S-21961] The phrases about time a card's context has, their values worded as everywhere in the app.</summary>
public static class FactSay
{
    /// <summary>"in 5h 56m".</summary>
    public static FactWords In(TimeSpan length) => Strings.Format(Strings.Current, Str.Facts_In, ("duration", Formatting.Duration(Strings.Current, length)));

    /// <summary>"since 5:25 AM".</summary>
    public static FactWords Since(TimeOnly time) => Strings.Format(Strings.Current, Str.Facts_Since, ("time", LocaleFormat.Time(Strings.Current, time)));

    /// <summary>"until 6:45 PM".</summary>
    public static FactWords Until(TimeOnly time) => Strings.Format(Strings.Current, Str.Facts_Until, ("time", LocaleFormat.Time(Strings.Current, time)));
}

/// <summary>[S-21966] What the fact comes from (the programs on the processor, the other drives): a title and its rows.</summary>
/// <param name="Title">What the rows are.</param>
/// <param name="Rows">The rows, the largest first.</param>
public sealed record FactCauses(string Title, IReadOnlyList<FactLine> Rows);

/// <summary>
/// [S-21960] [S-21961] What one of the 82 one-fact kinds gives the one card that draws them all: its class, its names, its figure and
/// everything it could say, each in the wordings it has. What stands in a box, and in which wording, is <see cref="FactCardPlan"/>'s.
/// </summary>
public sealed record FactCard(FactClass Class, IReadOnlyList<string> Names, IReadOnlyList<FactFigure> Figures)
{
    /// <summary>[S-21976] The widest each of <see cref="Names"/> can be, in their order ("Wind, Wednesday"), where a name holds a day. None: a name is as wide as it is.</summary>
    public IReadOnlyList<string> HeldNames { get; init; } = [];

    /// <summary>One or two words for a card under 100 wide, the longest first.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>Shorter figures for a card under 100 wide, the longest first; the last figure and its bare number come before them by themselves.</summary>
    public IReadOnlyList<FactFigure> ShortFigures { get; init; } = [];

    /// <summary>The figure under 30 wide: at most 18 wide in Caption. None: the shortest there is.</summary>
    public FactFigure? Dot { get; init; }

    public FigureKind Kind { get; init; }

    /// <summary>An address: a narrow card says it on two lines, and never a piece of it where the whole fits.</summary>
    public bool Address { get; init; }

    /// <summary>What stands for a word that fits no small card (a battery's type, a drive's kind).</summary>
    public string? Glyph { get; init; }

    /// <summary>[S-21962] The kind's own glyph, its view's to give: it stands alone where the box is too narrow for the least figure (20 wide at a scale over 1).</summary>
    public string? Sign { get; init; }

    /// <summary>"of 931 GB": the first piece of the context where the figure stands without it.</summary>
    public FactWords? Limit { get; init; }

    /// <summary>The one reason under the figure; none: the level's word.</summary>
    public FactWords? Note { get; init; }

    /// <summary>[S-22958] The one line of the meters' card, where it is neither the level's word nor <see cref="Note"/>; null: it is one of them.</summary>
    public FactWords? Says { get; init; }

    /// <summary>Whether the reason opens the context of a card from 130 high; not where <see cref="ContextTall"/> says it itself.</summary>
    public bool NoteInContext { get; init; } = true;

    public FactLevel? Level { get; init; }

    /// <summary>The picture 60 wide under the figure and at a tile's foot.</summary>
    public FactPicture? SmallPicture { get; init; }

    /// <summary>The picture in its slot of 34 under the head.</summary>
    public FactPicture? Picture { get; init; }

    public IReadOnlyList<FactWords> Context { get; init; } = [];

    /// <summary>The context where the picture's labels say the rest; none: <see cref="Context"/>.</summary>
    public IReadOnlyList<FactWords>? ContextTall { get; init; }

    /// <summary>The context of the one line, the tile (100 to 259 wide) and the stack (60 to 99 wide), where they differ.</summary>
    public IReadOnlyList<FactWords>? Line { get; init; }

    public IReadOnlyList<FactWords>? Tile { get; init; }

    public IReadOnlyList<FactWords>? Stack { get; init; }

    public IReadOnlyList<FactLine> Rows { get; init; } = [];

    public FactCauses? Causes { get; init; }

    public FactGraph? Graph { get; init; }

    /// <summary>
    /// [S-21977] What the kind asks a feed for only where a box has room, whether it is read or not: the plan keeps its place, so a card does
    /// not turn when it comes. A kind whose causes or graph are always there says nothing here.
    /// </summary>
    public FactAwaits Awaits { get; init; }

    /// <summary>[S-21969] Its reading comes over the network and can get old: the first line keeps the place of the mark that says so, on a new one too.</summary>
    public bool Ages { get; init; }

    /// <summary>
    /// [S-21976] The kind's fullest card, with the longest figure it can have and every part it ever shows, never drawn: the form, the figure's
    /// size and side and the places of a graph and of causes are its, whatever this one's value or state. None: the card is its own measure.
    /// </summary>
    public FactCard? Held { get; init; }

    /// <summary>[S-21978] The plate it lies on where the card has no ground of its own: a figure that warns never stands on a bare wallpaper. Null: none.</summary>
    public ColourRole? Plate => Off is not null ? null
        : Level?.Colour switch { ColourRole.Critical => ColourRole.CriticalGround, ColourRole.Caution => ColourRole.CautionGround, _ => null };

    internal bool HasGraph => Graph is not null || (Awaits & (FactAwaits.Graph | FactAwaits.OtherGraph)) != 0;

    internal bool HasCauses => Causes is not null || Awaits.HasFlag(FactAwaits.Causes);

    /// <summary>[S-21970] The name under the gauge's arc, the longest first ("C: free"); none: <see cref="Names"/>.</summary>
    public IReadOnlyList<string> GaugeNames { get; init; } = [];

    /// <summary>[S-21970] Where the levels begin on the gauge, 0..1.</summary>
    public IReadOnlyList<double> Marks { get; init; } = [];

    /// <summary>[S-21969] Why there is no reading; not null: there is none, the figure is "--".</summary>
    public IReadOnlyList<FactWords>? Off { get; init; }

    /// <summary>[S-21969] The time an old reading was taken, for the pointer's words; null: it is a new one.</summary>
    public TimeOnly? Stale { get; init; }

    /// <summary><see cref="Stale"/> in words.</summary>
    internal string? From => Stale is { } at ? AnswerSay.From(Strings.Current, at) : null;

    /// <summary>What only the pointer's words say (the place of a sky's fact).</summary>
    public string? Where { get; init; }

    /// <summary>[S-21969] The card of a kind without a reading: "--" where the figure stands, <paramref name="reasons"/> its only context.</summary>
    public static FactCard Unread(FactClass kind, IReadOnlyList<string> names, IReadOnlyList<string> tags, params IReadOnlyList<FactWords> reasons)
        => new(kind, names, [FactFigure.Of(None)]) { Tags = tags, Off = reasons, Kind = FigureKind.Text };

    /// <summary>What stands where a figure would.</summary>
    public const string None = "--";

    /// <summary>[S-21969] Everything the card would say, for the pointer: its name and figure, why or since when, then the context.</summary>
    public string Tooltip
    {
        get
        {
            var said = new List<string> { Names[0], Figures[0].Text };
            void Add(FactWords? words)
            {
                if (words is { Ways: [var whole, ..] } && !said.Contains(whole, StringComparer.CurrentCultureIgnoreCase))
                {
                    said.Add(whole);
                }
            }

            if (From is { } stale)
            {
                Add(stale);
            }

            Add(Off is null ? Note : null);
            if (Off is null && Level?.Said is { } word && !word.Ways.Any(Figures[0].Says))
            {
                Add(word);
            }

            foreach (var piece in Off ?? Context)
            {
                Add(piece);
            }

            if (Where is { } where)
            {
                Add(where);
            }

            return string.Join(" · ", said);
        }
    }

    internal static string Capital(string text)
        => text.Length > 0 && char.IsLower(text[0]) ? char.ToUpper(text[0], CultureInfo.CurrentCulture) + text[1..] : text;
}
