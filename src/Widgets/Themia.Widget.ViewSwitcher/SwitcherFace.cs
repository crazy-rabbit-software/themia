using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.ViewSwitcher;

/// <summary>[S-24614] The view bar's own parts laid over a card as <see cref="SwitcherLayout"/> says.</summary>
internal sealed partial class SwitcherFace : ViewSwitchPart
{
    private readonly Grid _strip = new() { ColumnSpacing = SwitcherLayout.Pad, RowSpacing = SwitcherLayout.Pad };
    private readonly Action<Border, string?, RightTappedRoutedEventArgs> _menu;
    private readonly Dictionary<(ViewBarSize, ViewBarLabels, bool), double> _lengths = [];
    private ViewBarType _type;
    private int _marked = -1;
    private (Border Part, Brush Plain)? _ringed;

    /// <param name="owner">What a click asks.</param>
    /// <param name="menu">A right-click: on a view, or on the button of a style that shows one alone (no id).</param>
    public SwitcherFace(IViewSwitchOwner owner, Action<Border, string?, RightTappedRoutedEventArgs> menu)
        : base(owner)
    {
        _menu = menu;
        Children.Add(_strip);
    }

    protected override Panel Strip => _strip;

    /// <summary>A view has its menu on a right-click at any time: the card is live outside edit mode alone.</summary>
    protected override bool ChipMenus => true;

    protected override void ButtonMenu(Border button, ViewBarLook look, RightTappedRoutedEventArgs e) => _menu(button, null, e);

    /// <summary>The views the keys go through, those with a part of their own, then the "…".</summary>
    public int Stops => Chips().Count() + (ViewSwitchRules.HasChips(_type) && MenuButton is not null ? 1 : 0);

    /// <summary>Where the shown view is among <see cref="Stops"/>.</summary>
    public int ShownStop => Chips().ToList().FindIndex(c => Items.Any(i => i.Shown && i.Id == (string)c.Tag));

    /// <summary>The view at a stop, or null for the "…".</summary>
    public string? At(int stop) => Chips().ElementAtOrDefault(stop)?.Tag as string;

    /// <summary>The part at a stop.</summary>
    public Border? Part(int stop) => Chips().ElementAtOrDefault(stop) ?? MenuButton;

    /// <summary>[S-24616] The part the keys are on, ringed; none for -1.</summary>
    public void Mark(int stop)
    {
        if (_ringed is { } last)
        {
            last.Part.BorderBrush = last.Plain;
        }

        _marked = stop;
        _ringed = stop >= 0 && Part(stop) is { } part ? (part, part.BorderBrush) : null;
        if (_ringed is { } on)
        {
            on.Part.BorderBrush = Family.Brush(ColourRole.TextPrimary);
        }
    }

    public new void Step(int delta) => base.Step(delta);

    /// <summary>Draws <paramref name="items"/> in a box of the card's size.</summary>
    public void Show(IReadOnlyList<ViewBarItem> items, ViewBarType type, ViewBarLabels labels, double width, double height)
    {
        _lengths.Clear();
        (Items, _type) = (items, type);
        Look = new ViewBarLook(ViewBarSize.Medium, labels, Vertical: false, Editing: false, Preview: false, type);
        BeginRebuild();
        _strip.ColumnDefinitions.Clear();
        _strip.RowDefinitions.Clear();
        _strip.Margin = new Thickness(SwitcherLayout.Pad);
        (_strip.HorizontalAlignment, _strip.VerticalAlignment) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch);
        var (w, h) = (Math.Max(1, width - (2 * SwitcherLayout.Pad)), Math.Max(1, height - (2 * SwitcherLayout.Pad)));
        MenuViews = [.. ViewSwitchRules.MenuViews(type, items.Count, new ViewBarFit([], Overflow: false)).Select(i => items[i])];
        switch (type)
        {
            case ViewBarType.Dots:
                Dots(w, h);
                break;
            case ViewBarType.Select:
            case ViewBarType.Cycle:
                Button(w, h, labels);
                break;
            case ViewBarType.Arrows:
                Arrows(w, h, labels);
                break;
            default:
                Inline(w, h, labels);
                break;
        }

