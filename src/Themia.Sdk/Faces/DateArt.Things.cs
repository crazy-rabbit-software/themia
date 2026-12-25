using System.Globalization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-22989]..[S-22996] The faces drawn after real things.</summary>
public static partial class DateArt
{
    private sealed partial class Laying
    {
        private const ColourRole Paper = ColourRole.Paper, Ink = ColourRole.PaperInk, InkQuiet = ColourRole.PaperInkQuiet, Red = ColourRole.PaperMark;

        /// <summary>A name on paper as large as asked where it fits, its short form where it does not; null: neither does on the smallest text.</summary>
        private (DateText Text, double Size)? Named(DateText whole, DateText cut, double most, double room, bool strong)
        {
            foreach (var text in new[] { whole, cut })
            {
                if (Fit(text, Math.Max(ArtRules.Least, most), room, strong) is var size && size >= ArtRules.Least)
                {
                    return (text, size);
                }
            }

            return null;
        }

        /// <summary>A sheet of paper with a hairline round it, inside its box, so it stands apart from a light card too.</summary>
        private void Sheet(double x, double y, double wide, double high, double radius, double strength = 1)
        {
            Fill(x, y, wide, high, radius, Paper, strength);
            _marks.Add(new ArtFrame(new(x, y, wide, high), radius, FamilyShape.Hairline, ColourRole.PaperEdge));
        }

        /// <summary>[S-22989] A desk calendar's page: the month on a red head under two rings, the day, the weekday.</summary>
        public ArtPlan? DeskCalendar()
        {
            var unit = Math.Min(_w / 100, _h / 110);
            var (wide, high, rings) = (Math.Floor(100 * unit), Math.Floor(104 * unit), Math.Floor(6 * unit));
            var head = Math.Max(20, Math.Round(28 * unit));
            var foot = Math.Max(18, Math.Round(24 * unit));
            var day = Fit(_says.Day, ArtRules.OfCap((high - head - foot) * 0.76), wide * 0.8, true);
            if (day < FamilyType.TitleSize || Named(Caps(_says.Month), Caps(art.MonthCut), 14 * unit, wide - FamilySpace.S2, true) is not { } month
                || Named(_says.Weekday, art.WeekdayCut, 13 * unit, wide - FamilySpace.S2, false) is not { } weekday)
            {
                return null;
            }

            var (x, y) = (Begin(wide), Centre(high + rings) + rings);
            var radius = Math.Round(8 * unit);
            Sheet(x, y, wide, high, radius);
            _marks.Add(new ArtBlock(new(x, y, wide, head), radius, 0, Red));
            foreach (var at in new[] { 0.24, 0.76 })
            {
                Fill(Math.Round(x + (wide * at) - (2.5 * unit)), y - rings, Math.Max(2, Math.Round(5 * unit)), Math.Round(12 * unit), 2.5 * unit, InkQuiet);
            }

            Say("month", month.Text, x, y + (head * 0.56), wide, month.Size, true, Paper, FacePlace.Middle);
            Say("day", _says.Day, x, y + head + ((high - head - foot) * 0.54), wide, day, true, Ink, FacePlace.Middle);
            Say("weekday", weekday.Text, x, y + high - (foot * 0.56), wide, weekday.Size, false, InkQuiet, FacePlace.Middle);
            return Done();
        }

        /// <summary>[S-22990] A tear-off block: the pages to come under today's.</summary>
        public ArtPlan? Block()
        {
            var unit = Math.Min(_w / 104, _h / 106);
            var step = Math.Max(2, Math.Round(4 * unit));
            var (wide, high) = (Math.Floor(104 * unit) - (2 * step), Math.Floor(106 * unit) - (2 * step));
            var edge = Math.Max(20, Math.Round(27 * unit));
            var day = Fit(_says.Day, ArtRules.OfCap((high - (2 * edge)) * 0.86), wide * 0.8, true);
            if (day < FamilyType.TitleSize || Named(_says.Weekday, art.WeekdayCut, 14 * unit, wide - FamilySpace.S2, true) is not { } weekday
                || Named(_says.Month, art.MonthCut, 13 * unit, wide - FamilySpace.S2, false) is not { } month)
            {
                return null;
            }

            var (x, y) = (Begin(wide + (2 * step)), Centre(high + (2 * step)));
            var radius = Math.Round(6 * unit);
            Sheet(x + (2 * step), y + (2 * step), wide, high, radius, 0.35);
            Sheet(x + step, y + step, wide, high, radius, 0.45);
            Sheet(x, y, wide, high, radius);
            Say("weekday", weekday.Text, x, y + (edge * 0.62), wide, weekday.Size, true, Red, FacePlace.Middle);
            Say("day", _says.Day, x, y + (high / 2), wide, day, true, Ink, FacePlace.Middle);
            Say("month", month.Text, x, y + high - (edge * 0.6), wide, month.Size, false, InkQuiet, FacePlace.Middle);
            return Done();
        }

