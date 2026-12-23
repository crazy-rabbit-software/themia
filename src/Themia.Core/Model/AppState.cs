using System.Text.Json.Serialization;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// One widget as one layout places it ([S-19600]): its box, fractional ([S-01]), here; its id, config ([S-13]) and own
/// look are its <see cref="Widget"/>'s, shared by every layout of its view, and every member below forwards to it.
/// </summary>
public sealed partial class WidgetInstance
{
    /// <summary>A widget of its own (filled by the initialiser or the file): an instance no view shares yet.</summary>
    public WidgetInstance() => Widget = new ViewWidget { Id = string.Empty, Config = null! };

    /// <summary>A placement of <paramref name="widget"/>, the shared part of a widget of a view, at no box yet.</summary>
    /// <remarks>Its id and config are <paramref name="widget"/>'s, which the compiler cannot see through the forwards.</remarks>
#pragma warning disable CS8618 // ignore: Id and Config forward to the widget, which holds both (its own members are required)
    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public WidgetInstance(ViewWidget widget)
#pragma warning restore CS8618
    {
        ArgumentNullException.ThrowIfNull(widget);
        Widget = widget;
    }

    /// <summary>[S-19600] The widget this places: what every layout of its view shares. Never null.</summary>
    [JsonIgnore]
    public ViewWidget Widget { get; }

    public required string Id { get => Widget.Id; set => Widget.Id = value; }

    /// <summary>
    /// [S-6908] Which widget this is: its config's id ([S-6903]). Not stored on its own: the config's
    /// discriminator is the kind, so the two cannot disagree.
    /// </summary>
    [JsonIgnore]
    public WidgetId Kind => Config.Kind;

    public double X { get; set; }

    public double Y { get; set; }

    public double W { get; set; }

    public double H { get; set; }

    /// <summary>
    /// [S-6562] This widget's own background ([S-6560]): Default follows the app-wide one
    /// (<see cref="DesignState.Background"/>), Transparent drops the card ([S-32]), a colour is that
    /// colour at its opacity. Set on the selection's page ([S-6520]).
    /// </summary>
    public FillChoice Background { get => Widget.Background; set => Widget.Background = value; }

    /// <summary>
    /// [S-6590] This widget's own background image: a picture file's full path, or null (the default)
    /// for none, which is not written. It covers the card's body behind the content; <see cref="Background"/> then tints it
    /// ([S-6592]). Set on the selection's page ([S-6593]).
    /// </summary>
    public string? BackgroundImage { get => Widget.BackgroundImage; set => Widget.BackgroundImage = value; }

    /// <summary>
    /// [S-6512] This widget's own item background ([S-6560]): Default (the default) follows the
    /// app-wide one (<see cref="DesignState.ItemBackground"/>). Set on the selection's page ([S-6520]).
    /// </summary>
    public FillChoice ItemBackground { get => Widget.ItemBackground; set => Widget.ItemBackground = value; }

    /// <summary>
    /// [S-6540] The colour of the text and glyphs drawn on this widget's items, as <c>#RRGGBB</c>, or
    /// empty (the default) to follow the app-wide one (<see cref="DesignState.ItemTextColor"/>). Apart
    /// from <see cref="ItemBackground"/>: each resolves on its own ([S-6541]). Set on the properties
    /// panel ([S-6544]).
    /// </summary>
    public string ItemTextColor { get => Widget.ItemTextColor; set => Widget.ItemTextColor = value; }

    /// <summary>
    /// [S-6530] This widget's own content scale, a factor (1 is 100 %): 0.5..2 on a 5 % grain
    /// (<see cref="WidgetScale"/>). It multiplies the display's scale ([S-6532]); like it, it magnifies
    /// what is inside the card, never the card's cell.
    /// </summary>
    public double Scale { get => Widget.Scale; set => Widget.Scale = value; }

    /// <summary>
    /// [S-6580] Where this widget's content sits across its card, or null (the default) for where the
    /// kind draws it (<see cref="Themia.Core.Widgets.ContentAlignment.Default"/>), so a widget that was
    /// never given one does not move. Set on the selection's page ([S-6584]); read through
    /// <see cref="Themia.Core.Widgets.ContentAlignment.Shown"/>.
    /// </summary>
    public ContentAlign? Align { get => Widget.Align; set => Widget.Align = value; }

