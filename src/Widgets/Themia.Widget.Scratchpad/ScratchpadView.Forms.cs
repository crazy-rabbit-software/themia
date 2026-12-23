using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>[S-20848] The forms a small scratchpad takes (<see cref="PadForms"/>): the ink bar, then the title bar, give way to the pad; and where the drawing stands on it ([S-20855]).</summary>
internal sealed partial class ScratchpadView
{
    private readonly BarHold _hold = new();
    private WidgetArea? _area;
    private PadForm _form = PadForm.Whole;

    /// <summary>The bars of the card's size.</summary>
    private void Stand()
    {
        if (_area is { } area)
        {
            var form = PadForms.Fit(_config, area.Width, area.Height, InkPalette.Inks.Count, InkPalette.Widths.Count);
            _form = _hold.Holds(_config.Head, room: form != PadForm.Pad) && form == PadForm.Pad ? PadForm.Titled : form;
        }

        if (_form != PadForm.Pad || _config.Head.Place == HeadPlace.Hidden)
        {
            _frame.Show(_config.Head);
        }
        else
        {
            var hidden = _config.Head.Clone();
            hidden.Place = HeadPlace.Hidden;
            _frame.Show(hidden);
        }

        LayBar();
        if (_alone != (_form == PadForm.Pad))
        {
            _alone = !_alone;
            RenderAll();
        }
    }

    /// <summary>Whether the pad was the whole card when it was last drawn.</summary>
    private bool _alone;

    /// <summary>What a stroke can be drawn in now, and where the drawing stands in it.</summary>
    private PadBox Room => PadFrame.Room(_pad.ActualWidth, _pad.ActualHeight, _alone && !IsFullScreen);

    private PadBox Frame => PadFrame.Fit(Room, Shape);

    /// <summary>The drawing's proportions: a new pad's where none were kept.</summary>
    private double Shape => _config.Shape > 0 ? _config.Shape : PadFrame.NaturalShape(InkPalette.Inks.Count, InkPalette.Widths.Count);

    /// <summary>
    /// [S-20855] A stroke was drawn on the pad: the drawing is of the pad's shape from now on, every point of it where it was, those of the
    /// strokes an undo can bring back too. Whether anything moved in its unit square.
    /// </summary>
    private bool TakeShape()
    {
        var (from, to) = (Frame, Room);
        if (!to.IsUsable)
        {
            return false;
        }

        var had = Shape;
        _config.Shape = to.Width / to.Height;
        if (from == to && Math.Abs(had - _config.Shape) < 1e-9)
        {
            return false;
        }

        foreach (var stroke in _config.Strokes.Concat(_undo.SelectMany(change => change.Removed).Select(r => r.Stroke)).Distinct())
        {
            stroke.Points = PadFrame.Moved(stroke.Points, from, to);
        }

        return true;
    }

    /// <summary>A line of <paramref name="width"/> as the drawing's size draws it, never under the thinnest pen.</summary>
    private double Drawn(double width) => Math.Max(Math.Min(width, InkGeometry.ThinnestPen), width * PadForms.InkScale(Frame.Width, Frame.Height));
}
