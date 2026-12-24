using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-21474] The city of a clock of another zone: its name and what it says beside it, the longest wording first (none: the name alone).</summary>
public sealed record ClockCity(string Name, IReadOnlyList<string> Relations)
{
    /// <summary>Shorter ways to say <see cref="Name"/>, the longest first, where it is a sentence of the app's: the first that fits is said, or none. A city has none: its name alone may be cut.</summary>
    public IReadOnlyList<string> Shorter { get; init; } = [];
}

/// <summary>[S-21473] The time in words: the sentence now, every sentence of the day (the step holds the longest) and how many of its first words lead every one ("It's").</summary>
public sealed record ClockWords(string Now, IReadOnlyList<string> Day, int Lead);

/// <summary>What a clock says at one instant, in the language's own digits. No meridiem: the 24-hour clock; no second: they are off.</summary>
public sealed record ClockSays(string Hour, string Minute, string? Second, string? Meridiem, string? WidestMeridiem, string Widest, ClockCity? City = null, ClockWords? Words = null)
{
    /// <summary>What the region writes between the figures.</summary>
    public string Between { get; init; } = ":";
}

/// <summary>[S-21473] A dial: its box from the card's top left and whether its second hand is drawn.</summary>
public readonly record struct ClockDial(double X, double Y, double Side, bool Seconds);

/// <summary>[S-21473] A leaf of the flip clock: its box and its figures.</summary>
public readonly record struct ClockLeaf(double X, double Y, double Width, double Height, TypeStep Step, string Text);

/// <summary>[S-21473] A clock laid in its card. <paramref name="Size"/>: the size its time is read by (a step's, or the dial's side); <paramref name="Look"/>: what shows it.</summary>
public sealed record ClockPlan(ClockShown Look, double Size, IReadOnlyList<FaceLine> Lines, ClockDial? Dial, IReadOnlyList<ClockLeaf> Leaves)
{
    /// <summary>Whether the seconds are drawn, in figures or by a hand: what the ticker is asked for.</summary>
    public bool Seconds { get; init; }
}

/// <summary>What shows a clock's time.</summary>
public enum ClockShown
{
    Figures,
    Dial,
    Words,
    Leaves,
}

/// <summary>
/// [S-21473] [S-21474] The clock's faces as one rule over the card's size: which form it takes and on which step, every place a whole DIP. The
/// step is the largest of the family's (<see cref="FaceRules.Figures"/>, at most 136) whose block fits, on one line or the hours over the minutes,
/// whichever is larger; nothing is ever scaled. A larger card never draws the time smaller and never says less. The step is the widest
/// time's, so it stays as the time runs. Pure: the view draws what this says.
/// </summary>
public static class ClockFace
{
    /// <summary>The widest a card shows the mark alone: two hands.</summary>
    private const double Mark = 40;

    /// <summary>From here a small card writes AM and PM, and a city, beside its time.</summary>
    private const double Beside = 80;

    /// <summary>The share of its room a line of figures fills in height, so a wide low card is not all ink.</summary>
    private const double Fill = 0.82;

    /// <summary>The same share for figures over figures on the hero steps.</summary>
    private const double StackFill = 0.88;

    /// <summary>The largest dial.</summary>
    private const double DialMost = 300;

    /// <summary>The least dial that shares its card with the time in figures.</summary>
    private const double DialLeast = 48;

    /// <summary>The largest dial beside figures of 20 and more is the card's width in this many parts, whatever its height, so the figures keep their room as the card grows.</summary>
    private const double DialWide = 1.8;

    /// <summary>The figures beside a dial are at most this share of the card's height; those under it have a dial this many times their size over them.</summary>
    private const double DialFigures = 0.4, DialOver = 6;

    /// <summary>Where a dial is as large either way, the time stands beside it in a card this much wider than high.</summary>
    private const double BesideFrom = 1.5;

    /// <summary>From here a card holds two lines.</summary>
    private const double TwoLines = 60;

    /// <summary>What a city says joins in a card whose height leaves a dial this share of it.</summary>
    private const double DialKeeps = 0.6;

    /// <summary>The most that stands over and under a dial with the time under it.</summary>
    private const double DialUnder = 130;

    /// <summary>A flip clock's leaf, in its figures' step.</summary>
    private const double LeafWide = 1.4, LeafHigh = 1.3;

    /// <summary>The least a cut name keeps: a few letters and the mark that it is cut.</summary>
    private const double NameLeast = 28;

    /// <summary>The most lines a sentence is set on.</summary>
    private const int WordLines = 4;

    /// <summary>The steps of a sentence and the lines it is set in: tighter than a line of its own from 40 up.</summary>
    private static IReadOnlyList<TypeStep> WordSteps =>
    [
        FamilyType.Hero68 with { LineHeight = Math.Round(FamilyType.Hero68.LineHeight * 0.87) },
        FamilyType.Big40 with { LineHeight = Math.Round(FamilyType.Big40.LineHeight * 0.925) },
        FamilyType.Big28, FamilyType.Title, FamilyType.BodyStrong,
    ];

    private static double Gap => FamilySpace.S3;