    /// <summary>Never null after a successful load; a missing or mismatched config is repaired to the kind's default.</summary>
    public required WidgetConfig Config { get => Widget.Config; set => Widget.Config = value; }

    [JsonIgnore]
    public FracRect Rect
    {
        get => new(X, Y, W, H);
        set
        {
            X = value.X;
            Y = value.Y;
            W = value.W;
            H = value.H;
        }
    }

    /// <summary>A new widget of <paramref name="pick"/> at <paramref name="rect"/>: [S-16683] a preset's is its kind with the preset applied.</summary>
    public static WidgetInstance Create(WidgetPick pick, FracRect rect) => new()
    {
        Id = Guid.NewGuid().ToString("n"),
        Background = DefaultBackground(pick.Kind),
        Config = pick.CreateConfig(),
        X = rect.X,
        Y = rect.Y,
        W = rect.W,
        H = rect.H,
    };

    /// <summary>
    /// [S-5600] A new widget's background: the app-wide one, or none at all for a kind drawn as a desktop
    /// icon (<see cref="WidgetTraits.StartsTransparent"/>). Only the default: the user can still give it a card.
    /// </summary>
    public static FillChoice DefaultBackground(WidgetId kind)
        => ModuleCatalog.Of(kind).Traits.HasFlag(WidgetTraits.StartsTransparent) ? FillChoice.Transparent() : new();

    /// <summary>A copy under a new id, its config copied too: a paste, a duplicate.</summary>
    public WidgetInstance Clone()
    {
        var copy = new WidgetInstance(Widget.Clone());
        copy.CopyBoxFrom(this);
        return copy;
    }

    /// <summary>
    /// [S-886] Take every stored property of <paramref name="source"/> but its id and its config: the widget's
    /// whole arrangement (its place and size and its own look). The one hand-written copy of a widget:
    /// <see cref="Clone"/>, the undo snapshot and its restore all go through it, and a guard test fails on a stored
    /// property it leaves out.
    /// </summary>
    public void CopyArrangementFrom(WidgetInstance source)
    {
        ArgumentNullException.ThrowIfNull(source);

        CopyBoxFrom(source);
        Widget.CopyLookFrom(source.Widget);
    }

    /// <summary>[S-19600] Take <paramref name="source"/>'s box alone: what a layout holds of a widget.</summary>
    public void CopyBoxFrom(WidgetInstance source)
    {
        ArgumentNullException.ThrowIfNull(source);

        X = source.X;
        Y = source.Y;
        W = source.W;
        H = source.H;
    }

    /// <summary>[S-886] Whether the two are arranged alike: every property <see cref="CopyArrangementFrom"/> copies is equal.</summary>
    public bool SameArrangement(WidgetInstance other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return SameBox(other) && SameLook(other);
    }

    /// <summary>[S-19600] Whether the two stand in the same box.</summary>
    public bool SameBox(WidgetInstance other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return X.Equals(other.X) && Y.Equals(other.Y) && W.Equals(other.W) && H.Equals(other.H);
    }

    /// <summary>
    /// [S-15660] Whether the two have the same own look: everything <see cref="SameArrangement"/> compares but the rect
    /// (a card moved needs no new look).
    /// </summary>
    public bool SameLook(WidgetInstance other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return Widget.SameLook(other.Widget);
    }
}

/// <summary>
/// A named desktop. Views are switched as a whole; each holds its own widgets once (<see cref="Widgets"/>, their shared
/// parts: id, config, look) and places them by its layouts ([S-19600], <see cref="Layouts"/>: one for now), each a box
/// for every widget and their drawing order.
/// </summary>
public sealed partial class ViewState : IJsonOnDeserialized
{
    private readonly List<ViewWidget> _widgets = [];
    private readonly List<Arrangement> _layouts;

    public ViewState() => _layouts = [new Arrangement(this)];

    public required string Id { get; set; }

    public required string Name { get; set; }

    /// <summary>
    /// [S-703] A Segoe Fluent glyph shown for the view in switchers and the view bar, or null for
    /// the name's initials. [S-903] Chosen in the View menu.
    /// </summary>
    public string? Icon { get; set; }

