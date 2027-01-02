using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.WeatherNow;

/// <summary>What a part of the card is.</summary>
public enum NowSlot
{
    Sky,
    Degrees,
    Words,

    /// <summary>The place, or since when an old reading holds.</summary>
    Under,

    /// <summary>The warning before <see cref="Under"/> of an old reading.</summary>
    Mark,
    Name,
    Value,
}

public enum NowAlign
{
    Start,
    Middle,
    End,
}

/// <summary>One part where it stands, from the card's top left corner.</summary>
/// <param name="Fact">Which value a name or a figure is of.</param>
public sealed record NowPart(NowSlot Slot, GraphBox Box, TypeStep Step, string Text, ColourRole Role, NowAlign Align, int Fact = 0);

/// <summary>
/// [S-24910] [S-24911] The weather summary's own layout: the sky as a large icon, the temperature and the sky in words, the place, and the current
/// values where there is room. One ladder of sizes, each with more or larger than the one before, in the arrangement a box has room for; so a larger
/// card never says less nor says it smaller. Pure.
/// </summary>
public static class WeatherNowFace
{
    /// <summary>The widest temperatures there are, whose room a card keeps: colder weather changes no layout.</summary>
    internal static readonly string[] Widest = ["-88°", "108°"];

    /// <summary>A card narrower than this is one column in its middle.</summary>
    private const double Column = 100;

    private enum Arrangement
    {
        /// <summary>One line: icon, temperature, words, and the place at its end.</summary>
        Strip,

        /// <summary>Icon and temperature, the words over the place beside them.</summary>
        Row,

        /// <summary>The icon, all the words beside it.</summary>
        Side,

        /// <summary>Icon and temperature in a line, the words under it.</summary>
        Over,

        /// <summary>The icon over everything.</summary>
        Tall,
    }

    private enum FactsAt
    {
        None,

        /// <summary>A line each, the name at one end and the figure at the other.</summary>
        RowsUnder,

        /// <summary>Side by side, each name over its figure.</summary>
        ColumnsUnder,
        RowsBeside,
        ColumnsBeside,
    }

    /// <param name="Full">A size that comes only with the current values: what a card gains next is them, then the larger type.</param>
    private sealed record Size(double Icon, TypeStep Degrees, double Gap, bool Full = false)
    {
        /// <summary>The sky in words: a large temperature has a larger line under it.</summary>
        public TypeStep Words => Degrees.FontSize > FamilyType.Big40.FontSize ? FamilyType.Title : FamilyType.BodyStrong;
    }

    private static Size[] Sizes =>
    [
        new(FamilyShape.Icon, MeterSteps.Of(MeterStep.Least), FamilySpace.S1),
        new(FamilyShape.Icon, FamilyType.Caption with { SemiBold = true }, FamilySpace.S1),
        new(FamilyShape.Icon, FamilyType.BodyStrong, FamilySpace.S1),
        new(FamilyShape.IconLarge, FamilyType.BodyStrong, FamilySpace.S1),
        new(FamilyShape.IconLarge, FamilyType.Title, FamilySpace.S1),
        new(FamilyShape.IconLarge, FamilyType.Figure(FamilyType.Big28), FamilySpace.S2),
        new(FamilyShape.IconHuge, FamilyType.Figure(FamilyType.Big28), FamilySpace.S3),
        new(FamilyShape.IconHuge, FamilyType.Figure(FamilyType.Big40), FamilySpace.S3),
        new(IconHero, FamilyType.Figure(FamilyType.Big40), FamilySpace.S3),
        new(IconFull, FamilyType.Figure(FamilyType.Big40), FamilySpace.S4),
        new(IconFull, FamilyType.Figure(FamilyType.Hero68), FamilySpace.S4, Full: true),
        new(IconMost, FamilyType.Figure(FamilyType.Hero96), FamilySpace.S6, Full: true),
    ];

    /// <summary>The icon's sizes over the family's three: the Hero steps, which a glyph read from across the room has. From the second on a card takes the current values under the weather.</summary>
    private const double IconHero = 68, IconFull = 96, IconMost = 136;

    private static TypeStep Small => FamilyType.Caption;

    /// <summary>The least room words are given: beside the temperature, and in a column of their own.</summary>
    private static double WordRoom => CardForms.Of(88);