        /// <summary>[S-22991] Three split-flap leaves that turn at midnight: in a row, or the day under the two names in a card not wide enough.</summary>
        public ArtPlan? Flip()
        {
            const double Gap = 6;
            var third = Math.Floor((_w - (2 * Gap)) / 3);
            var low = Math.Min(_h, Math.Round(third * 1.25));
            var row = (Day: Leaf(_says.Day, third, low), Name: Math.Min(Leaf(Caps(art.WeekdayCut), third, low), Leaf(Caps(art.MonthCut), third, low)));
            var half = Math.Floor((_w - Gap) / 2);
            var (upper, lower) = (Math.Floor((_h - Gap) * 0.4), Math.Floor((_h - Gap) * 0.6));
            var two = (Day: Leaf(_says.Day, _w, lower), Name: Math.Min(Leaf(Caps(art.WeekdayCut), half, upper), Leaf(Caps(art.MonthCut), half, upper)));
            var inRow = row.Name >= FamilyType.CaptionSize && (row.Day >= two.Day || _w >= 1.7 * _h);
            if (!inRow && two.Name < FamilyType.CaptionSize)
            {
                return null;
            }

            if (inRow)
            {
                var y = Centre(low);
                var start = _x + Math.Floor((_w - (3 * third) - (2 * Gap)) / 2);
                Turned(new(start, y, third, low), Caps(art.WeekdayCut), row.Name, Primary);
                Turned(new(start + third + Gap, y, third, low), _says.Day, row.Day, Accent);
                Turned(new(start + (2 * (third + Gap)), y, third, low), Caps(art.MonthCut), row.Name, Primary);
            }
            else
            {
                Turned(new(_x, _y, half, upper), Caps(art.WeekdayCut), two.Name, Primary);
                Turned(new(_x + _w - half, _y, half, upper), Caps(art.MonthCut), two.Name, Primary);
                Turned(new(_x, _y + upper + Gap, _w, lower), _says.Day, two.Day, Accent);
            }

            return Done();

            double Leaf(DateText text, double wide, double high)
                => new[] { 136.0, 96, 68, 40, 28, 20, 14, 12 }.FirstOrDefault(s => Held(text, s, true) <= wide - FamilySpace.S2 && ArtRules.Cap(s) <= high * 0.62);
            void Turned(GraphBox box, DateText text, double size, ColourRole role) => _marks.Add(new ArtLeaf(box, text.Now, Step(size, true), role));
        }

        /// <summary>[S-22992] Three wheels on a band: what was over it, what comes under it.</summary>
        public ArtPlan? Wheels()
        {
            DateWheel[] wheels = [art.WeekdayWheel, art.DayWheel, art.MonthWheel];
            foreach (var whole in new[] { true, false })
            {
                for (var size = 96.0; size >= FamilyType.BodySize; size--)
                {
                    var side = ArtRules.Under(size);
                    var held = wheels.Select(l => Held(whole ? l.Whole : l.Cut, size, true)).ToList();
                    var spare = _w - held.Sum() - (2 * FamilySpace.S2);
                    var band = Math.Max(Step(size, true).LineHeight, Math.Min(_h * 0.38, Step(size, true).LineHeight * 1.4));
                    if (spare < size || band + (2 * Step(side, false).LineHeight) > _h)
                    {
                        continue;
                    }

                    var gap = Math.Min(spare / 2, size * 1.2);
                    var x = (w - held.Sum() - (2 * gap)) / 2;
                    var away = Math.Min((_h - Step(side, false).LineHeight) / 2, (band / 2) + (Step(side, false).LineHeight * 0.95));
                    Fill(_x, Math.Round((h - band) / 2), _w, Math.Round(band), FamilyShape.Radius, Track);
                    for (var i = 0; i < wheels.Length; i++)
                    {
                        var part = new[] { "weekday", "day", "month" }[i];
                        var text = whole ? wheels[i].Whole : wheels[i].Cut;
                        Say(part, text, x, h / 2, held[i], size, true, Primary, FacePlace.Middle);
                        Say(part + "Before", new(whole ? wheels[i].Before : wheels[i].BeforeCut, text.Widest), x, (h / 2) - away, held[i], side, false, Dim, FacePlace.Middle);
                        Say(part + "After", new(whole ? wheels[i].After : wheels[i].AfterCut, text.Widest), x, (h / 2) + away, held[i], side, false, Dim, FacePlace.Middle);
                        x += held[i] + gap;
                    }

                    return Done();
                }
            }

            return null;
        }

