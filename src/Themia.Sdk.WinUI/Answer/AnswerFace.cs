using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-21181] An <see cref="AnswerPlan"/> drawn on the shared panel of placed parts ([S-21005]): its words, its picture, the shared rows of facts
/// ([S-21003]) and its graph. What only the kind can draw it hands in (<see cref="Picture"/>, <see cref="Graph"/>, <see cref="RowMark"/>,
/// <see cref="MarkLine"/>, <see cref="TileFoot"/>), asked again for every reading and size.
/// </summary>
public sealed partial class AnswerFace : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<TextBlock> _words = [];
    private readonly List<(FactRowsView Rows, List<Border> Leads)> _facts = [];
    private readonly Border _picture = new();
    private readonly Border _mark = new();
    private readonly Border _graph = new();
    private readonly FrameworkElement _stale = AnswerStale.Mark();
    private AnswerSheet? _sheet;
    private AnswerBox _box;

    /// <summary>The kind's picture, this large (the sky's glyph, the moon's disc).</summary>
    public Func<double, FrameworkElement>? Picture { get; set; }

    /// <summary>Draws the graph on its sheet, whose size is the graph's.</summary>
    public Action<AnswerGraph>? Graph { get; set; }

    /// <summary>The mark at a row's end, in its box.</summary>
    public Func<double, double, FrameworkElement>? RowMark { get; set; }

    /// <summary>The line of marks under the answer, in its box (<see cref="AnswerSheet.MarkLine"/>).</summary>
    public Func<double, double, FrameworkElement>? MarkLine { get; set; }

    /// <summary>The small graph at a tile's foot, in its box.</summary>
    public Func<double, double, FrameworkElement>? TileFoot { get; set; }

    /// <summary>The 16 mark before a fact's name, for a row that has one (<see cref="FactRow.Led"/>: a coming phase's disc): a new element each time it is asked.</summary>
    public Func<FactRow, FrameworkElement?>? Lead { get; set; }

    /// <summary>What it draws now; null before the first.</summary>
    public AnswerPlan? Plan { get; private set; }

    /// <summary>Whether the block alone is drawn, over a body of the kind's own (<see cref="AnswerPlan.Block"/>).</summary>
    public bool BlockAlone { get; set; }

    /// <summary>How wide a text is, as the plan asks it.</summary>
    public AnswerMeasure Measured => (text, step) => AnswerWords.Width(_ruler, text, step);

    /// <summary>Draw <paramref name="sheet"/> in the box as last sized.</summary>
    public void Show(AnswerSheet sheet)
    {
        _sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
        Again();
    }

    /// <summary>The card's box: the plan again where it is another.</summary>
    public void Size(AnswerBox box)
    {
        if (box != _box)
        {
            _box = box;
            Again();
        }
    }

    protected override void Lay(double width, double height)
    {
        if (_sheet is not { } sheet || !(_box.Width > 0) || !(_box.Height > 0))
        {
            return;
        }

        Plan = BlockAlone ? AnswerPlan.Block(sheet, _box, Measured) : AnswerPlan.Lay(sheet, _box, Measured);
        var (words, facts) = (0, 0);
        foreach (var piece in Plan.Pieces)
        {
            var box = new GraphBox(piece.X, piece.Y, piece.Width, piece.Height);
            switch (piece.Part)
            {
                case AnswerPart.Text:
                    var text = At(_words, words++, () => Figured());
                    text.Foreground = Family.Brush(piece.Role);
                    AnswerWords.Write(text, piece.Text!, piece.Step, piece.Role);
                    Put(text, box);
                    break;
                case AnswerPart.Facts:
                    var (rows, leads) = At(_facts, facts++, () => (new FactRowsView(), []));
                    rows.Bare = _box.Bare;
                    for (var i = 0; i < piece.Facts.Count; i++)
                    {
                        At(leads, i, () => new Border()).Child = piece.Facts[i].Led ? Lead?.Invoke(piece.Facts[i]) : null;
                    }

                    // The rows ask again in every pass and keep what they were given: each has one holder, only its mark is another.
                    rows.Show(piece.Facts, Lead is null ? null : i => leads[i]);
                    Put(rows, box);
                    break;
                case AnswerPart.Picture:
                    Hold(_picture, Picture?.Invoke(piece.Width), box);
                    break;
                case AnswerPart.RowMark:
                    Hold(_mark, RowMark?.Invoke(piece.Width, piece.Height), box);
                    break;
                case AnswerPart.MarkLine:
                    Hold(_mark, MarkLine?.Invoke(piece.Width, piece.Height), box);
                    break;
                case AnswerPart.TileFoot:
                    Hold(_mark, TileFoot?.Invoke(piece.Width, piece.Height), box);
                    break;
                case AnswerPart.Stale:
                    Put(_stale, box);
                    break;
                case AnswerPart.Graph when Graph is { } draw:
                    var graph = new AnswerGraph(piece.Width, piece.Height, CardForms.Side(_box.Bare), Measured);
                    draw(graph);
                    Hold(_graph, graph, box);
                    break;
            }
        }
    }

    private void Hold(Border holder, FrameworkElement? part, GraphBox box)
    {
        holder.Child = part;
        if (part is not null)
        {
            Put(holder, box);
        }
    }

    private static TextBlock Figured()
    {
        var block = Family.Text(AnswerType.Caption);
        Family.Figures(block);
        return block;
    }

    /// <summary>The part number <paramref name="at"/> of its sort, made when first needed.</summary>
    private static T At<T>(List<T> parts, int at, Func<T> make)
    {
        while (parts.Count <= at)
        {
            parts.Add(make());
        }

        return parts[at];
    }
}

/// <summary>[S-21186] What an old reading looks like: the warning glyph in the caution colour, and in a title bar since when it holds before it.</summary>
public static class AnswerStale
{
    /// <summary>The glyph alone.</summary>
    public static FrameworkElement Mark() => Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);

    /// <summary>"From 8:12 AM" and the glyph, for a title bar's right end (<c>HeadView.Trail</c>); the glyph alone where <paramref name="worded"/> says the words have no room. On hover it says it always.</summary>
    public static FrameworkElement Bar(string from, bool worded = true)
    {
        var words = AnswerWords.Of(from, AnswerType.Caption, ColourRole.TextSecondary);
        words.VerticalAlignment = VerticalAlignment.Center;
        var parts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1, VerticalAlignment = VerticalAlignment.Center };
        if (worded)
        {
            parts.Children.Add(words);
        }

        parts.Children.Add(Mark());
        ToolTipService.SetToolTip(parts, from);
        return parts;
    }
}
