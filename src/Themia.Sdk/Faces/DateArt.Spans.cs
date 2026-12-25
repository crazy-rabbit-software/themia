using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Faces;

/// <summary>[S-22997]..[S-23001] The faces with the week, the month or the year in view.</summary>
public static partial class DateArt
{
    private sealed partial class Laying
    {
        /// <summary>[S-22997] This week as pills under the weekday and the date; three or five days round today where seven have no room.</summary>
        public ArtPlan? Week()
        {
            const double Gap = 4;
            var least = Math.Max(20, measure(art.NearWidest, FamilyType.Caption) + 2);
            var count = new[] { 7, 5, 3 }.FirstOrDefault(n => ((_w + Gap) / n) - Gap >= least);
            if (count == 0 || _h < 20)
            {
                return null;
            }

            var top = _y;
            if (h >= 90)
            {
                var edge = bare ? 0 : 5.0;
                var body = FamilyType.BodySize;
                (DateText Name, DateText Date)? said = new[] { (_says.Weekday, _says.MonthDay), (_says.Weekday, _says.MonthDayShort), (art.WeekdayCut, _says.MonthDayShort) }
                    .Cast<(DateText, DateText)?>().FirstOrDefault(p => Held(p!.Value.Item1, body, true) + Held(p.Value.Item2, body, true) + FamilySpace.S3 <= _w);
                if (said is { } words)
                {
                    var (called, date) = (Held(words.Name, body, true), Held(words.Date, body, true));
                    Say("weekday", words.Name, _x, edge + 10, called, body, true, Primary, FacePlace.Start);
                    Say("date", words.Date, _x + _w - date, edge + 10, date, body, true, Primary, FacePlace.End);
                    Fill(_x, edge + 23, _w, FamilyShape.Hairline, 0, Track);
                    top = edge + 24 + FamilySpace.S3;
                }
            }

            var room = h - top - _y;
            var wide = ((_w + Gap) / count) - Gap;

            // A pill is a pill: in a high card it stands in the middle of the room, never a column.
            var high = Math.Min(room, Math.Floor(wide * 2.2));
            top += Math.Floor((room - high) / 2);
            var from = count == 7 ? art.WeekFrom : DateArtSays.Today - (count / 2);
            var both = high >= 44;
            var number = high >= 60 && wide >= 34 ? ArtRules.Snap(wide * 0.6, 20) : FamilyType.BodySize;
            var name = wide >= 60 && Held(new(art.NearWidest, art.NearWidest), FamilyType.BodySize, false) < wide ? FamilyType.BodySize : FamilyType.CaptionSize;
            var nameLine = Step(name, false).LineHeight;
            while (number > FamilyType.BodySize && nameLine + FamilySpace.S1 + Step(number, true).LineHeight > high - FamilySpace.S2)
            {
                number = ArtRules.Under(number);
            }

            var block = both ? nameLine + FamilySpace.S1 + Step(number, true).LineHeight : 0;
            for (var i = 0; i < count; i++)
            {
                var (day, x) = (art.Near[from + i], _x + (i * (wide + Gap)));
                var on = from + i == DateArtSays.Today;
                Fill(x, top, wide, high, Math.Min(10, Math.Min(wide, high) / 2), on ? Accent : Track);
                var y = top + ((high - block) / 2);
                if (both)
                {
                    Say(on ? "today" : "near", new(day.Name, art.NearWidest), x, y + (nameLine / 2), wide, name, false, on ? ColourRole.TextOnAccent : Quiet, FacePlace.Middle);
                }

                Say(on ? "day" : "near", new(day.Day, _says.Day.Widest), x, both ? y + nameLine + FamilySpace.S1 + (Step(number, true).LineHeight / 2) : top + (high / 2), wide, number, on, on ? ColourRole.TextOnAccent : Primary, FacePlace.Middle);
            }

            return Done();
        }

        /// <summary>[S-22998] Yesterday, today and tomorrow, the weekday and the month under today.</summary>
        public ArtPlan? Neighbours()
        {
            for (var size = ArtRules.OfCap(_h); size >= LeastDay; size--)
            {
                var side = Math.Max(FamilyType.BodySize, Math.Floor(size / 2));
                var (day, near) = (Held(_says.Day, size, true), Held(_says.Day, side, true));
                var gap = Math.Max(FamilySpace.S2, size * 0.25);
                if (day + (2 * near) + (2 * gap) > _w)
                {
                    continue;
                }

                var words = ArtRules.Snap(size * 0.17);
                foreach (var text in new[] { art.WeekdayMonth, art.WeekdayMonthCut })
                {
                    var line = Step(words, false).LineHeight;
                    var block = ArtRules.Cap(size) + FamilySpace.S2 + line;
                    if (block > _h || Held(text, words, false) > _w)
                    {
                        continue;
                    }

                    var spread = Math.Min((_w - day - (2 * near)) / 2, size * 0.6);
                    var middle = Centre(block) + (ArtRules.Cap(size) / 2);
                    var x = (w - day) / 2;
                    Say("day", _says.Day, x, middle, day, size, true, Primary, FacePlace.Middle);
                    Say("before", art.DayWheel.Whole with { Now = art.DayWheel.Before }, x - spread - near, middle, near, side, true, Dim, FacePlace.Middle);
                    Say("after", art.DayWheel.Whole with { Now = art.DayWheel.After }, x + day + spread, middle, near, side, true, Dim, FacePlace.Middle);
                    Say("words", text, _x, middle + (ArtRules.Cap(size) / 2) + FamilySpace.S2 + (line / 2), _w, words, false, Quiet, FacePlace.Middle);
                    return Done();
                }
            }

            return null;
        }

