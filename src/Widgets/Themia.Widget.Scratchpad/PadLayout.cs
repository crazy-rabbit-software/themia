using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-21712] A tool of the pad's row.</summary>
public enum PadTool
{
    Ink,
    Nib,
    Eraser,
    Undo,

    /// <summary>[S-24594] Everything off the pad: in the title bar and full screen, never in the row at the foot.</summary>
    Clear,
    FullScreen,
}

/// <summary>[S-21712] A tool in its box. <paramref name="Index"/>: which ink or nib; <see cref="Chosen"/>: the one drawn with now, whose press opens the others.</summary>
public readonly record struct PadToolBox(PadTool Tool, int Index, GraphBox Box)
{
    public const int Chosen = -1;
}

/// <summary>What a scratchpad's card is laid by.</summary>
/// <param name="Bare">Transparent: nothing keeps an inset at the sides.</param>
/// <param name="Tools">The tools are shown (Show tools).</param>
/// <param name="Head">The title bar's height; 0 where it is hidden.</param>
/// <param name="HeadStays">The title bar stands whatever the size: it is rolled up, or opening.</param>
/// <param name="Ink">What is drawn; the default: nothing.</param>
/// <param name="Words">How wide the words are that a line may say.</param>
public readonly record struct PadAsk(
    double Width, double Height, bool Bare, bool Tools, double Head, bool HeadStays, PadInk Ink, int Inks, int Nibs, PadWords Words);

/// <summary>How wide a line's words are: the name in BodyStrong and in the strong Caption, "Draw" in both, "Draw here" in both.</summary>
public readonly record struct PadWords((double Body, double Small) Name, (double Body, double Small) Draw, (double Body, double Small) Here);

/// <summary>[S-21711] Where everything in a scratchpad's card stands, under its title bar when it has one.</summary>
public sealed record PadPlan
{
    /// <summary>The title bar stands: it holds the name, the way to another drawing, clear and full screen.</summary>
    public bool Titled { get; init; }

    /// <summary>The drawing's box.</summary>
    public GraphBox Pad { get; init; }

    /// <summary>The pad is drawn on; otherwise it shows the ink alone, as large as its box, and a press opens full screen.</summary>
    public bool Draws { get; init; }

    /// <summary>The parts stand beside each other in a line.</summary>
    public bool Line { get; init; }

    /// <summary>The name, or with nothing drawn the word for it; empty: none.</summary>
    public GraphBox Name { get; init; }

    /// <summary><see cref="Name"/> says "Draw": there is neither a drawing nor room for the name.</summary>
    public bool SaysDraw { get; init; }

    /// <summary>The words are on the small step, Caption.</summary>
    public bool Strip { get; init; }

    /// <summary>[S-21713] What of the pad a drawing shown smaller than made keeps to, in the pad's own DIPs: the inset the tools stand on, at every edge of the card.</summary>
    public PadBox Within { get; init; }

    /// <summary>"Draw here" after the name while nothing is drawn; empty: not in a line, or no room.</summary>
    public GraphBox Hint { get; init; }

    /// <summary>Nothing is drawn and there is no word: the pencil stands in the pad's box.</summary>
    public bool Pencil { get; init; }

    /// <summary>[S-21713] The scale the drawing stands at: the largest at which it is whole here and no larger than in any larger card.</summary>
    public double Scale { get; init; } = 1;

    public IReadOnlyList<PadToolBox> Tools { get; init; } = [];
}

/// <summary>
/// [S-21711] [S-21712] The one rule of a scratchpad's card. The drawing leads and the tools keep one size; a smaller card has fewer of them:
/// under 60 wide the drawing alone, under 90 high the drawing, its name and full screen in a line, then a row of tools at the foot that
/// grows from the chosen ink to all six inks and the nibs, and from 160 by 160 the title bar with undo, clear and full screen. Pure.
/// </summary>
public static class PadLayout
{
    /// <summary>A tool's own box.</summary>
    public const double Tool = FamilyShape.LineButton;

    /// <summary>From one ink's centre to the next.</summary>
    public const double InkPitch = FamilyShape.Icon + FamilySpace.S3;

    /// <summary>How far a tool's box reaches past its glyph, so the first and the last glyph stand on the inset.</summary>
    public const double Overhang = (Tool - FamilyShape.Icon) / 2;

    /// <summary>The least card with a title bar, each way, and the least with every ink.</summary>
    public const double TitledFrom = 160, InksFrom = 300;

    /// <summary>The narrowest card with the name in a line and with a nib in the row, and the lowest that is no line.</summary>
    private const double NamedFrom = 200, LineTo = 90;

