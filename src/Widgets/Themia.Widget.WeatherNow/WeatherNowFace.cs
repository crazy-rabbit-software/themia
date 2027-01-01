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

    public static IReadOnlyList<NowPart> Lay(NowSays says, double width, double height, bool bare, TextWidth ruler)
    {
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(ruler);
        return new Draft(says, width, height, bare, ruler).Fit();
    }

    private sealed class Draft
    {
        private readonly NowSays _says;
        private readonly TextWidth _ruler;
        private readonly double _x, _y, _w, _h;
        private readonly bool _middle;
        private readonly double _factRow, _factColumn, _beside;
        private readonly List<NowPart> _parts = [];

        public Draft(NowSays says, double width, double height, bool bare, TextWidth ruler)
        {
            (_says, _ruler, _middle) = (says, ruler, width < CardForms.Of(Column));
            (_x, _y) = (bare ? 0 : Math.Round(_middle ? FamilySpace.CentredInsetAt(width) : FamilySpace.InsetAt(width)), bare ? 0 : Math.Round(FamilySpace.CentredInsetAt(height)));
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
            Put(NowSlot.Degrees, new(0, CardForms.Middle(_h, step.LineHeight), _w, step.LineHeight), step, figure, ColourRole.TextPrimary, NowAlign.Middle);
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
            var align = _middle ? NowAlign.Middle : NowAlign.Start;

            switch (way)
            {
                case Arrangement.Strip or Arrangement.Over:
                {
                    var head = Math.Max(icon, line);
                    var from = _middle ? Math.Max(0, Math.Floor((_w - lead - degrees) / 2)) : 0;
                    var y = top + CardForms.Middle(high, head + (way == Arrangement.Over ? said : 0));
                    Sky(size, from, y + CardForms.Middle(head, icon));
                    Degrees(size, from + lead, y + CardForms.Middle(head, line), degrees, NowAlign.Start);
                    if (way == Arrangement.Over)
                    {
                        Say(size, 0, y + head, wide, words, under, align);
                        break;
                    }

                    if (words)
                    {
                        var (start, end) = (lead + degrees + FamilySpace.S2, wide);
                        if (under)
                        {
                            var place = Math.Min(Wide(_says.Under!, Small) + (_says.Stale is null ? 0 : FamilyShape.Icon + FamilySpace.S1), Math.Floor((end - start - FamilySpace.S3) / 2));
                            Under(end - place, y + CardForms.Middle(head, Small.LineHeight), place, NowAlign.Start);
                            end -= place + FamilySpace.S3;
                        }

                        Words(start, y + CardForms.Middle(head, size.Words.LineHeight), end - start, size.Words, NowAlign.Start);
                    }

                    break;
                }

                case Arrangement.Row:
                {
                    Sky(size, 0, top + CardForms.Middle(high, icon));
                    Degrees(size, lead, top + CardForms.Middle(high, line), degrees, NowAlign.Start);
                    var start = lead + degrees + size.Gap;
                    Say(size, start, top + CardForms.Middle(high, said), wide - start, words, under, NowAlign.Start);
                    break;
                }

                case Arrangement.Side:
                {
                    Sky(size, 0, top + CardForms.Middle(high, icon));
                    var y = top + CardForms.Middle(high, line + said);
                    Degrees(size, lead, y, wide - lead, NowAlign.Start);
                    Say(size, lead, y + line, wide - lead, words, under, NowAlign.Start);
                    break;
                }

                case Arrangement.Tall:
                    Sky(size, _middle ? Math.Floor((_w - icon) / 2) : 0, top);
                    Degrees(size, 0, top + icon, _w, align);
                    Say(size, 0, top + icon + line, _w, words, under, align);
                    break;
            }

            Facts(facts, top, tall, wide);
        }

        private void Facts(FactsAt facts, double top, double tall, double wide)
        {
            var count = _says.Facts.Count;
            for (var i = 0; i < count && facts != FactsAt.None; i++)
            {
                var fact = _says.Facts[i];
                if (facts is FactsAt.RowsUnder or FactsAt.RowsBeside)
                {
                    var from = facts == FactsAt.RowsBeside ? wide + FamilySpace.S6 : 0;
                    var y = (facts == FactsAt.RowsBeside ? top + CardForms.Middle(tall, FactRow * count) : top + tall - (FactRow * count)) + (i * FactRow);
                    var figure = Wide(fact.Held, FamilyType.Body);
                    Put(NowSlot.Name, new(from, y, _w - from - figure - FamilySpace.S2, FactRow), Small, fact.Name, ColourRole.TextSecondary, NowAlign.Start, i);
                    Put(NowSlot.Value, new(_w - figure, y, figure, FactRow), FamilyType.Body, fact.Value, ColourRole.TextPrimary, NowAlign.End, i);
                    continue;
                }

                var beside = facts == FactsAt.ColumnsBeside;
                var (left, each) = beside ? (wide + FamilySpace.S6, _factColumn) : (0, Math.Floor(_w / count));
                var at = beside ? top + CardForms.Middle(tall, FactColumn) : top + tall - FactColumn;
                var x = left + (i * each);
                Put(NowSlot.Name, new(x, at, each - FamilySpace.S2, Small.LineHeight), Small, fact.Name, ColourRole.TextSecondary, NowAlign.Start, i);
                Put(NowSlot.Value, new(x, at + Small.LineHeight, each - FamilySpace.S2, FamilyType.Body.LineHeight), FamilyType.Body, fact.Value, ColourRole.TextPrimary, NowAlign.Start, i);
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
        private void Words(double x, double y, double width, TypeStep step, NowAlign align)
        {
            if (_says.Words.Count == 0)
            {
                return;
            }

            (string Text, TypeStep Type) said = (_says.Words[^1], Small with { SemiBold = true });
            foreach (var (text, type) in _says.Words.SelectMany(w => new[] { (w, step), (w, FamilyType.BodyStrong) }))
            {
                if (Wide(text, type) <= width)
                {
                    said = (text, type);
                    break;
                }
            }

            Put(NowSlot.Words, new(x, y + CardForms.Middle(step.LineHeight, said.Type.LineHeight), width, said.Type.LineHeight), said.Type, said.Text, _says.Glyph is null ? ColourRole.TextSecondary : ColourRole.TextPrimary, align);
        }

        private void Under(double x, double y, double width, NowAlign align)
        {
            if (_says.Stale is null)
            {
                Put(NowSlot.Under, new(x, y, width, Small.LineHeight), Small, _says.Under!, ColourRole.TextSecondary, align);
                return;
            }

            // A time is there whole or not at all; the warning stays.
            const double Before = FamilyShape.Icon + FamilySpace.S1;
            var text = new[] { _says.Stale, _says.StaleShort }.FirstOrDefault(t => t is not null && Wide(t, Small) <= width - Before);
            var taken = text is null ? FamilyShape.Icon : Before + Wide(text, Small);
            var from = align == NowAlign.Middle ? x + Math.Floor((width - taken) / 2) : x;
            Put(NowSlot.Mark, new(from, y + CardForms.Middle(Small.LineHeight, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon), Small, string.Empty, ColourRole.Caution, NowAlign.Start);
            if (text is not null)
            {
                Put(NowSlot.Under, new(from + Before, y, taken - Before, Small.LineHeight), Small, text, ColourRole.TextSecondary, NowAlign.Start);
            }
        }

        private void Put(NowSlot slot, GraphBox box, TypeStep step, string text, ColourRole role, NowAlign align, int fact = 0)
            => _parts.Add(new(slot, box with { X = _x + box.X, Y = _y + box.Y }, step, text, role, align, fact));
    }
}