    /// <summary>
    /// [S-3810] The colour the view's icon (or initials) is drawn in, as <c>#RRGGBB</c>, or null for
    /// the theme's text colour. Set with <see cref="ViewOps.SetColor"/>.
    /// </summary>
    public string? Color { get; set; }

    /// <summary>
    /// [S-19600] The view's widgets, each once: what every layout of the view shares of it (its id, config and own look),
    /// in the order they joined the view. Read only: a widget joins and leaves the view through <see cref="Add"/>,
    /// <see cref="Remove"/> and <see cref="RemoveAll"/>. Where a widget stands and what paints over what is a layout's
    /// (<see cref="Layouts"/>, <see cref="Arrangement.Find"/>).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<ViewWidget> Widgets => _widgets;

    /// <summary>
    /// [S-19600] The file's widgets of the view: each once, its id, config and own look, in the order they joined. Set once,
    /// as the file is read; bound to the file's layouts when the read is done (<see cref="Bind"/>).
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("widgets")]
    internal IReadOnlyList<ViewWidget> StoredWidgets { get => _widgets; init => _readWidgets = value; }

    /// <summary>
    /// [S-19600] [S-19620] The file's layouts of the view: each its grid (a screen's or a design's) and a box for every widget,
    /// by id, in whole cells of that grid, in drawing order.
    /// Set once, as the file is read; bound to the file's widgets when the read is done (<see cref="Bind"/>).
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("layouts")]
    internal IReadOnlyList<StoredArrangement> StoredLayouts { get => [.. _layouts.Select(StoredArrangement.Of)]; init => _readLayouts = value; }

    /// <summary>
    /// [S-5525] Which desktop items this view shows: All (the default, left out of the file), Chosen or None.
    /// Set in the view's card on the Views page (<see cref="Desktop.DesktopViews"/> holds the rules).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ViewDesktopIcons DesktopIcons { get; set; }

    /// <summary>
    /// [S-19600] [S-19602] The view's layouts, one per screen size it was edited on (a design alone until a display binds it,
    /// [S-19613]). Each holds a placement of every one of <see cref="Widgets"/>.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<Arrangement> Layouts => _layouts;

    /// <summary>
    /// [S-19600] The view's first saved layout: the one a rule goes by on purpose where no display decides (a widget's page
    /// with no display, a scratch view of one layout a render or check builds). Every other reader asks for the layout a
    /// display shows (the host's <c>ShownArrangement</c>) or goes through every layout.
    /// </summary>
    [JsonIgnore]
    public Arrangement FirstLayout => _layouts[0];

    /// <summary>
    /// [S-889] Take every stored property of <paramref name="source"/> but its id, its widgets and its layouts (the caller
    /// lays those): a guard test fails on a stored property it leaves out.
    /// </summary>
    public void CopyFrom(ViewState source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Name = source.Name;
        Icon = source.Icon;
        Color = source.Color;
        DesktopIcons = source.DesktopIcons;
    }

    /// <summary>The widget <paramref name="id"/> of this view, its shared part, or null. Its box is a layout's (<see cref="Arrangement.Find"/>).</summary>
    public ViewWidget? Find(string? id)
        => string.IsNullOrEmpty(id) ? null : _widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));

    // [S-19600] Membership: the only way a widget joins or leaves the view. Every layout holds every widget, so a widget
    // joins every layout and leaves every layout at once.

    /// <summary>
    /// [S-19606] <paramref name="widget"/>, placed on <paramref name="on"/> (its box there), joins the view: see
    /// <see cref="Add(IReadOnlyList{WidgetInstance}, Arrangement, Func{Arrangement, ArrangementMetrics}, Func{Arrangement, (double X, double Y)?}?)"/>.
    /// </summary>
    public void Add(WidgetInstance widget, Arrangement on, Func<Arrangement, ArrangementMetrics> metricsOf)
    {
        ArgumentNullException.ThrowIfNull(widget);
        Add([widget], on, metricsOf);
    }

    /// <summary>
    /// [S-19600] [S-19606] The widgets of <paramref name="block"/>, placed on <paramref name="on"/> (each its box there, these
    /// very objects), join the view, last in every layout's drawing order, in their order: <paramref name="on"/> takes them
    /// as they are; every other layout a placement of each at the box the spread gives it there (<see cref="LayoutSpread"/>,
    /// the block as one, on the metrics <paramref name="metricsOf"/> gives the layout; at the corner
    /// <paramref name="cornerOf"/> names for it, where it names one). The one way a widget joins a view, so every layout
    /// places every widget; what puts back boxes it knows (an undo, a change taken back, a duplicate, the file's read) builds
    /// the layouts whole instead.
    /// </summary>
    public void Add(IReadOnlyList<WidgetInstance> block, Arrangement on, Func<Arrangement, ArrangementMetrics> metricsOf, Func<Arrangement, (double X, double Y)?>? cornerOf = null)
    {
        ArgumentNullException.ThrowIfNull(block);
        ArgumentNullException.ThrowIfNull(on);
        ArgumentNullException.ThrowIfNull(metricsOf);
        if (!_layouts.Contains(on))
        {
            throw new ArgumentException("a layout that is not one of this view's", nameof(on));
        }

        if (block.Any(w => w is null || _widgets.Contains(w.Widget)) || block.Select(w => w.Widget).Distinct(ReferenceEqualityComparer.Instance).Count() != block.Count)
        {
            throw new ArgumentException("a widget the view holds already, or one twice", nameof(block));
        }

        if (block.Count == 0)
        {
            return;
        }

        // The boxes elsewhere first, each layout as it stood: the block is spread on none of them yet.
        var elsewhere = _layouts.Where(l => !ReferenceEquals(l, on))
            .Select(l => (Layout: l, Boxes: LayoutSpread.Boxes(block, on.Grid, l, metricsOf(l), cornerOf?.Invoke(l))))
            .ToList();

        _widgets.AddRange(block.Select(w => w.Widget));
        foreach (var widget in block)
        {
            on.Place(widget);
        }

        foreach (var (layout, boxes) in elsewhere)
        {
            for (var i = 0; i < block.Count; i++)
            {
                layout.Place(new WidgetInstance(block[i].Widget) { Rect = boxes[i] });
            }
        }
    }

    /// <summary>
    /// [S-19610] <paramref name="widget"/>, placed on <paramref name="on"/> (its box there, this very object), joins the view,
    /// last in every layout's drawing order; every other layout places it at the box <paramref name="boxOn"/> gives it there
    /// (a desktop icon's: the arrival rule on that layout's grid, <see cref="Desktop.DesktopArrivals"/>). The one add whose
    /// caller names every layout's box; the block spread (<see cref="Add(IReadOnlyList{WidgetInstance}, Arrangement, Func{Arrangement, ArrangementMetrics}, Func{Arrangement, (double X, double Y)?}?)"/>)
    /// is every other widget's.
    /// </summary>
    public void Add(WidgetInstance widget, Arrangement on, Func<Arrangement, FracRect> boxOn)
    {
        ArgumentNullException.ThrowIfNull(widget);
        ArgumentNullException.ThrowIfNull(on);
        ArgumentNullException.ThrowIfNull(boxOn);
        if (!_layouts.Contains(on))
        {
            throw new ArgumentException("a layout that is not one of this view's", nameof(on));
        }

        if (_widgets.Contains(widget.Widget))
        {
            throw new ArgumentException("a widget the view holds already", nameof(widget));
        }

        var elsewhere = _layouts.Where(l => !ReferenceEquals(l, on)).Select(l => (Layout: l, Box: boxOn(l))).ToList();
        _widgets.Add(widget.Widget);
        on.Place(widget);
        foreach (var (layout, box) in elsewhere)
        {
            layout.Place(new WidgetInstance(widget.Widget) { Rect = box });
        }
    }

    /// <summary>[S-19600] Widget <paramref name="id"/> leaves the view, out of every layout. False when the view has none.</summary>
    public bool Remove(string id) => RemoveAll(w => string.Equals(w.Id, id, StringComparison.Ordinal)) > 0;

    /// <summary>[S-19600] Every widget that matches leaves the view, out of every layout; how many went.</summary>
    public int RemoveAll(Predicate<ViewWidget> match)
    {
        ArgumentNullException.ThrowIfNull(match);

        var gone = new HashSet<ViewWidget>(_widgets.Where(w => match(w)), ReferenceEqualityComparer.Instance);
        if (gone.Count == 0)
        {
            return 0;
        }

        _widgets.RemoveAll(gone.Contains);
        foreach (var layout in _layouts)
        {
            layout.Take(gone);
        }

        return gone.Count;
    }

    /// <summary>
    /// [S-19604] Take <paramref name="layout"/>, made for this view, as one of its layouts: a preview saved by its first edit
    /// (<see cref="LayoutPreviews.Adopt"/>), placing every widget of the view already.
    /// </summary>
    internal void AddLayout(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!ReferenceEquals(layout.View, this))
        {
            throw new ArgumentException("a layout made for another view", nameof(layout));
        }

        _layouts.Add(layout);
    }

    /// <summary>
    /// [S-19611] <paramref name="layout"/> leaves the view: the user's Delete on the Views page (<see cref="LayoutCommands.Delete"/>),
    /// its one caller; a view keeps at least one layout. An undo, a change taken back and the file's read build the layouts
    /// whole instead (<see cref="Arrange"/>). A layout is never removed by anything else.
    /// </summary>
    internal void RemoveLayout(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (_layouts.Count <= 1)
        {
            throw new InvalidOperationException($"view '{Id}' keeps at least one layout");
        }

        if (!_layouts.Remove(layout))
        {
            throw new ArgumentException("a layout that is not one of this view's", nameof(layout));
        }
    }

    /// <summary>
    /// [S-884] [S-889] Make the view hold exactly <paramref name="widgets"/>, in that order, placed by exactly
    /// <paramref name="layouts"/> (this view's, each already holding its placements): what an undo and a change taken back
    /// put back, the objects they reuse included. The caller hands a whole arrangement; <see cref="CheckInvariants"/> says
    /// when it is not.
    /// </summary>
    internal void Arrange(IReadOnlyList<ViewWidget> widgets, IReadOnlyList<Arrangement> layouts)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        ArgumentNullException.ThrowIfNull(layouts);
        if (layouts.Count == 0)
        {
            throw new ArgumentException("a view holds at least one layout", nameof(layouts));
        }

        if (layouts.FirstOrDefault(l => !ReferenceEquals(l.View, this)) is not null)
        {
            throw new ArgumentException("a layout made for another view", nameof(layouts));
        }

        _widgets.Clear();
        _widgets.AddRange(widgets);
        _layouts.Clear();
        _layouts.AddRange(layouts);
    }

    /// <summary>
    /// A new empty view named <paramref name="name"/>: [S-19620] its one layout of <paramref name="grid"/>, the grid of the
    /// display it is made for; with none named, a design (<see cref="Arrangement.DesignGrid"/>) the first display that shows
    /// it binds.
    /// </summary>
    public static ViewState Create(string name, GridSpace? grid = null)
    {
        var view = new ViewState
        {
            Id = Guid.NewGuid().ToString("n"),
            Name = name,
        };

        if (grid is { } g)
        {
            view.FirstLayout.Bind(g);
        }

        return view;
    }

    /// <summary>
    /// [S-19600] What is wrong with how this view's layouts hold its widgets, one line each; empty when nothing is. The
    /// view holds each of its widgets once, and every layout holds every one of them exactly once (no widget twice, none
    /// missing) and no instance whose shared part is not one of them. The host checks it after every change in a Debug
    /// build.
    /// </summary>
    public IReadOnlyList<string> CheckInvariants()
    {
        var problems = new List<string>();
        if (_layouts.Count == 0)
        {
            problems.Add($"view '{Id}' has no layout");
            return problems;
        }

        var widgets = new HashSet<ViewWidget>(ReferenceEqualityComparer.Instance);
        foreach (var widget in _widgets)
        {
            if (widget is null)
            {
                problems.Add($"view '{Id}' holds a null widget");
            }
            else if (!widgets.Add(widget))
            {
                problems.Add($"view '{Id}' holds widget '{widget.Id}' more than once");
            }
        }

        for (var l = 0; l < _layouts.Count; l++)
        {
            var layout = _layouts[l];
            if (!ReferenceEquals(layout.View, this))
            {
                problems.Add($"view '{Id}': layout {l} is another view's");
            }

            var placed = new HashSet<ViewWidget>(ReferenceEqualityComparer.Instance);
            foreach (var instance in layout.Widgets)
            {
                if (instance is null)
                {
                    problems.Add($"view '{Id}': layout {l} holds a null instance");
                    continue;
                }

                if (!widgets.Contains(instance.Widget))
                {
                    problems.Add($"view '{Id}': layout {l} holds an instance of widget '{instance.Id}' whose shared part is not the view's");
                }
                else if (!placed.Add(instance.Widget))
                {
                    problems.Add($"view '{Id}': layout {l} holds widget '{instance.Id}' more than once");
                }
            }

            foreach (var missing in _widgets.Where(w => w is not null && !placed.Contains(w)))
            {
                problems.Add($"view '{Id}': layout {l} misses widget '{missing.Id}'");
            }
        }

        return problems;
    }
}