        FinishRebuild(Look);
        foreach (var part in _strip.Children)
        {
            WidgetItems.Mark(part);
        }

        _ringed = null;
        if (_marked >= 0)
        {
            Mark(Math.Min(_marked, Stops - 1));
        }
    }

    private int ShownIndex => Items.ToList().FindIndex(i => i.Shown);

    private void Inline(double w, double h, ViewBarLabels labels)
    {
        var anyColour = Items.Any(i => i.Color is not null);
        var plan = SwitcherLayout.Inline(w, h, Items.Count, ShownIndex, labels, (step, drawn) => Kept(step, drawn, false, look => Items.Count == 0 ? 0 : Items.Max(i => Length(BuildChip(i, look, MetricsFor(step), anyColour), vertical: false))));
        var look = Drawn(plan);
        var metrics = MetricsFor(plan.Size);
        var lead = ViewSwitchRules.ShowsMark(plan.Labels) || (plan.Labels == ViewBarLabels.TextOnly && anyColour) ? metrics.Icon + FamilySpace.GlyphGap : 0;
        var widest = Math.Max(metrics.Icon, plan.CellW - (2 * (metrics.PadX + Fluent.Hairline)) - lead);
        var parts = plan.Shown.Select(i => BuildChip(Items[i], look, metrics, anyColour, widest)).ToList();
        Rest(plan, parts, look, metrics);
        for (var i = 0; i < parts.Count; i++)
        {
            Fill(parts[i], plan.CellW, plan.CellH);
            Place(parts[i], i % plan.Cols, i / plan.Cols);
        }

        Tracks(Enumerable.Repeat(Star, plan.Cols), Enumerable.Repeat(Star, plan.Rows));
    }

    private void Dots(double w, double h)
    {
        var item = new ViewBarItem(string.Empty, string.Empty, null, Shown: false, IsDefault: false);
        var plan = SwitcherLayout.Dots(w, h, Items.Count, ShownIndex, (step, shown) => Kept(step, ViewBarLabels.IconOnly, shown, look => Length(BuildDotChip(item with { Shown = shown }, look, MetricsFor(step)), vertical: false)));
        var look = Drawn(plan);
        var metrics = MetricsFor(plan.Size);
        var parts = plan.Shown.Select(i => BuildDotChip(Items[i], look, metrics)).ToList();
        Rest(plan, parts, look, metrics);

        // The dots stand together in the middle, each part's own room between them.
        (_strip.HorizontalAlignment, _strip.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        for (var i = 0; i < parts.Count; i++)
        {
            Place(parts[i], plan.Vertical ? 0 : i, plan.Vertical ? i : 0);
        }

        var run = Enumerable.Repeat(GridLength.Auto, parts.Count);
        Tracks(plan.Vertical ? [GridLength.Auto] : run, plan.Vertical ? run : [GridLength.Auto]);
        (_strip.ColumnSpacing, _strip.RowSpacing) = (0, 0);
    }

    private void Button(double w, double h, ViewBarLabels labels)
    {
        var plan = SwitcherLayout.Button(w, h, labels, (step, drawn) => Kept(step, drawn, false, look => Length(One(look, MetricsFor(step), double.PositiveInfinity), vertical: false)));
        var button = One(Drawn(plan), MetricsFor(plan.Size), w);
        MenuButton = button;
        if (!plan.Label && button.Child is StackPanel { Children.Count: > 1 } face)
        {
            // The view alone, its mark first: what opens and where it stands is the tooltip's.
            button.Padding = new Thickness(0);
            while (face.Children.Count > 1)
            {
                face.Children.RemoveAt(face.Children.Count - 1);
            }
        }

        if (Look!.Type == ViewBarType.Select)
        {
            button.RightTapped += (_, e) => ButtonMenu(button, Look, e);
        }

        Fill(button, w, h);
        Place(button, 0, 0);
        Tracks([Star], [Star]);
    }

    private Border One(ViewBarLook look, Metrics metrics, double room)
        => look.Type == ViewBarType.Select ? BuildSelect(look, metrics, room) : BuildCycle(look, metrics, room);

    private void Arrows(double w, double h, ViewBarLabels labels)
    {
        var plan = SwitcherLayout.Arrows(w, h, labels, (step, drawn) => Kept(step, drawn, false, look => Length(BuildArrows(look, MetricsFor(step), double.PositiveInfinity, 0)[1], vertical: false)));
        var metrics = MetricsFor(plan.Size);

        // On each other the arrows take nothing from the view's width.
        var parts = plan.Vertical ? BuildArrows(Drawn(plan), metrics, w + (2 * metrics.Square), 0) : BuildArrows(Drawn(plan), metrics, w, SwitcherLayout.Pad);
        var (previous, label, next) = (parts[0], parts[1], parts[2]);
        MenuButton = plan.Label ? label : next;
        Border[] drawn = plan.Cols * plan.Rows == 1 ? [label] : plan.Label ? [previous, label, next] : [previous, next];
        for (var i = 0; i < drawn.Length; i++)
        {
            var arrow = !ReferenceEquals(drawn[i], label);
            var along = arrow && plan.Label ? metrics.Square : plan.Vertical ? plan.CellH : plan.CellW;
            Fill(drawn[i], plan.Vertical ? w : along, plan.Vertical ? along : h);
            Place(drawn[i], plan.Vertical ? 0 : i, plan.Vertical ? i : 0);
        }

        var run = Enumerable.Repeat(GridLength.Auto, drawn.Length);
        Tracks(plan.Vertical ? [Star] : run, plan.Vertical ? run : [Star]);
    }

    /// <summary>[S-917] The "…" after the parts that fit, for the views that do not.</summary>
    private void Rest(SwitcherPlan plan, List<Border> parts, ViewBarLook look, Metrics metrics)
    {
        (_strip.ColumnSpacing, _strip.RowSpacing) = (SwitcherLayout.Pad, SwitcherLayout.Pad);
        MenuViews = [.. ViewSwitchRules.MenuViews(look.Type, Items.Count, new ViewBarFit(plan.Shown, plan.Overflow)).Select(i => Items[i])];
        if (plan.Overflow)
        {
            parts.Add(AsOverflow(BuildOverflowChip(look, metrics)));
        }
    }

    private ViewBarLook Drawn(SwitcherPlan plan)
        => Look! with { Size = plan.Size, Labels = plan.Labels, Vertical = plan.Vertical };

    /// <summary>A length at a step, measured once a drawing.</summary>
    private double Kept(ViewBarSize step, ViewBarLabels labels, bool shown, Func<ViewBarLook, double> measure)
    {
        if (!_lengths.TryGetValue((step, labels, shown), out var length))
        {
            _lengths[(step, labels, shown)] = length = measure(Look! with { Size = step, Labels = labels });
        }

        return length;
    }

    private static GridLength Star => new(1, GridUnitType.Star);

    private void Tracks(IEnumerable<GridLength> cols, IEnumerable<GridLength> rows)
    {
        foreach (var col in cols)
        {
            _strip.ColumnDefinitions.Add(new ColumnDefinition { Width = col });
        }

        foreach (var row in rows)
        {
            _strip.RowDefinitions.Add(new RowDefinition { Height = row });
        }
    }

    private void Place(Border part, int col, int row)
    {
        SetColumn(part, col);
        SetRow(part, row);
        _strip.Children.Add(part);
    }

    private static void Fill(Border part, double width, double height)
    {
        (part.MinWidth, part.MinHeight) = (0, 0);
        (part.Width, part.Height) = (width, height);
    }
}
