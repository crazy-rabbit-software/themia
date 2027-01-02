using System.Text.Json.Serialization;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// One widget as one layout places it ([S-19600]): its box, fractional ([S-01]), here; its id, config ([S-13]) and own
/// look are its <see cref="Widget"/>'s, shared by its arrangement and every one scaled from it, and every member below forwards to it.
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

    /// <summary>[S-19600] The widget this places: what its view's arrangement and every one scaled from it share. Never null.</summary>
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

    /// <summary>[S-24839] How much of the background image shows, 0.1 to 1 (the default: all of it); the card shows through the rest. Set on the selection's page.</summary>
    public double BackgroundImageOpacity { get => Widget.BackgroundImageOpacity; set => Widget.BackgroundImageOpacity = value; }

    /// <summary>
    /// [S-6512] This widget's own item background ([S-6560]): Default (the default) follows the
    /// app-wide one (<see cref="DesignState.ItemBackground"/>). Set on the selection's page ([S-6520]).
    /// </summary>
    public FillChoice ItemBackground { get => Widget.ItemBackground; set => Widget.ItemBackground = value; }

    /// <summary>
    /// [S-6540] The colour of the text and glyphs drawn on this widget's items, as <c>#RRGGBB</c>, or
    /// empty (the default) to follow the app-wide one (<see cref="DesignState.ItemTextColours"/>). Apart
    /// from <see cref="ItemBackground"/>: each resolves on its own ([S-6541]). Set on the properties
    /// panel ([S-6544]).
    /// </summary>
    public ColourPair ItemTextColours { get => Widget.ItemTextColours; set => Widget.ItemTextColours = value; }

    /// <summary>
    /// [S-25016] The tone this widget's file icons are drawn in: Default follows the app-wide one, Transparent is none (their own colours), a
    /// colour that tone, its opacity how strongly. A fence's reaches the icons it holds.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public FillChoice IconTint { get => Widget.IconTint; set => Widget.IconTint = value; }

    /// <summary>[S-25020] The user excepted this widget: it stays whole where the others fade unused. A fence's holds for its icons.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool NeverFades { get => Widget.NeverFades; set => Widget.NeverFades = value; }

    /// <summary>[S-25025] The font of its title bar's title; empty: the card's.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string TitleFont { get => Widget.TitleFont; set => Widget.TitleFont = value; }

    /// <summary>[S-25026] The colour of that title, or none for the theme's.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ColourPair TitleColours { get => Widget.TitleColours; set => Widget.TitleColours = value; }

    /// <summary>[S-25027] The title bar shows its buttons only while the widget is used.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool TitleButtonsOnHover { get => Widget.TitleButtonsOnHover; set => Widget.TitleButtonsOnHover = value; }

    /// <summary>
    /// [S-24916] The colours this widget alone draws its own parts in (its graph, its levels), by the slots its kind has
    /// (<see cref="WidgetDescriptor.Colours"/>); a slot not in it follows the theme and the accent. Set on the selection's page.
    /// </summary>
    [JsonIgnore]
    public WidgetColours Colours { get => Widget.Colours; set => Widget.Colours = value; }

    /// <summary>[S-24916] <see cref="Colours"/> as the file has it: not written while none is set.</summary>
    [JsonInclude]
    [JsonPropertyName("colours")]
    internal WidgetColours? StoredColours { get => Colours.IsSet ? Colours : null; set => Colours = value ?? WidgetColours.None; }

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
/// parts: id, config, look) and places them by its one arrangement ([S-20890], <see cref="Design"/>): a box for every
/// widget and their drawing order.
/// </summary>
public sealed partial class ViewState : IJsonOnDeserialized
{
    private readonly List<ViewWidget> _widgets = [];
    private Arrangement? _working;

