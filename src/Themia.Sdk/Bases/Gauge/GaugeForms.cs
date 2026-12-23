using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Gauge;

/// <summary>[S-20725] How the gauge stands in its card.</summary>
public enum GaugeForm
{
    /// <summary>The value alone, or its figure: no room for an arc or a bar.</summary>
    Alone,

    /// <summary>A flat strip: the arc drawn out as a bar, the value after it, the name before it.</summary>
    Strip,

    /// <summary>A narrow column: the same bar upright over the value.</summary>
    Upright,

    /// <summary>The arc round its value and name, the controls at its foot: the gauge's own form, every card's that is neither clearly wide nor clearly tall.</summary>
    Arc,

    /// <summary>A clearly wide card: the arc, the value over the name beside it, the controls after them.</summary>
    Beside,

    /// <summary>A clearly tall card: the arc, the value, the name and the controls under each other.</summary>
    Column,
}

/// <summary>[S-20725] What a gauge draws, for its form: its widest (<paramref name="Spec"/>) and what its view measured.</summary>
/// <param name="Spec">Its widest value, whether it is named, its most controls.</param>
/// <param name="Name">The width of its name at Caption; 0 for none.</param>
/// <param name="Value">Its value now: a value of words or of several units ("3d 5h", "9:24") is held at its own shape, any other at the widest.</param>
public readonly record struct GaugeParts(GaugeSpec Spec, double Name, string Value)
{
    /// <summary>Whether it has its kind's glyph.</summary>
    public bool Marked { get; init; }

    /// <summary>The share of its name's width the longer of its two lines takes (<see cref="GaugeForms.Halved"/>); 1: one word.</summary>
    public double Half { get; init; } = 1;

    /// <summary>Whether its name is the user's own text (<see cref="GaugeFill.Own"/>): it may be cut, any other is whole or not there.</summary>
    public bool Own { get; init; }
}

/// <summary>
/// [S-20725] The gauge in one card: its form, what of it is drawn and where, in the card's DIPs. An empty box is a part it does
/// not draw.
/// </summary>
/// <param name="Form">How it stands.</param>
/// <param name="Text">The size its value is drawn at; the scale of the face is this over the value's own 28.</param>
/// <param name="Whole">Whether the value is drawn whole; false: its figure alone (<see cref="GaugeForms.Figure"/>).</param>
public readonly record struct GaugeFit(GaugeForm Form, double Text, bool Whole)
{
    /// <summary>Whether it is the gauge at three quarters of its natural size or over, in its natural proportions: a glyph may lead its value, a moment's time stand beside it.</summary>
    public bool Natural { get; init; }

    /// <summary>The arc's or the bar's stroke.</summary>
    public double Stroke { get; init; }

    /// <summary>The name's type size and its lines.</summary>
    public double NameSize { get; init; }

    /// <summary>The lines of the name: two in a tall card where one would cut it.</summary>
    public int NameLines { get; init; }

    /// <summary>A control's square.</summary>
    public double Square { get; init; }

    public DipRect Arc { get; init; }

    public DipRect Value { get; init; }

    /// <summary>Beside the arc, how much of <see cref="Value"/> the widest value takes from its start: the box is as wide as the name under it.</summary>
    public double Held { get; init; }

    public DipRect Name { get; init; }

    public DipRect Mark { get; init; }

    public DipRect Controls { get; init; }

    /// <summary>Whether the arc is drawn out as a bar.</summary>
    public bool Bar => Form is GaugeForm.Strip or GaugeForm.Upright;
}

/// <summary>
/// [S-20725] The forms of the gauge (WR-156, WR-157). As a card grows on either axis its arc and its value never get smaller, and
/// the form changes at most once each way: the value inside the arc is one rule of the arc's diameter (<see cref="Core.Inside"/>),
/// and beside it or under it the value starts at the size it has inside. So a form is not picked by a score of its own but by the
/// arc it can draw, the larger wins, and where two draw the same one the card's shape decides. Pure.
/// </summary>
public static class GaugeForms
{
    /// <summary>The least arc: smaller, its value would be under what the card shows without it.</summary>
    public const double ArcLeast = FamilyShape.IconHuge;

    /// <summary>The narrowest card's room a tall card stacks its arc and text in; narrower, the arc is drawn out as an upright bar.</summary>
    public const double ColumnLeast = 60;

    /// <summary>How much taller than wide the room is where a card is clearly tall.</summary>
    public const double Tall = 1.5;

