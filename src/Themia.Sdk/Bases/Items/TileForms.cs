using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases;

/// <summary>[S-20700] How much of its item a lone tile shows, the most first.</summary>
public enum TileShows
{
    /// <summary>Every part the item has.</summary>
    Whole,

    /// <summary>The lead, the value, the name and the control: without the second line and the bar.</summary>
    Named,

    /// <summary>The value with its lead, or with its control for an item that has one.</summary>
    Brief,

    /// <summary>The value alone (the name, for an item without one).</summary>
    Value,

    /// <summary>The value's figure without its unit.</summary>
    Figure,

    /// <summary>The lead alone, where not even the figure is legible.</summary>
    Mark,
}

/// <summary>[S-20700] How the parts it shows stand to each other.</summary>
public enum TileShape
{
    /// <summary>The tile's own places (<see cref="TileLayout.Slots"/>): the shape at the natural size and near it.</summary>
    Tile,

    /// <summary>Under each other, centred: a card taller than wide.</summary>
    Stack,

    /// <summary>Under each other with the value in text size: a tall card too narrow for a large value.</summary>
    Narrow,

    /// <summary>The lead beside the value, the name under the value: a card wider than tall.</summary>
    Side,

    /// <summary>All on one line of text: a strip.</summary>
    Line,

    /// <summary>In text size under each other: the lead, the figure and its unit, or the value and its control; a column too narrow for them on one line.</summary>
    Column,
}

/// <summary>[S-20700] What a lone tile's item draws, as its view measured it at scale 1. 0 is a part it does not draw.</summary>
public readonly record struct TileParts
{
    /// <summary>The lead's drawn side: its glyph in the slot, or the whole slot for a picture.</summary>
    public double Lead { get; init; }

    /// <summary>The kind's widest value at <see cref="TileForms.Large"/>.</summary>
    public double Value { get; init; }

    /// <summary>The kind's widest value at <see cref="TileForms.Small"/>.</summary>
    public double Text { get; init; }

    /// <summary>The widest figure without its unit at <see cref="TileForms.Small"/>.</summary>
    public double Figure { get; init; }

    /// <summary>The unit alone at <see cref="TileForms.Small"/>.</summary>
    public double Unit { get; init; }

    public double Title { get; init; }

    public double Subtitle { get; init; }

    public bool Bar { get; init; }

    /// <summary>The control's (or an end's button's) width.</summary>
    public double Control { get; init; }

    public double ControlHeight { get; init; }

    /// <summary>What of the control must stay readable: its glyph, a switch's track.</summary>
    public double ControlGlyph { get; init; }

    /// <summary>What the trend arrow and its gap take before the value, not counted in the widths above.</summary>
    public double Arrow { get; init; }

    /// <summary>Whether the tile's own shape has a lead (a clock whose time needs the whole band has none there).</summary>
    public bool TileLead { get; init; }

    /// <summary>The type size the tile's own shape draws the value at.</summary>
    public double TileText { get; init; }

    /// <summary>Whether the tile's own shape cuts one of its texts.</summary>
    public bool Cut { get; init; }

    /// <summary>[S-20703] The value it says now at <see cref="TileForms.Small"/>, and its figure alone (0: as wide as its kind's widest).</summary>
    public double NowText { get; init; }

    public double NowFigure { get; init; }

    /// <summary>[S-20703] The same item measured on what it says now instead of its kind's widest.</summary>
    public TileParts Now => this with { Text = NowText > 0 ? NowText : Text, Figure = NowFigure > 0 ? NowFigure : Figure };
}

/// <summary>[S-20700] One way the tile can stand: what it shows, in which shape.</summary>
public readonly record struct TileForm(TileShows Shows, TileShape Shape);

/// <summary>[S-20700] Where a form's parts stand at scale 1, from the block's top-left; an empty box is a part it leaves out.</summary>
public sealed record TilePlan(double Width, double Height)
{
    /// <summary>The lead's drawn side (<see cref="TileParts.Lead"/>, grown or shrunk to the form's).</summary>
    public TileBox Lead { get; init; }

    public TileBox Value { get; init; }

    public TileBox Title { get; init; }