        /// <summary>[S-22999] The day large beside its month; in a card not wide enough the month alone under the date.</summary>
        public ArtPlan? Month()
        {
            const double Rows = 6, Least = 16;
            var cell = Math.Min(48, Math.Min(_h / Rows, _w * 0.55 / 7));
            var room = _w - (7 * cell) - FamilySpace.S6;
            var (name, under) = _h >= 150 && room >= 160 ? (20.0, 14.0) : (14.0, 12.0);
            var words = Step(name, true).LineHeight + Step(under, false).LineHeight;
            var day = Fit(_says.Day, ArtRules.OfCap(_h - words - FamilySpace.S2), room, true);
            var names = Math.Max(Held(_says.Weekday, name, true), Held(_says.Month, under, false));
            if (cell >= Least && day >= 40 && names <= room)
            {
                day = Math.Min(day, 192);
                var high = ArtRules.Cap(day) + FamilySpace.S2 + words;
                var y = Centre(high);
                var wide = Math.Max(Held(_says.Day, day, true), names);

                // The day and its month are one group in the middle, never at the two ends of a wide card.
                var apart = Math.Min(_w - wide - (7 * cell), FamilySpace.S6 + cell);
                var x = _x + Math.Floor((_w - wide - apart - (7 * cell)) / 2);
                Say("day", _says.Day, x, y + (ArtRules.Cap(day) / 2), wide, day, true, Primary, FacePlace.Start);
                Say("weekday", _says.Weekday, x, y + ArtRules.Cap(day) + FamilySpace.S2 + (Step(name, true).LineHeight / 2), wide, name, true, Primary, FacePlace.Start);
                Say("month", _says.Month, x, y + ArtRules.Cap(day) + FamilySpace.S2 + words - (Step(under, false).LineHeight / 2), wide, under, false, Quiet, FacePlace.Start);
                Grid(x + wide + apart, Centre(Rows * cell), cell);
                return Done();
            }

            var line = FamilyType.Body.LineHeight + FamilySpace.S1;
            cell = Math.Min(48, Math.Min((_h - line) / Rows, _w / 7));
            foreach (var text in new[] { _says.Line, _says.LineShort })
            {
                if (cell >= Least && Held(text, FamilyType.BodySize, true) <= _w)
                {
                    var (x, y) = (Begin(7 * cell), Centre(line + (Rows * cell)));
                    Say("weekday", text, _x, y + (FamilyType.Body.LineHeight / 2), _w, FamilyType.BodySize, true, Primary, place);
                    Grid(x, y + line, cell);
                    return Done();
                }
            }

            return null;

            void Grid(double left, double top, double size)
            {
                var text = size >= 30 ? 14.0 : 12;
                for (var i = 0; i < art.Month.Count; i++)
                {
                    var at = art.Lead + i;
                    var (x, y) = (left + (at % 7 * size), top + (at / 7 * size));
                    var on = i + 1 == art.Day.Day;
                    if (on)
                    {
                        _marks.Add(ArtBlock.Dot(x + (size / 2), y + (size / 2), Math.Min(size / 2, 16), Accent));
                    }

                    Say(on ? "today" : "near", new(art.Month[i], _says.Day.Widest), x, y + (size / 2), size, text, on, on ? ColourRole.TextOnAccent : i + 1 < art.Day.Day ? Dim : Primary, FacePlace.Middle);
                }
            }
        }