/// <summary>
/// Global look-and-feel, mirroring the original app's design options minus anything tied to an
/// account. Colours are hex strings; <b>empty means "use the theme's own"</b>, which is what lets a
/// user override one colour without pinning all the others.
/// </summary>
public sealed partial class DesignState
{
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>A font-family preset, or the name of any installed family.</summary>
    public string FontFamily { get; set; } = "system";

    /// <summary>Multiplies the computed font sizes.</summary>
    public double FontScale { get; set; } = 1.0;

    /// <summary>
    /// Corner radius of a widget card, in device-independent pixels. [S-6482] 8: Windows' own radius
    /// for a top-level surface, the same as Themia's menus (<c>ShellMetrics.OverlayRadius</c>).
    /// </summary>
    public double CornerRadiusPx { get; set; } = DefaultCornerRadiusPx;

    /// <summary>[S-6482] The default card corner radius.</summary>
    public const double DefaultCornerRadiusPx = 8;

    /// <summary>
    /// [S-823] [S-6560] The app-wide widget background: Default is Themia's neutral translucent card
    /// for the theme ([S-2100]), Transparent no card at all, a colour exactly that colour at its opacity.
    /// </summary>
    public FillChoice Background { get; set; } = new();

    /// <summary>
    /// [S-2110] Blur behind widgets: the display's wallpaper, blurred, under every card whose fill is
    /// translucent. On by default; a preset owns it.
    /// </summary>
    public bool BlurBehind { get; set; } = true;