    /// <summary>[S-20726] The arc from which controls stand with it: no smaller one with controls, no larger one without, so none shrinks for them.</summary>
    public const double PressedArc = 90;

    /// <summary>[S-20726] The least square of a control: smaller, it is too small to press.</summary>
    public const double SquareLeast = 20;

    /// <summary>The least bar, across and up.</summary>
    public const double BarLeast = 24;

    /// <summary>The least room a cut name is worth.</summary>
    public const double NameCut = 88;

    private const string Parts = " · ";

    /// <summary>The gauge in a card of <paramref name="width"/> by <paramref name="height"/>, inside the inset of a face of few parts ([S-20603]).</summary>
    public static GaugeFit Fit(GaugeParts parts, double width, double height, ContentAlign align = ContentAlign.Center)
    {
        var inset = (X: FamilySpace.CentredInsetAt(width), Y: FamilySpace.CentredInsetAt(height));
        var room = new DipRect(inset.X, inset.Y, Math.Max(1, width - (2 * inset.X)), Math.Max(1, height - (2 * inset.Y)));
        return new Core(parts, room, align).Fit();
    }

    /// <summary>[S-18910] How strong the graph behind the gauge is drawn: faint behind an arc or an upright bar; not in a flat strip, where its line would lie on the bar's track, nor behind a value alone.</summary>
    public static double Behind(GaugeForm form) => form is GaugeForm.Strip or GaugeForm.Alone ? 0 : ItemGraphs.BehindStrength;

    /// <summary>[S-20056] The length a transparent card's form is picked for: the card's grown by the inset its form keeps in the grown one, which so falls on the card's edges.</summary>
    public static double Over(double length) => length + (2 * Math.Clamp(length / 8, FamilySpace.LeastInset, FamilySpace.Inset));

    /// <summary>[S-20729] Whether the status mark in the card's top end corner, <paramref name="mark"/>, stands on the card and clear of every part of the gauge.</summary>
    public static bool Clears(GaugeFit fit, DipRect mark, double width, double height)
    {
        const double Gap = FamilySpace.LeastInset;
        bool Off(DipRect part) => part.Width <= 0 || part.Height <= 0
            || mark.Right + Gap <= part.X || part.Right + Gap <= mark.X || mark.Bottom + Gap <= part.Y || part.Bottom + Gap <= mark.Y;

        if (mark.X < 0 || mark.Y < 0 || mark.Right > width || mark.Bottom > height || !Off(fit.Name) || !Off(fit.Controls))
        {
            return false;
        }

        if (fit.Bar || fit.Arc.Width <= 0)
        {
            return Off(fit.Arc) && Off(fit.Value) && Off(fit.Mark);
        }

        // The ring is round: its box's corner is free. What stands inside it (its value, its glyph) is cleared with it.
        var radius = fit.Arc.Width / 2;
        var (x, y) = (fit.Arc.X + radius, fit.Arc.Y + radius);
        var (dx, dy) = (Math.Clamp(x, mark.X, mark.Right) - x, Math.Clamp(y, mark.Y, mark.Bottom) - y);
        return Math.Sqrt((dx * dx) + (dy * dy)) >= radius + Gap && (fit.Form == GaugeForm.Arc || Off(fit.Held > 0 ? fit.Value with { Width = Math.Min(fit.Held, fit.Value.Width) } : fit.Value));
    }

    /// <summary>
    /// [S-20723] Whether the glyph a fill leads its value with has room before the widest value inside the arc, 4 off it: a wider value
    /// (a drive's "888 GB") stands alone, its glyph would cross the arc.
    /// </summary>
    public static bool Leads(GaugeSpec spec)
    {
        var inner = (GaugeLayout.Natural(spec) / 2) - GaugeLayout.Stroke - GaugeLayout.Room;
        var cap = FamilyType.Big28.FontSize / 2;
        var over = (GaugeLayout.Stack(spec) / 2) - ((GaugeLayout.Line - FamilyType.Big28.FontSize) / 2) - ((FamilyType.Big28.FontSize - cap) / 2);
        return FamilyType.Big28.FontSize + FamilySpace.GlyphGap + ValueWidth(spec) <= 2 * Math.Sqrt(Math.Max(0, (inner * inner) - (over * over)));
    }

