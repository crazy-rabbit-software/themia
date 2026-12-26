using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.Core.Links;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24531] [S-24532] The parts of one widget on the links, each by its ties (<see cref="LinkTie"/>). Under this widget's own pointer a
/// <see cref="Row"/> has the item layer's hover fill; what another widget points at never fills anything: the parts meant stay as they are and every
/// other part, an <see cref="Echo"/> (a text or a fill drawn beside its part) too, steps back. A pick has the selected fill with the accent pill. Parts
/// are registered as they are drawn and forgotten with <see cref="Clear"/>; a change elsewhere paints fills and opacities only: no part is rebuilt,
/// moved, scrolled to or resized. Which part stands how is <see cref="LinkPartsState{TPart}"/>'s.
/// </summary>
public sealed class LinkLights
{
    private readonly LinkPartsState<UIElement> _state;
    private readonly Dictionary<UIElement, Part> _parts = [];
    private readonly HashSet<UIElement> _wired = [];

    /// <summary>
    /// [S-24309] The elements the last <see cref="Clear"/> forgot, their handlers still on: a list that draws its rows again every second
    /// registers the same ones and takes no handler off and on. One not registered again lets go at the next <see cref="Clear"/>;
    /// until then it is no part, so the pointer on it says nothing.
    /// </summary>
    private readonly HashSet<UIElement> _idle = [];

    /// <param name="links">The widget's place on the links.</param>
    /// <param name="topics">What its parts are or belong to, and the picks it shows (<see cref="LinkTopics.SelectedApp"/>), named by the kind.</param>
    public LinkLights(WidgetLinks links, params LinkTopic[] topics)
        : this(links, graph: false, topics)
    {
    }

    /// <param name="graph">[S-11902] A graph, whose marks step back beside its own pointer's and the pick, too.</param>
    public LinkLights(WidgetLinks links, bool graph, params LinkTopic[] topics)
    {
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(topics);
        HashSet<LinkTopicId> picks = [.. topics.Select(t => t.Picks).OfType<LinkTopicId>()];
        _state = new LinkPartsState<UIElement>(links.Elsewhere, links.Point, topic => picks.Contains(topic) ? links.Picked(topic) : null) { Graph = graph };
        foreach (var topic in topics)
        {
            links.Follow(topic, () =>
            {
                _state.Heard(hover: topic.Picks is null);
                Apply();
            });
        }
    }

    /// <summary>Called after the parts were lit again (for what a widget draws itself).</summary>
    public event Action? Changed;

    /// <summary>Whether another widget points at something this one shows.</summary>
    public bool Meets => _state.Meets;

    /// <summary>Forget every part (before the widget draws its parts again): each is whole.</summary>
    public void Clear()
    {
        foreach (var element in _idle)
        {
            Unwire(element);
        }

        foreach (var element in _parts.Keys)
        {
            LinkShade.Dim(element, 1, glide: false);
        }

        _idle.Clear();
        foreach (var element in _wired)
        {
            PointerPreview.Forget(element);
            LinkProbe.Unwired?.Invoke(element);
            _idle.Add(element);
        }

        _wired.Clear();
        _parts.Clear();
        _state.ForgetAll();
    }

    /// <summary>Forget one part (a mark the widget took down while the rest stay).</summary>
    public void Remove(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (_parts.Remove(element))
        {
            LinkShade.Dim(element, 1, glide: false);
        }

        _state.Forget(element);
        if (_wired.Remove(element) || _idle.Remove(element))
        {
            Unwire(element);
        }
    }

    /// <summary>
    /// [S-11901] A row, a cell or a column of <paramref name="ties"/>: the pointer on it publishes them and fills it. <paramref name="rest"/> puts
    /// it back as the widget draws it when it stops being lit (its default: the item layer's rest fill).
    /// </summary>
    public void Row(FrameworkElement row, IEnumerable<LinkTie?> ties, ItemRole role = ItemRole.Row, Action? rest = null)
        => Add(row, LinkTie.All(ties), new Part(true, role, rest), publishes: true);

    /// <summary>A part whose face is its own (a disc, a chip in its event's colour, a graph's mark): it publishes under the pointer and is never filled.</summary>
    public void Mark(UIElement mark, IEnumerable<LinkTie?> ties) => Add(mark, LinkTie.All(ties), new Part(false, ItemRole.Row, null), publishes: true);

    /// <summary>What is drawn of a thing beside the part that takes its pointer (a number, a glyph, a bar): it stays or steps back with it.</summary>
    public void Echo(UIElement element, IEnumerable<LinkTie?> ties) => Add(element, LinkTie.All(ties), new Part(false, ItemRole.Row, null), publishes: false);