        /// <summary>[S-22993] A watch's rim with the weekday and the day in its window.</summary>
        public ArtPlan? Watch()
        {
            var side = Math.Min(_w, _h);
            var size = Math.Floor(side * 0.16) + 1;
            double Window(double s) => Held(Caps(art.WeekdayCut), s, true) + Held(_says.Day, s, true) + (s * 1.1);
            while (size > 0 && Window(size) > side * 0.72)
            {
                size--;
            }

            // Where both have no room on a text's smallest size, the window holds the day alone.
            var named = size >= ArtRules.Least;
            size = named ? size : Fit(_says.Day, side * 0.24, side * 0.4, true);
            if (size < ArtRules.Least)
            {
                return null;
            }

            var (cx, cy, r) = (Begin(side) + (side / 2), h / 2, side / 2);
            var rim = Math.Max(3, Math.Round(side * 0.07));
            _marks.Add(new ArtArc(cx, cy, r - (rim / 2), 0, 360, rim, Track));
            for (var minute = 0; minute < 60; minute++)
            {
                var hour = minute % 5 == 0;
                if (!hour && side < 90)
                {
                    continue;
                }

                var outer = r - rim - (side * 0.02);
                var (from, to) = (ArtRules.At(cx, cy, outer - (side * (hour ? 0.07 : 0.045)), minute * 6), ArtRules.At(cx, cy, outer, minute * 6));
                _marks.Add(new ArtLine(from.X, from.Y, to.X, to.Y, hour ? Math.Max(1.5, side * 0.015) : Math.Max(1, side * 0.008), hour ? Primary : Dim));
            }

            var (wide, high) = (Math.Ceiling(named ? Window(size) : Held(_says.Day, size, true) + (size * 0.7)), Math.Round(size * 1.75));
            var (x, y) = (Math.Round(cx - (wide / 2)), Math.Round(cy - (high / 2)));
            Sheet(x, y, wide, high, Math.Max(2, side * 0.02));
            var pad = size * 0.35;
            if (!named)
            {
                Say("day", _says.Day, x + pad, cy, Held(_says.Day, size, true), size, true, Red, FacePlace.Middle);
                return Done(turned: true);
            }

            var name = Held(Caps(art.WeekdayCut), size, true);
            Say("weekday", Caps(art.WeekdayCut), x + pad, cy, name, size, true, Ink, FacePlace.Middle);
            Say("day", _says.Day, x + pad + name + (size * 0.4), cy, Held(_says.Day, size, true), size, true, Red, FacePlace.Middle);
            return Done(turned: true);
        }

        /// <summary>Each digit's lit dots, five across and seven down, a row a number.</summary>
        private static readonly int[][] Lit =
        [
            [14, 17, 19, 21, 25, 17, 14], [4, 12, 4, 4, 4, 4, 14], [14, 17, 1, 6, 8, 16, 31], [31, 2, 4, 2, 1, 17, 14], [2, 6, 10, 18, 31, 2, 2],
            [31, 16, 30, 1, 1, 17, 14], [6, 8, 16, 30, 17, 17, 14], [31, 1, 2, 4, 8, 8, 8], [14, 17, 17, 14, 17, 17, 14], [14, 17, 17, 15, 1, 2, 12],
        ];