    /// <summary>
    /// [S-20724] A value's figure alone: as a row says it (<see cref="RowForms.Number"/>), and of a span of several units
    /// ("3d 5h") its first, which carries the rest.
    /// </summary>
    public static string Figure(string? value)
    {
        if (value is { Length: > 0 } && char.IsDigit(value[0]))
        {
            // A second count after the first one's unit.
            var unit = false;
            for (var i = 1; i < value.Length; i++)
            {
                if (unit && char.IsDigit(value[i]))
                {
                    return value[..i].TrimEnd();
                }

                unit |= char.IsLetter(value[i]);
            }
        }

        var figure = RowForms.Number(value);
        var space = figure.IndexOfAny([' ', '\u00a0', '\u202f']);
        return space > 0 && char.IsDigit(figure[0]) ? figure[..space] : figure;
    }

    /// <summary>
    /// [S-20727] A clock's first unit, what a timer shows where its time cannot be read: its minutes ("24" of "24:10"), its hours with
    /// their unit ("1h" of "1:02:03"), so an hour never reads as a minute.
    /// </summary>
    public static string First(Locale locale, string clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        var units = clock.Split(':');
        return units.Length switch
        {
            < 2 => Figure(clock),
            2 => units[0].Length > 1 && char.GetNumericValue(units[0][0]) == 0 ? units[0][1..] : units[0],
            _ => Figure(Formatting.Duration(locale, TimeSpan.FromHours(units[0].Aggregate(0.0, (sum, c) => (sum * 10) + Math.Max(0, char.GetNumericValue(c)))))),
        };
    }

    /// <summary>[S-20724] The whole number a figure starts with, where neither its fraction nor its unit has room; the figure itself where it starts with none ("--").</summary>
    public static string Digits(string figure)
        => new string([.. figure.TakeWhile(char.IsDigit)]) is { Length: > 0 } digits ? digits : figure;

    /// <summary>[S-20728] A name on two lines: a line of two parts ("Short break · 4 of 8") breaks between them, any other where its words do.</summary>
    public static string Broken(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.Split(Parts) is { Length: 2 } parts ? string.Join('\n', parts) : name;
    }

    /// <summary>[S-20728] The share of a name's width, by its letters, its longer line takes on two lines (<see cref="Broken"/>), broken as evenly as its words go; 1 for one word.</summary>
    public static double Halved(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return 1;
        }

        // The letters are not all as wide.
        const double Uneven = 1.08;
        if (name.Split(Parts) is { Length: 2 } parts)
        {
            return Math.Min(1, Uneven * parts.Max(p => p.Length) / name.Length);
        }

        var best = 1.0;
        for (var i = 1; i < name.Length - 1; i++)
        {
            if (name[i] == ' ')
            {
                best = Math.Min(best, Uneven * Math.Max(i, name.Length - i - 1) / name.Length);
            }
        }

