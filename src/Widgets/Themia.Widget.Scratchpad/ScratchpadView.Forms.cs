using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Parts;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>[S-21711] The card as <see cref="PadLayout"/> plans it, and where the drawing stands on its pad (<see cref="PadFrame"/>).</summary>
internal sealed partial class ScratchpadView
{
    private readonly BarHold _hold = new();
    private readonly TextRuler _ruler = new();
    private readonly Face _face;
    private WidgetArea? _area;
    private bool _bare;
    private PadPlan _plan = new() { Titled = true, Draws = true };

    /// <summary>Everything under the title bar, each part in its planned box.</summary>
    private sealed partial class Face(ScratchpadView view) : PlacedPanel
    {
        public void Refresh() => Again();

        protected override void Lay(double width, double height)
        {
            var plan = view._plan;
            Put(view._padHost, plan.Pad);
            if (view.Blank)
            {
                if (plan.Draws)
                {
                    var line = Math.Min(plan.Pad.Height, Math.Ceiling(FamilyType.Body.LineHeight));
                    Put(view._hint, new GraphBox(plan.Pad.X, plan.Pad.Y + Math.Round((plan.Pad.Height - line) / 2), plan.Pad.Width, line));
                }
                else if (plan.Pencil)
                {
                    Put(view._pencil, plan.Pad);
                }
                else
                {
                    Put(view._hint, plan.Hint);
                }
            }

            Put(view._name, plan.Name);
            foreach (var tool in plan.Tools)
            {
                Put(view.RowTool(tool.Tool, tool.Index), tool.Box);
            }
        }
    }

    /// <summary>Nothing is drawn, nor is a stroke under way.</summary>
    private bool Blank => _config.Strokes.Count == 0 && _current.Count == 0;

    /// <summary>[S-21711] Plan the card for its size, its ground, its tools and what is drawn.</summary>
    private void Stand()
    {
        var name = _config.Head.Title is { Length: > 0 } own ? own : ScratchpadStr.Widget_Scratchpad_Label.Text();
        var tools = PartRules.Shows(_config, ScratchpadPart.Tools);
        if (_area is { } area)
        {
            var ask = new PadAsk(
                area.Width, area.Height, _bare, tools,
                HeadLayout.Height(area.Grid(), _config.Head.Place), HeadStays: false,
                PadFrame.Needs(_config.Strokes, PadFrame.Made(_config)),
                InkPalette.Inks.Count, InkPalette.Widths.Count,
                new PadWords(Wide(name, strong: true), Wide(ScratchpadStr.WidgetsC_Scratchpad_Draw.Text(), strong: true), Wide(_hint.Text, strong: false)));
            var plan = PadLayout.Lay(ask);
            _plan = _hold.Holds(_config.Head, room: plan.Titled) && !plan.Titled ? PadLayout.Lay(ask with { HeadStays = true }) : plan;
        }

        // The head's place is the user's; a card too small for a title bar has none.
        if (_plan.Titled || _config.Head.Place == HeadPlace.Hidden)
        {
            _frame.Show(_config.Head);
        }
        else
        {
            var hidden = _config.Head.Clone();
            hidden.Place = HeadPlace.Hidden;
            _frame.Show(hidden);
        }

        foreach (var button in _headButtons)
        {
            _headTools.Want(button, tools);
        }

        Family.Step(_name, _plan.Strip ? FamilyType.Caption with { SemiBold = true } : FamilyType.BodyStrong);
        Family.Step(_hint, _plan is { Line: true, Strip: true } ? FamilyType.Caption : FamilyType.Body);
        _name.Text = _plan.SaysDraw ? ScratchpadStr.WidgetsC_Scratchpad_Draw.Text() : name;

        // A hidden eraser must not leave the pad in erase mode with no way out of it.
        if (!IsFullScreen && !_plan.Tools.Any(t => t.Tool == PadTool.Eraser))
        {
            SetEraser(false);
        }

        UpdateTools();
        _face.Refresh();
        RenderAll();
    }

    /// <summary>A line's word in Body and in Caption, to the whole DIP.</summary>
    private (double Body, double Small) Wide(string words, bool strong)
        => (Math.Ceiling(_ruler.Wide(words, FamilyType.Body with { SemiBold = strong })), Math.Ceiling(_ruler.Wide(words, FamilyType.Caption with { SemiBold = strong })));

    /// <summary>What a stroke can be drawn in now.</summary>
    private PadBox Room => new(0, 0, _pad.ActualWidth, _pad.ActualHeight);

    /// <summary>[S-21713] Where the drawing stood when it was last drawn: strokes, the eraser and the next stroke all go by it.</summary>
    private PadView _shown = new(default, 1);

    /// <summary>Where the drawing stands on the pad's size now.</summary>
    private PadView Placed()
    {
        var made = PadFrame.Made(_config);
        var room = Room;
        return _paper is { } paper ? PadFrame.Zoomed(paper.At, room.Width > 0 ? room.Width / paper.Size.Width : 1)
            : _plan.Draws ? PadFrame.Drawn(_config.Strokes, made, room.Width, room.Height, _plan.Scale)
            : PadFrame.Cropped(_config.Strokes, made, room.Width, room.Height, _plan.Scale);
    }

    /// <summary>
    /// [S-21714] A stroke was drawn, its points in the pad's unit square: keep them in the drawing's, whose paper becomes the pad where
    /// the stroke reaches past it or it past the pad, every point where it was, those of the strokes an undo can bring back too.
    /// </summary>
    private List<double> Kept(IReadOnlyList<InkPoint> points)
    {
        var (room, frame) = (Room, _shown.Frame);
        var kept = _config.Strokes.Concat(_undo.SelectMany(change => change.Removed).Select(r => r.Stroke)).Distinct().ToList();
        if (room.IsUsable && (kept.Count == 0 || !points.All(p => frame.Holds(room.At(p))) || !Inside(frame, room)))
        {
            var paper = PadFrame.Repapered(frame, room, kept);
            foreach (var stroke in kept)
            {
                stroke.Points = PadFrame.Moved(stroke.Points, frame, paper);
            }

            _config.Shape = paper.Width / paper.Height;
            _config.Across = paper.Width / _shown.Scale;
            _shown = _shown with { Frame = paper };
            _paper = _paper is { } sheet ? (sheet.Size, PadFrame.Unscaled(_shown)) : null;
        }

        return PadFrame.Moved(InkGeometry.Pack(points), room, _shown.Frame);
    }

    private static bool Inside(PadBox box, PadBox room)
        => room.Holds(new InkPoint(box.X, box.Y)) && room.Holds(new InkPoint(box.X + box.Width, box.Y + box.Height));

    /// <summary>[S-21713] A line of <paramref name="width"/> as the drawing's scale draws it: never thicker than its pen, never too thin to see.</summary>
    private double Drawn(double width)
        => Math.Max(Math.Min(width, _plan.Draws || IsFullScreen ? InkGeometry.ThinnestPen : PadFrame.ThinnestShown), width * Math.Min(1, _shown.Scale));
}