    /// <summary>[S-2123] What the cards are made of: a solid fill, or Liquid glass. A style owns it; left out of the file while Solid.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public CardMaterial Material { get; set; } = CardMaterial.Solid;

    /// <summary>
    /// [S-2130] The look tokens past the fill, border and font: the frost, the glass, the text levels and type, the
    /// items' surfaces, the rows' dividers and the rendering mode (<see cref="LookTokens"/>). A style owns them.
    /// Stored as <see cref="StoredTokens"/>: left out of the file while they are a fresh set's.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public LookTokens Tokens { get; set; } = new();

    /// <summary>[S-2130] <see cref="Tokens"/> as the file holds them: null (left out) while they are a fresh set's, as <see cref="Material"/> is while Solid.</summary>
    [System.Text.Json.Serialization.JsonInclude]
    [System.Text.Json.Serialization.JsonPropertyName("tokens")]
    internal LookTokens? StoredTokens
    {
        get => Tokens is null || Tokens.SameAs(new LookTokens()) ? null : Tokens;
        set => Tokens = value ?? new LookTokens();
    }

    /// <summary>
    /// [S-6510] The app-wide item background ([S-6560]): what the items inside every card are filled
    /// with, apart from the card's own fill. Default keeps each item's Fluent fill.
    /// </summary>
    public FillChoice ItemBackground { get; set; } = new();

