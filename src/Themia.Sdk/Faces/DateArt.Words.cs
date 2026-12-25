using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-22983]..[S-22988] The faces of words and numbers.</summary>
public static partial class DateArt
{
    private sealed partial class Laying
    {
        /// <summary>The least a leading number is: under it the card is a small one.</summary>
        private const double LeastDay = 28;

        /// <summary>[S-22983] The day large, its weekday and month beside it, or under it where that lets the day stand larger.</summary>
        public ArtPlan? BigDay()
        {
            var (row, column) = (0.0, 0.0);
            for (var size = ArtRules.OfCap(_h); size >= LeastDay && row == 0; size--)
            {
                var (name, month, wide, high) = Words(size);
                row = high <= _h && Held(_says.Day, size, true) + Apart(size) + wide <= _w ? size : 0;
            }

            for (var size = ArtRules.OfCap(_h); size >= LeastDay && column == 0; size--)
            {
                var (name, month, wide, high) = Words(size);
                column = ArtRules.Cap(size) + Under(size) + high <= _h && Math.Max(Held(_says.Day, size, true), wide) <= _w ? size : 0;
            }

            if (Math.Max(row, column) == 0)
            {
                return null;
            }

            var day = Math.Max(row, column);
            var words = Words(day);
            var dayWide = Held(_says.Day, day, true);
            if (row >= column)
            {
                var x = Begin(dayWide + Apart(day) + words.Wide);
                var middle = h / 2;
                Say("day", _says.Day, x, middle, dayWide, day, true, Primary, FacePlace.Start);
                Two(x + dayWide + Apart(day), middle - (words.High / 2), words.Wide, words.Name, words.Month, FacePlace.Start);
            }
            else
            {
                var high = ArtRules.Cap(day) + Under(day) + words.High;
                var wide = Math.Max(dayWide, words.Wide);
                var (x, y) = (Begin(wide), Centre(high));
                Say("day", _says.Day, x, y + (ArtRules.Cap(day) / 2), wide, day, true, Primary, place);
                Two(x, y + ArtRules.Cap(day) + Under(day), wide, words.Name, words.Month, place);
            }

            return Done();

            static double Apart(double size) => Math.Max(FamilySpace.S3, Math.Round(size * 0.16));
            static double Under(double size) => Math.Max(FamilySpace.S1, Math.Round(size * 0.1));
            (double Name, double Month, double Wide, double High) Words(double size)
            {
                var name = ArtRules.Snap(size * 0.27, FamilyType.BodySize);
                var month = ArtRules.Under(name);
                return (name, month, Math.Max(Held(_says.Weekday, name, true), Held(_says.Month, month, false)), Step(name, true).LineHeight + Step(month, false).LineHeight);
            }

            void Two(double x, double y, double wide, double name, double month, FacePlace at)
            {
                var (first, second) = (Step(name, true).LineHeight, Step(month, false).LineHeight);
                Say("weekday", _says.Weekday, x, y + (first / 2), wide, name, true, Primary, at);
                Say("month", _says.Month, x, y + first + (second / 2), wide, month, false, Quiet, at);
            }
        }

