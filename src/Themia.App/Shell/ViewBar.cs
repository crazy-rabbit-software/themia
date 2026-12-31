using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace Themia.App.Shell;

/// <summary>What the view bar asks of the surface it sits on. Points are in the window's content coordinates.</summary>
internal interface IViewBarOwner : IViewSwitchOwner
{
    /// <summary>[S-914] A chip was dragged into another chip's slot.</summary>
    void CommitReorder(string draggedId, string targetId);

    /// <summary>[S-913] The grip is being dragged; the pointer is at <paramref name="at"/>.</summary>
    void BarDragMoved(Point at);

    /// <summary>[S-913] The grip was let go, after a real drag or not.</summary>
    void BarDragEnded(Point at, bool moved);
}

/// <summary>
/// [S-906] The desktop view bar: a row (or column) of chips, one per view, on its display's edge ([S-24882]), that puts a view on the
/// display it sits on. The original's on-desktop switcher, ported as one element on the surface
/// rather than a window of its own, so it costs no HWND and sits wherever the surface does —
/// on the desktop, never over another app.
/// <para>
/// Its parts and what they do are the view switch's (<see cref="ViewSwitchPart"/>, the View switcher widget's too); its fill,
/// its fit in the work area, the grip and the drags are its own. The bar captures the pointer itself, so a chip can be moved within the row mid-drag without the
/// drag being lost.
/// </para>
/// </summary>
internal sealed partial class ViewBar : ViewSwitchPart, IInkScopeOwner
{
    private readonly IViewBarOwner _owner;
    private readonly Path _fill = new();
    private readonly Path _stroke = new() { StrokeThickness = Fluent.Hairline, IsHitTestVisible = false };
    private readonly StackPanel _panel = new();

    /// <summary>[S-24885] The chips, in the ink that reads on the bar's colour.</summary>
    private readonly InkScope _inks;
    InkScope IInkScopeOwner.Inks => _inks;

    /// <summary>[S-24882] The sides that stand on the screen's edge.</summary>
    private EdgeMelt _melt;
    private double _radius;

    private string _built = string.Empty;

    /// <summary>[S-917] The bar's length budget along its axis, in DIPs; infinite until the surface knows its work area.</summary>
    private double _room = double.PositiveInfinity;

    // A press in progress: on a chip (the view's id) or on the grip (null id).
    private bool _pressing;
    private string? _pressedId;
    private Point _pressedAt;
    private bool _dragging;
    private List<string> _orderAtPress = [];

    public ViewBar(IViewBarOwner owner)
        : base(owner)
    {
        _owner = owner;
        _inks = new InkScope(_panel);
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Top;
        // On canvases: a shape reaches past the bar's ends and never counts in its size; left stays the screen's left.
        Children.Add(new Canvas { Children = { _fill }, FlowDirection = FlowDirection.LeftToRight });
        Children.Add(_panel);
        Children.Add(new Canvas { Children = { _stroke }, FlowDirection = FlowDirection.LeftToRight, IsHitTestVisible = false });
        SizeChanged += (_, _) => DrawShape();

        PointerMoved += OnPointerMoved;
        PointerReleased += OnPointerReleased;
        PointerCaptureLost += OnPointerCaptureLost;
    }

    protected override Panel Strip => _panel;

    protected override bool Pressing => _pressing;

    /// <summary>A press on a chip is a click, or in edit mode the start of its drag ([S-914]).</summary>
    protected override void Pressable(Border chip, string viewId) => chip.PointerPressed += (_, e) => OnPressed(e, viewId);

    /// <summary>
    /// Draw the chips. Skipped when nothing that shows has changed: the surface calls this on every
    /// state change, and rebuilding would drop the pointer-over state under the cursor. A drag in
    /// progress is never rebuilt under the pointer.
    /// </summary>
    /// <param name="room">[S-917] The longest the whole bar may be along its axis (<see cref="ViewBarRules.Room"/>).</param>
    public void Update(IReadOnlyList<ViewBarItem> items, ViewBarLook look, DesignState design, double room)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(design);

        PaintSurface(look, design);

        // The language is part of what was built: a switch redraws the tooltips and names ([S-1110]).
        // [S-917] So is the room: a resize, a DPI change or the edit bar appearing refits the chips.
        var signature = $"{look}|{string.Join("|", items)}|{FamilyType.Body.FontSize}|{Strings.Current}|{Math.Floor(room)}";
        if ((_dragging && _pressedId is not null) || signature == _built)
        {
            return;
        }