    public ViewState() => Design = new Arrangement(this);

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
    /// [S-19600] The view's widgets, each once: what is its own wherever it stands (its id, config and own look),
    /// in the order they joined the view. Read only: a widget joins and leaves the view through <see cref="Add"/>,
    /// <see cref="Remove"/> and <see cref="RemoveAll"/>. Where a widget stands and what paints over what is the
    /// arrangement's (<see cref="Arrangement"/>, <see cref="Model.Arrangement.Find"/>).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<ViewWidget> Widgets => _widgets;

    /// <summary>
    /// [S-19600] The file's widgets of the view: each once, its id, config and own look, in the order they joined. Set once,
    /// as the file is read; bound to the file's arrangement when the read is done (<see cref="Bind"/>).
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("widgets")]
    internal IReadOnlyList<ViewWidget> StoredWidgets { get => _widgets; init => _readWidgets = value; }

    /// <summary>
    /// [S-20890] The file's arrangement of the view: its grid and a box for every widget, by id, in whole cells of that grid,
    /// in drawing order. Set once, as the file is read; bound to the file's widgets when the read is done (<see cref="Bind"/>).
    /// </summary>
    [JsonInclude]
    [JsonPropertyName("arrangement")]
    internal StoredArrangement? StoredDesign { get => StoredArrangement.Of(Design); init => _readDesign = value; }

    /// <summary>
    /// [S-24430] The size of this view's desktop icons ([S-5593]): Medium by default, as Explorer's (left out of the file). Set
    /// while the view is in sight by the desktop's own menu or Ctrl + wheel, or in the view's card on the Views page.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public DesktopIconSize IconSize { get; set; }

    /// <summary>[S-24430] How this view's desktop icons lay out their names ([S-13970]): the text below by default, as Explorer's; set where the size is.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public DesktopIconLayout IconLayout { get; set; }

    /// <summary>[S-24430] The look this view's free desktop icons are drawn and laid in: its icon size and icon layout.</summary>
    [JsonIgnore]
    public DesktopLook IconLook
    {
        get => new(IconSize, IconLayout);
        set => (IconSize, IconLayout) = (value.Size, value.Layout);
    }

    /// <summary>[S-25100] Whether this view's free icons stand in the cells of an icon grid; off by default (left out of the file). Set where the size is.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AlignIcons { get; set; }

    /// <summary>[S-25101] The space that grid keeps between the icons; kept while it is off.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Desktop.IconSpacing IconSpacing { get; set; }

    /// <summary>[S-25102] Whether that grid's first column is the rightmost, as the language was when it was switched on.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool IconsFromRight { get; set; }

    /// <summary>[S-25100] This view's icon grid.</summary>
    [JsonIgnore]
    public Desktop.IconGrid IconGrid
    {
        get => new(AlignIcons, IconSpacing, IconsFromRight);
        set => (AlignIcons, IconSpacing, IconsFromRight) = (value.On, value.Spacing, value.FromRight);
    }

    /// <summary>[S-24431] What this view's free icons are laid by: their look and their grid.</summary>
    [JsonIgnore]
    public Desktop.IconLaw IconLaw
    {
        get => new(IconLook, IconGrid);
        set => (IconLook, IconGrid) = (value.Look, value.Grid);
    }

    /// <summary>
    /// [S-24433] The picture this view stands on, a file's full path; null, the default (left out of the file), for the desktop
    /// background Windows shows. Set through <see cref="ViewOps.SetBackgroundImage"/>, brought inside the widgets' own rule on load
    /// (<see cref="Widgets.BackgroundImage"/>).
    /// </summary>
    public string? BackgroundImage { get; set; }

    /// <summary>
    /// [S-24431] The look and the grid the free icons' boxes were last laid by, or null where the boxes came with them (a file, an undo): what
    /// tells a change of them from a view that was made so (<see cref="Desktop.DesktopViews.FollowLook"/>). Never stored.
    /// </summary>
    [JsonIgnore]
    internal Desktop.IconLaw? LaidIn { get; private set; }

    /// <summary>[S-25104] Where the icons stood before their size or spacing changed, while they stand where that put them: what going back gives. Never stored.</summary>
    [JsonIgnore]
    internal Desktop.IconsBefore? Before { get; private set; }

    /// <summary>[S-24431] The free icons are laid by the view's law now, from where <paramref name="before"/> has them.</summary>
    internal void Laid(Desktop.IconsBefore? before = null) => (LaidIn, Before) = (IconLaw, before);

    /// <summary>[S-24431] The boxes came with the law: nothing is known of how they were laid.</summary>
    internal void CameLaid() => (LaidIn, Before) = (null, null);

    /// <summary>
    /// [S-20890] The view's stored arrangement: every one of <see cref="Widgets"/> placed, on the grid it was made on. What the
    /// file, the undo history and a copy of the view hold.
    /// </summary>
    [JsonIgnore]
    public Arrangement Design { get; }

    /// <summary>
    /// [S-20895] The arrangement a change works on: <see cref="Design"/>, or, while a change edits the view as a display of
    /// another grid shows it, that scaled one (<see cref="ScaledArrangements"/>, which writes it back into the design before
    /// the change is over). Outside a change it is the design.
    /// </summary>
    [JsonIgnore]
    public Arrangement Arrangement => _working ?? Design;

    /// <summary>[S-20895] Work on <paramref name="scaled"/>, this view as a display shows it, until <see cref="Rest"/>.</summary>
    internal void WorkOn(Arrangement scaled)
    {
        ArgumentNullException.ThrowIfNull(scaled);
        if (!ReferenceEquals(scaled.View, this))
        {
            throw new ArgumentException("an arrangement of another view", nameof(scaled));
        }

        _working = ReferenceEquals(scaled, Design) ? null : scaled;
    }

    /// <summary>[S-20895] Work on the design again.</summary>
    internal void Rest() => _working = null;

    /// <summary>
    /// [S-889] Take every stored property of <paramref name="source"/> but its id, its widgets and its arrangement (the caller
    /// lays those): a guard test fails on a stored property it leaves out.
    /// </summary>
    public void CopyFrom(ViewState source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Name = source.Name;
        Icon = source.Icon;
        Color = source.Color;
        IconSize = source.IconSize;
        IconLayout = source.IconLayout;
        IconGrid = source.IconGrid;
        BackgroundImage = source.BackgroundImage;
        CameLaid();
    }

    /// <summary>The widget <paramref name="id"/> of this view, its shared part, or null. Its box is the arrangement's (<see cref="Model.Arrangement.Find"/>).</summary>
    public ViewWidget? Find(string? id)
        => string.IsNullOrEmpty(id) ? null : _widgets.Find(w => string.Equals(w.Id, id, StringComparison.Ordinal));

    // [S-19600] Membership: the only way a widget joins or leaves the view, its placement with it.

    /// <summary>[S-19600] <paramref name="widget"/>, placed on <see cref="Arrangement"/> (its box there, this very object), joins the view, last in the drawing order.</summary>
    public void Add(WidgetInstance widget)
    {
        ArgumentNullException.ThrowIfNull(widget);
        if (_widgets.Contains(widget.Widget))
        {
            throw new ArgumentException("a widget the view holds already", nameof(widget));
        }

        _widgets.Add(widget.Widget);
        Arrangement.Place(widget);
    }

    /// <summary>[S-19600] Each of <paramref name="widgets"/> joins the view, in order (<see cref="Add"/>).</summary>
    public void AddRange(IEnumerable<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        foreach (var widget in widgets)
        {
            Add(widget);
        }
    }

    /// <summary>[S-19600] Widget <paramref name="id"/> leaves the view. False when the view has none.</summary>
    public bool Remove(string id) => RemoveAll(w => string.Equals(w.Id, id, StringComparison.Ordinal)) > 0;

    /// <summary>[S-19600] Every widget that matches leaves the view; how many went.</summary>
    public int RemoveAll(Predicate<ViewWidget> match)
    {
        ArgumentNullException.ThrowIfNull(match);

        var gone = new HashSet<ViewWidget>(_widgets.Where(w => match(w)), ReferenceEqualityComparer.Instance);
        if (gone.Count == 0)
        {
            return 0;
        }

        _widgets.RemoveAll(gone.Contains);
        Design.Take(gone);
        _working?.Take(gone);
        return gone.Count;
    }

    /// <summary>
    /// [S-884] [S-889] Make the view hold exactly <paramref name="widgets"/>, in that order; the caller gives the design their
    /// placements (<see cref="Model.Arrangement.Hold"/>): what an undo, a change taken back, a duplicate and the file's read
    /// put together whole. <see cref="CheckInvariants"/> says when it is not.
    /// </summary>
    internal void Arrange(IReadOnlyList<ViewWidget> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        _widgets.Clear();
        _widgets.AddRange(widgets);
    }

    /// <summary>
    /// A new empty view named <paramref name="name"/>, made on <paramref name="grid"/> (the display's it is made for; none
    /// named, <see cref="Model.Arrangement.DesignGrid"/>), <paramref name="area"/> of it visible.
    /// </summary>
    public static ViewState Create(string name, GridSpace? grid = null, GridSpace? area = null)
    {
        var view = new ViewState
        {
            Id = Guid.NewGuid().ToString("n"),
            Name = name,
        };

        if (grid is { } made)
        {
            view.Design.MadeOn(made, area);
        }

        return view;
    }

    /// <summary>
    /// [S-19600] What is wrong with how this view's arrangement holds its widgets, one line each; empty when nothing is. The
    /// view holds each of its widgets once, and its arrangement every one of them exactly once (no widget twice, none
    /// missing) and no instance whose shared part is not one of them. The host checks it after every change in a Debug
    /// build.
    /// </summary>
    public IReadOnlyList<string> CheckInvariants()
    {
        var problems = new List<string>();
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

        if (_working is not null)
        {
            problems.Add($"view '{Id}' still works on a scaled arrangement");
        }

        var placed = new HashSet<ViewWidget>(ReferenceEqualityComparer.Instance);
        foreach (var instance in Design.Widgets)
        {
            if (instance is null)
            {
                problems.Add($"view '{Id}': the arrangement holds a null instance");
            }
            else if (!widgets.Contains(instance.Widget))
            {
                problems.Add($"view '{Id}': the arrangement holds an instance of widget '{instance.Id}' whose shared part is not the view's");
            }
            else if (!placed.Add(instance.Widget))
            {
                problems.Add($"view '{Id}': the arrangement holds widget '{instance.Id}' more than once");
            }
        }

        foreach (var missing in _widgets.Where(w => w is not null && !placed.Contains(w)))
        {
            problems.Add($"view '{Id}': the arrangement misses widget '{missing.Id}'");
        }

        return problems;
    }
}