    /// <summary>
    /// [S-3307] The widget's keyboard cursor (or a part it draws without registering) is on a thing of <paramref name="ties"/>
    /// (none: it let go): publish it. Nothing here is lit for it ([S-11965]): the cursor's own mark says where it is.
    /// </summary>
    public void Point(params IEnumerable<LinkTie?> ties)
    {
        _state.Point(LinkTie.All(ties));
        Apply();
    }

    /// <summary>Light every registered part against what is pointed at and picked now.</summary>
    public void Apply()
    {
        foreach (var (element, part) in _parts)
        {
            Paint(element, part, drawn: false);
        }

        Changed?.Invoke();
    }

    private void Add(UIElement element, IReadOnlyList<LinkTie> ties, Part part, bool publishes)
    {
        if (_parts.TryGetValue(element, out var before))
        {
            // A part drawn again keeps how it was lit, so nothing repaints that need not.
            part.Shown = before.Shown;
        }

        _parts[element] = part;
        var others = _state.Set(element, ties);
        if (publishes && ties.Count > 0 && _wired.Add(element))
        {
            if (!_idle.Remove(element))
            {
                element.PointerEntered += OnEntered;
                element.PointerExited += OnLeft;
                element.PointerCanceled += OnLeft;
                element.PointerCaptureLost += OnLeft;
            }

            // [S-15781] What the part shows under the pointer, for the renders' --hover and --pressed (WR-13): the part
            // alone lit, as the pointer on it lights it.
            PointerPreview.Register(element, _ => Enter(element));
            LinkProbe.Wired?.Invoke(element, () => Enter(element), () => Leave(element));
        }

        Paint(element, part, drawn: true);
        if (others)
        {
            // [S-15791] The first part drawn that is meant: those drawn before it step back too.
            foreach (var (other, drawn) in _parts)
            {
                LinkShade.Dim(other, _state.Strength(other), glide: false);
            }
        }
    }

    /// <summary>One part as it stands now: how strong it is, and a row's fill when its light changed (a row just drawn is at rest).</summary>
    private void Paint(UIElement element, Part part, bool drawn)
    {
        LinkShade.Dim(element, _state.Strength(element), glide: !drawn);
        if (!part.Fills)
        {
            return;
        }

        // A part drawn again at rest keeps the light it had, so the next Apply puts a row that was lit back.
        var light = _state.Light(element) is (LinkLight.Pointed or LinkLight.Picked) and var lit ? lit : LinkLight.None;
        if (drawn ? light == LinkLight.None : light == part.Shown)
        {
            return;
        }

        part.Shown = light;
        if (light == LinkLight.None && part.Rest is { } back)
        {
            back();
            LinkLook.Pill((FrameworkElement)element, false);
        }
        else
        {
            LinkLook.Row((FrameworkElement)element, light, part.Role);
        }
    }

    /// <summary>A part forgotten lets go of its pointer, so a list drawn anew holds none of its old rows.</summary>
    private void Unwire(UIElement element)
    {
        PointerPreview.Forget(element);
        LinkProbe.Unwired?.Invoke(element);
        element.PointerEntered -= OnEntered;
        element.PointerExited -= OnLeft;
        element.PointerCanceled -= OnLeft;
        element.PointerCaptureLost -= OnLeft;
    }

    private void OnEntered(object sender, PointerRoutedEventArgs args) => Enter((UIElement)sender);

    private void OnLeft(object sender, PointerRoutedEventArgs args) => Leave((UIElement)sender);

    private void Enter(UIElement element)
    {
        if (_state.Enter(element))
        {
            Apply();
        }
    }

    private void Leave(UIElement element)
    {
        if (!_parts.TryGetValue(element, out var part))
        {
            return;
        }

        if (_state.Leave(element))
        {
            Apply();
        }

        // An interactive row paints itself at rest as the pointer leaves: one still lit (a pick) is lit again.
        if (part is { Fills: true, Shown: not LinkLight.None } && element is FrameworkElement row)
        {
            LinkLook.Row(row, part.Shown, part.Role);
        }
    }

    private sealed class Part(bool fills, ItemRole role, Action? rest)
    {
        public bool Fills { get; } = fills;

        public ItemRole Role { get; } = role;

        public Action? Rest { get; } = rest;

        public LinkLight Shown { get; set; }
    }
}

/// <summary>[S-24557] What <c>--check links</c> hears of every part that takes the pointer for the links: XAML takes no pointer without a real one.</summary>
internal static class LinkProbe
{
    /// <summary>A part, what the pointer coming onto it does, and what its leaving does.</summary>
    public static Action<UIElement, Action, Action>? Wired { get; set; }

    public static Action<UIElement>? Unwired { get; set; }
}

/// <summary>
/// [S-11901] [S-24533] The one look of the links' rows and cards: the item layer's hover fill under the widget's own pointer, its selected fill and
/// the accent pill at the start for a thing picked, and a card's mark for what another widget points at. High contrast is the item layer's own.
/// </summary>
public static class LinkLook
{
    private const string PillTag = "link-pill";