    public TileBox Subtitle { get; init; }

    public TileBox Bar { get; init; }

    public TileBox Control { get; init; }

    /// <summary>The lines its title is given.</summary>
    public int TitleLines { get; init; } = 1;

    /// <summary>Whether its texts are centred in their boxes.</summary>
    public bool Centred { get; init; }
}

/// <summary>[S-20700] The form of a lone tile for a card and the scale it is drawn at.</summary>
public readonly record struct TileFit(TileForm Form, double Scale)
{
    /// <summary>[S-20702] What the status mark before the block takes of the card's start (0: the mark keeps the corner).</summary>
    public double Shift { get; init; }

    /// <summary>[S-20702] Whether the status mark stands before the block instead of in the card's corner.</summary>
    public bool Marked { get; init; }

    /// <summary>[S-20703] Whether it is laid on what the item says now (<see cref="TileParts.Now"/>).</summary>
    public bool Now { get; init; }
}

/// <summary>
/// [S-20700] The forms of a single item's tile (WR-156, WR-157), over <see cref="FormFit"/>. At its natural size and near that shape
/// it is the tile a grid draws, scaled as one ([S-18685]); a card far from it stands the same parts under each other, beside each
/// other or on one line, so both of its axes are used; a smaller one gives up the second line and the bar, then the name, then
/// the lead (an item's control outlasts it), then the unit. [S-20701] A text the tile's own shape cuts is whole as soon as another
/// shape holds it at its full size. Pure.
/// </summary>
public static class TileForms
{
    /// <summary>The value's type where it leads (<see cref="TileShape.Stack"/>, <see cref="TileShape.Side"/>).</summary>
    public static TypeStep Large => FamilyType.Big28;

    /// <summary>The value's type among text (<see cref="TileShape.Narrow"/>, <see cref="TileShape.Line"/>, <see cref="TileShape.Column"/>).</summary>
    public static TypeStep Small => FamilyType.BodyStrong;

    /// <summary>The lead's drawn side beside or over a large value.</summary>
    public const double LargeLead = FamilyShape.IconLarge;

    /// <summary>The lead's drawn side on a line of text, of the line's height: in the least strip, 16 between its insets, a glyph's floor.</summary>
    public const double LineLead = 0.75;

    /// <summary>A longer name takes two lines where the whole tile is shown, and is cut where only the name is.</summary>
    public const double NameMost = 160;

    /// <summary>The least another shape is drawn at with every part the item has: under it the parts it can do without go.</summary>
    private const double WholeLeast = 0.8;

    private const double InnerWidth = TileLayout.Width - (2 * FamilySpace.Inset);

    private static double InnerHeight => TileLayout.Natural - (2 * FamilySpace.Inset);

    private static readonly TileForm[] All =
    [
        new(TileShows.Whole, TileShape.Tile), new(TileShows.Whole, TileShape.Stack), new(TileShows.Whole, TileShape.Narrow), new(TileShows.Whole, TileShape.Side), new(TileShows.Whole, TileShape.Line),
        new(TileShows.Named, TileShape.Stack), new(TileShows.Named, TileShape.Narrow), new(TileShows.Named, TileShape.Side), new(TileShows.Named, TileShape.Line),
        new(TileShows.Brief, TileShape.Stack), new(TileShows.Brief, TileShape.Narrow), new(TileShows.Brief, TileShape.Line), new(TileShows.Brief, TileShape.Column),
        new(TileShows.Value, TileShape.Line), new(TileShows.Figure, TileShape.Line), new(TileShows.Mark, TileShape.Line),
    ];

    private static readonly TileForm[] Now = [new(TileShows.Value, TileShape.Line), new(TileShows.Figure, TileShape.Line)];

