using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>[S-20848] The forms a small scratchpad takes (<see cref="PadForms"/>): the ink bar by its groups, then the title bar, give way to the pad.</summary>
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
            var form = PadForms.Fit(_config, area.Width, area.Height + FamilySpace.Inset, InkPalette.Inks.Count, InkPalette.Widths.Count);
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
    }

    /// <summary>A line of <paramref name="width"/> as the pad's size draws it, never under the thinnest pen.</summary>
    private double Drawn(double width) => Math.Max(Math.Min(width, InkGeometry.ThinnestPen), width * PadForms.InkScale(_pad.ActualWidth, _pad.ActualHeight));
}