    /// <summary>The widest a drawing stands in a line, without and with the name beside it.</summary>
    private const double Narrow = 80, Wide = 120;

    /// <summary>Where the nibs start after the last ink: two steps on.</summary>
    private static double NibStart(int inks) => (inks * InkPitch) + FamilySpace.S3;

    /// <summary>The cards at which the parts round the drawing change: there the room left for it may be less than in a card just smaller.</summary>
    private static readonly double[] Wides = [CardForms.Head, CardForms.Narrow, TitledFrom, NamedFrom, InksFrom], Highs = [CardForms.Row, 40, CardForms.Head, LineTo, TitledFrom];

    public static PadPlan Lay(PadAsk ask)
    {
        var plan = Parts(ask);
        if (!ask.Ink.IsUsable)
        {
            return plan;
        }

        // [S-21713] A larger card never shows the drawing smaller: here it is no larger than in the first card of every form over this one.
        var scale = (from w in Wides.Where(at => at > ask.Width).Prepend(ask.Width)
                     from h in Highs.Where(at => at > ask.Height).Prepend(ask.Height)
                     let there = Parts(ask with { Width = w, Height = h })
                     select ask.Ink.In(there)).Min();
        plan = plan with { Scale = scale };
        if (plan.Draws || !plan.Line)
        {
            return plan;
        }

        // In a line the picture's box is the drawing's own, so the name stands as far from it as from anything.
        var wide = Math.Clamp(Math.Ceiling(ask.Ink.Width * scale), Math.Min(FamilyShape.Icon, plan.Pad.Width), plan.Pad.Width);
        var freed = plan.Pad.Width - wide;
        return plan with { Pad = plan.Pad with { Width = wide }, Name = plan.Name.Width > 0 ? plan.Name with { X = plan.Name.X - freed, Width = plan.Name.Width + freed } : plan.Name };
    }

    private static PadPlan Parts(PadAsk ask)
    {
        var (w, h) = (Math.Round(ask.Width), Math.Round(ask.Height));
        var titled = ask.Head > 0 && (ask.HeadStays || (w >= TitledFrom && h >= TitledFrom));
        if (titled)
        {
            return Block(ask, w, Math.Max(0, h - ask.Head), titled: true);
        }

        if (w < CardForms.Head || (w < CardForms.Narrow && h >= 40))
        {
            var side = ask.Bare ? 0 : Math.Min(FamilySpace.S2, Math.Round(FamilySpace.InsetAt(w)));
            var top = ask.Bare ? 0 : Math.Round(FamilySpace.InsetAt(h));
            return new PadPlan { Pad = new(side, top, w - (2 * side), h - (2 * top)), Pencil = !ask.Ink.IsUsable };
        }

        return h < LineTo ? Line(ask, w, h) : Block(ask, w, h, titled: false);
    }

    /// <summary>The drawing, the name and full screen beside each other.</summary>
    private static PadPlan Line(PadAsk ask, double w, double h)
    {
        var strip = h < CardForms.Row;
        var side = ask.Bare ? 0 : strip ? Math.Round(FamilySpace.InsetAt(CardForms.Row)) : FamilySpace.Inset;
        var foot = strip ? FamilySpace.LeastInset : h < 40 ? FamilySpace.S1 : FamilySpace.S2;
        var tool = Math.Min(Tool, h);
        var end = w - side;
        List<PadToolBox> tools = [];
        if (ask.Tools)
        {
            tools.Add(new(PadTool.FullScreen, 0, new(w - side + ((tool - FamilyShape.Icon) / 2) - tool, CardForms.Middle(h, tool), tool, tool)));
            end = tools[0].Box.X - FamilySpace.S1;
        }

        var named = w >= NamedFrom;
        var high = h - (2 * foot);
        if (!ask.Ink.IsUsable)
        {
            return Blank(ask, new PadPlan { Line = true, Tools = tools, Strip = strip }, side, end, h, named);
        }

        // The drawing gives the name its room, down to a square of its own.
        double Picture(double tall)
        {
            var least = Math.Min(tall, end - side);
            var most = named ? Math.Clamp(Math.Floor(end - side - FamilySpace.S3 - ask.Words.Name.Small), least, Math.Max(least, Wide)) : Math.Max(least, Math.Min(Narrow, end - side));
            return Math.Clamp(Math.Ceiling(tall * ask.Ink.Width / ask.Ink.Height), least, most);
        }

        var wide = Picture(high);
        var from = side + wide + FamilySpace.S3;

        // The name stands whole, smaller where it must, or not at all: by the highest line's picture, so it is no smaller in a higher one.
        var small = strip || (named && ask.Words.Name.Body > end - side - FamilySpace.S3 - Picture(LineTo - (2 * FamilySpace.S2)));
        named &= ask.Words.Name.Small <= end - from;
        var line = Math.Min(h, Math.Round(small ? FamilyType.Caption.LineHeight : FamilyType.Body.LineHeight));
        return new PadPlan
        {
            Line = true,
            Strip = small,
            Pad = new(side, foot, wide, high),
            Name = named && end > from ? new(from, CardForms.Middle(h, line), end - from, line) : default,
            Tools = tools,
        };
    }