    /// <summary>The form of <paramref name="parts"/> in a card of that size; <paramref name="mark"/>: the room its status mark takes (0: none).</summary>
    public static TileFit Fit(TileParts parts, double width, double height, double mark = 0)
    {
        var fit = Best(parts, width, height, tile: true);
        if (mark <= 0 || fit.Form.Shape == TileShape.Tile || ClearOfMark(parts, fit, width, height, mark))
        {
            return fit;
        }

        // [S-20702] The block gives the mark its room at its start; where that would cost it the value, the mark is what gives way.
        if (width - mark <= 2 * FamilySpace.LeastInset)
        {
            return fit with { Marked = true };
        }

        var beside = Best(parts, width - mark, height, tile: false);
        return beside.Form.Shows <= TileShows.Value && FormFit.Legible(Need(beside.Now ? parts.Now : parts, beside.Form)!.Value, beside.Scale)
            ? beside with { Shift = mark, Marked = true }
            : fit with { Marked = true };
    }

    /// <summary>Whether the mark in the card's top end corner stands on nothing of the block.</summary>
    private static bool ClearOfMark(TileParts parts, TileFit fit, double width, double height, double mark)
    {
        var plan = Lay(fit.Now ? parts.Now : parts, fit.Form);
        var foot = FamilySpace.Inset + FamilySpace.S1 + FamilyShape.Icon;
        if (foot > height - FamilySpace.S1 || width < FamilySpace.Inset + FamilyShape.Icon + FamilySpace.LeastInset)
        {
            return false;
        }

        var (left, top) = ((width - (plan.Width * fit.Scale)) / 2, (height - (plan.Height * fit.Scale)) / 2);
        return new[] { plan.Lead, plan.Value, plan.Title, plan.Subtitle, plan.Bar, plan.Control }
            .All(box => box.Width <= 0 || left + ((box.X + box.Width) * fit.Scale) <= width - FamilySpace.Inset - mark || top + (box.Y * fit.Scale) >= foot);
    }

    private static TileFit Best(TileParts parts, double width, double height, bool tile)
    {
        var forms = new List<TileForm>(All.Length);
        var needs = new List<FormNeed>(All.Length);
        foreach (var form in All)
        {
            if ((tile || form.Shape != TileShape.Tile) && Need(parts, form) is { } need)
            {
                forms.Add(form);
                needs.Add(need);
            }
        }

        var chosen = FormFit.Fit(needs, width, height);
        if (chosen.Index < 0 || !(chosen.Scale > 0))
        {
            return new TileFit(All[0], 1);
        }

        // [S-20703] No room for its kind's widest value: the one it has now, where that is legible, never over its own size (so a
        // little more room, which holds the widest, does not draw it much smaller).
        var fit = new TileFit(forms[chosen.Index], chosen.Scale);
        if (fit.Form.Shows >= TileShows.Figure)
        {
            foreach (var form in Now)
            {
                if (Need(parts.Now, form) is { } need && parts.Text > 0 && FormFit.ScaleOf(need, width, height) is var scale && FormFit.Legible(need, scale))
                {
                    return form.Shows < fit.Form.Shows ? new TileFit(form, Math.Min(1, scale)) { Now = true } : fit;
                }
            }
        }

        return fit;
    }