        /// <summary>[S-22984] The weekday, the month and the day one over the other, each drawn as wide as the block.</summary>
        public ArtPlan? Stack()
        {
            (string Part, DateText Text, ColourRole Role)[] lines = [("weekday", Caps(art.WeekdayCut), Primary), ("month", Caps(art.MonthCut), Dim), ("day", _says.Day, Accent)];

            // A script that reaches over and under a capital needs more air between its lines, and half as much at the ends.
            var tall = lines.Any(l => ArtRules.Tall(l.Text.Widest));
            var size = ArtRules.OfCap(tall ? _h / 4.5 : (_h - (2 * Apart(_h))) / 3);

            // A name is drawn no narrower than three quarters of itself: the lines are lower instead.
            size = Math.Min(size, lines.Min(l => Fit(l.Text, size, _w / 0.75, true)));
            if (size < FamilyType.BodySize)
            {
                return null;
            }

            var wide = Math.Min(_w, Math.Floor(lines.Min(l => Held(l.Text, size, true)) * 1.9));
            var cap = ArtRules.Cap(size);
            var gap = tall ? cap / 2 : Apart(_h);
            var (x, y) = (Begin(wide), Centre((3 * cap) + (2 * gap)));
            for (var i = 0; i < lines.Length; i++)
            {
                var now = measure(lines[i].Text.Now, Step(size, true));
                _marks.Add(new ArtText(lines[i].Part, lines[i].Text.Now, x, y + (i * (cap + gap)) + (cap / 2), wide, Step(size, true), lines[i].Role, FacePlace.Middle, wide, Stretch: Math.Min(tall ? 1.5 : 3, wide / Math.Max(1, now))));
            }

            return Done();

            static double Apart(double high) => Math.Max(FamilySpace.S1, Math.Round(high * 0.07));
        }

        /// <summary>[S-22985] A day so large that it runs off the card, its weekday and month clear of it.</summary>
        public ArtPlan? Cropped()
        {
            const double Shown = 0.8;
            var name = ArtRules.Snap(h * 0.16, FamilyType.BodySize);
            while (name > FamilyType.BodySize && Math.Max(Held(_says.Weekday, name, true), Held(_says.Month, ArtRules.Under(name), false)) > _w)
            {
                name = ArtRules.Under(name);
            }

            var month = ArtRules.Under(name);
            var (first, second) = (Step(name, true).LineHeight, Step(month, false).LineHeight);
            var words = Math.Max(Held(_says.Weekday, name, true), Held(_says.Month, month, false));
            if (words > _w || first + second > _h)
            {
                return null;
            }

            // Beside the words, or under them: where it stands larger.
            var em = Held(_says.Day, 100, true) / 100;
            double Size(double left, double top) => Math.Floor(Math.Min((w - left) / (em * Shown), (h - top) / ArtRules.Cap(Shown)));
            var (sideX, sideY) = (_x + words + FamilySpace.S3, _y);
            var (underX, underY) = (_x + (_w * 0.15), _y + first + second + FamilySpace.S1);
            var beside = Size(sideX, sideY) >= Size(underX, underY);
            var size = Math.Max(Size(sideX, sideY), Size(underX, underY));
            if (size < 48)
            {
                return null;
            }

            var held = Held(_says.Day, size, true);
            var x = Math.Max(beside ? sideX : underX, w - (held * Shown));
            var top = Math.Max(beside ? sideY : underY, h - (ArtRules.Cap(size) * Shown));
            _marks.Add(new ArtText("day", _says.Day.Now, x, top + (ArtRules.Cap(size) / 2), held, Step(size, true), Accent, FacePlace.Start, held, Strength: Faded));
            Say("weekday", _says.Weekday, _x, _y + (first / 2), words, name, true, Primary, FacePlace.Start);
            Say("month", _says.Month, _x, _y + first + (second / 2), words, month, false, Quiet, FacePlace.Start);
            return Done(clips: true);
        }

        /// <summary>[S-22986] One quiet line in the language's own order, the day alone in the accent.</summary>
        public ArtPlan? Line()
        {
            for (var size = 136.0; size >= FamilyType.BodySize; size--)
            {
                var held = Held(_says.LineShort, size, true);
                if (held <= _w && Step(size, false).LineHeight <= Math.Max(_h, h - (2 * FamilySpace.S1)))
                {
                    _marks.Add(new ArtText("line", _says.LineShort.Now, _x, h / 2, _w, Step(size, false), Primary, place, held, Led: _says.Day.Now));
                    return Done();
                }
            }

            return null;
        }