    private static double Narrow => CardForms.Of(56);

    /// <summary>A line of the values, and a name over its figure.</summary>
    private static double FactRow => FamilyType.Body.LineHeight + FamilySpace.S1;

    private static double FactColumn => Small.LineHeight + FamilyType.Body.LineHeight;

    /// <param name="place">[S-25150] Where the person put the content across the card; null: nobody did, so it begins at the start edge, and in a narrow card stands in the middle.</param>
    public static IReadOnlyList<NowPart> Lay(NowSays says, double width, double height, bool bare, TextWidth ruler, NowAlign? place = null)
    {
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(ruler);
        return new Draft(says, width, height, bare, ruler, place).Fit();
    }

    private sealed class Draft
    {
        private readonly NowSays _says;
        private readonly TextWidth _ruler;
        private readonly double _x, _y, _w, _h;

        /// <summary>Where the content stands. At the end edge it is laid as from the start one, then turned over ([S-25151]).</summary>
        private readonly NowAlign _place;

        /// <summary>The temperature alone: in the middle unless the person put it elsewhere.</summary>
        private readonly NowAlign _alone;
        private readonly double _factRow, _factColumn, _beside;
        private readonly List<NowPart> _parts = [];

        public Draft(NowSays says, double width, double height, bool bare, TextWidth ruler, NowAlign? place)
        {
            // The insets are the same wherever it stands, so an alignment changes nothing of what fits.
            var narrow = width < CardForms.Of(Column);
            (_says, _ruler, _place, _alone) = (says, ruler, place ?? (narrow ? NowAlign.Middle : NowAlign.Start), place ?? NowAlign.Middle);
            (_x, _y) = (bare ? 0 : Math.Round(narrow ? FamilySpace.CentredInsetAt(width) : FamilySpace.InsetAt(width)), bare ? 0 : Math.Round(FamilySpace.CentredInsetAt(height)));
            (_w, _h) = (width - (2 * _x), height - (2 * _y));
            if (says.Facts.Count > 0)
            {
                _factRow = says.Facts.Max(f => Wide(f.Name, Small) + FamilySpace.S3 + Wide(f.Held, FamilyType.Body));
                _factColumn = says.Facts.Max(f => Math.Max(Wide(f.Name, Small), Wide(f.Held, FamilyType.Body))) + FamilySpace.S3;

                // From one width on the values stand beside the weather at every height: the width their columns have beside the widest line.
                _beside = Sizes.Where(s => s.Icon <= IconHero).Max(s => Lead(s) + Held(s) + s.Gap + WordRoom) + FamilySpace.S6 + (_factColumn * says.Facts.Count);
            }
        }

        private double Wide(string text, TypeStep step) => Math.Ceiling(_ruler(text, step));

        private double Held(Size size) => Widest.Max(w => Wide(w, size.Degrees));

        /// <summary>The icon and what is free after it; nothing without a reading.</summary>
        private double Lead(Size size) => _says.Glyph is null ? 0 : size.Icon + size.Gap;

        private double Icon(Size size) => _says.Glyph is null ? 0 : size.Icon;

        public IReadOnlyList<NowPart> Fit()
        {
            var sizes = Sizes;
            foreach (var (words, under) in new[] { (true, true), (true, false), (false, false) })
            {
                if (under && _says.Under is null)
                {
                    continue;
                }

                for (var at = sizes.Length - 1; at >= 0; at--)
                {
                    foreach (var facts in new[] { FactsAt.RowsBeside, FactsAt.ColumnsBeside, FactsAt.RowsUnder, FactsAt.ColumnsUnder, FactsAt.None })
                    {
                        if (!Takes(facts, sizes[at], words, under))
                        {
                            continue;
                        }

                        foreach (var way in new[] { Arrangement.Side, Arrangement.Row, Arrangement.Over, Arrangement.Tall, Arrangement.Strip })
                        {
                            if (Need(way, sizes[at], words, under, facts) is { } need && need.Width <= _w && need.Height <= _h)
                            {
                                Stand(way, sizes[at], words, under, facts, need);
                                return _parts;
                            }
                        }
                    }
                }
            }

            // Not even the icon fits beside or over it: the temperature alone.
            var step = sizes.Take(2).Select(s => s.Degrees).LastOrDefault(s => Widest.Max(w => Wide(w, s)) <= _w && s.LineHeight <= _h, sizes[0].Degrees);

            // In the narrowest box the sign goes before the figure is cut.
            var figure = Wide(_says.Degrees, step) <= _w ? _says.Degrees : _says.Degrees.TrimEnd('°');
            Put(NowSlot.Degrees, new(0, CardForms.Middle(_h, step.LineHeight), _w, step.LineHeight), step, figure, ColourRole.TextPrimary, _alone);
            return _parts;
        }

