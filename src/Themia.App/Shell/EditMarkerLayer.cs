using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>
/// [S-31b] The edit markers' ink of every card on a surface, above all the cards: every card's halos
/// on one canvas, every card's bars on the next, so where two widgets meet on an edge their marks are
/// one line and no neighbour's halo cuts through a bar. [S-1597] Over the ink, the lift plates: a selected
/// card's grips and move area, so a selected card under another takes every press on its handles and its
/// body first (<see cref="Themia.Core.Model.SelectionRules.PressTarget"/>). Every other card keeps its grips.
/// A card's plates follow it on their own; it takes them off as it detaches. [S-2460] Over them all, the selection's
/// frame: its halos and bars on the same plates, its grips over every card's.
/// </summary>
internal sealed class EditMarkerLayer
{
    public EditMarkerLayer()
    {
        // [S-2460] The frame's parts over every card's on each plate, whatever joins later.
        foreach (var (plate, part) in new[] { (Halos, Frame.Halos), (Inks, Frame.Inks), (Lifts, Frame.Grips) })
        {
            Canvas.SetZIndex(part, FrameOrder);
            plate.Children.Add(part);
        }
    }

    /// <summary>[S-2460] Where the frame stands on each plate: over a selected card's bars (1) and every lifted grip.</summary>
    private const int FrameOrder = 2;

    /// <summary>[S-2460] The frame round a selection of several, with its grips.</summary>
    public SelectionFrame Frame { get; } = new();

    /// <summary>Every card's halos, drawn first.</summary>
    public Canvas Halos { get; } = UiLanguage.KeepLeftToRight(new Canvas { IsHitTestVisible = false });

    /// <summary>Every card's bars, over every halo.</summary>
    public Canvas Inks { get; } = UiLanguage.KeepLeftToRight(new Canvas { IsHitTestVisible = false });

    /// <summary>[S-1597] The selected cards' grips and move areas, over every card and its ink; empty room takes no press.</summary>
    public Canvas Lifts { get; } = UiLanguage.KeepLeftToRight(new Canvas());

    /// <summary>
    /// [S-13975] What views draw past their cards (an icon's name in icon only, its rename box), over every card and under
    /// the edit marks; empty room takes no press.
    /// </summary>
    public Canvas Overhangs { get; } = UiLanguage.KeepLeftToRight(new Canvas());

    /// <summary>
    /// [S-23580] How strongly every mark is drawn, 0 to 1: edit mode coming or going. The frame's here, each card's by the card
    /// (<see cref="WidgetCard.SetEditStrength"/>): a plate over the whole surface, see-through as a whole, is drawn to a picture
    /// of the surface first ([S-24302]).
    /// </summary>
    public void SetStrength(double marks) => Frame.Halos.Opacity = Frame.Inks.Opacity = marks;

    /// <summary>Draw <paramref name="card"/>'s markers here, as it joins the surface.</summary>
    public void Add(WidgetCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        card.MarkOn(this);
        if (card.OverhangPlate.Parent is null)
        {
            Overhangs.Children.Add(card.OverhangPlate);
        }

        // [S-1597] A card selected before it joined the layer lifts its grips now.
        card.ApplySelection();
    }

    /// <summary>[S-23501] The plates of <paramref name="card"/>'s marks, as they are built.</summary>
    internal void Hold(WidgetCard card)
    {
        Halos.Children.Add(card.MarkerHalos);
        Inks.Children.Add(card.MarkerInks);
        Lifts.Children.Add(card.MarkerLift);
    }
}