    /// <summary>
    /// [S-6540] The app-wide colour of the text and glyphs drawn on items, as <c>#RRGGBB</c>. Empty (the
    /// default) keeps the theme's text colours.
    /// </summary>
    public string ItemTextColor { get; set; } = string.Empty;

    /// <summary>Accent override, as <c>#RRGGBB</c>. Empty follows the Windows accent colour.</summary>
    public string PrimaryColor { get; set; } = string.Empty;

    public WidgetBorderStyle BorderStyle { get; set; } = WidgetBorderStyle.Solid;

    /// <summary>Border thickness in device-independent pixels, 0 to 8.</summary>
    public double BorderWidthPx { get; set; } = 1;

    /// <summary>Border colour, as <c>#RRGGBB</c>. Empty uses the theme's card stroke.</summary>
    public string BorderColor { get; set; } = string.Empty;

    public double BorderOpacity { get; set; } = 1.0;

    /// <summary>The one-shot animation widgets play when a view appears.</summary>
    public IntroAnimation IntroAnimation { get; set; } = IntroAnimation.Scale;

    /// <summary>Duration of that animation, in milliseconds.</summary>
    public double IntroAnimationMs { get; set; } = 500;

    /// <summary>[S-704] The animation widgets play when the user switches views.</summary>
    public IntroAnimation TransitionAnimation { get; set; } = IntroAnimation.Scale;