    /// <summary>What <paramref name="form"/> needs of <paramref name="parts"/>; null where the item has nothing to draw it with.</summary>
    public static FormNeed? Need(TileParts parts, TileForm form)
    {
        var valued = parts.Text > 0;
        var named = parts.Title > 0;
        var (shows, shape) = form;
        if (shape == TileShape.Tile)
        {
            var text = parts.Subtitle > 0 ? FamilyType.Caption.FontSize : FamilyType.Body.FontSize;
            text = valued ? Math.Min(text, parts.TileText) : text;
            var glyph = Least(parts.TileLead ? parts.Lead : 0, parts.ControlGlyph);
            return new FormNeed(parts.Cut ? 6 : 7, InnerWidth, InnerHeight, text, glyph) { Reads = valued ? parts.TileText : FamilyType.Body.FontSize };
        }

        var fits = shows switch
        {
            TileShows.Whole => shape != TileShape.Line || (parts.Subtitle <= 0 && !parts.Bar),
            TileShows.Named => named,
            TileShows.Brief => valued && (parts.Control > 0 || (parts.Lead > 0 && (shape != TileShape.Column || parts.Unit > 0))),
            TileShows.Value => valued || named,
            TileShows.Figure => valued && parts.Figure > 0 && parts.Unit > 0,
            _ => parts.Lead > 0,
        };
        if (!fits)
        {
            return null;
        }

        var plan = Lay(parts, form);
        var smallest = (plan.Subtitle.Width > 0, plan.Title.Width > 0, plan.Value.Width > 0) switch
        {
            (true, _, _) => FamilyType.Caption.FontSize,
            (_, true, _) => FamilyType.Body.FontSize,
            (_, _, true) => ValueStep(shape).FontSize,
            _ => 0,
        };
        var least = Least(plan.Lead.Width, plan.Control.Width > 0 ? parts.ControlGlyph : 0);
        var reads = valued ? ValueStep(shape).FontSize : FamilyType.Body.FontSize;
        if (shows == TileShows.Whole)
        {
            // [S-20701] The other shapes take the tile's place at about their own type sizes or larger, never in its natural box:
            // each asks for more than that box on its axis, and its text is stated so that a scale under WholeLeast is not legible.
            var (across, down) = shape switch
            {
                TileShape.Stack or TileShape.Narrow => (0.0, InnerHeight + FamilySpace.S6),
                TileShape.Side => (InnerWidth + FamilySpace.S6, 0.0),
                _ => (InnerWidth * 2, 0.0),
            };
            return new FormNeed(7, Math.Max(plan.Width, across), Math.Max(plan.Height, down), shape == TileShape.Line ? smallest : (ScaleFloor.Text - LayoutMath.Tolerance) / WholeLeast, shape == TileShape.Line ? least : 0)
            {
                Reads = reads,
            };
        }

        var name = Math.Min(parts.Title, RowForms.NameLeast);
        return new FormNeed(shows switch { TileShows.Named => 5, TileShows.Brief => 4, TileShows.Value => 3, TileShows.Figure => 2, _ => 1 }, plan.Width, plan.Height, smallest, least)
        {
            Reads = reads,
            Centred = shows > TileShows.Named,
            Cut = plan.Title.Width > name && (shape == TileShape.Line || !valued) ? plan.Width - plan.Title.Width + name : 0,
        };
    }

    /// <summary>The value's type in <paramref name="shape"/> (the tile's own is its kind's, <see cref="TileLayout.ValueStep"/>).</summary>
    public static TypeStep ValueStep(TileShape shape) => shape is TileShape.Stack or TileShape.Side ? Large : Small;

    /// <summary>[S-20700] Whether <paramref name="shows"/> keeps the trend arrow: beside a name, never in place of one.</summary>
    public static bool Arrow(TileShows shows) => shows <= TileShows.Named;

    /// <summary>Whether <paramref name="shape"/> stands the unit on a line of its own under the figure.</summary>
    public static bool Split(TileParts parts, TileShape shape) => shape == TileShape.Column && parts.Control <= 0;