        /// <summary>[S-23000] The year's twelve months round the day, filled up to today.</summary>
        public ArtPlan? YearRing()
        {
            const double Gap = 4;
            var side = Math.Min(_w, _h);
            var stroke = Math.Max(4, Math.Round(side * 0.075));
            var hole = side - (2 * stroke);
            var day = Fit(_says.Day, side * 0.32, hole * 0.6, true);
            if (day < ArtRules.Least)
            {
                return null;
            }

            var (cx, cy) = (Begin(side) + (side / 2), h / 2);
            for (var month = 1; month <= 12; month++)
            {
                var from = ((month - 1) * 30) + (Gap / 2);
                var over = month < art.Day.Month;
                _marks.Add(new ArtArc(cx, cy, (side - stroke) / 2, from, from + 30 - Gap, stroke, over ? Accent : Track, Strength: over ? Faded : 1));
                if (month == art.Day.Month)
                {
                    _marks.Add(new ArtArc(cx, cy, (side - stroke) / 2, from, from + ((30 - Gap) * art.Day.Day / art.Month.Count), stroke, Accent));
                }
            }

            if (day < FamilyType.TitleSize || Named(_says.Weekday, art.WeekdayCut, ArtRules.Snap(side * 0.1), hole * 0.72, false) is not { } weekday)
            {
                Say("day", _says.Day, cx - (hole / 2), cy, hole, day, true, Primary, FacePlace.Middle);
                return Done(turned: true);
            }

            var line = Step(weekday.Size, false).LineHeight;
            var top = cy - ((ArtRules.Cap(day) + FamilySpace.S1 + line) / 2);
            Say("day", _says.Day, cx - (hole / 2), top + (ArtRules.Cap(day) / 2), hole, day, true, Primary, FacePlace.Middle);
            Say("weekday", weekday.Text, cx - (hole / 2), top + ArtRules.Cap(day) + FamilySpace.S1 + (line / 2), hole, weekday.Size, false, Quiet, FacePlace.Middle);
            return Done(turned: true);
        }

        /// <summary>[S-23001] How far the year, the month and the week are, a ring each, with what they stand for beside or under them; else the day in their middle.</summary>
        public ArtPlan? Rings()
        {
            (string Part, DateText Text, double Share, ColourRole Role)[] rings =
            [
                ("year", art.YearShare, (double)art.Day.DayOfYear / art.DaysInYear, Accent),
                ("month", _says.MonthDay, (double)art.Day.Day / art.Month.Count, ColourRole.Gain),
                ("week", art.WeekShare, (DateArtSays.Today - art.WeekFrom + 1) / 7.0, ColourRole.Caution),
            ];
            var most = Math.Min(_w, _h);
            foreach (var (name, fact) in new[] { (40.0, 20.0), (28, 20), (20, 14), (14, 12) })
            {
                var (first, line) = (Step(name, true).LineHeight, Step(fact, false).LineHeight);
                var dot = Math.Round(fact * 0.6);
                var words = Math.Max(Held(_says.Weekday, name, true), rings.Max(r => Held(r.Text, fact, false)) + dot + FamilySpace.S2);
                var high = first + (3 * line);
                var beside = high <= _h ? Math.Min(_h, _w - words - FamilySpace.S6) : 0;
                var under = words <= _w ? Math.Min(_w, _h - high - FamilySpace.S3) : 0;
                var side = Math.Floor(Math.Max(beside, under));

                // The words never cost the rings more than a third of what they could be, but for the smallest.
                if (side < (name > 14 ? Math.Max(60, most * 0.66) : 48))
                {
                    continue;
                }

                var row = beside >= under;
                var all = row ? side + FamilySpace.S6 + words : Math.Max(side, words);
                var x = Begin(all);
                var y = Centre(row ? side : side + FamilySpace.S3 + high);
                Draw(row ? x + (side / 2) : x + (all / 2), row ? h / 2 : y + (side / 2), side);
                var (left, top) = row ? (x + side + FamilySpace.S6, (h - high) / 2) : (x + ((all - words) / 2), y + side + FamilySpace.S3);
                Say("weekday", _says.Weekday, left, top + (first / 2), words, name, true, Primary, FacePlace.Start);
                for (var i = 0; i < rings.Length; i++)
                {
                    var middle = top + first + (i * line) + (line / 2);
                    _marks.Add(ArtBlock.Dot(left + (dot / 2), middle, dot / 2, rings[i].Role));
                    Say(rings[i].Part, rings[i].Text, left + dot + FamilySpace.S2, middle, words - dot - FamilySpace.S2, fact, false, Quiet, FacePlace.Start);
                }

                return Done(turned: true);
            }

            var day = Fit(_says.Day, most * 0.18, most * 0.27, true);
            if (day < ArtRules.Least)
            {
                return null;
            }

            var cx = Begin(most) + (most / 2);
            Draw(cx, h / 2, most);
            Say("day", _says.Day, cx - (most / 6), h / 2, most / 3, day, true, Primary, FacePlace.Middle);
            return Done(turned: true);

            void Draw(double x, double y, double side)
            {
                var stroke = side * 0.095;
                for (var i = 0; i < rings.Length; i++)
                {
                    var radius = (side / 2) - (stroke / 2) - (i * (stroke + (side * 0.022)));
                    _marks.Add(new ArtArc(x, y, radius, 0, 360, stroke, Track));
                    _marks.Add(new ArtArc(x, y, radius, 0, 360 * rings[i].Share, stroke, rings[i].Role, Round: true));
                }
            }
        }
    }
}