    public double TransitionAnimationMs { get; set; } = 500;

    /// <summary>[S-704] The animation replayed when the session is unlocked. None turns the replay off.</summary>
    public IntroAnimation UnlockAnimation { get; set; } = IntroAnimation.Scale;

    public double UnlockAnimationMs { get; set; } = 500;

    /// <summary>
    /// [S-6334] Smooth graphs (WR-72): a live history glides from one reading to the next instead of stepping; off by
    /// default ([S-6330]). The user's own choice, never a style preset's.
    /// </summary>
    public bool SmoothGraphs { get; set; }

    public DesignState Clone() => new()
    {
        Theme = Theme,
        FontFamily = FontFamily,
        FontScale = FontScale,
        CornerRadiusPx = CornerRadiusPx,
        Background = Background.Clone(),
        BlurBehind = BlurBehind,
        Material = Material,
        Tokens = Tokens.Clone(),
        ItemBackground = ItemBackground.Clone(),
        ItemTextColor = ItemTextColor,
        PrimaryColor = PrimaryColor,
        BorderStyle = BorderStyle,
        BorderWidthPx = BorderWidthPx,
        BorderColor = BorderColor,
        BorderOpacity = BorderOpacity,
        IntroAnimation = IntroAnimation,
        IntroAnimationMs = IntroAnimationMs,
        TransitionAnimation = TransitionAnimation,
        TransitionAnimationMs = TransitionAnimationMs,
        UnlockAnimation = UnlockAnimation,
        UnlockAnimationMs = UnlockAnimationMs,
        SmoothGraphs = SmoothGraphs,
    };
}

/// <summary>
/// The whole persisted document. <see cref="SchemaVersion"/> is the load-time trust boundary: a
/// document from the future is refused rather than half-read.
/// </summary>
public sealed class AppState
{
    /// <summary>Bumped whenever the shape changes. Only this version is read; there is no upgrade path.</summary>
    public const int CurrentSchemaVersion = 3;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public List<ViewState> Views { get; set; } = [];

    public string? ActiveViewId { get; set; }

    /// <summary>Per-monitor view assignment: monitor stable id to view id. Missing means "use the active view".</summary>
    public Dictionary<string, string> MonitorViews { get; set; } = [];

    public DesignState Design { get; set; } = new();

    /// <summary>[S-702] How the app behaves: language, game mode, network guard, developer switches.</summary>
    public AppPreferences Preferences { get; set; } = new();

    /// <summary>
    /// [S-705] The view a display shows the first time it is seen, or null for the active view.
    /// Repaired to null when the view is deleted.
    /// </summary>
    public string? DefaultViewForNewDisplays { get; set; }

    /// <summary>[S-705] Displays the user turned Themia off on, keyed like <see cref="MonitorViews"/>. No surface is built there.</summary>
    public List<string> DisabledMonitors { get; set; } = [];

    /// <summary>
    /// [S-705] Per-display widget scale, keyed like <see cref="MonitorViews"/>, as a factor from 0.5 to 2. Missing means 1, so
    /// only displays the user changed are stored.
    /// </summary>
    public Dictionary<string, double> MonitorScales { get; set; } = [];