        private bool Takes(FactsAt facts, Size size, bool words, bool under)
        {
            // The words come before anything larger, and the place before anything larger than this.
            if ((!words && size.Icon > FamilyShape.Icon) || (!under && _says.Under is not null && size.Degrees.FontSize > FamilyType.Title.FontSize))
            {
                return false;
            }

            if (_says.Facts.Count == 0)
            {
                // Without a reading there is nothing to say as large as one.
                return facts == FactsAt.None && !(size.Full && _says.Glyph is null);
            }

            var beside = words && _w >= _beside;
            return facts switch
            {
                FactsAt.None => !size.Full && (!beside || _h < FactColumn),
                FactsAt.RowsBeside or FactsAt.ColumnsBeside => beside,
                // Past this width a name and its figure are too far apart to be read as one line.
                FactsAt.RowsUnder => words && !beside && size.Icon >= IconFull && _w <= 3 * _factRow,
                _ => words && !beside && size.Icon >= IconFull,
            };
        }

        /// <summary>The room an arrangement needs; null where it does not say this much.</summary>
        private (double Width, double Height)? Need(Arrangement way, Size size, bool words, bool under, FactsAt facts)
        {
            var (degrees, line, icon) = (Held(size), size.Degrees.LineHeight, Icon(size));
            var said = (words ? size.Words.LineHeight : 0) + (under ? Small.LineHeight : 0);
            var (mini, small) = (size.Degrees.FontSize < FamilyType.Body.FontSize, size.Degrees.FontSize <= FamilyType.Body.FontSize);
            (double Width, double Height)? need = way switch
            {
                Arrangement.Strip when size.Icon <= FamilyShape.Icon && !(words && mini)
                    => (Lead(size) + degrees + (words ? FamilySpace.S2 + WordRoom : 0) + (under ? FamilySpace.S3 + WordRoom : 0), Math.Max(icon, line)),
                Arrangement.Row when words && under && !small => (Lead(size) + degrees + size.Gap + WordRoom, Math.Max(Math.Max(icon, line), said)),
                Arrangement.Side when words && size.Icon > FamilyShape.Icon && !(under && small) => (Lead(size) + Math.Max(degrees, WordRoom), Math.Max(icon, line + said)),
                Arrangement.Over when !mini && !(under && small) => (Math.Max(Lead(size) + degrees, words ? Narrow : 0), Math.Max(icon, line) + said),
                Arrangement.Tall when !(words && mini) && !(under && small) => (Math.Max(Math.Max(icon, degrees), words ? Narrow : 0), icon + line + said),
                _ => null,
            };
            if (need is not { } own)
            {
                return null;
            }

            var count = _says.Facts.Count;
            return facts switch
            {
                FactsAt.RowsUnder => (Math.Max(own.Width, _factRow), own.Height + FamilySpace.S3 + (FactRow * count)),
                FactsAt.ColumnsUnder => (Math.Max(own.Width, _factColumn * count), own.Height + FamilySpace.S3 + FactColumn),
                FactsAt.RowsBeside => (own.Width + FamilySpace.S6 + _factRow, Math.Max(own.Height, FactRow * count)),
                FactsAt.ColumnsBeside => (own.Width + FamilySpace.S6 + (_factColumn * count), Math.Max(own.Height, FactColumn)),
                _ => own,
            };
        }