/// <summary>
/// Global look-and-feel, mirroring the original app's design options minus anything tied to an
/// account. A colour is a light and a dark one (<see cref="ColourPair"/>, [S-24340]); <b>not set means "use the theme's
/// own"</b>, which is what lets a user override one colour without pinning all the others.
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
    /// [S-6540] The app-wide colours of the text and glyphs drawn on items. None (the default) keeps the
    /// theme's text colours.
    /// </summary>
    public ColourPair ItemTextColours { get; set; } = ColourPair.None;

    /// <summary>
    /// [S-25015] The one tone every file icon is drawn in, its opacity how strongly; Default (and Transparent) is off: each icon keeps its
    /// own colours. The user's own choice, never a style preset's.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public FillChoice IconTint { get; set; } = new();

    /// <summary>[S-25015] <see cref="IconTint"/> as the file holds it: left out while it is off.</summary>
    [System.Text.Json.Serialization.JsonInclude]
    [System.Text.Json.Serialization.JsonPropertyName("iconTint")]
    internal FillChoice? StoredIconTint
    {
        get => IconTint is null || IconTint.Kind == FillKind.Default ? null : IconTint;
        set => IconTint = value ?? new FillChoice();
    }

    /// <summary>Accent override. None follows the Windows accent colour.</summary>
    public ColourPair AccentColours { get; set; } = ColourPair.None;

    public WidgetBorderStyle BorderStyle { get; set; } = WidgetBorderStyle.Solid;

    /// <summary>Border thickness in device-independent pixels, 0 to 8.</summary>
    public double BorderWidthPx { get; set; } = 1;

    /// <summary>Border colours. None uses the theme's card stroke.</summary>
    public ColourPair BorderColours { get; set; } = ColourPair.None;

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

    /// <summary>
    /// [S-24264] Whether anything of Themia moves; off, nothing does, whatever the other motion settings say. The user's own choice,
    /// never a style preset's.
    /// </summary>
    public bool Animations { get; set; } = true;

    /// <summary>[S-25019] Whether widgets fade while nobody uses them; off by default. The user's own choice, never a style preset's.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool FadeUnused { get; set; }

    /// <summary>[S-25022] How long unused until they do, in seconds (<see cref="DesignNumbers.FadeAfter"/>).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double FadeAfterSeconds { get; set; } = DesignNumbers.FadeAfter.Default;

    /// <summary>[S-25022] How much of a faded one is still seen (<see cref="DesignNumbers.FadeStrength"/>).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double FadeStrength { get; set; } = DesignNumbers.FadeStrength.Default;

    /// <summary>[S-25022] <see cref="FadeAfterSeconds"/> as the file holds it: left out while it is the default.</summary>
    [System.Text.Json.Serialization.JsonInclude]
    [System.Text.Json.Serialization.JsonPropertyName("fadeAfterSeconds")]
    internal double? StoredFadeAfter
    {
        get => FadeAfterSeconds.Equals(DesignNumbers.FadeAfter.Default) ? null : FadeAfterSeconds;
        set => FadeAfterSeconds = value ?? DesignNumbers.FadeAfter.Default;
    }

    /// <summary>[S-25022] <see cref="FadeStrength"/> as the file holds it: left out while it is the default.</summary>
    [System.Text.Json.Serialization.JsonInclude]
    [System.Text.Json.Serialization.JsonPropertyName("fadeStrength")]
    internal double? StoredFadeStrength
    {
        get => FadeStrength.Equals(DesignNumbers.FadeStrength.Default) ? null : FadeStrength;
        set => FadeStrength = value ?? DesignNumbers.FadeStrength.Default;
    }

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
        ItemTextColours = ItemTextColours,
        IconTint = IconTint.Clone(),
        AccentColours = AccentColours,
        BorderStyle = BorderStyle,
        BorderWidthPx = BorderWidthPx,
        BorderColours = BorderColours,
        BorderOpacity = BorderOpacity,
        IntroAnimation = IntroAnimation,
        IntroAnimationMs = IntroAnimationMs,
        TransitionAnimation = TransitionAnimation,
        TransitionAnimationMs = TransitionAnimationMs,
        UnlockAnimation = UnlockAnimation,
        UnlockAnimationMs = UnlockAnimationMs,
        SmoothGraphs = SmoothGraphs,
        Animations = Animations,
        FadeUnused = FadeUnused,
        FadeAfterSeconds = FadeAfterSeconds,
        FadeStrength = FadeStrength,
    };
}

/// <summary>
/// The whole persisted document. <see cref="SchemaVersion"/> is the load-time trust boundary: a
/// document from the future is refused rather than half-read.
/// </summary>
public sealed class AppState
{
    /// <summary>Bumped whenever the shape changes. This version is read, and the released 1.0.1's through the one upgrade step (<see cref="Storage.StateUpgrade"/>, [S-1050]).</summary>
    public const int CurrentSchemaVersion = 4;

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

    /// <summary>[S-24803] Displays that show none of the desktop's icons, keyed like <see cref="MonitorViews"/>. The icons keep their places.</summary>
    public List<string> DisplaysWithoutIcons { get; set; } = [];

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
        DisplaysWithoutIcons = source.DisplaysWithoutIcons;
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