    /// <summary>[S-21715] A line with nothing drawn: the name and "Draw here" where both stand whole, else "Draw", else the pencil.</summary>
    private static PadPlan Blank(PadAsk ask, PadPlan plan, double side, double end, double h, bool named)
    {
        var room = end - side;
        var words = ask.Words;
        GraphBox Box(double x, double wide, TypeStep step) => new(x, CardForms.Middle(h, Math.Min(h, step.LineHeight)), wide, Math.Min(h, step.LineHeight));
        foreach (var small in plan.Strip ? new[] { true } : [false, true])
        {
            var step = small ? FamilyType.Caption : FamilyType.Body;
            var (name, here, draw) = small ? (words.Name.Small, words.Here.Small, words.Draw.Small) : (words.Name.Body, words.Here.Body, words.Draw.Body);
            if (named && name + FamilySpace.S3 + here <= room)
            {
                return plan with { Strip = small, Name = Box(side, name, step), Hint = Box(side + name + FamilySpace.S3, here, step) };
            }

            if (!named && draw <= room)
            {
                return plan with { Strip = small, Name = Box(side, room, step), SaysDraw = true };
            }
        }

        return named ? Blank(ask, plan, side, end, h, named: false) : plan with { Pencil = true, Pad = new(side, 0, room, h) };
    }

    /// <summary>The pad with its row of tools at the foot, in the <paramref name="h"/> the title bar leaves.</summary>
    private static PadPlan Block(PadAsk ask, double w, double h, bool titled)
    {
        // The drawing keeps the card's inset at each of its edges, and its own small air from the bar.
        var side = ask.Bare ? 0 : FamilySpace.Inset;
        var over = titled ? FamilySpace.S1 : side;
        PadBox Clear(double high, double under) => new(side, over, Math.Max(0, w - (2 * side)), Math.Max(0, high - over - under));
        if (!ask.Tools)
        {
            return new PadPlan { Titled = titled, Draws = true, Pad = new(0, 0, w, h), Within = Clear(h, side) };
        }

        var top = h - FamilySpace.S2 - Tool;
        var pad = Math.Max(0, top - FamilySpace.S1);
        return new PadPlan
        {
            Titled = titled,
            Draws = true,
            Pad = new(0, 0, w, pad),
            Within = Clear(pad, 0),
            Tools = top >= 0 ? Row(ask, w, side, top, titled) : [],
        };
    }

    private static List<PadToolBox> Row(PadAsk ask, double w, double side, double top, bool titled)
    {
        List<PadToolBox> tools = [];
        PadTool[] ends = titled ? [PadTool.Eraser, PadTool.Undo]
            : w >= TitledFrom ? [PadTool.Eraser, PadTool.Undo, PadTool.FullScreen]
            : [PadTool.FullScreen];
        var end = w - side + Overhang - (ends.Length * Tool);
        var first = side - Overhang;

        void Stand(PadTool tool, int index, double x) => tools.Add(new(tool, index, new(x, top, Tool, Tool)));

        var all = w >= InksFrom;
        for (var i = 0; i < (all ? ask.Inks : 1); i++)
        {
            Stand(PadTool.Ink, all ? i : PadToolBox.Chosen, first + (i * InkPitch));
        }

        // The nibs where all of them stand clear of what ends the row; else the chosen one, which opens them.
        var nibs = first + NibStart(ask.Inks);
        if (all && nibs + (ask.Nibs * Tool) <= end)
        {
            for (var i = 0; i < ask.Nibs; i++)
            {
                Stand(PadTool.Nib, i, nibs + (i * Tool));
            }
        }
        else if (w >= NamedFrom)
        {
            // Beside the tools, not after the inks: a dot in their row reads as one more ink.
            Stand(PadTool.Nib, PadToolBox.Chosen, end - Tool);
        }

        for (var i = 0; i < ends.Length; i++)
        {
            Stand(ends[i], 0, end + (i * Tool));
        }

        return tools;
    }
}