        private void Stand(Arrangement way, Size size, bool words, bool under, FactsAt facts, (double Width, double Height) need)
        {
            var tall = need.Height;
            var top = CardForms.Middle(_h, tall);
            var (icon, line, lead) = (Icon(size), size.Degrees.LineHeight, Lead(size));
            var degrees = Math.Min(Wide(_says.Degrees, size.Degrees), _w - (way is Arrangement.Tall ? 0 : lead));
            var said = (words ? size.Words.LineHeight : 0) + (under ? Small.LineHeight : 0);

            // What the weather itself has of the card: all of it but the values' room.
            var wide = facts switch
            {
                FactsAt.RowsBeside => _w - FamilySpace.S6 - Math.Min(_factRow + _w - need.Width, _factRow * 2),
                FactsAt.ColumnsBeside => _w - FamilySpace.S6 - (_factColumn * _says.Facts.Count),
                _ => _w,
            };
            var high = facts switch
            {
                FactsAt.RowsUnder => tall - FamilySpace.S3 - (FactRow * _says.Facts.Count),
                FactsAt.ColumnsUnder => tall - FamilySpace.S3 - FactColumn,
                _ => tall,
            };

            // [S-25152] In the middle the weather is as wide as it is drawn, and it and the values beside it move in by half of what is free.
            var (from, factsFrom, factsTo) = (0d, wide + FamilySpace.S6, _w);
            var place = way == Arrangement.Strip && under ? PlaceRoom(wide - lead - degrees - FamilySpace.S2) : 0;
            var beside = facts is FactsAt.RowsBeside or FactsAt.ColumnsBeside;
            if (_place == NowAlign.Middle && (beside || way is not (Arrangement.Over or Arrangement.Tall)))
            {
                var drawn = Math.Min(wide, Drawn(way, size, words, under, lead + degrees, lead, place, wide));
                var free = wide - drawn;
                from = Math.Floor((free + (facts == FactsAt.ColumnsBeside ? FamilySpace.S2 : 0)) / 2);
                place = PlaceDrawn(place);
                (wide, factsFrom, factsTo) = (drawn, factsFrom - free + from, factsTo - free + from);
            }

            // Within its room a line begins at the start edge, or stands in the middle where the icon stands over it.
            var align = _place == NowAlign.Middle ? NowAlign.Middle : NowAlign.Start;
            switch (way)
            {
                case Arrangement.Strip or Arrangement.Over:
                {
                    var head = Math.Max(icon, line);
                    var x = from + (way == Arrangement.Over && _place == NowAlign.Middle ? Math.Max(0, Math.Floor((wide - lead - degrees) / 2)) : 0);
                    var y = top + CardForms.Middle(high, head + (way == Arrangement.Over ? said : 0));
                    Sky(size, x, y + CardForms.Middle(head, icon));
                    Degrees(size, x + lead, y + CardForms.Middle(head, line), degrees, NowAlign.Start);
                    if (way == Arrangement.Over)
                    {
                        Say(size, from, y + head, wide, words, under, align);
                        break;
                    }

                    if (words)
                    {
                        var (start, end) = (from + lead + degrees + FamilySpace.S2, from + wide);
                        if (under)
                        {
                            Under(end - place, y + CardForms.Middle(head, Small.LineHeight), place, NowAlign.Start);
                            end -= place + FamilySpace.S3;
                        }

                        Words(start, y + CardForms.Middle(head, size.Words.LineHeight), end - start, size.Words, NowAlign.Start);
                    }

                    break;
                }

                case Arrangement.Row:
                {
                    Sky(size, from, top + CardForms.Middle(high, icon));
                    Degrees(size, from + lead, top + CardForms.Middle(high, line), degrees, NowAlign.Start);
                    var start = lead + degrees + size.Gap;
                    Say(size, from + start, top + CardForms.Middle(high, said), wide - start, words, under, NowAlign.Start);
                    break;
                }

                case Arrangement.Side:
                {
                    Sky(size, from, top + CardForms.Middle(high, icon));
                    var y = top + CardForms.Middle(high, line + said);

                    // Without an icon beside them the lines stand on one axis.
                    var set = lead > 0 ? NowAlign.Start : align;
                    Degrees(size, from + lead, y, wide - lead, set);
                    Say(size, from + lead, y + line, wide - lead, words, under, set);
                    break;
                }

                case Arrangement.Tall:
                    Sky(size, from + (_place == NowAlign.Middle ? Math.Floor((wide - icon) / 2) : 0), top);
                    Degrees(size, from, top + icon, wide, align);
                    Say(size, from, top + icon + line, wide, words, under, align);
                    break;
            }

            Facts(facts, top, tall, factsFrom, factsTo);
        }