        /// <summary>[S-22994] The day in lit dots, the weekday and the month beside it or under it.</summary>
        public ArtPlan? Dots()
        {
            const int Across = 11, Down = 7;
            var (big, small) = _h >= 90 ? (20.0, 14.0) : (14.0, 12.0);
            var words = Math.Max(Held(art.WeekdayCut, big, true), Held(art.MonthCut, small, false));
            var beside = Math.Min(_h / Down, (_w - words - FamilySpace.S4) / Across);
            var foot = ArtRules.Snap(_h * 0.1, FamilyType.BodySize);
            var line = Step(foot, true).LineHeight;
            var under = Held(art.WeekdayCut, foot, true) + Held(art.MonthCut, foot, false) + FamilySpace.S2 <= _w ? Math.Min((_h - line - FamilySpace.S2) / Down, _w / Across) : 0;
            var pitch = Math.Floor(Math.Max(beside, under) * 2) / 2;
            if (pitch < 4.5)
            {
                return null;
            }

            var side = beside >= under;
            var (wide, high) = (Across * pitch, Down * pitch);
            var all = side ? wide + FamilySpace.S4 + words : wide;
            var (x, y) = (Begin(all), Centre(side ? high : high + FamilySpace.S2 + line));
            int[] digits = [art.Day.Day / 10, art.Day.Day % 10];
            for (var row = 0; row < Down; row++)
            {
                for (var column = 0; column < Across; column++)
                {
                    var on = column != 5 && ((Lit[digits[column / 6]][row] >> (4 - (column % 6))) & 1) == 1;
                    _marks.Add(ArtBlock.Dot(x + ((column + 0.5) * pitch), y + ((row + 0.5) * pitch), pitch * 0.4, on ? Accent : Track));
                }
            }

            if (side)
            {
                var (first, second) = (Step(big, true).LineHeight, Step(small, false).LineHeight);
                var top = (h - first - second) / 2;
                Say("weekday", art.WeekdayCut, x + wide + FamilySpace.S4, top + (first / 2), words, big, true, Primary, FacePlace.Start);
                Say("month", art.MonthCut, x + wide + FamilySpace.S4, top + first + (second / 2), words, small, false, Quiet, FacePlace.Start);
            }
            else
            {
                var middle = y + high + FamilySpace.S2 + (line / 2);
                Say("weekday", art.WeekdayCut, _x, middle, _w / 2, foot, true, Primary, FacePlace.Start);
                Say("month", art.MonthCut, _x + (_w / 2), middle, _w / 2, foot, false, Quiet, FacePlace.End);
            }

            return Done(turned: true);
        }

        /// <summary>The seven bars of each digit: the top, the upper right, the lower right, the foot, the lower left, the upper left, the middle.</summary>
        private static readonly int[] Bars = [0b0111111, 0b0000110, 0b1011011, 0b1001111, 0b1100110, 0b1101101, 0b1111101, 0b0000111, 0b1111111, 0b1101111];

        /// <summary>[S-22995] A digital watch: the day and the month in lit bars, in the order the language writes them, under its week.</summary>
        public ArtPlan? Digital()
        {
            const double Digit = 0.56, Space = 0.13, Dash = 0.32, All = (4 * Digit) + (2 * Space) + Dash;
            var near = art.Capitals(art.NearWidest);
            var names = _w / 7 >= measure(near, Step(12, true)) + 2;
            var name = names ? Math.Min(20, Math.Max(12, ArtRules.Snap(_h * 0.13))) : 12;
            while (names && name > 12 && _w / 7 < measure(near, Step(name, true)) + FamilySpace.S2)
            {
                name = ArtRules.Under(name);
            }

            var line = Step(name, true).LineHeight;
            var high = Math.Floor(Math.Min(_h - line - FamilySpace.S2, _w / All));
            if (high < 24)
            {
                return null;
            }

            var wide = high * All;
            var x = Begin(wide);
            var y = Centre(line + FamilySpace.S2 + high);
            if (names)
            {
                var across = Math.Max(wide, 7 * (measure(near, Step(name, true)) + 2));
                var from = Begin(across);
                for (var i = 0; i < 7; i++)
                {
                    var on = art.WeekFrom + i == DateArtSays.Today;
                    Say(on ? "weekday" : "near", new(art.Capitals(art.Near[art.WeekFrom + i].Name), near), from + (i * across / 7), y + (line / 2), across / 7, name, true, on ? Accent : ColourRole.TextDisabled, FacePlace.Middle);
                }
            }
            else
            {
                Say("weekday", Caps(art.WeekdayCut), x, y + (line / 2), wide, name, true, Accent, FacePlace.Middle);
            }

            var top = y + line + FamilySpace.S2;
            var (first, second) = art.DayFirst ? (art.Day.Day, art.Day.Month) : (art.Day.Month, art.Day.Day);
            int[] digits = [first / 10, first % 10, second / 10, second % 10];
            for (var i = 0; i < 4; i++)
            {
                Lamp(digits[i], x, top, high * Digit, high);
                x += high * (Digit + (i == 1 ? 0 : Space));
                if (i == 1)
                {
                    var bar = high * 0.1;
                    Fill(x + (high * 0.09), top + ((high - bar) / 2), high * (Dash - 0.18), bar, bar / 2, Accent);
                    x += high * Dash;
                }
            }

            return Done(turned: true);
        }

