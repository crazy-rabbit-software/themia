using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Timers;

/// <summary>[S-21510] What stands at a place of a timer's body.</summary>
public enum TimeSlot
{
    /// <summary>The time, where no title bar says it.</summary>
    Figure,

    /// <summary>The name, in a card too low for the title bar.</summary>
    Name,

    /// <summary>What the time means, and the caution glyph before it.</summary>
    Line,
    Warning,

    /// <summary>The kind's glyph, alone in the middle of a card too small for more.</summary>
    Mark,

    Bar,

    /// <summary>A section's name under it; <see cref="TimeSpot.Index"/> says which.</summary>
    Label,

    /// <summary>A button of the kind's actions, or its switch; and one of its answers.</summary>
    Button,
    Answer,
}

/// <summary>[S-21510] One part of the body, its box in whole DIPs from the body's top left.</summary>
public sealed record TimeSpot(TimeSlot Slot, GraphBox Box)
{
    /// <summary>Which button, answer or label.</summary>
    public int Index { get; init; }

    /// <summary>What a text says.</summary>
    public IReadOnlyList<MeterRun> Runs { get; init; } = [];

    public bool Centred { get; init; }

    /// <summary>An answer's word; empty: its glyph.</summary>
    public string Word { get; init; } = string.Empty;
}

/// <summary>
/// [S-21510] The alarm and the timers by the system widgets' rules (WR-197): the title bar says the name and the time, the body has their margins
/// (<see cref="MeterLayout.Edge"/>) and is filled by one thick bar, alone under a title bar ([S-24107]: that says what the time means and holds the
/// buttons); without one a line over it does. A larger card is
/// the same one larger, a low one its bar alone, nothing is written on the bar, and what stands never follows the time of the moment. Pure.
/// </summary>
public static class TimeFrameLayout
{
    /// <summary>[S-21513] The corner of a button that fills the body: a quarter of its height, the bar's 12 at most.</summary>
    public static double AnswerCorner(double height) => Math.Min(height / 4, FamilySpace.S3);

    /// <summary>A switch's box.</summary>
    public const double SwitchWidth = ControlsRules.SwitchWidth, SwitchHeight = 20;

    /// <summary>A button's square, between two of them, and between two parts.</summary>
    private const double Button = FamilyShape.Button, Apart = FamilySpace.S1, Gap = FamilySpace.S2;

    /// <summary>The least the bar is worth drawing at under a line; where the card has no title bar the bar goes first (WR-187), so the line asks for more.</summary>
    private const double LeastBar = FamilySpace.S2, LeastBare = FamilySpace.S4;

    /// <summary>The least a bar is high that keeps its names under it.</summary>
    private const double LeastNamed = FamilySpace.S3;

    /// <summary>[S-24630] A new card with one bar, the system widgets' own.</summary>
    public static WidgetSizing Natural(Core.Model.HeadConfig head) => HeadLayout.Over(MeterLayout.Slim, head);

    /// <summary>[S-24631] A new card whose bars say more than how far it is: an alarm's named days, a stopwatch's laps.</summary>
    public static WidgetSizing Taller(Core.Model.HeadConfig head) => HeadLayout.Over(MeterLayout.Low, head);

    /// <summary>[S-21510] What the title bar asks before it stands: the system widgets' own ([S-22601]).</summary>
    public static HeadItem Least(double width, double height) => MeterLayout.Body(width, height);

    /// <summary>[S-21515] Whether the aside stands after the title: only where the whole title, it and what the bar says at its end fit. So it is the first to go.</summary>
    public static bool Aside(double width, double title, double aside, double trail) => aside > 0 && title + aside + trail <= width;

    /// <summary>The line of a title bar on a card <paramref name="card"/> wide: between its insets, less its chevron where it rolls up.</summary>
    public static double TitleRoom(double card, bool apart, bool chevron) => card - (2 * HeadLayout.SideInset(apart)) - (chevron ? FamilyShape.LineButton : 0);