        return best;
    }

    /// <summary>[S-20727] A clock without its tenth: shown where the gauge is not in its natural proportions, so a pause never changes its size.</summary>
    public static string Seconds(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var colon = value.LastIndexOf(':');
        return colon >= 0 && value.Length > colon + 3 ? value[..(colon + 3)] : value;
    }

    /// <summary>
    /// [S-20727] The shape a value of words or several units is held at: every figure an 8, every count two at least ("9:24" is "88:88",
    /// "3d 5h" is "88d 88h"), so it changes only where a unit comes or goes. Null: a plain figure, held at its kind's widest.
    /// </summary>
    public static string? Shape(GaugeSpec spec, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!string.IsNullOrEmpty(spec.Worst.Unit) || !spec.Worst.Value.Any(c => c == ':' || char.IsLetter(c)) || !value.Any(char.IsLetterOrDigit))
        {
            return null;
        }

        var shape = new System.Text.StringBuilder();
        var text = Seconds(value);
        for (var i = 0; i < text.Length;)
        {
            var end = i;
            while (end < text.Length && char.IsDigit(text[end]))
            {
                end++;
            }

            if (end > i)
            {
                // An hour is one figure until its tenth: the first unit of three.
                var least = i == 0 && text.Count(c => c == ':') > 1 ? 1 : 2;
                shape.Append(FigureTemplate.Digit, Math.Max(least, end - i));
                i = end;
            }
            else
            {
                shape.Append(text[i++]);
            }
        }

        return shape.ToString();
    }

    /// <summary>[S-20720] <paramref name="spec"/> with room for <paramref name="value"/>: a session set longer than its kind's widest takes the room it needs, never a cut one.</summary>
    public static GaugeSpec Holding(GaugeSpec spec, string value)
    {
        var wider = spec with { Worst = spec.Worst with { Value = value } };
        return ValueWidth(wider) > ValueWidth(spec) ? wider : spec;
    }

    /// <summary>The widest value at 28, without a glyph before it.</summary>
    public static double ValueWidth(GaugeSpec spec) => GaugeLayout.ValueWidth(spec with { Worst = spec.Worst with { Lead = false } });

    /// <summary>The rules for one gauge in one room.</summary>
    private readonly struct Core
    {
        private const double Text = ScaleFloor.Text;
        private const double Half = 0.75;
        private const double Near = 0.001;

        // How tall for its width a card is that holds the controls under the text as well.
        private const double TallPressed = 1.7;

        private readonly GaugeParts _parts;
        private readonly GaugeSpec _spec;
        private readonly DipRect _room;
        private readonly ContentAlign _align;
        private readonly double _natural;
        private readonly double _whole;
        private readonly double _figure;
        private readonly double _now;

        // Whether the least arc holds the whole value: then the unit never leaves it.
        private readonly bool _keeps;

        public Core(GaugeParts parts, DipRect room, ContentAlign align)
        {
            var shape = Shape(parts.Spec, parts.Value);
            _parts = parts;
            _spec = Holding(parts.Spec, FigureTemplate.Of(parts.Value));
            _room = room;
            _align = align;
            _natural = GaugeLayout.Natural(_spec);
            _whole = (shape is null ? ValueWidth(_spec) : Ems(shape)) / Big;
            _figure = Ems(parts.Value.Contains(':') ? "888" : Figure(shape ?? _spec.Worst.Value)) / Big;
            _now = Ems(FigureTemplate.Of(Digits(Figure(parts.Value)))) / Big;
            _keeps = Tight(ArcLeast, _whole) >= Text;
        }

        private static double Big => FamilyType.Big28.FontSize;

        private static double Small => FamilyType.Caption.FontSize;

        private static double LineOf(double name) => name * FamilyType.Caption.LineHeight / FamilyType.Caption.FontSize;

        private double W => _room.Width;

        private double H => _room.Height;

        private bool Pressed => _spec.Controls > 0;

        public GaugeFit Fit()
        {
            if (W < ArcLeast)
            {
                return H >= Tall * W && Upright(Inside(ArcLeast).Text) is { } narrow ? narrow : Alone(Inside(ArcLeast).Text);
            }

            if (Diameter(H) < ArcLeast)
            {
                var most = Flat();
                return Strip(most) ?? Alone(most);
            }

            if (W < ColumnLeast && H >= Tall * W && Upright(Math.Min(Under(), Inside(ColumnLeast).Text)) is { } upright)
            {
                return upright;
            }

            if (W >= ColumnLeast && H >= Tall * W && Column() is { } column)
            {
                return column;
            }

            var (diameter, pressed) = Around(H);
            return Beside(H) is { } beside && beside.Diameter + Near >= diameter && (beside.Pressed || !pressed) ? Draw(beside) : Arc(diameter, pressed);
        }

        private static double Ems(string text) => ReadoutRules.Width(FamilyType.Big28, new ReadoutText(text));

        /// <summary>The arc's stroke: the track's 4 in the natural proportions, on a small arc never so thin that it is lost.</summary>
        private double Stroke(double diameter) => Math.Max(GaugeLayout.Stroke * diameter / _natural, Math.Min(GaugeLayout.Stroke * Half, diameter / 22));

        private double Height(double diameter) => (0.75 * (diameter - Stroke(diameter))) + Stroke(diameter);

        /// <summary>From the ring's centre to where its text may reach.</summary>
        private double Inner(double diameter) => (diameter / 2) - (2 * Stroke(diameter));

        /// <summary>The largest value <paramref name="ems"/> wide inside the arc.</summary>
        private double Tight(double diameter, double ems) => Math.Max(0, Inner(diameter)) / Math.Sqrt((ems * ems / 4) + 0.25);

        /// <summary>
        /// The value inside an arc: as large as it fits up to three quarters of its natural size, then in the natural proportions; whole,
        /// or its figure alone until the whole one has that size too. It never falls as the arc grows.
        /// </summary>
        public (double Text, bool Whole) Inside(double diameter)
        {
            var natural = Big * diameter / _natural;
            var most = Big * Half;
            if (natural >= most)
            {
                return (natural, true);
            }

            var whole = Tight(diameter, _whole);
            return _keeps || whole >= most ? (Math.Max(natural, Math.Min(most, whole)), true) : (Math.Max(natural, Math.Min(most, Tight(diameter, _figure))), false);
        }

        private double Ems(bool whole) => whole ? _whole : _figure;

        private double SquareAt(double scale) => Math.Max(SquareLeast, ItemControls.Square * scale);

        private double PressedWidth(double square) => ItemControls.Width(_spec.Controls) * square / ItemControls.Square;

        /// <summary>The largest value of 0..<paramref name="most"/> that <paramref name="fits"/>; it holds for every smaller one.</summary>
        private static double Largest(double most, Func<double, bool> fits)
        {
            if (fits(most))
            {
                return most;
            }

            var (low, high) = (0.0, most);
            for (var i = 0; i < 48; i++)
            {
                var middle = (low + high) / 2;
                (low, high) = fits(middle) ? (middle, high) : (low, middle);
            }

            return low;
        }

        /// <summary>The arc a height holds.</summary>
        private double Diameter(double height)
        {
            var core = this;
            return Largest(2 * height, d => core.Height(d) <= height);
        }

        /// <summary>The value's line inside the arc: its own line height in the natural proportions, its type alone in a smaller arc.</summary>
        private double ValueLine(double diameter, double text)
            => diameter / _natural >= Half - Near ? text * FamilyType.Big28.LineHeight / Big : text;

        /// <summary>[S-18694] Where the controls stand under the text: between the arc's ends where they fit there, else under them.</summary>
        private (double Inside, double Under, bool Fits) Foot(double diameter)
        {
            var text = Inside(diameter).Text;
            var stroke = Stroke(diameter);
            var square = SquareAt(diameter / _natural);
            var stack = ValueLine(diameter, text) + (_spec.Title ? LineOf(Math.Max(Text, Small * diameter / _natural)) : 0);
            var inside = ((diameter + stack) / 2) + stroke;
            var foot = inside + square - (diameter / 2);
            var chord = 2 * Math.Sqrt(Math.Max(0, (Inner(diameter) * Inner(diameter)) - (foot * foot)));
            return (inside, Height(diameter) + stroke, PressedWidth(square) <= chord + Near);
        }

        private double PressedDiameter(double height)
        {
            var core = this;
            var inside = Largest(2 * height, d => Math.Max(core.Height(d), core.Foot(d).Inside + core.SquareAt(d / core._natural)) <= height);
            return Foot(inside).Fits ? inside : Largest(2 * height, d => core.Foot(d).Under + core.SquareAt(d / core._natural) <= height);
        }

        /// <summary>The arc with its text inside it, in <paramref name="height"/>.</summary>
        private (double Diameter, bool Pressed) Around(double height)
        {
            var alone = Math.Min(W, Diameter(height));
            if (!Pressed)
            {
                return (alone, false);
            }

            var pressed = PressedDiameter(height);
            var stands = pressed + Near >= Math.Min(Diameter(height), PressedArc);
            (alone, pressed) = (Math.Min(alone, PressedArc), Math.Min(W, pressed));
            return stands && PressedWidth(SquareAt(pressed / _natural)) <= W ? (pressed, true) : (alone, false);
        }

        /// <summary>The most a value has under its arc or its bar: what the widest arc of this height that is not beside its text shows, so a wider card never shows it smaller.</summary>
        private double Under()
        {
            if (!Pressed)
            {
                return Inside(H / Tall).Text;
            }

            var pressed = PressedDiameter(H);
            return Math.Max(Inside(W).Text, Inside(Math.Min(H / TallPressed, pressed >= PressedArc ? pressed : PressedArc)).Text);
        }

        private static double Between(double text) => Math.Max(FamilySpace.S2, FamilySpace.S3 * text / Big);

        /// <summary>The arc whose value, at the size it has inside it, fills the width beside it.</summary>
        private double Star(double ems, bool pressed)
        {
            var core = this;
            return Largest(W, d =>
            {
                var text = core.Inside(d).Text;
                var controls = pressed ? Between(text) + core.PressedWidth(core.SquareAt(text / Big)) : 0;
                return d + Between(text) + (ems * text) + controls <= core.W;
            });
        }

        private readonly record struct Side(double Diameter, double Text, bool Whole, bool Pressed);

        /// <summary>
        /// The arc with its text beside it: the arc the height holds, the value at the size it has inside the widest arc this width would
        /// have beside it. Null where the width does not hold that.
        /// </summary>
        private Side? Beside(double height)
        {
            var tall = Diameter(height);
            var pressed = Pressed && Star(_whole, pressed: true) >= PressedArc;
            double diameter, text;
            var whole = true;
            if (pressed)
            {
                var most = Star(_whole, pressed: true);
                (diameter, text) = (Math.Min(tall, most), Inside(most).Text);
            }
            else
            {
                diameter = Pressed ? Math.Min(tall, PressedArc) : tall;
                var most = Star(_whole, pressed: false);
                if (!_keeps && Star(_figure, pressed: false) is var wider && (most < diameter || Inside(most).Text < Math.Min(Inside(wider).Text, Big * Half)))
                {
                    (most, whole) = (wider, false);
                }

                if (most < diameter || (!whole && Inside(diameter).Whole))
                {
                    return null;
                }

                text = Math.Min(whole ? Inside(most).Text : Math.Min(Inside(most).Text, Big * Half), Pressed ? Inside(PressedArc).Text : double.PositiveInfinity);
            }

            var title = _spec.Title;
            text = Largest(text, t => t + (title ? LineOf(NameFor(t)) : 0) <= height);
            return new Side(diameter, text, whole, pressed);
        }

        private static double NameFor(double text) => Math.Max(Text, Small * text / Big);

        /// <summary>The most a value has in a flat card: what the least arc's form shows at this width, so a taller card never shows it smaller.</summary>
        private double Flat() => Beside(Height(ArcLeast)) is { } side ? side.Text : Inside(ArcLeast).Text;

        /// <summary>[S-20728] The name's size in <paramref name="room"/>: at <paramref name="wanted"/>, smaller where that shows it whole, never under the least; 0: not drawn.</summary>
        private double Named(double room, double wanted)
        {
            if (_parts.Name <= 0 || room <= 0)
            {
                return 0;
            }

            // The font is drawn a little wider the smaller it is (its optical sizes).
            var size = Math.Min(wanted, Small * room / (_parts.Name * (wanted * _parts.Name / Small <= room ? 1 : 1.04)));
            if (size >= Text)
            {
                return size;
            }

            return _parts.Own && room >= NameCut ? Text : 0;
        }

        /// <summary>[S-20728] The name on two lines of <paramref name="room"/> where one does not show it whole and <paramref name="height"/> holds both; 0: not so.</summary>
        private double Wrapped(double room, double height, double wanted)
        {
            var size = Math.Min(Math.Min(wanted, height / LineOf(2)), Small * room / Math.Max(1, _parts.Name * _parts.Half));
            return size >= Text && _parts.Name > 0 && _parts.Half < 1 ? size : 0;
        }

        private DipRect At(double wide, double tall, double x, double y, double width, double height)
        {
            var left = _room.X + ((W - wide) * (_align switch { ContentAlign.Left => 0, ContentAlign.Right => 1, _ => 0.5 }));
            return width <= 0 || height <= 0 ? default : new(left + x, _room.Y + ((H - tall) / 2) + y, width, height);
        }

        private DipRect Glyph(DipRect arc, double diameter)
        {
            var side = diameter / 2;
            return _parts.Marked ? new(arc.X + ((diameter - side) / 2), arc.Y + ((diameter - side) / 2), side, side) : default;
        }

        private GaugeFit Arc(double diameter, bool pressed)
        {
            var (text, whole) = Inside(diameter);
            var stroke = Stroke(diameter);
            var scale = diameter / _natural;
            var natural = scale >= Half - Near;
            var inner = Inner(diameter);
            var wanted = Math.Max(Text, Small * scale);
            var line = ValueLine(diameter, text);

            // The name inside, on the chord at the block's foot, where the value over it stays inside the arc as well.
            var foot = ((line + LineOf(wanted)) / 2) - (natural ? 0 : wanted / 4);
            var chord = Math.Floor(2 * Math.Sqrt(Math.Max(0, (inner * inner) - (foot * foot))));
            var held = natural || Math.Sqrt(Math.Pow(Ems(whole) * text / 2, 2) + Math.Pow((text + LineOf(wanted)) / 2, 2)) <= inner + (stroke / 2);
            var name = held ? Named(chord, wanted) : 0;
            var height = Height(diameter);
            var under = false;
            if (!pressed && (name <= 0 || name * _parts.Name / Small > chord))
            {
                // [S-20728] A longer name under the arc's ends, as wide as the card, where the height leaves its line.
                var below = Math.Min(wanted, (H - height) / LineOf(1));
                if (below >= Text && Named(W, below) is > 0 and var foots && foots * _parts.Name / Small <= W)
                {
                    (name, under) = (foots, true);
                }
            }

            if (name <= 0 && natural && _parts.Name > 0)
            {
                // The gauge in its natural proportions always says what it reads.
                name = wanted;
            }

            var stack = line + (!under && (name > 0 || (natural && _spec.Title)) ? LineOf(wanted) : 0);
            var top = (diameter - stack) / 2;
            var square = SquareAt(scale);
            var feet = Foot(diameter);
            var controls = feet.Fits ? feet.Inside : feet.Under;
            var width = Math.Max(diameter, Math.Max(under ? Math.Min(W, (name * _parts.Name / Small) + 2) : 0, pressed ? PressedWidth(square) : 0));
            var tall = pressed ? Math.Max(height, controls + square) : under ? height + LineOf(name) : height;
            var core = this;
            DipRect Centre(double y, double wide, double high) => core.At(width, tall, (width - wide) / 2, y, wide, high);
            return new GaugeFit(GaugeForm.Arc, text, whole)
            {
                Natural = natural,
                Stroke = stroke,
                Arc = Centre(0, diameter, height),
                Value = Centre(top + ((line - text) / 2), diameter, text),
                Name = name <= 0 ? default : under ? Centre(height, width, LineOf(name)) : Centre(top + line, chord, LineOf(wanted)),
                NameSize = name,
                NameLines = 1,
                Square = square,
                Controls = pressed ? Centre(controls, PressedWidth(square), square) : default,
            };
        }

        private GaugeFit Draw(Side side)
        {
            var gap = Between(side.Text);
            var square = SquareAt(side.Text / Big);
            var controls = side.Pressed ? PressedWidth(square) : 0;
            var value = Ems(side.Whole) * side.Text;
            var room = W - side.Diameter - gap - (side.Pressed ? gap + controls : 0);
            var name = Named(room, NameFor(side.Text));
            var lines = 1;
            if ((name <= 0 || name * _parts.Name / Small > room) && Wrapped(room, H - side.Text, NameFor(side.Text)) is > 0 and var wrapped)
            {
                (name, lines) = (wrapped, 2);
            }

            var column = Math.Min(room, Math.Max(value, name > 0 ? (name * _parts.Name / Small) + 2 : 0));
            var wide = side.Diameter + gap + column + (side.Pressed ? gap + controls : 0);
            var stack = side.Text + (name > 0 ? lines * LineOf(name) : 0);
            var height = Height(side.Diameter);
            var tall = Math.Max(height, stack);
            var arc = At(wide, tall, 0, (tall - height) / 2, side.Diameter, height);
            var start = side.Diameter + gap;
            var top = (tall - stack) / 2;
            return new GaugeFit(GaugeForm.Beside, side.Text, side.Whole)
            {
                Stroke = Stroke(side.Diameter),
                Arc = arc,
                Value = At(wide, tall, start, top, column, side.Text),
                Held = value,
                Name = name > 0 ? At(wide, tall, start, top + side.Text, column, lines * LineOf(name)) : default,
                NameSize = name,
                NameLines = lines,
                Mark = Glyph(arc, side.Diameter),
                Square = square,
                Controls = At(wide, tall, wide - controls, (tall - square) / 2, controls, square),
            };
        }

        private GaugeFit? Column()
        {
            var most = Under();
            var whole = _keeps || W / _whole >= Math.Min(most, Big * Half);
            var text = Math.Min(whole ? most : Math.Min(most, Big * Half), W / Ems(whole));
            var pressed = Pressed && PressedWidth(SquareLeast) <= W;
            var height = Height(W);
            var core = this;

            (double Size, int Lines) NameAt(double value)
            {
                var wanted = NameFor(value);
                var one = core.Named(core.W, wanted);
                if (core._parts.Name <= 0 || (one > 0 && one * core._parts.Name / Small <= core.W))
                {
                    return (one, 1);
                }

                // [S-20728] A tall card has the height for a second line.
                return core.Wrapped(core.W, core.H, wanted) is > 0 and var wrapped ? (wrapped, 2) : (one, 1);
            }

            double Square(double value) => Math.Min(core.SquareAt(value / Big), core.W / core.PressedWidth(1));
            double Stack(double value) => height + FamilySpace.S1 + value + (NameAt(value) is var (size, lines) ? lines * LineOf(size) : 0) + (pressed ? FamilySpace.S2 + Square(value) : 0);
            if (Stack(text) > H)
            {
                return null;
            }

            var name = NameAt(text);
            var tall = Stack(text);
            var top = height + FamilySpace.S1;
            var square = Square(text);
            var arc = At(W, tall, 0, 0, W, height);
            return new GaugeFit(GaugeForm.Column, text, whole)
            {
                Stroke = Stroke(W),
                Arc = arc,
                Value = At(W, tall, 0, top, W, text),
                Name = name.Size > 0 ? At(W, tall, 0, top + text, W, name.Lines * LineOf(name.Size)) : default,
                NameSize = name.Size,
                NameLines = name.Lines,
                Mark = Glyph(arc, W),
                Square = square,
                Controls = pressed ? At(W, tall, (W - PressedWidth(square)) / 2, tall - square, PressedWidth(square), square) : default,
            };
        }

        private static double BarStroke(double text) => Math.Clamp(GaugeLayout.Stroke * text / FamilyType.Body.FontSize, 2.5, 6);

        /// <summary>The value of a card without an arc, no larger than <paramref name="most"/>: whole where it is read, else its figure at the least size, so the whole one is never smaller.</summary>
        private (double Text, bool Whole) Bare(double most)
        {
            if (_keeps)
            {
                return W / _whole >= Text ? (Math.Min(most, W / _whole), true) : (Math.Min(Text, W / Least), false);
            }

            return W / _whole >= most ? (most, true) : (Math.Min(most, W / Least), false);
        }

        /// <summary>The figure's width: its widest; where that is not read ("88.8" in the least card), the one it is now, without its fraction.</summary>
        private double Least => W / _figure >= Text ? _figure : Math.Min(_figure, Math.Max(_now, W / Text));

        private GaugeFit? Upright(double most)
        {
            var (text, whole) = Bare(most);
            var gap = Math.Max(FamilySpace.S1, text / 3);
            var bar = H - text - gap;
            return bar < BarLeast ? null : new GaugeFit(GaugeForm.Upright, text, whole)
            {
                Stroke = BarStroke(text),
                Arc = At(W, H, (W - BarStroke(text)) / 2, 0, BarStroke(text), bar),
                Value = At(W, H, 0, H - text, W, text),
            };
        }

        /// <summary>A line of a flat card: its line box is a little over the type.</summary>
        private double OnLine(double most) => Math.Min(most, 0.875 * H);

        private GaugeFit? Strip(double most)
        {
            var text = OnLine(most);
            var gap = Math.Max(FamilySpace.S2, text / 2);
            var pressed = Pressed && H >= SquareLeast && Star(_whole, pressed: true) >= PressedArc;
            var square = Math.Min(H, SquareAt(text / Big));
            var controls = pressed ? PressedWidth(square) + gap : 0;
            var whole = _keeps || (_whole * text) + gap + BarLeast <= W;
            var value = Ems(whole) * text;
            if (value + gap + BarLeast + controls > W)
            {
                return null;
            }

            var end = W - controls;
            var wanted = Math.Clamp(text * Small / FamilyType.Body.FontSize, Text, FamilyType.Body.FontSize);
            var name = Named(end - value - gap - BarLeast - gap, wanted);
            var named = name > 0 ? Math.Min((name * _parts.Name / Small) + 2, end - value - gap - BarLeast - gap) : 0;
            var from = named > 0 ? named + gap : 0;
            var stroke = BarStroke(text);
            return new GaugeFit(GaugeForm.Strip, text, whole)
            {
                Stroke = stroke,
                Arc = At(W, H, from, (H - stroke) / 2, end - value - gap - from, stroke),
                Value = At(W, H, end - value, (H - text) / 2, value, text),
                Name = named > 0 ? At(W, H, 0, (H - LineOf(name)) / 2, named, LineOf(name)) : default,
                NameSize = name,
                NameLines = 1,
                Square = square,
                Controls = pressed ? At(W, H, W - PressedWidth(square), (H - square) / 2, PressedWidth(square), square) : default,
            };
        }

        private GaugeFit Alone(double most)
        {
            var (text, whole) = Bare(OnLine(most));
            if (text < Text - 0.5 && _parts.Marked)
            {
                // Words with no figure in them ("in a moment") in the least card.
                var side = Math.Min(Math.Min(W, H), FamilyShape.Icon);
                return new GaugeFit(GaugeForm.Alone, Text, whole) { Mark = At(side, side, 0, 0, side, side) };
            }

            return new GaugeFit(GaugeForm.Alone, text, whole) { Value = At(W, text, 0, 0, W, text) };
        }
    }
}