        /// <summary>A digit of seven bars in its box; the ones that are off stay faintly there, as on the thing itself.</summary>
        private void Lamp(int digit, double x, double y, double wide, double high)
        {
            var bar = high * 0.1;
            var (across, down) = (wide - (1.4 * bar), (high - (1.8 * bar)) / 2);
            GraphBox[] boxes =
            [
                new(x + (0.7 * bar), y, across, bar),
                new(x + wide - bar, y + (0.7 * bar), bar, down - (0.2 * bar)),
                new(x + wide - bar, y + (high / 2) + (0.4 * bar), bar, down - (0.2 * bar)),
                new(x + (0.7 * bar), y + high - bar, across, bar),
                new(x, y + (high / 2) + (0.4 * bar), bar, down - (0.2 * bar)),
                new(x, y + (0.7 * bar), bar, down - (0.2 * bar)),
                new(x + (0.7 * bar), y + ((high - bar) / 2), across, bar),
            ];
            for (var i = 0; i < boxes.Length; i++)
            {
                var on = ((Bars[digit] >> i) & 1) == 1;
                _marks.Add(new ArtBlock(boxes[i], bar / 2, bar / 2, on ? Accent : Track, on ? 1 : 0.6));
            }
        }

        /// <summary>[S-22996] A round postmark, set a little askew: the weekday and the year round the day and its month.</summary>
        public ArtPlan? Stamp()
        {
            const double Askew = -10;
            var side = Math.Min(_w, _h);
            var (cx, cy) = (Begin(side) + (side / 2), h / 2);
            var letter = Math.Max(ArtRules.Least, Math.Floor(side * 0.105));
            var (outer, inner) = (side * 0.485, side * 0.31);
            var reach = (outer + inner) / 2;
            var day = Fit(_says.Day, side * 0.27, inner * 1.3, true);
            var month = Fit(Caps(art.MonthCut), Math.Max(ArtRules.Least, side * 0.09), inner * 1.35, true);
            if (outer - inner < letter * 1.2 || day < FamilyType.TitleSize)
            {
                return null;
            }

            _marks.Add(new ArtArc(cx, cy, outer - (side * 0.011), 0, 360, Math.Max(1.5, side * 0.022), Accent));
            _marks.Add(new ArtArc(cx, cy, inner, 0, 360, Math.Max(1, side * 0.013), Accent));
            if (!(Round(Caps(_says.Weekday), 150, top: true) || Round(Caps(art.WeekdayCut), 170, top: true)))
            {
                // A script whose letters join is not bent: its short name stands straight in the band.
                var (px, py) = ArtRules.At(cx, cy, reach, Askew);
                var held = Held(Caps(art.WeekdayCut), letter, true);
                if (held <= side * 0.42)
                {
                    _marks.Add(new ArtText("weekday", Caps(art.WeekdayCut).Now, px - (held / 2), py, held, Step(letter, true), Accent, FacePlace.Middle, held, Askew));
                }
            }

            _ = Round(_says.Year, 150, top: false);
            // A month with no room under the day leaves it alone in the middle.
            var both = month >= ArtRules.Least;
            var middle = ArtRules.At(cx, cy, both ? side * 0.045 : 0, Askew);
            var under = ArtRules.At(cx, cy, side * 0.145, 180 + Askew);
            foreach (var (part, text, at, size) in new[] { ("day", _says.Day, middle, day), ("month", Caps(art.MonthCut), under, month) }.Take(both ? 2 : 1))
            {
                var held = Held(text, size, true);
                _marks.Add(new ArtText(part, text.Now, at.X - (held / 2), at.Y, held, Step(size, true), Accent, FacePlace.Middle, held, Askew));
            }

            return Done(turned: true);

            bool Round(DateText text, double most, bool top)
            {
                const double Spaced = 1.18;
                if (!ArtRules.Splits(text.Now) || Turn(Held(text, letter, true) * Spaced) > most)
                {
                    return false;
                }

                var info = new StringInfo(text.Now);
                var letters = Enumerable.Range(0, info.LengthInTextElements).Select(i => info.SubstringByTextElements(i, 1)).ToList();
                var wides = letters.Select(l => measure(l, Step(letter, true)) * Spaced).ToList();
                var at = -Turn(wides.Sum()) / 2;
                for (var i = 0; i < letters.Count; i++)
                {
                    var turn = at + (Turn(wides[i]) / 2);
                    var (px, py) = ArtRules.At(cx, cy, reach, (top ? turn : 180 - turn) + Askew);
                    _marks.Add(new ArtText(top ? "weekday" : "year", letters[i], px - wides[i], py, 2 * wides[i], Step(letter, true), Accent, FacePlace.Middle, wides[i], (top ? turn : -turn) + Askew));
                    at += Turn(wides[i]);
                }

                return true;
            }

            double Turn(double length) => length / reach * 180 / Math.PI;
        }
    }
}