    /// <summary>[S-21473] The digital clock.</summary>
    public static ClockPlan Digital(ClockSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Digital(FamilyType.Hero136);

    /// <summary>[S-21473] The dial, its time beside or under it wherever a dial of 48 has the room for it.</summary>
    public static ClockPlan Analog(ClockSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Analog();

    /// <summary>[S-21473] The time in words.</summary>
    public static ClockPlan Words(ClockSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Words();

    /// <summary>[S-21473] The split-flap leaves.</summary>
    public static ClockPlan Flip(ClockSays says, double width, double height, bool bare, Func<string, TypeStep, double> measure, FacePlace place = FacePlace.Middle)
        => new Laying(says, width, height, bare, measure, place).Flip();

    private sealed class Laying(ClockSays says, double w, double h, bool bare, Func<string, TypeStep, double> measure, FacePlace place)
    {
        private readonly double _side = FaceRules.SideOf(w, bare);
        private readonly double _inner = Math.Floor(w - (2 * FaceRules.SideOf(w, bare)));
        private readonly double _high = Math.Floor(h - (2 * FaceRules.FootOf(h, bare)));

        private Laying At(double width, double height) => new(says, width, height, bare, measure, place);

        /// <summary>What the forms depend on besides the card: the widest texts and how wide the font writes them, never the time itself.</summary>
        private object Face(string look) => (look, bare, measure(says.Widest + "AM", FamilyType.Hero136), says.Widest + says.Between, says.WidestMeridiem, says.Second is not null,
            says.City is { } city ? city.Name + "\n" + string.Join('\n', city.Relations.Concat(city.Shorter)) : null, look == "words" ? string.Join('\n', says.Words?.Day ?? []) : null);

        /// <summary>
        /// How far down the clock's own order of facts a form says all: the city, AM or PM, the day there, how far ahead, the seconds. Null: it says a
        /// fact before one that goes before it, so a larger card would have to take it back.
        /// </summary>
        private int? Detail(bool city, bool meridiem, int relation, bool seconds)
        {
            List<bool> facts = [];
            if (says.City is { } there)
            {
                facts.Add(city);
                facts.AddRange(Twelve ? [meridiem] : []);
                facts.AddRange(Enumerable.Range(1, Grades(there)).Select(i => relation >= i));
            }
            else if (Twelve)
            {
                facts.Add(meridiem);
            }

            facts.AddRange(says.Second is null ? [] : [seconds]);
            var said = facts.TakeWhile(f => f).Count();
            return facts.Skip(said).Any(f => f) ? null : said;
        }

        /// <summary>How much more than its name a city says: what it says beside it, or the longer wordings of a sentence.</summary>
        private static int Grades(ClockCity city) => city.Shorter.Count > 0 ? city.Shorter.Count : city.Relations.Count;

        /// <summary>What a card may say of the city, the most first: its name with each thing it says beside it, then the name alone; of a sentence each wording. A name may be cut, a sentence stands whole.</summary>
        private static IEnumerable<(string Name, string? Relation, int Said, bool Whole)> Wordings(ClockCity city)
            => city.Shorter.Count > 0 ? city.Shorter.Prepend(city.Name).Select((n, i) => (n, (string?)null, city.Shorter.Count - i, true))
                : city.Relations.Append(null).Select((r, i) => (city.Name, r, city.Relations.Count - i, false));

        private int Most => (says.City is { } city ? 1 + Grades(city) : 0) + (Twelve ? 1 : 0) + (says.Second is null ? 0 : 1);

        private string Time => says.Hour + says.Between + says.Minute;

        // ---------------------------------------------------------------- the time on one line

        /// <summary>The time on <paramref name="step"/> with its seconds and its AM or PM after it, as asked.</summary>
        private FaceItem Line(TypeStep step, bool seconds, bool meridiem, TypeStep? unit = null, double gap = 0, string part = "time")
        {
            List<FaceRun> shown = [new(Time, step)];
            var held = measure(says.Widest + says.Between + says.Widest, step);
            if (seconds)
            {
                shown.Add(new(says.Between + says.Second, FamilyType.Regular(step), ColourRole.TextSecondary));
                held += measure(says.Between + says.Widest, FamilyType.Regular(step));
            }

            if (meridiem)
            {
                var after = unit ?? UnitOf(step);
                shown.Add(new(" " + says.Meridiem, after, ColourRole.TextSecondary));
                held += measure(" " + says.WidestMeridiem, after);
            }

            return new FaceItem(part, shown, held, gap, Figure: true);
        }

        /// <summary>The step beside a time: the family's unit, Body beside 20 and less.</summary>
        private static TypeStep UnitOf(TypeStep step)
            => FamilyType.BaseOf(step) switch
            {
                >= 28 => FamilyType.Unit(step),
                >= 14 => FamilyType.Body,
                _ => FamilyType.Caption,
            };

        private bool Twelve => says.Meridiem is not null;

        /// <summary>Every wording of the time on <paramref name="step"/> that <paramref name="room"/> holds, the one that says most first; under 80 wide the time alone.</summary>
        private IEnumerable<(FaceItem Line, bool Seconds, bool Meridiem)> Rich(TypeStep step, double room, double gap = 0)
        {
            foreach (var (seconds, meridiem) in new[] { (true, true), (false, true), (true, false), (false, false) })
            {
                if ((seconds && says.Second is null) || (meridiem && !Twelve) || ((seconds || meridiem) && w < Beside))
                {
                    continue;
                }

                var line = Line(step, seconds, meridiem, gap: gap);
                if (line.Held <= room)
                {
                    yield return (line, seconds, meridiem);
                }
                else if (meridiem && FamilyType.BaseOf(step) <= FamilyType.TitleSize && Line(step, seconds, true, FamilyType.Caption, gap) is var small && small.Held <= room)
                {
                    yield return (small, seconds, true);
                }
            }
        }

        // ---------------------------------------------------------------- digital

        /// <summary>The time in figures, on <paramref name="most"/> at most. <paramref name="style"/>: the clock's own face, which says all of a city; else what another
        /// face is in a card too small for it, which names the city alone, as that face does from its least card on.</summary>
        public ClockPlan Digital(TypeStep most, bool style = true)
        {
            if (w < Mark)
            {
                var side = Math.Min(w, 20) - (bare ? 0 : 2);
                return Dialled(side, false, []);
            }

            if (!style && says.City is { Relations.Count: > 0 } city)
            {
                return new Laying(says with { City = city with { Relations = [] } }, w, h, bare, measure, place).Digital(most);
            }

            var form = Pick("figures" + most.FontSize, laying => laying.Figures().Where(f => f.Step.FontSize <= most.FontSize))!;

            // In the lowest boxes the text's own step may stand where a size with room at the edges does not: the time is not made smaller than it.
            if (bare && Fitted(FitFigures(), form.Detail, form.Seconds) is { } fit && fit.Size >= Math.Min(FamilyType.BaseOf(form.Step), FamilyType.BodySize))
            {
                return new(ClockShown.Figures, fit.Size, fit.Lines, null, []) { Seconds = form.Seconds };
            }

            return new(ClockShown.Figures, form.Step.FontSize, form.Lay(), null, []) { Seconds = form.Seconds };
        }

        /// <summary>
        /// The form of the card. The seconds are a setting, not the time: they join in a card that draws the rest no smaller for them, and stay in every
        /// larger one; where they do not stand, the form is the one of a clock without them.
        /// </summary>
        private FaceForm? Pick(string look, Func<Laying, IEnumerable<FaceForm>> forms)
        {
            var face = Face(look);
            return FaceGrowth.Pick(face, Most, w, h, (x, y) => says.Second is null ? forms(At(x, y))
                : forms(At(x, y)).Where(f => !f.Seconds || FaceGrowth.Since(face, x, y, Joins)));

            // Smaller figures with their seconds would hold the time down in the cards beside them that have none; a strip asks the card it grows into.
            bool Joins(double x, double y) => Free(x, Math.Max(y, TwoLines), FamilyType.Big28.FontSize) && Free(x, y, 0) && Free(x, Math.Max(y, FaceRules.Strip), 0);

            bool Free(double x, double y, double least)
            {
                FaceForm? full = null, rest = null;
                foreach (var form in forms(At(x, y)))
                {
                    ref var best = ref form.Seconds ? ref full : ref rest;
                    if (best is null || form.Detail > best.Detail || (form.Detail == best.Detail && form.Step.FontSize > best.Step.FontSize))
                    {
                        best = form;
                    }
                }

                return full is not null && full.Step.FontSize >= Math.Max(least, rest?.Step.FontSize ?? 0);
            }
        }

        private IEnumerable<FaceForm> Figures()
        {
            foreach (var (detail, step, seconds, lay) in Lined().Concat(Stacked()).Concat(says.City is { } city ? Sided(city).Concat(Tiled(city)).Concat(Over(city)).Concat(Ends(city)) : []).Concat(Low()))
            {
                if (detail is { } said)
                {
                    yield return new FaceForm(said, step, 0, seconds, lay);
                }
            }
        }

        /// <summary>One line: Title from 120 wide, Body before, the smallest text in a card under 30 high.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Low()
        {
            if (h >= FaceRules.Strip)
            {
                foreach (var step in w >= 120 ? new[] { FamilyType.Title, FamilyType.BodyStrong } : [FamilyType.BodyStrong])
                {
                    foreach (var (line, seconds, meridiem) in Rich(step, _inner))
                    {
                        yield return (Detail(false, meridiem, 0, seconds), step, seconds, () => FaceRules.Column([line], _side, _inner, h, place));
                    }
                }
            }

            var small = FaceRules.CaptionStrong;
            var side = FaceRules.StripSide(w, bare);
            foreach (var (line, seconds, meridiem) in Rich(small, Math.Floor(w - (2 * side))))
            {
                yield return (Detail(false, meridiem, 0, seconds), small, seconds, () => FaceRules.Column([line], side, w - (2 * side), h, place));
            }

            yield return (0, small, false, () => FaceRules.Column([Line(small, false, false)], 0, w, h, place));
        }

        /// <summary>One line: a city, what it says beside it, then its time; in the smallest text in a card under 30 high, the name alone.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Ends(ClockCity city)
        {
            foreach (var (step, body, side, from) in new[] { (FamilyType.BodyStrong, FamilyType.Body, FamilySpace.Inset, FaceRules.Strip), (FaceRules.CaptionStrong, FamilyType.Caption, FamilySpace.S1, 0) })
            {
                var row = from > 0;
                if (h < from || w < (row ? FaceRules.Narrow : Beside))
                {
                    continue;
                }

                var edge = bare ? 0 : side;
                var room = Math.Floor(w - (2 * edge));

                foreach (var (said, relation, grade, whole) in Wordings(city))
                {
                    if (relation is not null && !row)
                    {
                        continue;
                    }

                    // A name too long for its place in Body is said in Caption before it is cut, and is cut to what the time alone leaves of the row.
                    var least = Line(step, false, false).Held;
                    var name = measure(said, body) + FamilySpace.S2 + least <= room ? body : FamilyType.Caption;
                    var named = Math.Min(measure(said, name), Math.Floor(room - FamilySpace.S2 - least));
                    if (named < measure(said, name) && (whole || named < NameLeast))
                    {
                        continue;
                    }

                    foreach (var (time, seconds, meridiem) in Rich(step, room - named - FamilySpace.S2))
                    {
                        var left = room - time.Held - FamilySpace.S2;
                        if ((seconds || meridiem) && measure(said, name) > left)
                        {
                            // A name is not cut for what the time says beside itself.
                            continue;
                        }

                        if (relation is not null && measure(relation, FamilyType.Caption) > left - named - FamilySpace.S2)
                        {
                            continue;
                        }

                        yield return (Detail(true, meridiem, grade, seconds), step, seconds, () =>
                        {
                            var wide = relation is null ? Math.Min(left, measure(said, name)) : named;
                            List<FaceLine> lines = FaceRules.Column([new("city", [new(said, name, row ? ColourRole.TextPrimary : ColourRole.TextSecondary)], wide)], edge, wide, h, FacePlace.Start);
                            if (relation is not null)
                            {
                                lines.AddRange(FaceRules.Column([new("relation", [new(relation, FamilyType.Caption, ColourRole.TextSecondary)], measure(relation, FamilyType.Caption))], edge + named + FamilySpace.S2, left - named - FamilySpace.S2, h, FacePlace.Start));
                            }

                            return FaceRules.Row(lines, time, edge, room, h);
                        });
                    }
                }
            }
        }

        /// <summary>The time on one line, a city under it.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Lined()
        {
            var labels = Labels();
            foreach (var step in h >= FaceRules.OneLine ? FaceRules.Figures : [])
            {
                foreach (var (line, seconds, meridiem) in Rich(step, _inner - (FamilyType.BaseOf(step) > FamilyType.TitleSize ? FamilySpace.S2 : 0)))
                {
                    foreach (var (under, lab, said) in labels)
                    {
                        if (FaceRules.Cap(step) <= (_high - lab) * Fill)
                        {
                            yield return (Detail(under.Count > 0, meridiem, said, seconds), step, seconds, () => FaceRules.Column([line, .. under], _side, _inner, h, place));
                        }
                    }
                }
            }
        }

        /// <summary>The hours over the minutes, the seconds and AM or PM under them, then a city.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Stacked()
        {
            var labels = Labels();
            foreach (var step in h >= FaceRules.OneLine ? FaceRules.Figures.Append(FamilyType.BodyStrong) : [])
            {
                var hero = FamilyType.IsHero(step);
                var gap = Math.Max(6, Math.Round(step.FontSize * 0.16));
                var held = measure(says.Widest, step);
                if (held > _inner)
                {
                    continue;
                }

                FaceItem[] time =
                [
                    new("time", [new(says.Hour, step)], held, 0, Figure: true),
                    new("minutes", [new(says.Minute, step)], held, gap, Figure: true),
                ];
                foreach (var (after, seconds, meridiem) in After(step, gap, hero))
                {
                    FaceItem[] block = after is null ? time : [.. time, after];
                    foreach (var (under, lab, said) in labels)
                    {
                        if (FaceRules.Height(block) <= Math.Floor((_high - lab) * (hero ? StackFill : 1)))
                        {
                            yield return (Detail(under.Count > 0, meridiem, said, seconds), step, seconds, () => FaceRules.Column([.. block, .. under], _side, _inner, h, place));
                        }
                    }
                }
            }
        }

        /// <summary>The line under the minutes, ":18 AM" or less of it: Title under the large steps, else Caption; last nothing.</summary>
        private IEnumerable<(FaceItem? Line, bool Seconds, bool Meridiem)> After(TypeStep step, double gap, bool hero)
        {
            foreach (var small in hero ? new[] { FamilyType.Regular(FamilyType.Title) } : FamilyType.BaseOf(step) >= FamilyType.BigCap ? [FamilyType.Regular(FamilyType.Title), FamilyType.Caption] : [FamilyType.Caption])
            {
                foreach (var (seconds, meridiem) in new[] { (true, true), (false, true), (true, false) })
                {
                    if ((seconds && says.Second is null) || (meridiem && !Twelve))
                    {
                        continue;
                    }

                    List<FaceRun> runs = [];
                    var held = 0.0;
                    if (seconds)
                    {
                        runs.Add(new(says.Between + says.Second, small, ColourRole.TextSecondary));
                        held += measure(says.Between + says.Widest, small);
                    }

                    if (meridiem)
                    {
                        var space = seconds ? " " : string.Empty;
                        runs.Add(new(space + says.Meridiem, small, ColourRole.TextSecondary));
                        held += measure(space + says.WidestMeridiem, small);
                    }

                    if (held <= _inner)
                    {
                        yield return (new FaceItem("after", runs, held, gap, Figure: true), seconds, meridiem);
                    }
                }
            }

            yield return (null, false, false);
        }

        // ---------------------------------------------------------------- fitted, on a Transparent ground

        /// <summary>[S-21481] A form laid on a size: its lines and leaves, null where the card does not hold them.</summary>
        private delegate (List<FaceLine> Lines, List<ClockLeaf> Leaves)? Sized(TypeStep size);

        /// <summary>
        /// [S-21481] A Transparent card draws no edge, so the room a step leaves is seen as room round the clock: the steps decide what is said there, as on a
        /// card, and the time is then as large as the box holds it, in whichever of its forms is the largest.
        /// </summary>
        private (double Size, List<FaceLine> Lines, List<ClockLeaf> Leaves)? Fitted(IEnumerable<(int? Detail, bool Seconds, Sized At)> forms, int detail, bool seconds)
        {
            (double Size, List<FaceLine> Lines, List<ClockLeaf> Leaves)? best = null;
            foreach (var form in forms.Where(f => f.Detail == detail && f.Seconds == seconds))
            {
                // Every part grows with the size, so what does not fit at one fits at none above it.
                var (low, high) = (best?.Size ?? (FamilyType.CaptionSize - 1), Math.Ceiling(Math.Max(w, h) / LineInk.FaceCap));
                while (high - low > 1)
                {
                    var size = Math.Floor((low + high) / 2);
                    if (form.At(FamilyType.Fitted(size)) is { } laid)
                    {
                        (best, low) = ((size, laid.Lines, laid.Leaves), size);
                    }
                    else
                    {
                        high = size;
                    }
                }
            }

            return best;
        }

        /// <summary>From here up a size's widths are its share of <see cref="Scale"/>'s: the face has one drawing there, so a resize measures no text again.</summary>
        private const double Linear = 40, Scale = 400;

        private double Across(string text, TypeStep step)
            => step.FontSize < Linear ? measure(text, step) : Math.Ceiling(measure(text, FamilyType.Fitted(Scale, step.SemiBold)) * step.FontSize / Scale);

        /// <summary>The wordings of the time a form may have, the seconds and AM or PM each only where there are some.</summary>
        private IEnumerable<(bool Seconds, bool Meridiem)> Tails()
            => new[] { (true, true), (false, true), (true, false), (false, false) }.Where(t => (!t.Item1 || says.Second is not null) && (!t.Item2 || Twelve));

        /// <summary>The seconds and AM or PM after a fitted time, or under it.</summary>
        private (List<FaceRun> Runs, double Held) Tail(TypeStep size, TypeStep second, bool seconds, bool meridiem, bool led)
        {
            List<FaceRun> runs = [];
            var held = 0.0;
            var unit = FamilyType.FittedUnit(size);
            if (seconds)
            {
                runs.Add(new(says.Between + says.Second, second, ColourRole.TextSecondary));
                held += Across(says.Between + says.Widest, second);
            }

            if (meridiem)
            {
                var space = seconds || led ? " " : string.Empty;
                runs.Add(new(space + says.Meridiem, unit, ColourRole.TextSecondary));
                held += Across(space + says.WidestMeridiem, unit);
            }

            return (runs, held);
        }

        /// <summary>The room a digit keeps beside itself; none is known of another script's.</summary>
        private double Spare(TypeStep size) => char.IsAsciiDigit(says.Hour[0]) ? Math.Floor(size.FontSize * FaceRules.Bearing) : 0;

        private FaceItem FitLine(TypeStep size, bool seconds, bool meridiem)
        {
            var (runs, held) = Tail(size, FamilyType.Regular(size), seconds, meridiem, led: true);
            // Its last letter may be any script's, which keeps less room beside itself than a digit does.
            var end = !meridiem ? Spare(size) : says.Meridiem!.EndsWith('M') && says.WidestMeridiem!.EndsWith('M') ? Math.Floor(FamilyType.FittedUnit(size).FontSize * FaceRules.BearingOfM) : 0;

            // Twelve hours have two digits only behind a 1; an hour of one digit is so much narrower that it is held to the same.
            var one = Spare(size) > 0 ? Math.Floor(size.FontSize * FaceRules.BearingOfOne) : 0;
            var start = Twelve && says.Hour[0] == '1' && says.Hour.Length > 1 ? one : Spare(size);
            var least = Twelve && (says.Hour[0] == '1' || says.Hour.Length == 1) ? one : start;
            return new FaceItem("time", [new(Time, size), .. runs], held + Across(says.Widest + says.Between + says.Widest, size) - least - end, 0, Figure: true, new(start, end));
        }

        private List<FaceItem> FitStack(TypeStep size, bool seconds, bool meridiem)
        {
            var gap = Math.Max(4, Math.Round(size.FontSize * 0.16));
            var reach = new FaceReach(Spare(size), Spare(size));
            var held = Across(says.Widest, size) - reach.Start - reach.End;
            List<FaceItem> items = [new("time", [new(says.Hour, size)], held, 0, Figure: true, reach), new("minutes", [new(says.Minute, size)], held, gap, Figure: true, reach)];
            if (seconds || meridiem)
            {
                var (runs, wide) = Tail(size, FamilyType.FittedUnit(size), seconds, meridiem, led: false);
                items.Add(new("after", runs, wide, gap, Figure: true));
            }

            return items;
        }

        /// <summary>Lines one under the other in the middle of the box, the figures' own pixels inside it; null: they do not fit.</summary>
        private List<FaceLine>? FitColumn(IReadOnlyList<FaceItem> items, TypeStep size)
            => items.All(i => i.Held <= w) && FaceRules.Height(items) + (2 * FaceRules.Over(size)) <= h ? FaceRules.Column(items, 0, Math.Floor(w), h, place) : null;

        private static (List<FaceLine>, List<ClockLeaf>)? Only(List<FaceLine>? lines) => lines is null ? null : (lines, []);

        /// <summary>
        /// The city under a fitted time, on the step of the box's height: the time leaves it that step's line even where the box is too narrow for it, so
        /// a wider box never takes room from the time. Each with what it says.
        /// </summary>
        private List<(List<FaceItem> Items, int Said)> FitLabels()
        {
            if (says.City is not { } city)
            {
                return [([], 0)];
            }

            TypeStep[] steps = h >= 250 ? [FamilyType.Regular(FamilyType.Title), FamilyType.Body, FamilyType.Caption] : h >= FaceRules.Tall ? [FamilyType.Body, FamilyType.Caption] : [FamilyType.Caption];
            var gap = h >= FaceRules.Tall ? FamilySpace.S3 : h >= TwoLines ? FamilySpace.S2 : FamilySpace.S1;
            var all = new List<(List<FaceItem> Items, int Said)>();
            foreach (var (name, relation, grade, whole) in Wordings(city))
            {
                bool Holds(TypeStep step) => measure(name, step) + (relation is null ? 0 : measure(Point + relation, step)) <= w;
                var step = steps.FirstOrDefault(Holds);
                if (step.FontSize > 0)
                {
                    all.Add(([Named(name, step, w, relation, gap + steps[0].LineHeight - step.LineHeight)], grade));
                }
                else if (relation is not null && measure(relation, FamilyType.Caption) <= w)
                {
                    all.Add(([Named(name, FamilyType.Caption, w, null, gap), new FaceItem("relation", [new(relation, FamilyType.Caption, ColourRole.TextSecondary)], measure(relation, FamilyType.Caption))], grade));
                }
                else if (relation is null && !whole)
                {
                    all.Add(([Named(name, FamilyType.Caption, w, null, gap)], grade));
                }
            }

            return all;
        }

        /// <summary>The time on one line or the hours over the minutes, a city under them; and, for a low box, the city at its start and the time at its end.</summary>
        private IEnumerable<(int? Detail, bool Seconds, Sized At)> FitFigures()
        {
            // A box too small to name the city has its time alone.
            List<(List<FaceItem> Items, int Said)> labels = says.City is null ? FitLabels() : [.. FitLabels(), ([], 0)];
            foreach (var (seconds, meridiem) in Tails())
            {
                foreach (var (under, said) in labels)
                {
                    var detail = Detail(under.Count > 0, meridiem, said, seconds);
                    yield return (detail, seconds, size => Only(FitColumn([FitLine(size, seconds, meridiem), .. under], size)));
                    yield return (detail, seconds, size => Only(FitColumn([.. FitStack(size, seconds, meridiem), .. under], size)));
                }

                foreach (var (name, relation, grade, whole) in says.City is { } city ? Wordings(city) : [])
                {
                    yield return (Detail(true, meridiem, grade, seconds), seconds, size => Only(FitRow(name, relation, whole, FitLine(size, seconds, meridiem), size)));
                }
            }
        }

        /// <summary>The city at the box's start, what it says under it or, in a box too low for that, beside it, and the time at its end.</summary>
        private List<FaceLine>? FitRow(string name, string? relation, bool whole, FaceItem time, TypeStep size)
        {
            var step = FamilyType.Caption;
            var left = Math.Floor(w - time.Held - FamilySpace.S2);
            var two = relation is not null && h >= 2 * step.LineHeight;
            var named = measure(name, step);
            var beside = relation is null || two ? 0 : FamilySpace.S2 + measure(relation, step);
            if (time.Height + (2 * FaceRules.Over(size)) > h || h < step.LineHeight || left < (whole || relation is not null ? named + beside : Math.Min(named, NameLeast)) || (two && measure(relation!, step) > left))
            {
                return null;
            }

            named = Math.Min(named, left);
            List<FaceItem> words = [new("city", [new(name, step)], named)];
            if (two)
            {
                words.Add(new("relation", [new(relation!, step, ColourRole.TextSecondary)], measure(relation!, step)));
            }

            var lines = FaceRules.Column(words, 0, left, h, FacePlace.Start);
            if (beside > 0)
            {
                lines.AddRange(FaceRules.Column([new("relation", [new(relation!, step, ColourRole.TextSecondary)], measure(relation!, step))], named + FamilySpace.S2, left - named - FamilySpace.S2, h, FacePlace.Start));
            }

            return FaceRules.Row(lines, time, 0, Math.Floor(w), h);
        }

        /// <summary>The leaves side by side or one over the other, as large as the box holds them.</summary>
        private IEnumerable<(int? Detail, bool Seconds, Sized At)> FitLeaves()
        {
            foreach (var (under, said) in FitLabels())
            {
                foreach (var (stacked, seconds) in new[] { (false, true), (true, true), (false, false), (true, false) })
                {
                    if (seconds && says.Second is null)
                    {
                        continue;
                    }

                    yield return (Detail(under.Count > 0, Twelve, said, seconds), seconds, size =>
                    {
                        var (wide, tall) = (Math.Round(LeafWide * size.FontSize), 2 * Math.Round(LeafHigh * size.FontSize / 2));
                        var unit = FamilyType.FittedUnit(size);
                        var meridiem = Twelve ? new FaceItem("after", [new(says.Meridiem!, unit, ColourRole.TextSecondary)], Across(says.WidestMeridiem!, unit), Gap, Figure: true) : null;
                        return Leaved(size, stacked, seconds, Block(wide, tall, stacked, seconds ? 3 : 2, meridiem), under, Math.Floor(w), h);
                    });
                }
            }
        }

        /// <summary>The time in words on the largest size at which every sentence of the day stands whole.</summary>
        private IEnumerable<(int? Detail, bool Seconds, Sized At)> FitWords()
        {
            if (says.Words is not { } words)
            {
                yield break;
            }

            // Letters with nothing over the capitals stand by their ink; any other script keeps its whole line.
            var plain = words.Day.Append(words.Now).All(d => d.All(c => c < 'À' || c is >= 'ß' and < 'ɐ'));
            foreach (var (under, said) in FitLabels())
            {
                yield return (Detail(under.Count > 0, true, said, true), false, size =>
                {
                    var step = size with { LineHeight = Math.Round(size.FontSize * (plain ? 1.2 : 1.4)) };
                    var count = words.Day.Max(d => Count(d, step));
                    if (count > WordLines)
                    {
                        return null;
                    }

                    var (cap, tail) = plain ? (FaceRules.Cap(step), Math.Ceiling(step.FontSize * Descent)) : (step.LineHeight, 0);
                    if ((count * cap) + ((count - 1) * (step.LineHeight - cap)) + tail + under.Sum(i => i.Gap + i.Height) + FaceRules.Over(step) > h)
                    {
                        return null;
                    }

                    List<FaceItem> lines = [.. Set(words, step).Select((l, i) => plain ? l with { Figure = true, Gap = i > 0 ? step.LineHeight - cap : 0 } : l)];
                    List<FaceItem> items = under.Count > 0 ? [.. lines, under[0] with { Gap = under[0].Gap + tail }, .. under.Skip(1)] : lines;
                    return (FaceRules.Column(items, 0, Math.Floor(w), under.Count > 0 ? h : h - tail, place), []);
                });
            }
        }

        /// <summary>What a letter reaches under its line, in its size.</summary>
        private const double Descent = 0.22;

        // ---------------------------------------------------------------- a city

        /// <summary>The city's name over its time: a small card.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Over(ClockCity city)
        {
            foreach (var (said, _, grade, whole) in Wordings(city).Where(x => x.Relation is null))
            {
                foreach (var step in h >= FaceRules.Strip && !(whole && measure(said, FamilyType.Caption) > _inner) ? new[] { FamilyType.Title, FamilyType.BodyStrong } : [])
                {
                    var title = step == FamilyType.Title;
                    foreach (var (time, seconds, meridiem) in Rich(step, _inner - (title ? FamilySpace.S2 : 0), title ? 6 : FamilySpace.S1))
                    {
                        FaceItem[] items = [new("city", [new(said, FamilyType.Caption, ColourRole.TextSecondary)], Math.Min(_inner, measure(said, FamilyType.Caption))), time];
                        if (FaceRules.Height(items) <= h - (2 * (bare ? 0 : FamilySpace.S1)))
                        {
                            yield return (Detail(true, meridiem, grade, seconds), step, seconds, () => FaceRules.Column(items, _side, _inner, h, place));
                        }
                    }
                }
            }
        }

        /// <summary>A low wide card: the city over what it says, its time beside them.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Sided(ClockCity city)
        {
            foreach (var (said, relation, grade, _) in Wordings(city))
            {
                var named = measure(said, FamilyType.Body);
                foreach (var step in named > _inner / 2 ? [] : w >= 260 ? new[] { FamilyType.Big28, FamilyType.Title } : w >= 160 ? [FamilyType.Title] : [])
                {
                    foreach (var (time, seconds, meridiem) in Rich(step, _inner - named - Gap))
                    {
                        var left = _inner - time.Held - Gap;
                        List<FaceItem> words = [new("city", [new(said, FamilyType.Body)], Math.Min(left, named))];
                        if (relation is not null)
                        {
                            words.Add(new("relation", [new(relation, FamilyType.Caption, ColourRole.TextSecondary)], measure(relation, FamilyType.Caption)));
                        }

                        if (FaceRules.Height(words) <= _high && words.All(x => x.Held <= left))
                        {
                            yield return (Detail(true, meridiem, grade, seconds), step, seconds, ()
                                => FaceRules.Row(FaceRules.Column(words, _side, left, h, FacePlace.Start), time, _side, _inner, h));
                        }
                    }
                }
            }
        }

        /// <summary>A card near a tile's size: the city, its time, and AM or PM with what the city says.</summary>
        private IEnumerable<(int? Detail, TypeStep Step, bool Seconds, Func<List<FaceLine>> Lay)> Tiled(ClockCity city)
        {
            var step = FamilyType.Big28;
            var small = FamilyType.Caption;
            foreach (var seconds in says.Second is null ? new[] { false } : [true, false])
            {
                // Its AM stands in the line under, before what the city says.
                var time = Line(step, seconds, false, gap: 6);
                foreach (var (called, said, grade, whole) in time.Held > _inner ? [] : Wordings(city))
                {
                    var named = measure(called, FamilyType.Body) <= _inner ? FamilyType.Body : small;
                    var after = !Twelve ? said : said is null ? says.Meridiem : $"{says.Meridiem}, {said}";
                    var held = after is null ? 0 : measure(!Twelve ? said! : said is null ? says.WidestMeridiem! : $"{says.WidestMeridiem}, {said}", small);
                    List<FaceItem> items = [new("city", [new(called, named)], Math.Min(_inner, measure(called, named))), time];
                    if (after is not null)
                    {
                        items.Add(new("relation", [new(after, small, ColourRole.TextSecondary)], held, 6));
                    }

                    if (held <= _inner && !(whole && measure(called, named) > _inner) && FaceRules.Height(items) <= _high)
                    {
                        yield return (Detail(true, Twelve, grade, seconds), step, seconds, () => FaceRules.Column(items, _side, _inner, h, place));
                    }
                }
            }
        }

        /// <summary>
        /// What stands under a time: a city's name and what it says on one line, in Body or Caption, and in a narrow card on two; each with the height
        /// it takes from the time and how much it says. Nothing where there is no city.
        /// </summary>
        private List<(IReadOnlyList<FaceItem> Items, double Height, int Detail)> Labels()
        {
            if (says.City is not { } city)
            {
                return [([], 0, 0)];
            }

            var all = new List<(IReadOnlyList<FaceItem> Items, double Height, int Detail)>();
            foreach (var step in h >= FaceRules.Tall ? new[] { FamilyType.Body, FamilyType.Caption } : [FamilyType.Caption])
            {
                var gap = FamilyType.BaseOf(step) > FamilyType.CaptionSize ? FamilySpace.S3 : FamilySpace.S2;
                foreach (var (name, said, grade, whole) in Wordings(city))
                {
                    // A name that fits in Caption alone is not cut in Body.
                    if (measure(name, step) > _inner && (whole || step == FamilyType.Body))
                    {
                        continue;
                    }

                    if (said is null || measure(name, step) + measure(Point + said, step) <= _inner)
                    {
                        all.Add(([Named(name, step, _inner, said, gap)], gap + step.LineHeight, grade));
                    }
                    else if (measure(said, step) <= _inner)
                    {
                        all.Add(([Named(name, step, _inner, null, gap), new FaceItem("relation", [new(said, step, ColourRole.TextSecondary)], measure(said, step))], gap + (2 * step.LineHeight), grade));
                    }
                }
            }

            return all;
        }

        private const string Point = " · ";

        private FaceItem Named(string name, TypeStep step, double room, string? relation, double gap)
        {
            List<FaceRun> runs = [new(name, step)];
            if (relation is not null)
            {
                runs.Add(new(Point + relation, step, ColourRole.TextSecondary));
            }

            return new FaceItem("city", runs, Math.Min(room, FaceRules.Wide(runs, measure)), gap);
        }

        // ---------------------------------------------------------------- the dial

        /// <summary>The room a dial has of a side: 4 kept at each end of a small card, 12 of a large one, the dial never smaller between.</summary>
        private double Room(double side) => Math.Floor(bare ? side : side <= 92 ? side - FamilySpace.S2 : Math.Max(84, side - (2 * FamilySpace.Inset)));

        private ClockPlan Dialled(double side, bool seconds, List<FaceLine> lines, double? x = null, double? y = null)
        {
            side = Math.Floor(side);

            // A dial wider than the room between the margins of text stands in the card's middle.
            var margined = side <= _inner;
            return new(ClockShown.Dial, side, lines, new ClockDial(x ?? FaceRules.Begin(margined ? _side : 0, margined ? _inner : w, side, margined ? place : FacePlace.Middle), y ?? Math.Floor((h - side) / 2), side, seconds), []) { Seconds = seconds };
        }

        public ClockPlan Analog()
        {
            var city = says.City;
            if (w < Mark || h < FaceRules.Strip || (city is null ? h < FaceRules.OneLine && w >= FaceRules.Narrow : h < 60 && w >= Beside))
            {
                // A sentence is no longer in a row than beside the dial the card grows into.
                return city is not { Shorter.Count: > 0 } || w < Mark ? Digital(FamilyType.Title, style: false)
                    : new Laying(says with { City = At(w, Math.Max(h, TwoLines)).Least() }, w, h, bare, measure, place).Digital(FamilyType.Title, style: false);
            }

            var second = says.Second is not null;
            if (city is not null && Math.Min(w, h) < 60)
            {
                // The name has its room from 60 on: a smaller dial waits at the size it has there.
                return Dialled(Math.Min(36, Math.Min(Room(w), Room(h))), second, []);
            }

            var fit = Fit();
            var side = FaceGrowth.Hold(Face("dial"), w, h, (x, y) => At(x, y).Fit().Side, (x, y) => Math.Min(DialMost, Math.Min(x, y)) - DialUnder);
            var items = DialItems(fit);
            if (items.Count == 0)
            {
                return Dialled(side, second, []);
            }

            if (fit.Beside)
            {
                var words = Math.Ceiling(items.Max(i => i.Held));
                var x = FaceRules.Begin(_side, _inner, side + FamilySpace.S6 + words, place);
                return Dialled(side, second, FaceRules.Column(items, x + side + FamilySpace.S6, words, h, FacePlace.Start), x: x);
            }

            var height = side + items.Sum(i => i.Gap + i.Height);
            var y = Math.Max(Math.Floor((h - Room(h)) / 2), Math.Floor((h - height) / 2));
            return Dialled(side, second, FaceRules.Column(items, _side, _inner, FaceRules.Height(items), place, y + side + items[0].Gap), y: y);
        }

        /// <summary>The city with no longer wording than this card's dial has.</summary>
        private ClockCity Least()
        {
            var names = Told.Skip(Fit() is { At: >= 0 } fit ? fit.At : Told.Count - 1).Select(t => t.Name).ToList();
            return new ClockCity(names[0], []) { Shorter = names.Count > 1 ? names[1..] : names };
        }

        /// <summary>
        /// What a dial's card holds: the size of the time in figures (0: none), which of the city's relations (-1: none), the dial's side and whether the
        /// words stand beside it.
        /// </summary>
        private readonly record struct DialFit(int Detail, double Size, int At, double Side, bool Beside);

        /// <summary>
        /// The time stands wherever a dial of 48 has the room for it beside or over it, never by the card's shape, so it stands in every larger card too; then
        /// what the city says, then the figures' step. Beside or under: whichever leaves the larger dial, but a city stands under it in a card that is not
        /// clearly wider than high: the dial is the picture there.
        /// </summary>
        private DialFit Fit()
        {
            var alone = Math.Min(DialMost, Math.Min(Room(w), says.City is null ? Room(h) : Math.Max(Math.Min(Room(h) - FamilyType.Caption.LineHeight, 68), Room(h) - (2 * FamilyType.Caption.LineHeight))));
            var best = new DialFit(0, 0, -1, alone, false);
            var under = says.City is not null && w < BesideFrom * h;
            foreach (var step in DialSteps)
            {
                foreach (var at in says.City is null ? [-1] : Enumerable.Range(0, Told.Count))
                {
                    foreach (var beside in new[] { false, true })
                    {
                        if ((beside ? BesideIt(step, at) : UnderIt(step, at)) is { } side)
                        {
                            var fit = new DialFit(at < 0 ? 1 : 1 + Told[at].Said, step.FontSize, at, side, beside);
                            var more = (fit.Detail, under && !fit.Beside ? 1 : 0, fit.Size, fit.Side).CompareTo((best.Detail, under && !best.Beside ? 1 : 0, best.Size, best.Side));
                            best = more > 0 || (more == 0 && w >= BesideFrom * h) ? fit : best;
                        }
                    }
                }
            }

            return best;
        }

        /// <summary>What may stand of the city at the dial, the most first.</summary>
        private List<(string Name, string? Relation, int Said, bool Whole)> Told => _told ??= says.City is { } city ? [.. Wordings(city)] : [];

        private List<(string Name, string? Relation, int Said, bool Whole)>? _told;

        /// <summary>The steps of the figures at a dial.</summary>
        private static IEnumerable<TypeStep> DialSteps => FaceRules.Figures.Skip(1).Append(FamilyType.BodyStrong);

        /// <summary>The room beside the largest dial a card of this width has, however high it is: figures of 20 and more, and what a city says, stand in it alone.</summary>
        private double Aside => _inner - FamilySpace.S6 - DialAcross;

        private double DialAcross => Math.Min(DialMost, Math.Floor(w / DialWide) - (2 * _side));

        /// <summary>The side of a dial with the time on <paramref name="step"/> beside it; null: they do not fit.</summary>
        private double? BesideIt(TypeStep step, int at)
        {
            var time = Line(step, false, Twelve);
            var least = step == FamilyType.BodyStrong;
            if (time.Height > DialFigures * h && !least)
            {
                return null;
            }

            var (wide, high) = (time.Held, time.Height);
            if (at >= 0)
            {
                // The longest word a sentence keeps on a line; a name may be cut.
                var words = Lines(at, Math.Max(Aside, time.Held));
                if (words is null || (Told[at].Relation is { } relation && measure(relation, FamilyType.Caption) > Aside))
                {
                    return null;
                }

                wide = Math.Max(wide, words.Max(t => measure(t, FamilyType.Caption)));

                // A second line is asked of the largest figures a card this high may have, so they never take it away.
                high = words.Count > 1 || (Told[at].Relation is not null && Said(at, FamilyType.Caption) > Aside)
                    ? DialSteps.Max(s => FaceRules.Cap(s) <= DialFigures * h ? FaceRules.Cap(s) : 0) + FamilySpace.S2 + (2 * FamilyType.Caption.LineHeight)
                    : high + FamilySpace.S2 + FamilyType.Caption.LineHeight;
            }

            if (high > _high || (wide > Aside && !least))
            {
                return null;
            }

            var side = Math.Min(DialMost, Math.Min(Room(h), wide <= Aside ? DialAcross : Math.Floor(_inner - FamilySpace.S6 - wide)));
            return side >= DialLeast ? side : null;
        }

        /// <summary>A wording of the city in <paramref name="room"/> beside a dial: a name on one line, cut where it must be; a sentence whole on one line or, between two words, on two; null: it does not stand.</summary>
        private List<string>? Lines(int at, double room)
        {
            var (name, _, _, whole) = Told[at];
            if (!whole || measure(name, FamilyType.Caption) <= room)
            {
                return [name];
            }

            for (var i = name.LastIndexOf(' '); i > 0; i = name.LastIndexOf(' ', i - 1))
            {
                if (measure(name[..i], FamilyType.Caption) <= room)
                {
                    return measure(name[(i + 1)..], FamilyType.Caption) <= room ? [name[..i], name[(i + 1)..]] : null;
                }
            }

            return null;
        }

        /// <summary>The side of a dial with the time on <paramref name="step"/> under it; null: they do not fit.</summary>
        private double? UnderIt(TypeStep step, int at)
        {
            var time = Line(step, false, Twelve);
            var most = Math.Min(DialMost, Room(w));
            var top = h - Math.Ceiling((h - Room(h)) / 2) - (bare ? 1 : FaceRules.FootOf(h, bare)) - DialGap;
            var small = step == FamilyType.BodyStrong || BesideIt(step, at < 0 ? -1 : Told.Count - 1) is not null;
            if (time.Held > _inner)
            {
                return null;
            }

            if (at < 0)
            {
                var side = Math.Floor(Math.Min(most, top - time.Height));
                return side < DialLeast || (!small && side < DialOver * FamilyType.BaseOf(step)) ? null : side;
            }

            if ((Told[at].Whole || Told[at].Relation is not null) && Said(at, FamilyType.Caption) > _inner)
            {
                return null;
            }

            // What joins is asked of the room under the least text, so neither the figures nor what the city says takes the other's place.
            var room = top - CityGap - FamilyType.Caption.LineHeight;
            var dial = Math.Floor(Math.Min(most, room - time.Height - ((CityStep(at, _inner) ?? FamilyType.Caption).LineHeight - FamilyType.Caption.LineHeight)));
            return dial < DialLeast || (!small && Math.Min(most, room - time.Height) < DialOver * FamilyType.BaseOf(step))
                || (Told[at].Said > 0 && room - FaceRules.Cap(FamilyType.BodyStrong) < DialKeeps * h) ? null : dial;
        }

        private double DialGap => h >= 260 ? FamilySpace.S4 : h >= FaceRules.Tall ? (says.City is null ? FamilySpace.S3 : FamilySpace.S2) : FamilySpace.S1;

        private double CityGap => h >= 260 ? FamilySpace.S3 : FamilySpace.S2;

        /// <summary>Body for a city's line in a high card that holds it whole; null: Caption.</summary>
        private TypeStep? CityStep(int at, double room) => h >= 200 && Said(at, FamilyType.Body) <= room ? FamilyType.Body : null;

        /// <summary>The lines at a dial: the time, then the city with what it says, on a line of its own where one does not hold both.</summary>
        private List<FaceItem> DialItems(DialFit fit)
        {
            List<FaceItem> items = [];
            if (fit.Size > 0)
            {
                items.Add(Line(DialSteps.First(s => s.FontSize == fit.Size), false, Twelve, gap: DialGap));
            }

            if (says.City is null)
            {
                return items;
            }

            if (items.Count == 0)
            {
                // A dial alone has the shortest there is to say under it.
                var (called, _, _, whole) = Told[^1];
                return whole && measure(called, FamilyType.Caption) > _inner ? items
                    : [Named(called, FamilyType.Caption, _inner, null, Math.Clamp(Math.Floor(Room(h) - fit.Side - FamilyType.Caption.LineHeight), 0, Gap))];
            }

            var (name, relation, _, _) = Told[fit.At];
            if (!fit.Beside)
            {
                items.Add(Named(name, CityStep(fit.At, _inner) ?? FamilyType.Caption, _inner, relation, CityGap));
                return items;
            }

            // Beside the dial there is what the largest one leaves, or the time's own width where that is more.
            var room = Math.Max(Aside, items[0].Held);
            var lines = Lines(fit.At, room)!;
            room = Math.Max(room, lines.Max(t => measure(t, FamilyType.Caption)));
            if (relation is null && lines.Count == 1)
            {
                var step = CityStep(fit.At, room) ?? FamilyType.Caption;
                items.Add(Named(name, step, room, null, step == FamilyType.Caption ? FamilySpace.S2 : CityGap));
            }
            else if (relation is not null && Said(fit.At, FamilyType.Caption) <= room)
            {
                var step = CityStep(fit.At, room) ?? FamilyType.Caption;
                items.Add(Named(name, step, room, relation, step == FamilyType.Caption ? FamilySpace.S2 : CityGap));
            }
            else
            {
                var second = relation ?? lines[1];
                var own = h >= 200 && measure(lines[0], FamilyType.Body) <= room && measure(second, FamilyType.Body) <= room && items[0].Height + CityGap + (2 * FamilyType.Body.LineHeight) <= _high ? FamilyType.Body : FamilyType.Caption;
                items.Add(Named(lines[0], own, room, null, own == FamilyType.Caption ? FamilySpace.S2 : CityGap));
                items.Add(new("relation", [new(second, own, relation is null ? ColourRole.TextPrimary : ColourRole.TextSecondary)], measure(second, own)));
            }

            return items;
        }

        /// <summary>The width of a wording of the city with what it says after its name.</summary>
        private double Said(int at, TypeStep step) => measure(Told[at].Name, step) + (Told[at].Relation is { } relation ? measure(Point + relation, step) : 0);

        // ---------------------------------------------------------------- the flip clock

        public ClockPlan Flip()
        {
            // The figures before the first leaves are no larger than the leaves are, and have the seconds only where the leaves of a higher card hold them.
            var form = Leaves();
            if (form is not null && bare && Fitted(FitLeaves(), form.Detail, form.Seconds) is { } fit)
            {
                return new(ClockShown.Leaves, fit.Size, fit.Lines, null, fit.Leaves) { Seconds = form.Seconds };
            }

            return form is null ? (says.Second is null || At(w, Math.Max(h, TwoLines)).Leaves()?.Seconds == true ? this : new Laying(says with { Second = null }, w, h, bare, measure, place)).Digital(FamilyType.Big28, style: false) : Leaved().First(l => l.Form.Detail == form.Detail && l.Form.Step == form.Step).Plan();
        }

        private FaceForm? Leaves() => Pick("flip", laying => laying.Leaved().Select(l => l.Form));

        /// <summary>Leaves on <paramref name="step"/>: a leaf's box, the room they take together with AM or PM, and that.</summary>
        private (double Wide, double Tall, double Across, double Down, FaceItem? Meridiem) Block(TypeStep step, bool stacked, int count)
        {
            var unit = stacked ? FamilyType.Regular(FamilyType.Title) : UnitOf(step);
            return Block(Math.Round(LeafWide * step.FontSize), 2 * Math.Round(LeafHigh * step.FontSize / 2), stacked, count,
                Twelve ? new FaceItem("after", [new(says.Meridiem!, unit, ColourRole.TextSecondary)], measure(says.WidestMeridiem!, unit), Gap, Figure: true) : null);
        }

        private static (double Wide, double Tall, double Across, double Down, FaceItem? Meridiem) Block(double wide, double tall, bool stacked, int count, FaceItem? meridiem)
            => stacked ? (wide, tall, wide, (count * tall) + ((count - 1) * FamilySpace.S2) + (meridiem is null ? 0 : Gap + meridiem.Height), meridiem)
                : (wide, tall, (count * wide) + ((count - 1) * FamilySpace.S2) + (meridiem is null ? 0 : Gap + meridiem.Held), tall, meridiem);

        /// <summary>The leaves of <paramref name="block"/> in the card's middle with <paramref name="items"/> under them; null: <paramref name="room"/> by <paramref name="high"/> does not hold them.</summary>
        private (List<FaceLine> Lines, List<ClockLeaf> Leaves)? Leaved(TypeStep step, bool stacked, bool seconds, (double Wide, double Tall, double Across, double Down, FaceItem? Meridiem) block, IReadOnlyList<FaceItem> items, double room, double high)
        {
            var (wide, tall, across, down, meridiem) = block;
            var lab = items.Sum(i => i.Gap + i.Height);
            if (across > room || meridiem?.Held > room || down + lab > high)
            {
                return null;
            }

            string[] texts = seconds ? [says.Hour, says.Minute, says.Second!] : [says.Hour, says.Minute];
            var x = FaceRules.Begin(_side, _inner, across, place);
            var y = Math.Floor((h - down - lab) / 2);
            List<ClockLeaf> leaves = [.. texts.Select((t, i) => new ClockLeaf(x + (stacked ? 0 : i * (wide + FamilySpace.S2)), y + (stacked ? i * (tall + FamilySpace.S2) : 0), wide, tall, step, t))];
            List<FaceLine> lines = [];
            if (meridiem is not null)
            {
                lines.AddRange(stacked
                    ? FaceRules.Column([meridiem], _side, _inner, meridiem.Height, place, y + down - meridiem.Height)
                    : FaceRules.Column([meridiem], x + across - meridiem.Held, meridiem.Held, tall, FacePlace.Start, y));
            }

            if (items.Count > 0)
            {
                lines.AddRange(FaceRules.Column(items, _side, _inner, FaceRules.Height(items), place, y + down + items[0].Gap));
            }

            return (lines, leaves);
        }

        /// <summary>Whether the card has room for the hours' and the minutes' leaves of a clock that says nothing else.</summary>
        private bool Holds(bool stacked)
        {
            var (_, _, across, down, meridiem) = Block(FamilyType.Big28, stacked, 2);
            return across <= _inner && down <= _high && !(meridiem?.Held > _inner);
        }

        /// <summary>
        /// The leaves in a row or one under the other. On the least step only for a city's name: a card that holds the leaves of a clock without one
        /// holds them with it too, so the leaves come by the card alone.
        /// </summary>
        private IEnumerable<(FaceForm Form, Func<ClockPlan> Plan)> Leaved()
        {
            if (w < Mark || h < FaceRules.OneLine)
            {
                yield break;
            }

            var labels = Labels();
            var plain = says.City is not null && (Holds(false) || Holds(true));
            foreach (var step in FaceRules.Figures.SkipLast(plain ? 0 : 1))
            {
                foreach (var (stacked, seconds) in new[] { (false, true), (true, true), (false, false), (true, false) })
                {
                    if (seconds && says.Second is null)
                    {
                        continue;
                    }

                    var block = Block(step, stacked, seconds ? 3 : 2);
                    foreach (var (under, lab, said) in labels)
                    {
                        // The least leaves stand closer, as a name over its time does.
                        var tight = under.Count > 0 && step == FamilyType.Title ? under[0].Gap - FamilySpace.S1 : 0;
                        var items = tight > 0 ? [under[0] with { Gap = FamilySpace.S1 }, .. under.Skip(1)] : under;
                        var room = tight > 0 ? h - (2 * (bare ? 0 : FamilySpace.S1)) : _high;
                        if (Detail(items.Count > 0, Twelve, said, seconds) is { } detail && block.Down + lab - tight <= room && Leaved(step, stacked, seconds, block, items, _inner, room) is { } laid)
                        {
                            yield return (new FaceForm(detail, step, 1, seconds, () => []), () => new(ClockShown.Leaves, step.FontSize, laid.Lines, null, laid.Leaves) { Seconds = seconds });
                        }
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the words

        public ClockPlan Words()
        {
            var form = FaceGrowth.Pick(Face("words"), Most, w, h, (x, y) => At(x, y).Worded());
            if (form is not null && bare && Fitted(FitWords(), form.Detail, false) is { } fit)
            {
                return new(ClockShown.Words, fit.Size, fit.Lines, null, []);
            }

            return form is null ? Digital(FamilyType.Title, style: false) : new(ClockShown.Words, form.Step.FontSize, form.Lay(), null, []);
        }

        private IEnumerable<FaceForm> Worded()
        {
            if (says.Words is not { } words || w < FaceRules.Narrow || h < FaceRules.OneLine)
            {
                yield break;
            }

            var labels = Labels();
            foreach (var step in WordSteps)
            {
                // Its lines' leading stands over the first and under the last: in a card half of one may leave the inset.
                var spare = bare ? 0 : FamilySpace.S1 * 1.5;
                var lines = words.Day.Max(s => Count(s, step));
                foreach (var (items, lab, said) in labels)
                {
                    if (lines <= Math.Min(WordLines, Math.Floor((_high - lab + spare) / step.LineHeight)) && Detail(items.Count > 0, true, said, true) is { } detail)
                    {
                        yield return new FaceForm(detail, step, 2, false, () => FaceRules.Column([.. Set(words, step), .. items], _side, _inner, h, place));
                    }
                }
            }
        }

        /// <summary>A word's width: a fitted size's from the one width it is a share of.</summary>
        private double Of(string text, TypeStep step) => bare ? Across(text, step) : measure(text, step);

        /// <summary>A space between two words: measured before a letter, for a text block leaves it out at its end.</summary>
        private double Space(TypeStep step) => Of(" n", step) - Of("n", step);

        private static List<string> Tokens(string text) => [.. text.Split(' ', StringSplitOptions.RemoveEmptyEntries)];

        /// <summary>How many lines a sentence takes on <paramref name="step"/>; more than any card holds where a word alone does not fit.</summary>
        private int Count(string text, TypeStep step)
        {
            var (count, used, space) = (1, 0.0, Space(step));
            foreach (var word in Tokens(text))
            {
                var wide = Of(word, step);
                if (wide > _inner)
                {
                    return int.MaxValue;
                }

                var with = used > 0 ? used + space + wide : wide;
                (count, used) = with <= _inner ? (count, with) : (count + 1, wide);
            }

            return count;
        }

        /// <summary>The sentence on as few lines as it takes, broken so that the widest is as narrow as it can be.</summary>
        private List<FaceItem> Set(ClockWords words, TypeStep step)
        {
            var tokens = Tokens(words.Now);
            var count = Count(words.Now, step);
            var space = Space(step);
            double Span(int from, int to) => Enumerable.Range(from, to - from).Sum(i => Of(tokens[i], step)) + ((to - from - 1) * space);

            // best[n][i]: the least widest line of the first i words on n lines, and where its last line begins.
            var best = new (double Wide, int From)[count + 1, tokens.Count + 1];
            for (var n = 1; n <= count; n++)
            {
                for (var i = n; i <= tokens.Count; i++)
                {
                    best[n, i] = (double.PositiveInfinity, 0);
                    for (var from = n - 1; from < i; from++)
                    {
                        if ((n == 1) != (from == 0))
                        {
                            continue;
                        }

                        var wide = Math.Max(n == 1 ? 0 : best[n - 1, from].Wide, Span(from, i));
                        if (wide < best[n, i].Wide)
                        {
                            best[n, i] = (wide, from);
                        }
                    }
                }
            }

            var items = new List<FaceItem>();
            var end = tokens.Count;
            for (var n = count; n >= 1; n--)
            {
                var from = best[n, end].From;
                List<FaceRun> runs = [];
                var lead = Math.Clamp(words.Lead - from, 0, end - from);
                if (lead > 0)
                {
                    runs.Add(new(string.Join(' ', tokens.Skip(from).Take(lead)), FamilyType.Regular(step), ColourRole.TextSecondary));
                }

                if (lead < end - from)
                {
                    runs.Add(new((lead > 0 ? " " : string.Empty) + string.Join(' ', tokens.Skip(from + lead).Take(end - from - lead)), step));
                }

                items.Insert(0, new FaceItem(n == 1 ? "time" : "words" + n.ToString(System.Globalization.CultureInfo.InvariantCulture), runs, Math.Min(_inner, FaceRules.Wide(runs, Of))));
                end = from;
            }

            return items;
        }
    }
}
