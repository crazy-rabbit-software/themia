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
/// [S-21181] An <see cref="AnswerPlan"/> drawn on the shared panel of placed parts ([S-21005]): its words, the picture its kind hands in
/// (<see cref="Picture"/>, asked again for every reading and size) and the glyph of an old reading.
/// </summary>
public sealed partial class AnswerFace : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<TextBlock> _words = [];
    private readonly Border _picture = new();
    private readonly FrameworkElement _stale = AnswerStale.Mark();
    private AnswerSheet? _sheet;
    private AnswerBox _box;

    /// <summary>The kind's picture, this large (the sky's glyph, the moon's disc).</summary>
    public Func<double, FrameworkElement>? Picture { get; set; }

    /// <summary>What it draws now; null before the first.</summary>
    public AnswerPlan? Plan { get; private set; }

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

        Plan = AnswerPlan.Lay(sheet, _box, Measured);
        var words = 0;
        foreach (var piece in Plan.Pieces)
        {
            var box = new GraphBox(piece.X, piece.Y, piece.Width, piece.Height);
            switch (piece.Part)
            {
                case AnswerPart.Text:
                    var text = Word(words++);
                    text.Foreground = Family.Brush(piece.Role);
                    AnswerWords.Write(text, piece.Text!, piece.Step, piece.Role);
                    Put(text, box);
                    break;
                case AnswerPart.Picture:
                    _picture.Child = Picture?.Invoke(piece.Width);
                    Put(_picture, box);
                    break;
                case AnswerPart.Stale:
                    Put(_stale, box);
                    break;
            }
        }
    }

    /// <summary>The text block number <paramref name="at"/>, made when first needed.</summary>
    private TextBlock Word(int at)
    {
        while (_words.Count <= at)
        {
            var block = Family.Text(AnswerType.Caption);
            Family.Figures(block);
            _words.Add(block);
        }

        return _words[at];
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