        /// <summary>The room the place has at the end of a line that leaves <paramref name="room"/> for it and the words.</summary>
        private double PlaceRoom(double room) => Math.Min(Wide(_says.Under!, Small) + (_says.Stale is null ? 0 : Before), Math.Floor((room - FamilySpace.S3) / 2));

        /// <summary>What of that room is drawn in: a shorter time leaves some of it.</summary>
        private double PlaceDrawn(double room) => _says.Stale is null || room <= 0 ? room : Since(room).Taken;

        /// <summary>How much of <paramref name="wide"/> the weather's parts take as they are drawn.</summary>
        /// <param name="head">The icon and the temperature beside it.</param>
        private double Drawn(Arrangement way, Size size, bool words, bool under, double head, double lead, double place, double wide)
        {
            double Said(double room) => Math.Max(words ? WordsWide(room, size.Words) : 0, !under ? 0 : _says.Stale is null ? Math.Min(room, Wide(_says.Under!, Small)) : Since(room).Taken);
            return way switch
            {
                Arrangement.Strip when !words => head,
                Arrangement.Strip when under => head + FamilySpace.S2 + WordsWide(wide - head - FamilySpace.S2 - place - FamilySpace.S3, size.Words) + FamilySpace.S3 + PlaceDrawn(place),
                Arrangement.Strip => head + FamilySpace.S2 + WordsWide(wide - head - FamilySpace.S2, size.Words),
                Arrangement.Row => head + size.Gap + Said(wide - head - size.Gap),
                Arrangement.Side => lead + Math.Max(head - lead, Said(wide - lead)),
                Arrangement.Over => Math.Max(head, Said(wide)),
                _ => Math.Max(Icon(size), Math.Max(head - lead, Said(wide))),
            };
        }

        /// <summary>
        /// [S-25153] The values keep their order and a name its figure after it wherever the weather stands: beside it they take the side away from the
        /// icon, under it each column's texts stand as the weather does.
        /// </summary>
        private void Facts(FactsAt facts, double top, double tall, double from, double to)
        {
            var count = _says.Facts.Count;
            var end = _place == NowAlign.End;
            if (end)
            {
                (from, to) = (_w - to, _w - from);
            }

            for (var i = 0; i < count && facts != FactsAt.None; i++)
            {
                var fact = _says.Facts[i];
                if (facts is FactsAt.RowsUnder or FactsAt.RowsBeside)
                {
                    var beside = facts == FactsAt.RowsBeside;
                    var (left, right) = beside ? (from, to) : (0, _w);
                    var y = (beside ? top + CardForms.Middle(tall, FactRow * count) : top + tall - (FactRow * count)) + (i * FactRow);
                    var figure = Wide(fact.Held, FamilyType.Body);
                    PutAt(NowSlot.Name, new(left, y, right - left - figure - FamilySpace.S2, FactRow), Small, fact.Name, ColourRole.TextSecondary, NowAlign.Start, i);
                    PutAt(NowSlot.Value, new(right - figure, y, figure, FactRow), FamilyType.Body, fact.Value, ColourRole.TextPrimary, NowAlign.End, i);
                    continue;
                }

                var side = facts == FactsAt.ColumnsBeside;
                var each = side ? _factColumn : Math.Floor(_w / count);
                var at = side ? top + CardForms.Middle(tall, FactColumn) : top + tall - FactColumn;

                // What is free between two columns is at a column's end, before its text at the end edge, and around it in the middle.
                var first = end ? (side ? to : _w) - (each * count) + FamilySpace.S2
                    : side ? from
                    : _place == NowAlign.Middle ? Math.Floor((_w - (each * count) + FamilySpace.S2) / 2)
                    : 0;
                var align = side && !end ? NowAlign.Start : _place;
                var x = first + (i * each);
                PutAt(NowSlot.Name, new(x, at, each - FamilySpace.S2, Small.LineHeight), Small, fact.Name, ColourRole.TextSecondary, align, i);
                PutAt(NowSlot.Value, new(x, at + Small.LineHeight, each - FamilySpace.S2, FamilyType.Body.LineHeight), FamilyType.Body, fact.Value, ColourRole.TextPrimary, align, i);
            }
        }

        private void Sky(Size size, double x, double y)
        {
            if (_says.Glyph is { } glyph)
            {
                Put(NowSlot.Sky, new(x, y, size.Icon, size.Icon), size.Degrees, glyph, ColourRole.TextPrimary, NowAlign.Start);
            }
        }

