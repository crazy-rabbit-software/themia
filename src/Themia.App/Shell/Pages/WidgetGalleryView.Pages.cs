using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Diagnostics;
using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.App.Shell;

/// <summary>
/// [S-23864] [S-23865] The gallery's cards come a few a frame, those in sight first, after the frame that shows the window, its tabs and the
/// titles (<see cref="FrameBuild{T}"/>, a view switch's own way); a tab that was built stays built, out of the layout, for the
/// next time it is shown, until <see cref="MostKept"/> cards are kept or the gallery itself is let go.
/// </summary>
internal sealed partial class WidgetGalleryView
{
    /// <summary>[S-23865] How many cards of tabs not shown are kept at the most; the tab shown longest ago goes first.</summary>
    internal const int MostKept = 60;

    /// <summary>A tab as it was built.</summary>
    private sealed record KeptTab(
        AddFolderId Id,
        WidgetGround Ground,
        GallerySheet Sheet,
        Arrangement Screen,
        List<WidgetCard> Cards,
        List<(FrameworkElement Label, CellBox Box)> Labels,
        Dictionary<string, (int Tile, CellBox Box)> Placed);

    /// <summary>The tabs built and not shown, the one shown last at the end.</summary>
    private readonly List<KeptTab> _kept = [];

    private FrameBuild<WidgetInstance>? _build;

    /// <summary>The cards this frame built.</summary>
    private readonly List<WidgetCard> _sliceBuilt = [];

    /// <summary>Done when the last card of the sheet stands: a render's settle waits for it.</summary>
    private TaskCompletionSource? _building;

    /// <summary>Whether cards of the sheet shown are still to come.</summary>
    internal bool Building => _build is { Busy: true };

    /// <summary>Lays the surface now and takes off it a card whose layout throws ([S-23862]); the surface's.</summary>
    internal Action? Laid { get; init; }

    /// <summary>How many cards are kept of tabs not shown, for a check.</summary>
    internal int KeptCards => _kept.Sum(t => t.Cards.Count);

    /// <summary>The cards of <paramref name="widgets"/> from the next frames on, those in sight first.</summary>
    private void BuildCards(IReadOnlyList<WidgetInstance> widgets)
    {
        if (widgets.Count == 0)
        {
            return;
        }

        _build ??= new(BuildCard, OnSlice);
        _build.Start(widgets, afterFrame: true);
        SightFirst();
        _building = new TaskCompletionSource();
        _ = Services.LoadWatch.Of(_building.Task);
    }

    /// <summary>What is still to come in the order it is seen: the cards in the well from its top, then those under its foot.</summary>
    private void SightFirst() => _build?.Order(w => (int)Math.Round(((Below(w.Rect) ? 2 : 0) + w.Rect.Y) * 1000));

    private bool Below(FracRect rect) => rect.Bottom <= _view.Y / (double)GridGeometry.GridDims(_metrics).Rows || rect.Y >= (_view.Y + _view.H) / (double)GridGeometry.GridDims(_metrics).Rows;