        _built = signature;
        Items = items;
        Look = look;
        _room = room;
        Rebuild();
    }

    // ---- look ------------------------------------------------------------------------------

    /// <summary>
    /// The bar reads as a widget: the card's own fill, colour and opacity, and its stroke. In edit
    /// mode on a display where the user hid it, it is drawn faded with a dashed edge ([S-907]).
    /// </summary>
    private void PaintSurface(ViewBarLook look, DesignState design)
    {
        var metrics = MetricsFor(look.Size);
        _radius = Fluent.ControlRadius + metrics.BarPad;
        DrawShape();
        // [S-6563] The app-wide background: its colour (Themia's card for Default, unfrosted: the bar
        // has no backdrop, [S-2110]), at its opacity but never under 20 %, so the bar can always be
        // found (a transparent design draws it at the floor).
        var fill = DesignLook.Card(design.Background ?? new FillChoice(), DesignApplier.IsDark, frosted: false);
        _fill.Fill = (fill.Colour is { } c ? DesignApplier.UserBrush(HexColor.From(c.R, c.G, c.B)) : null)
            ?? ShellBrush.Of(ShellRole.CardBase);
        _fill.Opacity = Math.Clamp(fill.Opacity, 0.2, 1);

        _inks.Set(fill.Dark);
        var line = look.Preview ? Family.Brush(ColourRole.TextTertiary) : ShellBrush.Of(ShellRole.CardStroke);
        _stroke.Stroke = DesignApplier.UserBrush(design.BorderColours.In(DesignApplier.IsDark)) ?? DesignApplier.Counterpart(line, fill.Dark) ?? line;
        var dashes = new DoubleCollection();
        if (look.Preview)
        {
            dashes.Add(4);
            dashes.Add(3);
        }

        _stroke.StrokeDashArray = dashes;

        Opacity = look.Preview ? 0.45 : 1;
    }

    /// <summary>[S-24882] The bar stands on these edges of its display: it melts into them.</summary>
    public void MeltInto(EdgeMelt melt)
    {
        if (melt != _melt)
        {
            _melt = melt;
            DrawShape();
        }
    }

    private void DrawShape()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
        {
            return;
        }

        _fill.Data = OutlinePath.Of([_melt.Fill(ActualWidth, ActualHeight, _radius)], filled: true);
        _stroke.Data = OutlinePath.Of(_melt.Stroke(ActualWidth, ActualHeight, _radius, Fluent.Hairline), filled: false);
    }

    private void Rebuild()
    {
        if (Look is not { } look)
        {
            return;
        }

        var metrics = MetricsFor(look.Size);
        BeginRebuild();
        _panel.Orientation = look.Vertical ? Orientation.Vertical : Orientation.Horizontal;
        // [S-13401] The dots' slots carry their own room either side, so the dots sit evenly.
        _panel.Spacing = look.Type == ViewBarType.Dots ? 0 : Fluent.Space1;
        _panel.Margin = new Thickness(metrics.BarPad);

        // [S-917] What the bar spends besides chips: its padding at both ends, and the grip with its gap.
        var fixedLength = 2 * metrics.BarPad;
        if (look.Editing)
        {
            var grip = BuildGrip(look, metrics);
            _panel.Children.Add(grip);
            fixedLength += Length(grip, look.Vertical) + _panel.Spacing;
        }

        if (look.Type == ViewBarType.Select)
        {
            // [S-5401] One button for the whole bar; its menu lists every view on it ([S-5402]).
            MenuViews = [.. ViewSwitchRules.MenuViews(look.Type, Items.Count, new ViewBarFit([], Overflow: false)).Select(i => Items[i])];
            MenuButton = BuildSelect(look, metrics, _room - fixedLength);
            _panel.Children.Add(MenuButton);
            FinishRebuild(look);
            return;
        }

        if (look.Type is ViewBarType.Arrows or ViewBarType.Cycle)
        {
            // [S-13402] [S-13403] The shown view alone, stepped through; the menu lists every view on the bar.
            MenuViews = [.. ViewSwitchRules.MenuViews(look.Type, Items.Count, new ViewBarFit([], Overflow: false)).Select(i => Items[i])];
            if (look.Type == ViewBarType.Arrows)
            {
                foreach (var part in BuildArrows(look, metrics, _room - fixedLength, _panel.Spacing))
                {
                    _panel.Children.Add(part);
                }
            }
            else
            {
                MenuButton = BuildCycle(look, metrics, _room - fixedLength);
                _panel.Children.Add(MenuButton);
            }

            FinishRebuild(look);
            return;
        }

        var anyColour = Items.Any(i => HexBrush.Of(i.Color) is not null);
        var chips = Items.Select(item => look.Type == ViewBarType.Dots ? BuildDotChip(item, look, metrics) : BuildChip(item, look, metrics, anyColour)).ToList();
        var overflow = BuildOverflowChip(look, metrics);
        var fit = ViewSwitchRules.Fit(
            [.. chips.Select(c => Length(c, look.Vertical))],
            Items.ToList().FindIndex(i => i.Shown),
            _room,
            fixedLength,
            _panel.Spacing,
            Length(overflow, look.Vertical));

        foreach (var index in fit.Shown)
        {
            _panel.Children.Add(chips[index]);
        }

        MenuViews = [.. ViewSwitchRules.MenuViews(look.Type, Items.Count, fit).Select(i => Items[i])];
        if (fit.Overflow)
        {
            _panel.Children.Add(AsOverflow(overflow));
        }

        FinishRebuild(look);
    }

    /// <summary>[S-913] The handle the bar is dragged by, in edit mode only, as in the original.</summary>
    private Border BuildGrip(ViewBarLook look, Metrics metrics)
    {
        var icon = Fluent.Icon(look.Vertical ? Glyphs.GripperHorizontal : Glyphs.GripperVertical, "TextFillColorTertiaryBrush", metrics.Icon);
        var grip = new Border
        {
            Child = icon,
            Background = Family.Brush(ColourRole.Clear),
            Padding = new Thickness(look.Vertical ? 0 : Fluent.Space1, look.Vertical ? Fluent.Space1 : 0, look.Vertical ? 0 : Fluent.Space1, look.Vertical ? Fluent.Space1 : 0),
            CornerRadius = new CornerRadius(Fluent.ControlRadius),
            HorizontalAlignment = look.Vertical ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Stretch,
        };

        ToolTipService.SetToolTip(grip, Str.App_DragBar.Text());
        AutomationProperties.SetName(grip, Str.Shell_ViewBar_GripName.Text());
        grip.PointerPressed += (_, e) => OnPressed(e, null);
        HoverFill(grip, shown: false);
        return grip;
    }

    // ---- pointer -----------------------------------------------------------------------------

    private void OnPressed(PointerRoutedEventArgs e, string? viewId)
    {
        var point = e.GetCurrentPoint(null);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        // A press on the grip outside edit mode cannot happen (there is no grip); a chip press
        // outside edit mode is only ever a click.
        _pressing = true;
        _pressedId = viewId;
        _pressedAt = point.Position;
        _dragging = false;
        // [S-917] The chips drawn, in their slots: a chip only ever lands on a slot it can see.
        _orderAtPress = [.. Chips().Select(c => (string)c.Tag)];

        CapturePointer(e.Pointer);

        // Handled, so the surface underneath neither starts a rubber band nor drops a ghost here.
        e.Handled = true;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_pressing || Look is not { Editing: true } look)
        {
            return;
        }

        var at = e.GetCurrentPoint(null).Position;
        if (!_dragging)
        {
            var moved = Math.Max(Math.Abs(at.X - _pressedAt.X), Math.Abs(at.Y - _pressedAt.Y));
            if (moved < ViewBarRules.DragThreshold)
            {
                return;
            }

            _dragging = true;
            if (_pressedId is not null && Chip(_pressedId) is { } lifted)
            {
                lifted.Opacity = SelectionLook.Faded;
            }
        }

        if (_pressedId is null)
        {
            _owner.BarDragMoved(at);
        }
        else
        {
            MoveChipTo(_pressedId, e.GetCurrentPoint(_panel).Position, look.Vertical);
        }

        e.Handled = true;
    }

    /// <summary>[S-914] Slide the dragged chip into the slot nearest the pointer, in the row only; the state changes on release.</summary>
    private void MoveChipTo(string viewId, Point inPanel, bool vertical)
    {
        var chips = Chips().ToList();
        var from = chips.FindIndex(c => (string)c.Tag == viewId);
        if (from < 0)
        {
            return;
        }

        var centres = chips.Select(c =>
        {
            var origin = c.TransformToVisual(_panel).TransformPoint(new Point(0, 0));
            return vertical ? origin.Y + (c.ActualHeight / 2) : origin.X + (c.ActualWidth / 2);
        }).ToList();

        var to = ViewSwitchRules.NearestSlot(centres, vertical ? inPanel.Y : inPanel.X);
        if (to < 0 || to == from)
        {
            return;
        }

        // The chips sit together between the grip (edit mode) and the overflow chip ([S-918]).
        _panel.Children.Move((uint)_panel.Children.IndexOf(chips[from]), (uint)_panel.Children.IndexOf(chips[to]));
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_pressing)
        {
            return;
        }

        var at = e.GetCurrentPoint(null).Position;
        var (id, dragged) = (_pressedId, _dragging);
        EndPress();
        ReleasePointerCapture(e.Pointer);
        e.Handled = true;

        if (id is null)
        {
            _owner.BarDragEnded(at, dragged);
            return;
        }

        if (!dragged)
        {
            _owner.SwitchTo(id);
            return;
        }

        // The slot the chip ended in, named by the view that held it when the drag began.
        var slot = Chips().ToList().FindIndex(c => (string)c.Tag == id);
        if (slot >= 0 && slot < _orderAtPress.Count && _orderAtPress[slot] != id)
        {
            _owner.CommitReorder(id, _orderAtPress[slot]);
        }
        else
        {
            ForceRebuild();
        }
    }

    /// <summary>The drag was taken away (a window came up, the pointer was cancelled): undo what it showed.</summary>
    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!_pressing)
        {
            return;
        }

        var (id, dragged, at) = (_pressedId, _dragging, _pressedAt);
        EndPress();

        if (id is null)
        {
            _owner.BarDragEnded(at, moved: false);
        }
        else if (dragged)
        {
            ForceRebuild();
        }
    }

    private void EndPress()
    {
        _pressing = false;
        _dragging = false;
    }

    private void ForceRebuild()
    {
        _built = string.Empty;
        Rebuild();
    }
}