        private void Degrees(Size size, double x, double y, double width, NowAlign align)
            => Put(NowSlot.Degrees, new(x, y, width, size.Degrees.LineHeight), size.Degrees, _says.Degrees, _says.Glyph is null || _says.Stale is not null ? ColourRole.TextSecondary : ColourRole.TextPrimary, align);

        /// <summary>The words, and the place under them.</summary>
        private void Say(Size size, double x, double y, double width, bool words, bool under, NowAlign align)
        {
            if (words)
            {
                Words(x, y, width, size.Words, align);
            }

            if (under)
            {
                Under(x, y + (words ? size.Words.LineHeight : 0), width, align);
            }
        }

        /// <summary>The longest wording that stands whole, in smaller type before it says less; else the shortest, at the last cut.</summary>
        private (string Text, TypeStep Type) Wording(double width, TypeStep step)
        {
            foreach (var (text, type) in _says.Words.SelectMany(w => new[] { (w, step), (w, FamilyType.BodyStrong) }))
            {
                if (Wide(text, type) <= width)
                {
                    return (text, type);
                }
            }

            return (_says.Words[^1], Small with { SemiBold = true });
        }

        /// <summary>How wide the words are drawn in <paramref name="width"/>.</summary>
        private double WordsWide(double width, TypeStep step) => _says.Words.Count == 0 ? 0 : Wording(width, step) is var (text, type) ? Math.Min(width, Wide(text, type)) : 0;

        private void Words(double x, double y, double width, TypeStep step, NowAlign align)
        {
            if (_says.Words.Count == 0)
            {
                return;
            }

            var (text, type) = Wording(width, step);
            Put(NowSlot.Words, new(x, y + CardForms.Middle(step.LineHeight, type.LineHeight), width, type.LineHeight), type, text, _says.Glyph is null ? ColourRole.TextSecondary : ColourRole.TextPrimary, align);
        }

        /// <summary>The warning and the space after it.</summary>
        private const double Before = FamilyShape.Icon + FamilySpace.S1;

        /// <summary>Since when an old reading holds as <paramref name="width"/> has room for it, null: the warning alone; and what the two take.</summary>
        private (string? Text, double Taken) Since(double width)
        {
            var text = new[] { _says.Stale, _says.StaleShort }.FirstOrDefault(t => t is not null && Wide(t, Small) <= width - Before);
            return (text, text is null ? FamilyShape.Icon : Before + Wide(text, Small));
        }

        private void Under(double x, double y, double width, NowAlign align)
        {
            if (_says.Stale is null)
            {
                Put(NowSlot.Under, new(x, y, width, Small.LineHeight), Small, _says.Under!, ColourRole.TextSecondary, align);
                return;
            }

            // A time is there whole or not at all; the warning stays, and stands before it at the end edge too.
            var (text, taken) = Since(width);
            var from = align == NowAlign.Middle ? x + Math.Floor((width - taken) / 2) : x;
            from = _place == NowAlign.End ? _w - from - taken : from;
            PutAt(NowSlot.Mark, new(from, y + CardForms.Middle(Small.LineHeight, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon), Small, string.Empty, ColourRole.Caution, NowAlign.Start);
            if (text is not null)
            {
                PutAt(NowSlot.Under, new(from + Before, y, taken - Before, Small.LineHeight), Small, text, ColourRole.TextSecondary, NowAlign.Start);
            }
        }

        /// <summary>[S-25151] A part of the weather, laid from the start edge: at the end edge it stands turned over, its text set against the other side.</summary>
        private void Put(NowSlot slot, GraphBox box, TypeStep step, string text, ColourRole role, NowAlign align)
        {
            if (_place == NowAlign.End)
            {
                (box, align) = (box with { X = _w - box.X - box.Width }, align == NowAlign.Start ? NowAlign.End : align);
            }

            PutAt(slot, box, step, text, role, align);
        }

        /// <summary>A part that stands where it is put.</summary>
        private void PutAt(NowSlot slot, GraphBox box, TypeStep step, string text, ColourRole role, NowAlign align, int fact = 0)
            => _parts.Add(new(slot, box with { X = _x + box.X, Y = _y + box.Y }, step, text, role, align, fact));
    }
}