    /// <summary>Light <paramref name="row"/> as <paramref name="light"/>.</summary>
    public static void Row(FrameworkElement row, LinkLight light, ItemRole role = ItemRole.Row)
    {
        ItemFill.Paint(row, role, light switch
        {
            LinkLight.Pointed => ItemState.Hover,
            LinkLight.Picked => ItemState.Selected,
            _ => ItemState.Rest,
        });
        Pill(row, light == LinkLight.Picked);
    }

    /// <summary>
    /// [S-11962] [S-11963] Light the whole card <paramref name="view"/> stands in as <paramref name="light"/>: the card
    /// paints the item layer's fill over its whole box, edge to edge and in its own corners
    /// (<see cref="IWidgetSurface.LightCard"/>), never the view's own background, which stops at the inset the card
    /// gives the view's top and at any margin the view keeps at its foot. [S-24533] One that is what another widget points at is marked
    /// in its place (<see cref="IWidgetSurface.MarkCard"/>). A view not yet in its card is lit as it loads into it.
    /// </summary>
    public static void Card(FrameworkElement view, LinkLight light)
    {
        ArgumentNullException.ThrowIfNull(view);
        Wanted.AddOrUpdate(view, new CardLight(light));
        if (SurfaceOf(view) is { } surface)
        {
            Light(surface, light);
        }
        else if (light != LinkLight.None)
        {
            view.Loaded -= OnCardLoaded;
            view.Loaded += OnCardLoaded;
        }
    }

    /// <summary>
    /// [S-15745] Light the whole card <paramref name="view"/> stands in as the thing a click on it opens, under the pointer
    /// (<see cref="ItemState.Hover"/>), pressed (<see cref="ItemState.Pressed"/>) or not (<see cref="ItemState.Rest"/>): the
    /// same fill over the card's whole box as <see cref="Card"/>'s (<see cref="OpensLight"/>).
    /// </summary>
    public static void Opens(FrameworkElement view, ItemState state)
    {
        ArgumentNullException.ThrowIfNull(view);
        SurfaceOf(view)?.LightCard(state);
    }

    /// <summary>What each view last asked of its card, for one that asked before it stood in it.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FrameworkElement, CardLight> Wanted = [];

    private sealed record CardLight(LinkLight Light);

    private static void Light(IWidgetSurface surface, LinkLight light)
    {
        surface.LightCard(light switch
        {
            LinkLight.Pointed => ItemState.Hover,
            LinkLight.Picked => ItemState.Selected,
            _ => ItemState.Rest,
        });
        surface.MarkCard(light == LinkLight.Meant);
    }

    private static void OnCardLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is not FrameworkElement view)
        {
            return;
        }

        view.Loaded -= OnCardLoaded;
        if (Wanted.TryGetValue(view, out var wanted) && SurfaceOf(view) is { } surface)
        {
            Light(surface, wanted.Light);
        }
    }

    /// <summary>The card (the surface) <paramref name="view"/> stands in, or null while it stands in none.</summary>
    private static IWidgetSurface? SurfaceOf(DependencyObject view)
    {
        for (var at = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(view) ?? (view as FrameworkElement)?.Parent;
             at is not null;
             at = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(at) ?? (at as FrameworkElement)?.Parent)
        {
            if (at is IWidgetSurface surface)
            {
                return surface;
            }
        }

        return null;
    }

    /// <summary>
    /// [S-11901] The accent pill at a picked row's start, centred in its side inset: on a grid (a
    /// <see cref="Themia.Sdk.WinUI.Kit.RowBlock"/>, a cell) or a border holding one; a part of another
    /// shape shows its selected fill alone.
    /// </summary>
    public static void Pill(FrameworkElement row, bool shown)
    {
        var grid = row as Grid ?? (row as Border)?.Child as Grid;
        if (grid is null)
        {
            return;
        }

        var pill = grid.Children.OfType<Border>().FirstOrDefault(b => Equals(b.Tag, PillTag));
        if (pill is null)
        {
            if (!shown)
            {
                return;
            }

            var inset = grid.Padding.Left;
            pill = new Border
            {
                Tag = PillTag,
                Width = FamilyShape.LinkPillWidth,
                Height = FamilyShape.LinkPillHeight,
                CornerRadius = Family.Round(FamilyShape.LinkPillWidth, FamilyShape.LinkPillHeight),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(FamilyShape.LinkPillStart(inset), 0, 0, 0),
                IsHitTestVisible = false,
                Background = Family.Brush(ColourRole.Accent),
            };
            Grid.SetColumnSpan(pill, Math.Max(1, grid.ColumnDefinitions.Count));
            Grid.SetRowSpan(pill, Math.Max(1, grid.RowDefinitions.Count));
            grid.Children.Add(pill);
        }

        pill.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
    }
}