    /// <summary>What a time <paramref name="wide"/> takes of that line, the gap before it with it.</summary>
    public static double TimeRoom(double wide, bool chevron) => wide <= 0 ? 0 : wide + HeadForms.PhraseGap + (chevron ? HeadForms.PhraseEnd : 0);

    /// <summary>[S-23301] The least of a name the title bar keeps beside its control: a longer one ends in an ellipsis.</summary>
    private const double LeastName = 8 * FamilySpace.Inset;

    /// <summary>[S-23301] What the controls take of the title bar's line, the gap before them with it: the family's switch, else a title bar's buttons.</summary>
    public static double ControlRoom(IReadOnlyList<TimeAction> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        return actions.Count == 0 ? 0 : HeadForms.PhraseEnd + actions.Sum(static a => a.On is not null ? SwitchWidth : FamilyShape.LineButton);
    }

    /// <summary>
    /// [S-23301] Whether the title bar holds the kind's control beside its name and its whole time: the time never leaves for it, and in a bar with a
    /// chevron, whose line never cuts a name, neither does the name. <paramref name="title"/>: the shortest the name may be said.
    /// </summary>
    public static bool InBar(double line, double title, double time, double control, bool chevron)
        => control > 0 && (chevron ? title : Math.Min(title, LeastName)) + time + control <= line;

