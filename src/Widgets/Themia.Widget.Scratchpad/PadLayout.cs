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
/// <param name="Name">How wide the name is in Body, and in Caption.</param>
/// <param name="Aspect">The ink's width over its height; 0: nothing drawn.</param>
public readonly record struct PadAsk(
    double Width, double Height, bool Bare, bool Tools, double Head, bool HeadStays, double Aspect, int Inks, int Nibs, (double Body, double Small) Name);

/// <summary>[S-21711] Where everything in a scratchpad's card stands, under its title bar when it has one.</summary>
public sealed record PadPlan
{
    /// <summary>The title bar stands: it holds the name, undo and full screen.</summary>
    public bool Titled { get; init; }

    /// <summary>The drawing's box.</summary>
    public GraphBox Pad { get; init; }

    /// <summary>The pad is drawn on; otherwise it shows the ink alone, as large as its box, and a press opens full screen.</summary>
    public bool Draws { get; init; }

    /// <summary>The name, or with nothing drawn the word for it; empty: none.</summary>
    public GraphBox Name { get; init; }

    /// <summary><see cref="Name"/> says "Draw": there is neither a drawing nor room for the name.</summary>
    public bool SaysDraw { get; init; }

    /// <summary>The words are on the small step, Caption.</summary>
    public bool Strip { get; init; }

    /// <summary>Nothing is drawn and there is no word: the pencil stands in the pad's box.</summary>
    public bool Pencil { get; init; }

    public IReadOnlyList<PadToolBox> Tools { get; init; } = [];
}

/// <summary>
/// [S-21711] [S-21712] The one rule of a scratchpad's card. The drawing leads and the tools keep one size; a smaller card has fewer of them:
/// under 60 wide the drawing alone, under 90 high the drawing, its name and full screen in a line, then a row of tools at the foot that
/// grows from the chosen ink to all six inks and the nibs, and from 160 by 160 the title bar with undo and full screen. Pure.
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

    /// <summary>The widest a drawing stands in a line, without and with the name beside it.</summary>
    private const double Narrow = 80, Wide = 120;

    /// <summary>Where the nibs start after the last ink: two steps on.</summary>
    private static double NibStart(int inks) => (inks * InkPitch) + FamilySpace.S3;

    public static PadPlan Lay(PadAsk ask)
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
            return new PadPlan { Pad = new(side, top, w - (2 * side), h - (2 * top)), Pencil = ask.Aspect <= 0 };
        }

        return h < CardForms.Of(90) ? Line(ask, w, h) : Block(ask, w, h, titled: false);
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

        var named = w >= 200;
        var high = h - (2 * foot);

        // The drawing gives the name its room, down to a square of its own.
        var least = Math.Min(high, end - side);
        var most = named ? Math.Clamp(Math.Floor(end - side - FamilySpace.S3 - ask.Name.Small), least, Math.Max(least, Wide)) : Math.Max(least, Math.Min(Narrow, end - side));
        var wide = ask.Aspect > 0 ? Math.Clamp(Math.Ceiling(high * ask.Aspect), least, most) : 0;
        var from = wide > 0 ? side + wide + FamilySpace.S3 : side;

        // The name stands whole, smaller where it must, or not at all; "Draw" has nothing beside it.
        var small = strip || (named && ask.Name.Body > end - from);
        named &= ask.Name.Small <= end - from;
        var line = Math.Min(h, Math.Round(small ? FamilyType.Caption.LineHeight : FamilyType.Body.LineHeight));
        return new PadPlan
        {
            Strip = small,
            Pad = new(side, foot, wide, wide > 0 ? high : 0),
            Name = (named || wide <= 0) && end > from ? new(from, CardForms.Middle(h, line), end - from, line) : default,
            SaysDraw = !named && wide <= 0,
            Tools = tools,
        };
    }

    /// <summary>The pad with its row of tools at the foot, in the <paramref name="h"/> the title bar leaves.</summary>
    private static PadPlan Block(PadAsk ask, double w, double h, bool titled)
    {
        if (!ask.Tools)
        {
            return new PadPlan { Titled = titled, Draws = true, Pad = new(0, 0, w, h) };
        }

        var top = h - FamilySpace.S2 - Tool;
        var side = ask.Bare ? 0 : FamilySpace.Inset;
        return new PadPlan
        {
            Titled = titled,
            Draws = true,
            Pad = new(0, 0, w, Math.Max(0, top - FamilySpace.S1)),
            Tools = top >= 0 ? Row(ask, w, side, top, titled) : [],
        };
    }

    private static List<PadToolBox> Row(PadAsk ask, double w, double side, double top, bool titled)
    {
        List<PadToolBox> tools = [];
        PadTool[] ends = titled ? [PadTool.Eraser]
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
        else if (w >= 200)
        {
            Stand(PadTool.Nib, PadToolBox.Chosen, first + ((all ? ask.Inks : 1) * InkPitch) - FamilySpace.S1);
        }

        for (var i = 0; i < ends.Length; i++)
        {
            Stand(ends[i], 0, end + (i * Tool));
        }

        return tools;
    }
}