    /// <summary>Where <paramref name="form"/> (any but the tile's own shape) stands the item's parts, at scale 1.</summary>
    public static TilePlan Lay(TileParts parts, TileForm form)
    {
        var (shows, shape) = form;
        var whole = shows == TileShows.Whole;
        var named = shows <= TileShows.Named;
        var valued = parts.Text > 0;
        var arrow = Arrow(shows) ? parts.Arrow : 0;

        // The name stands for an item without a value.
        var title = named || (shows == TileShows.Value && !valued) ? parts.Title : 0;
        var lines = whole && title > NameMost ? TileLayout.TitleLines(subtitle: false) : 1;
        title = lines > 1 ? Math.Max(NameMost, Math.Ceiling(title * 0.6)) : Math.Min(title, NameMost);
        var control = shows <= TileShows.Brief ? parts.Control : 0;
        var lead = parts.Lead > 0 && (named || shows == TileShows.Mark || (shows == TileShows.Brief && parts.Control <= 0));
        var value = !valued || shows == TileShows.Mark ? 0
            : shows == TileShows.Figure ? parts.Figure
            : Split(parts, shape) ? Math.Max(parts.Figure, parts.Unit)
            : (ValueStep(shape) == Large ? parts.Value : parts.Text) + arrow;
        var subtitle = whole ? parts.Subtitle : 0;
        var bar = whole && parts.Bar;
        return shape switch
        {
            TileShape.Stack or TileShape.Narrow or TileShape.Column => Down(shape),
            TileShape.Side => Beside(),
            _ => Across(),
        };

        TilePlan Down(TileShape down)
        {
            var side = lead ? down == TileShape.Column ? TileLayout.LeadGlyph : LargeLead : 0;
            var width = new[] { side, value, title, subtitle, control }.Max();
            var y = 0.0;
            TileBox Next(double wide, double tall, double gap)
            {
                if (wide <= 0)
                {
                    return default;
                }

                y += y > 0 ? gap : 0;
                var box = new TileBox((width - wide) / 2, y, wide, tall);
                y += tall;
                return box;
            }

            var line = ValueStep(down).LineHeight * (Split(parts, down) ? 2 : 1);
            var plan = new TilePlan(width, 0)
            {
                Lead = Next(side, side, 0),
                Value = Next(value, line, FamilySpace.S1),
                Title = Next(title, lines * FamilyType.Body.LineHeight, 0),
                Subtitle = Next(subtitle, FamilyType.Caption.LineHeight, 0),
                Bar = Next(bar ? width : 0, FamilyShape.Track, FamilySpace.S2),
                Control = Next(control, parts.ControlHeight, FamilySpace.S2),
                TitleLines = lines,
                Centred = true,
            };
            return plan with { Height = y };
        }

        TilePlan Beside()
        {
            var start = lead ? LargeLead + FamilySpace.S3 : 0;
            var texts = Math.Max(value, Math.Max(title, subtitle));
            var tall = (value > 0 ? Large.LineHeight : 0) + (title > 0 ? lines * FamilyType.Body.LineHeight : 0) + (subtitle > 0 ? FamilyType.Caption.LineHeight : 0);
            var height = Math.Max(Math.Max(tall, lead ? LargeLead : 0), control > 0 ? parts.ControlHeight : 0);
            var y = (height - tall) / 2;
            TileBox Next(double wide, double high)
            {
                var box = wide > 0 ? new TileBox(start, y, texts, high) : default;
                y += wide > 0 ? high : 0;
                return box;
            }

            var width = start + texts + (control > 0 ? FamilySpace.S3 + control : 0);
            return new TilePlan(width, height + (bar ? FamilySpace.S2 + FamilyShape.Track : 0))
            {
                Lead = lead ? new TileBox(0, (height - LargeLead) / 2, LargeLead, LargeLead) : default,
                Value = Next(value, Large.LineHeight),
                Title = Next(title, lines * FamilyType.Body.LineHeight),
                Subtitle = Next(subtitle, FamilyType.Caption.LineHeight),
                Bar = bar ? new TileBox(0, height + FamilySpace.S2, width, FamilyShape.Track) : default,
                Control = control > 0 ? new TileBox(width - control, (height - parts.ControlHeight) / 2, control, parts.ControlHeight) : default,
                TitleLines = lines,
            };
        }

        TilePlan Across()
        {
            var tall = Math.Max(value > 0 || title > 0 ? Small.LineHeight : 0, control > 0 ? parts.ControlHeight : 0);
            var side = !lead ? 0 : shows == TileShows.Mark ? TileLayout.LeadGlyph : tall * LineLead;
            var height = Math.Max(side, tall);
            var x = 0.0;
            TileBox Next(double wide, double tall, double gap)
            {
                if (wide <= 0)
                {
                    return default;
                }

                x += x > 0 ? gap : 0;
                var box = new TileBox(x, (height - tall) / 2, wide, tall);
                x += wide;
                return box;
            }

            var plan = new TilePlan(0, height)
            {
                Lead = Next(side, side, 0),
                Title = Next(title, FamilyType.Body.LineHeight, FamilySpace.GlyphGap),
                Value = Next(value, Small.LineHeight, title > 0 ? FamilySpace.S3 : FamilySpace.GlyphGap),
                Control = Next(control, parts.ControlHeight, FamilySpace.S3),
                Centred = shows >= TileShows.Value,
            };
            return plan with { Width = x };
        }
    }

    /// <summary>The smaller of two glyph sizes, 0 being none.</summary>
    private static double Least(double a, double b) => a <= 0 ? b : b <= 0 ? a : Math.Min(a, b);
}