    private void BuildCard(WidgetInstance widget)
    {
        try
        {
            var cell = GridGeometry.PaintedCell(widget.Rect, _metrics, _raster);
            var card = new WidgetCard(_host, widget) { Width = cell.Width, Height = cell.Height };
            card.SetLiveRect(widget.Rect);
            card.ApplyEditMode(false);
            card.ApplyContentScale(_contentScale);
            Canvas.SetLeft(card, cell.X);
            Canvas.SetTop(card, cell.Y);
            _cardLayer.Children.Add(card);
            _marks.Add(card);
            _cards.Add(card);
            _sliceBuilt.Add(card);

            // [S-16724] A quick toggle shows this PC's own state, as a placed card does: no sample over it.
            if (!Live(card))
            {
                _ = SampleCards.ShowAsync([card], () => _disposed || !_cards.Contains(card), Scope);
            }

            // Laid now, so what it takes counts to this frame's share, and one that throws is known by name.
            Laid?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, $"the gallery's {widget.Kind} card could not be built; the sheet shows the rest", ex);
        }
    }

    private void OnSlice(IReadOnlyList<WidgetInstance> widgets, bool last)
    {
        var fresh = _sliceBuilt.ToList();
        _sliceBuilt.Clear();

        // [S-2240] [S-17223] Cards that touch are one panel: a ready-made group's own, a curated group of touching widgets; pieces
        // a cell apart never join.
        WidgetCard.Join(_cards, _metrics, _raster, editMode: false, _ => 0);
        if (_selection.Count > 0)
        {
            Sync();
        }

        // [S-16745] An edit shows at once: nothing fades while the owner works.
        Animate([], [.. fresh], fade: !Editing);
        if (last)
        {
            EndBuilding();
        }
    }

    private void EndBuilding()
    {
        _building?.TrySetResult();
        _building = null;
    }

    /// <summary>Every card of the sheet shown stands now: what is about to happen reads them all (a drag, a check).</summary>
    internal void FinishBuild() => _build?.Finish();

    /// <summary>
    /// The sheet shown makes room for another: kept whole where it is a tab's of the build, else let go. Returns what stood there, to fade.
    /// </summary>
    private List<FrameworkElement> Leave()
    {
        var done = !Building;
        _build?.Drop();
        EndBuilding();
        List<FrameworkElement> leaving = [.. _cards, .. _labels.Select(l => l.Label)];
        if (done && _shown is { } tab && !Edited(tab.Id) && _laid is { } sheet && _cards.Count is > 0 and <= MostKept && !_cards.Exists(Live) && !_cards.Exists(c => c.IsFaulted))
        {
            _kept.RemoveAll(t => t.Id == tab.Id && t.Ground == tab.Ground);
            _kept.Add(new KeptTab(tab.Id, tab.Ground, sheet, _screen, [.. _cards], [.. _labels], new(_placed, StringComparer.Ordinal)));
        }

        _shown = null;
        _cards.Clear();
        _labels.Clear();
        _placed.Clear();
        return leaving;
    }

    /// <summary>Whether the owner's editor (Debug) is at work, or has laid this tab by hand since: such a tab is built as it is now, never kept.</summary>
#if DEBUG
    private bool Edited(AddFolderId id) => Editing || EditedLayouts.ContainsKey(id);
#else
    private static bool Edited(AddFolderId id) => false;
#endif

    /// <summary>The tab the sheet shown is, on its ground; null: a search's finds, or one the owner's editor holds.</summary>
    private (AddFolderId Id, WidgetGround Ground)? _shown;

    /// <summary>The tab of <paramref name="content"/> as it was built, taken back to be shown; null: it is to be built.</summary>
    private KeptTab? Taken(GalleryCategory content)
    {
        var at = _kept.FindIndex(t => t.Id == content.Id && t.Ground == Ground);
        if (at < 0 || Edited(content.Id) || !_categories.Any(c => ReferenceEquals(c, content)))
        {
            return null;
        }

        var tab = _kept[at];
        _kept.RemoveAt(at);
        return tab;
    }

    /// <summary>Tabs past <see cref="MostKept"/> cards go, the one shown longest ago first.</summary>
    private void Trim(int most = MostKept)
    {
        while (_kept.Count > 0 && KeptCards > most)
        {
            var tab = _kept[0];
            _kept.RemoveAt(0);
            foreach (var card in tab.Cards)
            {
                card.Detach();
                _cardLayer.Children.Remove(card);
            }

            foreach (var (label, _) in tab.Labels)
            {
                _cardLayer.Children.Remove(label);
            }
        }
    }

    /// <summary>[S-23865] Closed, and kept for the next opening: nothing of it is shown or laid, and nothing in it runs.</summary>
    internal void Rest()
    {
        if (_disposed)
        {
            return;
        }

        Settle();
        EndPress();
        _selection.Clear();
        foreach (var gone in Leave())
        {
            LetGo(gone);
        }

        _base = null;
        _laid = null;
        _screen = Empty();
        LeaveIcons();
        Trim();
        Visibility = Visibility.Collapsed;
    }

    /// <summary>[S-23865] Opened again: the window as a new one, on its first tab.</summary>
    internal void Wake()
    {
        Visibility = Visibility.Visible;
        _at = 0;
        _groundSwitch.Show(Ground);
        if (_search.Text.Length > 0)
        {
            _searched = string.Empty;
            _search.Text = string.Empty;
            _searchQueued = false;
        }
    }
}