        /// <summary>[S-22987] The day as a line round its digits, the weekday and the month at the card's upper corners.</summary>
        public ArtPlan? Outline()
        {
            var word = ArtRules.Snap(_h * 0.1, FamilyType.BodySize);
            var line = Step(word, false).LineHeight;
            var words = Math.Max(Held(art.WeekdayCut, word, true), Held(art.MonthCut, word, false));
            var pair = ((2 * DrawnDigits.Widest) + DrawnDigits.Gap) / DrawnDigits.Cap;
            var beside = Math.Min(_h, (_w - (2 * (words + FamilySpace.S2))) / pair);
            var under = Math.Min(_h - line - FamilySpace.S1, _w / pair);
            var high = Math.Floor(Math.Max(beside, under));
            if (high < 30 || (2 * words) + FamilySpace.S2 > _w)
            {
                return null;
            }

            var top = beside >= under ? Centre(high) : _y + line + FamilySpace.S1 + Math.Floor((_h - line - FamilySpace.S1 - high) / 2);
            var wide = DrawnDigits.NumberWidth(art.Day.Day) * high / DrawnDigits.Cap;
            var stroke = Math.Clamp(Math.Round(high * 0.025, 1), 1.5, 5);
            _marks.Add(new ArtDigits(art.Day.Day, (w - wide) / 2, top, high, stroke, Accent));
            Say("weekday", art.WeekdayCut, _x, _y + (line / 2), words, word, true, Primary, FacePlace.Start);
            Say("month", art.MonthCut, _x + _w - words, _y + (line / 2), words, word, false, Quiet, FacePlace.End);
            return Done();
        }

        /// <summary>[S-22988] The weekday, the day and the month as equals, each over what it is part of; one under the other in a card higher than wide.</summary>
        public ArtPlan? Columns()
        {
            (string Part, DateText Big, DateText Small, ColourRole Role)[] three =
                [("weekday", art.WeekdayCut, _says.Week, Primary), ("day", _says.Day, art.YearDay, Accent), ("month", art.MonthCut, _says.Year, Primary)];
            var down = _h > _w;
            var room = down ? _w : Math.Floor(_w / 3) - FamilySpace.S3;
            var high = down ? Math.Floor(_h / 3) - FamilySpace.S1 : _h;
            for (var size = 136.0; size >= FamilyType.BodySize; size--)
            {
                var small = size >= 60 ? 20.0 : size >= 40 ? 14 : 12;
                var facts = three.All(t => Held(t.Small, small, false) <= room) && ArtRules.Cap(size) + FamilySpace.S2 + Step(small, false).LineHeight <= high;
                if (three.Any(t => Held(t.Big, size, true) > room) || Step(size, true).LineHeight > high || (size > 14 && !facts))
                {
                    continue;
                }

                var block = facts ? ArtRules.Cap(size) + FamilySpace.S2 + Step(small, false).LineHeight : ArtRules.Cap(size);
                for (var i = 0; i < 3; i++)
                {
                    var (x, wide) = down ? (_x, _w) : (_x + Math.Round(i * _w / 3), Math.Round(_w / 3));
                    var (y, tall) = down ? (_y + Math.Round(i * _h / 3), Math.Round(_h / 3)) : (_y, _h);
                    var top = y + ((tall - block) / 2);
                    Say(three[i].Part, three[i].Big, x, top + (ArtRules.Cap(size) / 2), wide, size, true, three[i].Role, FacePlace.Middle);
                    if (facts)
                    {
                        Say(three[i].Part + "Of", three[i].Small, x, top + ArtRules.Cap(size) + FamilySpace.S2 + (Step(small, false).LineHeight / 2), wide, small, false, Quiet, FacePlace.Middle);
                    }

                    if (i > 0 && down)
                    {
                        Fill(_x + (_w / 4), y, _w / 2, FamilyShape.Hairline, 0, Track);
                    }
                    else if (i > 0)
                    {
                        var rule = Math.Min(_h, block * 1.2);
                        Fill(x, Math.Round(y + ((_h - rule) / 2)), FamilyShape.Hairline, rule, 0, Track);
                    }
                }

                return Done();
            }

            return null;
        }
    }
}