    /// <summary>The body's parts in <paramref name="room"/> (<see cref="MeterRoom.Bar"/> high its title bar; not <see cref="MeterRoom.Named"/>: the user hid it).</summary>
    public static IReadOnlyList<TimeSpot> Fit(TimeShown shown, MeterRoom room, MeterRuler ruler)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(ruler);
        var pen = new Pen(shown, room, ruler);
        pen.Draw();
        pen.Mark();
        return pen.Spots;
    }

    private sealed class Pen(TimeShown shown, MeterRoom room, MeterRuler ruler)
    {
        private readonly double _w = Math.Floor(room.Width);
        private readonly double _h = Math.Floor(Math.Max(0, room.Height - room.Bar));

        public List<TimeSpot> Spots { get; } = [];

        private bool Titled => room.Bar > 0;

        private static double Strong => MeterSteps.Line(MeterStep.BodyStrong);

        private static double Small => MeterSteps.Line(MeterStep.Caption);

        public void Draw()
        {
            var (side, end) = MeterLayout.Edge(room);
            side = room.Edgeless ? 0 : side;
            var (wide, high) = (_w - (2 * side), _h - (2 * end));
            if (wide < 1 || high < 1)
            {
                return;
            }

            if (shown.Answers.Count > 0)
            {
                Answer(side, end, wide, high);
            }
            else if (Titled)
            {
                Rest(side, end, wide, high, said: true);
            }
            else if (_w < CardForms.Of(100))
            {
                Tile(side, end, wide, high);
            }
            else if (room.Named && _h < CardForms.Of(60))
            {
                Single(side, wide, []);
            }
            else
            {
                Rest(side, end, wide, high, said: false);
            }
        }

        /// <summary>[S-21512] A card is never empty: where nothing had room, and no title bar says it, the glyph.</summary>
        public void Mark()
        {
            if (Spots.Count == 0 && !Titled && shown.Mark is not null && _w >= FamilyShape.Icon && _h >= FamilyShape.Icon)
            {
                Spots.Add(new(TimeSlot.Mark, new(Math.Floor((_w - FamilyShape.Icon) / 2), Math.Floor((_h - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon)));
            }
        }

        // ---- the forms -------------------------------------------------------------------------------

        /// <summary>The line with the buttons at its right, and the bar over all that is left. <paramref name="said"/>: the title bar says the time.</summary>
        private void Rest(double x, double y, double wide, double high, bool said)
        {
            var figure = !said && shown.Figure.Length > 0;

            // [S-24107] Under a title bar, which says the line, the body is its bar alone.
            var line = shown.Line.Count > 0 && !(said && shown.Draws);
            var head = shown.Actions.Count > 0 ? Button : figure ? Strong : line ? Small : 0;
            var bar = shown.Bar is not null && (shown.Draws || !said || shown.Actions.Count > 0);
            if (bar && high < head + Gap + (said ? LeastBar : LeastBare))
            {
                // Too low for both: the bar alone, and the words where there is nothing to draw yet.
                if (shown.Bar!.Blocks.Count > 0)
                {
                    head = 0;
                }

                bar = head == 0;
            }

            if (head > 0)
            {
                head = Math.Min(head, high);

                // With nothing under it, it stands in the middle.
                var top = bar ? y : y + Math.Floor((high - head) / 2);
                var right = Buttons(x, x + wide, top, head);
                Words(x, top, right - x, head, figure, line);
            }

            if (bar)
            {
                var over = head > 0 ? head + Gap : 0;
                Bar(x, y + over, wide, high - over);
            }
        }

        /// <summary>Under 100 wide: the time in the middle, the main button under it where there is room, the bar over all that is left; under a hidden title bar the bar goes first.</summary>
        private void Tile(double side, double end, double wide, double high)
        {
            var time = Time(_w - Math.Min(2 * FamilySpace.S1, Math.Floor(_w / 5)));
            var line = time is { } t ? MeterSteps.Line(t[0].Step) : 0;
            var bar = shown.Bar is { Blocks.Count: > 0 };
            if (!room.Named && bar && high < Strong + Gap + LeastBare)
            {
                Bar(side, end, wide, high);
                return;
            }

            if (time is null)
            {
                if (bar)
                {
                    Bar(side, end, wide, high);
                }

                return;
            }

            if (!bar || high < Strong + Gap + LeastBar)
            {
                Middle(time, Math.Floor((_h - line) / 2), line);
                return;
            }

            Middle(time, end, line);
            var y = end + line + Gap;
            var main = Main();
            if (main >= 0 && wide >= Button && end + high - y >= Button + Gap + LeastBare)
            {
                Spots.Add(new(TimeSlot.Button, new(side + Math.Floor((wide - Button) / 2), y, Button, Button)) { Index = main });
                y += Button + Gap;
            }

            Bar(side, y, wide, end + high - y);
        }

        private void Middle(IReadOnlyList<MeterRun> time, double y, double line) => Spots.Add(new(TimeSlot.Figure, new(0, y, _w, line)) { Runs = time, Centred = true });

        /// <summary>A card one line high: the name and the time at its end, else the time alone; <paramref name="answers"/> as glyphs after it.</summary>
        private void Single(double x, double wide, IReadOnlyList<TimeAction> answers)
        {
            var size = Math.Min(FamilyShape.SmallButton, _h);
            var right = x + wide;
            for (var i = answers.Count - 1; i >= 0 && right - x >= (2 * FamilyShape.SmallButton) + CardForms.Of(40); i--)
            {
                right -= FamilyShape.SmallButton;
                Spots.Add(new(TimeSlot.Answer, new(right + FamilyShape.SmallButton - size, Math.Floor((_h - size) / 2), size, size)) { Index = i });
                right -= Apart;
            }

            right -= right < x + wide ? Apart : 0;
            var (y, high) = (Math.Floor((_h - Math.Min(Strong, _h)) / 2), Math.Min(Strong, _h));
            var time = Time(right - x) ?? [];
            var held = time.Count > 0 ? Held(time) : 0;
            var name = shown.Names.FirstOrDefault(n => ruler(n, MeterStep.BodyStrong) + (held > 0 ? FamilySpace.Inset + held : 0) <= right - x);
            if (name is not null)
            {
                Spots.Add(new(TimeSlot.Name, new(x, y, Math.Ceiling(ruler(name, MeterStep.BodyStrong)), high)) { Runs = [new(name, MeterStep.BodyStrong, ColourRole.TextPrimary)] });
            }

            if (time.Count > 0)
            {
                var own = Math.Ceiling(time.Sum(Wide));
                Spots.Add(new(TimeSlot.Figure, new(name is null ? x : right - own, y, own, high)) { Runs = time });
            }
        }

        /// <summary>[S-21520] The answers fill the body beside each other, in a narrow card under each other; over them the time where no title bar says it.</summary>
        private void Answer(double side, double end, double wide, double high)
        {
            var answers = shown.Answers;
            var stacked = _w < CardForms.Of(100);
            var rows = stacked ? answers.Count : 1;
            var least = (rows * FamilyShape.SmallButton) + ((rows - 1) * Apart);
            least = !room.Named && !stacked ? Math.Min(least, _h) : least;
            if (_h < least || (room.Named && !Titled && !stacked))
            {
                if (stacked)
                {
                    Tile(side, end, wide, high);
                }
                else
                {
                    Single(side, wide, answers);
                }

                return;
            }

            // A body too low for its margins gives them up before a button gets lower than a small one.
            if (high < least)
            {
                (end, high) = (Math.Floor((_h - least) / 2), least);
            }

            if (!Titled && high >= Strong + Gap + (rows * Button) + ((rows - 1) * Apart))
            {
                if (stacked)
                {
                    if (Time(_w - (2 * FamilySpace.S1)) is { } time)
                    {
                        Middle(time, end, MeterSteps.Line(time[0].Step));
                    }
                }
                else
                {
                    Words(side, end, wide, Strong, figure: true, line: shown.Line.Count > 0);
                }

                (end, high) = (end + Strong + Gap, high - Strong - Gap);
            }

            var gap = stacked ? Apart : Gap;
            var each = Math.Floor(((stacked ? high : wide) - (gap * (answers.Count - 1))) / answers.Count);
            for (var i = 0; i < answers.Count; i++)
            {
                // The last ends on the margin.
                var from = i == answers.Count - 1 ? (stacked ? high : wide) - each : i * (each + gap);
                var box = stacked ? new GraphBox(side, end + from, wide, each) : new GraphBox(side + from, end, each, high);
                var word = new[] { answers[i].LongWord, answers[i].Word }.FirstOrDefault(w => w is not null && ruler(w, MeterStep.Body) + (2 * Gap) <= box.Width);
                Spots.Add(new(TimeSlot.Answer, box) { Index = i, Word = word ?? string.Empty });
            }
        }

        // ---- the parts -------------------------------------------------------------------------------

        private int Main()
        {
            for (var i = 0; i < shown.Actions.Count; i++)
            {
                if (shown.Actions[i] is { Main: true, On: null })
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The buttons against <paramref name="right"/>: all of them where the words keep 100, else the first alone.</summary>
        /// <returns>Where the words end.</returns>
        private double Buttons(double left, double right, double top, double high)
        {
            if (shown.Actions.Count == 0)
            {
                return right;
            }

            // Never squeezed: a row lower than a small button keeps its words alone.
            if (high < FamilyShape.SmallButton)
            {
                return right;
            }

            if (shown.Actions[0].On is not null)
            {
                if (right - left < SwitchWidth)
                {
                    return right;
                }

                Spots.Add(new(TimeSlot.Button, new(right - SwitchWidth, top + Math.Floor((high - SwitchHeight) / 2), SwitchWidth, SwitchHeight)));
                return right - SwitchWidth - Gap;
            }

            // How many stand is the width's alone: a low row draws them smaller, never more.
            var size = Math.Min(Button, high);
            double Row(double each, int count) => (count * each) + ((count - 1) * Apart);
            var count = right - left - Row(Button, shown.Actions.Count) - Gap >= CardForms.Of(100) ? shown.Actions.Count : 1;
            var x = right - Row(size, count);
            var end = right - Row(Button, count) - Gap;
            for (var i = 0; i < count; i++)
            {
                Spots.Add(new(TimeSlot.Button, new(x, top + Math.Floor((high - size) / 2), size, size)) { Index = i });
                x += size + Apart;
            }

            return end;
        }

        /// <summary>The time where no title bar says it, and after it the first wording that is whole; none is cut.</summary>
        private void Words(double x, double y, double wide, double high, bool figure, bool line)
        {
            if (figure && Time(wide) is { } time)
            {
                var held = Math.Ceiling(Held(time));
                Spots.Add(new(TimeSlot.Figure, new(x, y + Math.Floor((high - Strong) / 2), Math.Ceiling(time.Sum(Wide)), Math.Min(Strong, high))) { Runs = time });
                (x, wide) = (x + held + Gap, wide - held - Gap);
            }

            if (!line)
            {
                return;
            }

            var mark = shown.Warning is null ? 0 : FamilyShape.Icon + FamilySpace.S1;
            if (shown.Line.FirstOrDefault(w => mark + ruler(FigureTemplate.Of(w), MeterStep.Caption) <= wide) is not { } said)
            {
                return;
            }

            if (mark > 0)
            {
                Spots.Add(new(TimeSlot.Warning, new(x, y + Math.Floor((high - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon)));
            }

            Spots.Add(new(TimeSlot.Line, new(x + mark, y + Math.Floor((high - Small) / 2), wide - mark, Small)) { Runs = [new(said, MeterStep.Caption, ColourRole.TextSecondary)] });
        }

        /// <summary>The bar over all of its box, its names under it where it stays high enough and they all stay apart.</summary>
        private void Bar(double x, double y, double wide, double high)
        {
            if (shown.Bar is not { } bar || wide < 1 || high < 1)
            {
                return;
            }

            var under = FamilySpace.S1 + Small;
            if (high - under >= LeastNamed && Names(bar, wide) is { } names)
            {
                high -= under;
                var spans = TimeBars.Spans(bar.Blocks, wide);
                for (var i = 0; i < names.Count; i++)
                {
                    var role = names[i].Strong ? ColourRole.TextPrimary : ColourRole.TextSecondary;
                    Spots.Add(new(TimeSlot.Label, new(x + spans[i].From, y + high + FamilySpace.S1, spans[i].To - spans[i].From, Small)) { Index = i, Centred = true, Runs = [new(names[i].Text, MeterStep.Caption, role)] });
                }
            }

            Spots.Add(new(TimeSlot.Bar, new(x, y, wide, high)));
        }

        private IReadOnlyList<TimeLabel>? Names(TimeBar bar, double wide)
        {
            var spans = TimeBars.Spans(bar.Blocks, wide);
            return bar.Labels.FirstOrDefault(names => names.Count == spans.Count && names.Select((n, i) => ruler(n.Text, MeterStep.Caption) <= spans[i].To - spans[i].From).All(static fits => fits));
        }

        private double Wide(MeterRun run) => ruler(run.Text, run.Step);

        /// <summary>What a time takes at its widest.</summary>
        private double Held(IReadOnlyList<MeterRun> time)
            => Math.Max(time.Sum(Wide), ReferenceEquals(time, _whole) ? shown.Held.Sum(Wide) : time.Sum(r => ruler(FigureTemplate.Of(r.Text), r.Step)));

        private IReadOnlyList<MeterRun>? _whole;

        /// <summary>The time in <paramref name="wide"/>: whole, else shorter, else smaller; null: none is whole.</summary>
        private IReadOnlyList<MeterRun>? Time(double wide)
        {
            if (shown.Figure.Length == 0 && shown.Short.Count == 0)
            {
                return null;
            }

            _whole = shown.Runs;
            if (_whole.Count > 0 && Held(_whole) <= wide)
            {
                return _whole;
            }

            foreach (var step in new[] { MeterStep.BodyStrong, MeterStep.CaptionStrong, MeterStep.Least })
            {
                foreach (var text in shown.Short)
                {
                    IReadOnlyList<MeterRun> small = [new(text, step, shown.Role)];
                    if (Held(small) <= wide)
                    {
                        return small;
                    }
                }
            }

            return null;
        }
    }
}