    /// <summary>
    /// [S-906] Per-display view bar settings, keyed like <see cref="MonitorViews"/>. Missing means the
    /// defaults (<see cref="ViewBarRules.For"/>), so only displays the user changed are stored.
    /// </summary>
    public Dictionary<string, ViewBarSettings> ViewBars { get; set; } = [];

    /// <summary>[S-5522] The desktop layer's memory: the desktop items the reconcile has seen.</summary>
    public DesktopState Desktop { get; set; } = new();

    /// <summary>
    /// [S-893] A fresh profile: the maker's own Home and Work views, so switching views is
    /// discoverable from the start and the desktop looks lived-in (<see cref="FirstRunDesktop"/>, the
    /// seed as data). Nothing in it is anyone's data: the weather waits for a place, calendar and
    /// tasks for an account ([S-1860]), the note is made on first show, and every id is new on each
    /// call.
    /// </summary>
    public static AppState CreateDefault()
    {
        var home = FirstRunDesktop.View(Str.Shell_View_HomeName.Text(), FirstRunDesktop.Home);
        var work = FirstRunDesktop.View(Str.Shell_View_WorkName.Text(), FirstRunDesktop.Work);
        return new AppState
        {
            Views = [home, work],
            ActiveViewId = home.Id,
        };
    }

    /// <summary>
    /// [S-498] Make this state <paramref name="source"/>'s, in place, so everything holding the live state sees it:
    /// every stored property taken over (by reference: <paramref name="source"/> is given up). The one hand-written
    /// copy of the whole state; a guard test fails on a stored property it leaves out.
    /// </summary>
    public void CopyFrom(AppState source)
    {
        ArgumentNullException.ThrowIfNull(source);

        SchemaVersion = source.SchemaVersion;
        Views = source.Views;
        ActiveViewId = source.ActiveViewId;
        MonitorViews = source.MonitorViews;
        Design = source.Design;
        Preferences = source.Preferences;
        DefaultViewForNewDisplays = source.DefaultViewForNewDisplays;
        DisabledMonitors = source.DisabledMonitors;
        MonitorScales = source.MonitorScales;
        ViewBars = source.ViewBars;
        Desktop = source.Desktop;
    }

    public ViewState? FindView(string? id)
        => id is null ? null : Views.FirstOrDefault(v => v.Id == id);

    /// <summary>The active view, repairing a dangling or missing id to the first view.</summary>
    public ViewState ActiveView()
    {
        var found = FindView(ActiveViewId);
        if (found is not null)
        {
            return found;
        }

        if (Views.Count == 0)
        {
            var seeded = ViewState.Create(Str.Shell_View_DefaultName.Text());
            Views.Add(seeded);
        }

        ActiveViewId = Views[0].Id;
        return Views[0];
    }

    /// <summary>The view a given monitor shows, falling back to the active view.</summary>
    public ViewState ViewForMonitor(string monitorId)
    {
        if (MonitorViews.TryGetValue(monitorId, out var viewId))
        {
            var view = FindView(viewId);
            if (view is not null)
            {
                return view;
            }

            // Dangling assignment (the view was deleted): drop it rather than keep resolving it.
            MonitorViews.Remove(monitorId);
        }

        return ActiveView();
    }

    /// <summary>
    /// [S-19] Show a view on one display. Returns false, changing nothing, when the view does not exist.
    /// <para>
    /// The display's own assignment is what is changed, not just the active view. Every display is
    /// given an assignment at startup ([S-18]), and an assignment always wins over the active view,
    /// so switching only the active view — which is what switching did — changed nothing on screen.
    /// The active view follows too, so a display that has no assignment of its own, such as one
    /// plugged in later, starts on the view the user last chose.
    /// </para>
    /// </summary>
    public bool ShowViewOn(string monitorId, string viewId)
    {
        ArgumentNullException.ThrowIfNull(monitorId);

        if (FindView(viewId) is null)
        {
            return false;
        }

        MonitorViews[monitorId] = viewId;
        ActiveViewId = viewId;
        return true;
    }
}
