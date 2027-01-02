using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-25020] What the selected widgets do while nobody uses them.</summary>
public enum WidgetFade
{
    None,
    AsApp,
    Never,
    Mixed,
}

/// <summary>
/// [S-3701] What the selection's page ([S-2340]) offers for the selection on one
/// display: how many widgets it acts on, their background (null where they differ), and for exactly one
/// widget which one it is (its own lines are on the page).
/// <see cref="None"/> hides the strip.
/// </summary>
/// <param name="Count">The selected widgets in the view the display shows.</param>
/// <param name="Background">[S-6566] Their own background, or null when they differ.</param>
/// <param name="TitleWidgetId">The one widget the page is about (its own lines); null with several.</param>
/// <param name="TitleKind">That widget's kind.</param>
/// <param name="StyleKind">[S-6007] The one kind whose style the Style choice sets: every selected widget is of it and it has styles. Null hides the choice.</param>
/// <param name="Style">[S-6007] Their style, or null when they differ.</param>
/// <param name="Items">[S-6521] The own item background the widgets with items share, or null when they differ.</param>
/// <param name="HasItems">[S-6571] [S-6573] Whether any selected widget draws items now ([S-6570]); the item lines are not shown without.</param>
/// <param name="Scale">[S-6531] Their own content scale, or null when they differ.</param>
/// <param name="ItemText">[S-6544] Their own item text colours (none: they follow the app-wide one), or null when they differ.</param>
/// <param name="CanAlign">[S-6584] Whether any selected widget can align its content in its style ([S-6581]); the Alignment line is not shown without.</param>
/// <param name="Align">[S-6584] Where the widgets that can align draw their content, or null when they differ.</param>
/// <param name="BackgroundImage">[S-6593] Their background image's path (empty: none), or null when they differ.</param>
/// <param name="CommonKind">[S-2341] The kind every selected widget is of (the selection's entry says "2 × Clock"); null when they differ, [S-16684] or are its different presets.</param>
/// <param name="CanScale">[S-6532] Whether any selected widget takes a scale of its own: a desktop icon is drawn at 1 always, so the Scale line is not shown for icons alone.</param>
public sealed record QuickSetOffer(
    int Count,
    FillChoice? Background,
    string? TitleWidgetId,
    WidgetId? TitleKind,
    WidgetId? StyleKind = null,
    int? Style = null,
    FillChoice? Items = null,
    bool HasItems = true,
    double? Scale = 1.0,
    ColourPair? ItemText = null,
    bool CanAlign = false,
    ContentAlign? Align = null,
    string? BackgroundImage = "",
    WidgetId? CommonKind = null,
    bool CanScale = true)
{
    /// <summary>[S-16684] What every selected widget is offered as (its kind, or the one preset of it they all are); null when they differ.</summary>
    public WidgetPick? CommonPick { get; init; }

    /// <summary>
    /// [S-19926] Every selected widget is of one kind and lists items (<see cref="Themia.Sdk.Items.IListLayout"/>): its Layout
    /// tab is a list's, the kinds of list a dropdown in place of the pictures.
    /// </summary>
    public bool IsList { get; init; }

    /// <summary>[S-24839] How much of their pictures shows, of the widgets that have one; null when they differ.</summary>
    public double? ImageOpacity { get; init; } = 1.0;

    /// <summary>[S-25016] The tone of their own the widgets that show file icons share (Default: the app's), or null when they differ.</summary>
    public FillChoice? IconTint { get; init; } = new();

    /// <summary>[S-25016] Whether any selected widget shows file icons; the tone's lines are not shown without.</summary>
    public bool HasFileIcons { get; init; }

    /// <summary>[S-25020] Whether the widgets that can fade do so unused, as the app has it, or never; Mixed where they differ, and None where the line is not shown: the app fades nothing, or no selected widget could.</summary>
    public WidgetFade Fade { get; init; }

    /// <summary>[S-25028] Whether any selected widget shows a title bar; the title's lines are not shown without.</summary>
    public bool HasTitleBar { get; init; }

    /// <summary>[S-25025] The title's font those share (empty: their card's), or null when they differ.</summary>
    public string? TitleFont { get; init; } = string.Empty;

    /// <summary>[S-25026] The title's colour those share, or null when they differ.</summary>
    public ColourPair? TitleColours { get; init; } = ColourPair.None;

    /// <summary>[S-25027] Whether any of them has buttons in its title bar.</summary>
    public bool HasTitleButtons { get; init; }

    /// <summary>[S-25027] Whether those show them only while the widget is used, or null when they differ.</summary>
    public bool? TitleButtonsOnHover { get; init; } = false;

    /// <summary>[S-24886] Some selected widget's picture could be seen: false where a colour of its own covers every one's.</summary>
    public bool ShowsImage { get; init; } = true;

    /// <summary>[S-24919] The colours of their own every selected widget has, each with what they share; empty where they have none in common.</summary>
    public IReadOnlyList<ColourOffer> Colours { get; init; } = [];

    public static readonly QuickSetOffer None = new(0, null, null, null);

    /// <summary>[S-20051] What every selected widget stands on, or null when they differ.</summary>
    public WidgetGround? Ground { get; init; } = WidgetGround.Card;

    /// <summary>[S-20053] Some selected widget stands on a card: its picture is drawn.</summary>
    public bool HasCard => Ground != WidgetGround.Transparent;

    /// <summary>[S-20064] Some selected widget paints a card, its own or its items' (<see cref="WidgetGrounds.PaintsCard"/>): a card's colour reaches it.</summary>
    public bool PaintsCard { get; init; } = true;

    /// <summary>[S-6007] The Style choice shows.</summary>
    public bool HasStyle => StyleKind is not null;

    /// <summary>[S-2378] The selection has looks to choose: they stand on the page's Layout tab.</summary>
    public bool HasLooks => HasStyle;

    /// <summary>Whether the group shows at all.</summary>
    public bool Shows => Count > 0;

    /// <summary>[S-3702] The title box: one widget only.</summary>
    public bool HasTitle => TitleWidgetId is not null;
}

/// <summary>[S-24919] One colour slot of the selected widgets: its name, and the colours they gave it (none: it follows the theme), or null where they differ.</summary>
public sealed record ColourOffer(Themia.Sdk.Kit.ColourSlot Slot, ColourPair? Colours);

/// <summary>
/// [S-3701]..[S-3711] The rules behind the selection's page: which controls show for a
/// selection, what a mixed selection reads as, what a typed title stores, and applying a choice to
/// every selected widget. Pure; the host runs the writes through its one mutation path.
/// </summary>
public static class QuickSet
{
    /// <summary>
    /// [S-3701]/[S-3702] The offer for the display showing <paramref name="shownViewId"/>: nothing
    /// unless the selection is in that view; with one widget, its background and which one it is; with
    /// several, what they share.
    /// </summary>
    public static QuickSetOffer For(AppState state, WidgetSelection selection, string? shownViewId)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(selection);

        if (selection.IsEmpty || shownViewId is null
            || !string.Equals(selection.ViewId, shownViewId, StringComparison.Ordinal)
            || state.FindView(shownViewId) is not { } view)
        {
            return QuickSetOffer.None;
        }

        var widgets = Selected(view, selection.Ids);
        if (widgets.Count == 0)
        {
            return QuickSetOffer.None;
        }

        // [S-20053] The fill of the widgets that paint a card, as it is painted, and the picture of those that stand on one: the
        // others have neither to show.
        var appWide = state.Design.Background;
        var ground = Common(widgets.Select(w => WidgetGrounds.Of(appWide, w)));
        var onCard = ground == WidgetGround.Transparent ? widgets : widgets.Where(w => WidgetGrounds.Of(appWide, w) == WidgetGround.Card).ToList();
        var painting = widgets.Where(w => WidgetGrounds.PaintsCard(appWide, w)).ToList();
        var background = CommonFill(painting.Count == 0
            ? widgets.Select(_ => FillChoice.Transparent())
            : painting.Select(w => WidgetGrounds.Of(appWide, w) == WidgetGround.Card ? w.Background : WidgetGrounds.On(WidgetGround.Card, appWide, w.Background)));

        // [S-24886] The picture of those it can be seen on: a colour of its own covers another's.
        var uncovered = onCard.Where(w => !Widgets.BackgroundImage.Hidden(w.Background)).ToList();
        var showsImage = uncovered.Count > 0;
        var image = uncovered.TrueForAll(w => string.Equals(w.BackgroundImage ?? string.Empty, uncovered[0].BackgroundImage ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            ? uncovered.FirstOrDefault()?.BackgroundImage ?? string.Empty
            : null;

        // [S-24839] Of those with a picture: the others have none to fade.
        var pictured = uncovered.Where(w => !string.IsNullOrEmpty(w.BackgroundImage)).ToList();
        var imageOpacity = pictured.Count == 0 ? 1.0 : Common(pictured.Select(w => w.BackgroundImageOpacity));

        // [S-6007] A style choice only where it means one thing: every widget the same kind, and
        // that kind with two styles or more; [S-6075] and the look able to change one of them now.
        var kind = widgets[0].Kind;
        var styleKind = widgets.TrueForAll(w => w.Kind == kind) && WidgetStyles.Offers(kind) && widgets.Exists(w => WidgetStyles.Applies(w.Config))
            ? kind
            : (WidgetId?)null;
        var style = styleKind is null ? null : Common(widgets.Select(w => WidgetStyles.Current(w.Config) ?? 0));

        // [S-19926] A list widget's looks are its kinds of list, chosen from a dropdown.
        var isList = widgets.TrueForAll(w => w.Kind == kind && w.Config is Themia.Sdk.Items.IListLayout);

        // [S-6571] [S-6573] The item background of the widgets that draw items now: the others have none to show.
        var withItems = widgets.Where(ItemKinds.Draws).ToList();
        var hasItems = withItems.Count > 0;
        var items = hasItems ? CommonFill(withItems.Select(w => w.ItemBackground)) : new FillChoice();

        // [S-6531] Read as stored, so two widgets at the same percentage always share it.
        var scale = Common(widgets.Select(w => WidgetScale.Normalise(w.Scale)));
        var canScale = widgets.Exists(w => WidgetScale.Applies(w.Config));

        var itemText = CommonItemText(hasItems ? withItems : widgets);

        // [S-6584] The alignment the widgets that can align draw with: the others have none to show.
        var aligned = widgets.Where(ContentAlignment.Applies).ToList();
        var canAlign = aligned.Count > 0;
        var align = canAlign ? Common(aligned.Select(ContentAlignment.Shown)) : null;

        // [S-25016] The tone of the widgets that show file icons.
        var withIcons = widgets.Where(w => ItemKinds.ShowsFileIcons(w.Kind)).ToList();
        var hasIcons = withIcons.Count > 0;
        var tint = hasIcons ? CommonFill(withIcons.Select(w => w.IconTint)) : new FillChoice();

        // [S-25020] Said only while the app fades what is not used.
        var fading = state.Design.FadeUnused ? widgets.Where(HasFade).ToList() : [];
        var fade = fading.Count == 0 ? WidgetFade.None
            : fading.TrueForAll(w => w.NeverFades) ? WidgetFade.Never
            : fading.Exists(w => w.NeverFades) ? WidgetFade.Mixed
            : WidgetFade.AsApp;

        // [S-25028] The title of the widgets that show a title bar, and the buttons of those that have some.
        var titled = widgets.Where(TitleLook.Shows).ToList();
        var buttoned = titled.Where(TitleLook.HasButtons).ToList();
        QuickSetOffer Titled(QuickSetOffer offer) => titled.Count == 0 ? offer : offer with
        {
            HasTitleBar = true,
            TitleFont = titled.TrueForAll(w => string.Equals(w.TitleFont, titled[0].TitleFont, StringComparison.OrdinalIgnoreCase)) ? titled[0].TitleFont : null,
            TitleColours = titled.TrueForAll(w => w.TitleColours.SameAs(titled[0].TitleColours)) ? titled[0].TitleColours : null,
            HasTitleButtons = buttoned.Count > 0,
            TitleButtonsOnHover = buttoned.Count == 0 ? false : Common(buttoned.Select(w => w.TitleButtonsOnHover)),
        };

        // [S-16684] A preset's widgets are named as the preset: two Wi-Fi toggles "2 × Wi-Fi", a Wi-Fi and a Bluetooth "2 widgets".
        var pick = WidgetPick.Of(widgets[0].Config);
        var samePick = widgets.TrueForAll(w => WidgetPick.Of(w.Config) == pick) ? pick : (WidgetPick?)null;
        if (widgets.Count == 1)
        {
            var only = widgets[0];
            return Titled(new QuickSetOffer(1, background, only.Id, only.Kind, styleKind, style, items, hasItems, scale, itemText, canAlign, align, image, kind, canScale) { Fade = fade, IconTint = tint, HasFileIcons = hasIcons, ShowsImage = showsImage, Ground = ground, PaintsCard = painting.Count > 0, ImageOpacity = imageOpacity, CommonPick = pick, IsList = isList, Colours = ColoursOf(widgets) });
        }

        return Titled(new QuickSetOffer(widgets.Count, background, null, null, styleKind, style, items, hasItems, scale, itemText, canAlign, align, image, samePick is not null ? kind : null, canScale) { Fade = fade, IconTint = tint, HasFileIcons = hasIcons, ShowsImage = showsImage, Ground = ground, PaintsCard = painting.Count > 0, ImageOpacity = imageOpacity, CommonPick = samePick, IsList = isList, Colours = ColoursOf(widgets) });
    }

    /// <summary>
    /// [S-6566] The fill choice the widgets share (a copy of it), or null when any two differ
    /// (<see cref="FillChoice.SameAs"/>) or there are none. Default is a choice like the others: a
    /// widget following the app-wide fill and one of its own are mixed.
    /// </summary>
    public static FillChoice? CommonFill(IEnumerable<FillChoice> fills)
    {
        ArgumentNullException.ThrowIfNull(fills);

        FillChoice? first = null;
        foreach (var fill in fills)
        {
            if (first is null)
            {
                first = fill;
            }
            else if (!first.SameAs(fill))
            {
                return null;
            }
        }

        return first?.Clone();
    }

    /// <summary>
    /// [S-6544] The item text colours the widgets share: none when no widget has one of its
    /// own, the pair when all have the same, null when they differ (one own and one following too).
    /// </summary>
    public static ColourPair? CommonItemText(IReadOnlyList<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);

        if (widgets.Count == 0)
        {
            return ColourPair.None;
        }

        var first = widgets[0].ItemTextColours;
        return widgets.All(w => first.SameAs(w.ItemTextColours)) ? first : null;
    }

    /// <summary>
    /// [S-24919] The slots every one of <paramref name="widgets"/> has as it is set up now, in the first one's order: the same role by the same
    /// name, so a CPU and a memory graph share "High" and a graph is never coloured through a switch.
    /// </summary>
    public static IReadOnlyList<ColourOffer> ColoursOf(IReadOnlyList<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);
        if (widgets.Count == 0)
        {
            return [];
        }

        var slots = widgets.Select(w => Slots(w)).ToList();
        return
        [
            .. slots[0].Where(slot => slots.TrueForAll(s => s.Contains(slot))).Select(slot =>
            {
                var first = widgets[0].Colours.Of(slot.Role);
                return new ColourOffer(slot, widgets.All(w => first.SameAs(w.Colours.Of(slot.Role))) ? first : null);
            }),
        ];
    }

    private static IReadOnlyList<Themia.Sdk.Kit.ColourSlot> Slots(WidgetInstance widget) => ModuleCatalog.Of(widget.Kind).Colours(widget.Config);

    /// <summary>[S-3703] The one value all of <paramref name="values"/> share; null when they differ or there are none.</summary>
    public static T? Common<T>(IEnumerable<T> values)
        where T : struct
    {
        ArgumentNullException.ThrowIfNull(values);

        T? common = null;
        foreach (var value in values)
        {
            if (common is null)
            {
                common = value;
            }
            else if (!EqualityComparer<T>.Default.Equals(common.Value, value))
            {
                return null;
            }
        }

        return common;
    }

    /// <summary>
    /// [S-20051] Put every selected widget of <paramref name="view"/> on <paramref name="ground"/> (<see cref="WidgetGrounds.On"/>)
    /// under the app-wide fill <paramref name="appWide"/>. One already there is left as it is. Returns how many changed.
    /// </summary>
    public static int SetGround(ViewState view, IEnumerable<string> ids, FillChoice appWide, WidgetGround ground)
        => Apply(view, ids, w => WidgetGrounds.Of(appWide, w) != ground
            && Set(() => w.Background = WidgetGrounds.On(ground, appWide, w.Background)));

    /// <summary>
    /// [S-3703] [S-6566] Set the card's fill of every selected widget of <paramref name="view"/> that paints one
    /// (<see cref="WidgetGrounds.PaintsCard"/>) to a copy of <paramref name="fill"/>: Default follows the app-wide card again
    /// ([S-20052]). No widget's ground changes, that is <see cref="SetGround"/>'s alone ([S-20053]): a Transparent list keeps
    /// the colour in its fill, where its items' cards are painted from ([S-20065]). Returns how many changed.
    /// </summary>
    public static int SetBackground(ViewState view, IEnumerable<string> ids, FillChoice appWide, FillChoice fill)
    {
        var card = WidgetGrounds.CardFill(appWide, fill);
        var bare = WidgetGrounds.On(WidgetGround.Transparent, appWide, fill);
        return Apply(view, ids, w => WidgetGrounds.Of(appWide, w) == WidgetGround.Card
            ? !w.Background.SameAs(card) && Set(() => w.Background = card.Clone())
            : WidgetGrounds.ItemsApart(appWide, w)
                && !WidgetGrounds.On(WidgetGround.Card, appWide, w.Background).SameAs(card) && Set(() => w.Background = bare.Clone()));
    }

    /// <summary>
    /// [S-6593] Set the background image of every selected widget of <paramref name="view"/> on a card ([S-20053]): a picture
    /// file's full path ([S-6591]), or empty to remove it. A path that cannot name a picture changes
    /// nothing. [S-20065] A widget that stood on a card for its picture alone, under an app-wide Transparent, keeps the card
    /// when the picture goes. Returns how many changed.
    /// </summary>
    public static int SetBackgroundImage(ViewState view, IEnumerable<string> ids, FillChoice appWide, string? path)
    {
        var trimmed = path?.Trim() ?? string.Empty;
        if (trimmed.Length > 0 && !Widgets.BackgroundImage.IsImagePath(trimmed))
        {
            return 0;
        }

        var image = trimmed.Length == 0 ? null : trimmed;

        return Apply(view, ids, w => ShowsImage(appWide, w) && !string.Equals(w.BackgroundImage, image, StringComparison.Ordinal)
            && Set(() =>
            {
                w.BackgroundImage = image;
                if (image is null)
                {
                    // [S-24839] The next picture starts whole.
                    w.BackgroundImageOpacity = 1;
                }

                if (WidgetGrounds.Of(appWide, w) != WidgetGround.Card)
                {
                    w.Background = WidgetGrounds.CardFill(appWide, w.Background);
                }
            }));
    }

    /// <summary>[S-24886] Whether a picture of this widget's can be seen: it stands on a card, under no colour of its own that covers it.</summary>
    private static bool ShowsImage(FillChoice appWide, WidgetInstance w) => WidgetGrounds.Of(appWide, w) == WidgetGround.Card && !Widgets.BackgroundImage.Hidden(w.Background);

    /// <summary>[S-24839] Set how much of the background image shows on every selected widget of <paramref name="view"/> that has one on a card. Returns how many changed.</summary>
    public static int SetBackgroundImageOpacity(ViewState view, IEnumerable<string> ids, FillChoice appWide, double opacity)
    {
        var shows = Widgets.BackgroundImage.Opacity(opacity);
        return Apply(view, ids, w => ShowsImage(appWide, w) && !string.IsNullOrEmpty(w.BackgroundImage) && !w.BackgroundImageOpacity.Equals(shows)
            && Set(() => w.BackgroundImageOpacity = shows));
    }

    /// <summary>
    /// [S-6008] Set the style of every selected widget of <paramref name="view"/>. Returns how many
    /// changed. A widget of a kind without that style is left as it is.
    /// </summary>
    public static int SetStyle(ViewState view, IEnumerable<string> ids, int style)
        => Apply(view, ids, w => WidgetStyles.Set(w.Config, style));

    /// <summary>
    /// [S-6521] [S-6571] Set the item background of every selected widget of <paramref name="view"/>
    /// that draws items now ([S-6570], [S-6573]) to a copy of <paramref name="fill"/>: Default follows
    /// the app-wide one again. A widget without items is left as it is. Returns how many changed.
    /// </summary>
    public static int SetItemBackground(ViewState view, IEnumerable<string> ids, FillChoice fill)
    {
        ArgumentNullException.ThrowIfNull(fill);
        return Apply(view, ids, w => ItemKinds.Draws(w) && !w.ItemBackground.SameAs(fill)
            && Set(() => w.ItemBackground = fill.Clone()));
    }

    /// <summary>
    /// [S-6544] Set the item text colours of every selected widget of <paramref name="view"/>: a
    /// colour of their own, or none ("Default") to follow the app-wide one again. Apart from their
    /// item background, which it never touches. Returns how many changed.
    /// </summary>
    public static int SetItemText(ViewState view, IEnumerable<string> ids, ColourPair colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        // [S-6571] Only on widgets that draw items now.
        return Apply(view, ids, w => ItemKinds.Draws(w)
            && !w.ItemTextColours.SameAs(colours)
            && Set(() => w.ItemTextColours = colours));
    }

    /// <summary>
    /// [S-25016] Set the tone of the file icons of every selected widget of <paramref name="view"/> that shows some: Default follows the app-wide
    /// one again, Transparent is none. Returns how many changed.
    /// </summary>
    public static int SetIconTint(ViewState view, IEnumerable<string> ids, FillChoice tint)
    {
        ArgumentNullException.ThrowIfNull(tint);
        return Apply(view, ids, w => ItemKinds.ShowsFileIcons(w.Kind) && !w.IconTint.SameAs(tint)
            && Set(() => w.IconTint = tint.Clone()));
    }

    /// <summary>[S-25025] Give the title bar of every selected widget of <paramref name="view"/> that shows one this font, empty for its card's. Returns how many changed.</summary>
    public static int SetTitleFont(ViewState view, IEnumerable<string> ids, string font)
    {
        ArgumentNullException.ThrowIfNull(font);
        return Apply(view, ids, w => TitleLook.Shows(w) && !string.Equals(w.TitleFont, font, StringComparison.OrdinalIgnoreCase) && Set(() => w.TitleFont = font));
    }

    /// <summary>[S-25026] Give their titles this colour, or none for the theme's. Returns how many changed.</summary>
    public static int SetTitleColour(ViewState view, IEnumerable<string> ids, ColourPair colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        return Apply(view, ids, w => TitleLook.Shows(w) && !w.TitleColours.SameAs(colours) && Set(() => w.TitleColours = colours));
    }

    /// <summary>[S-25027] Have the title bars with buttons show them only while their widget is used, or always. Returns how many changed.</summary>
    public static int SetTitleButtonsOnHover(ViewState view, IEnumerable<string> ids, bool onHover)
        => Apply(view, ids, w => TitleLook.Shows(w) && TitleLook.HasButtons(w) && w.TitleButtonsOnHover != onHover && Set(() => w.TitleButtonsOnHover = onHover));

    /// <summary>[S-25020] Whether <paramref name="widget"/> fades on its own account: every one but a desktop icon, which follows its fence, or stands free and never does.</summary>
    public static bool HasFade(WidgetInstance widget) => widget?.Config is not (null or IDesktopItemConfig);

    /// <summary>[S-25020] Have every selected widget of <paramref name="view"/> stay whole while the others fade unused, or not. Returns how many changed.</summary>
    public static int SetNeverFades(ViewState view, IEnumerable<string> ids, bool never)
        => Apply(view, ids, w => HasFade(w) && w.NeverFades != never && Set(() => w.NeverFades = never));

    /// <summary>
    /// [S-24919] Give every selected widget of <paramref name="view"/> that has the slot <paramref name="role"/> these colours for it, or none for the
    /// theme's again. Returns how many changed.
    /// </summary>
    public static int SetColour(ViewState view, IEnumerable<string> ids, Themia.Sdk.Kit.ColourRole role, ColourPair colours)
    {
        ArgumentNullException.ThrowIfNull(colours);
        return Apply(view, ids, w => Slots(w).Any(s => s.Role == role)
            && !w.Colours.Of(role).SameAs(colours)
            && Set(() => w.Colours = w.Colours.With(role, colours)));
    }

    /// <summary>[S-24919] Every colour of their own off every selected widget of <paramref name="view"/>: each is as it came. Returns how many changed.</summary>
    public static int ResetColours(ViewState view, IEnumerable<string> ids)
        => Apply(view, ids, w => w.Colours.IsSet && Set(() => w.Colours = WidgetColours.None));

    /// <summary>
    /// [S-6531] Set the content scale of every selected widget of <paramref name="view"/>, as stored
    /// (<see cref="WidgetScale.Normalise"/>). Returns how many changed.
    /// </summary>
    public static int SetScale(ViewState view, IEnumerable<string> ids, double scale)
    {
        var value = WidgetScale.Normalise(scale);
        return Apply(view, ids, w => !w.Scale.Equals(value) && Set(() => w.Scale = value));
    }

    /// <summary>
    /// [S-6584] Set where every selected widget of <paramref name="view"/> that can align in its
    /// style ([S-6581]) draws its content. The others are left as they are. Returns how many changed.
    /// </summary>
    public static int SetAlign(ViewState view, IEnumerable<string> ids, ContentAlign align)
        => Apply(view, ids, w => ContentAlignment.Applies(w) && w.Align != align && Set(() => w.Align = align));

    /// <summary>
    /// [S-11751] Set <paramref name="setting"/> on every selected widget of <paramref name="view"/> that
    /// holds it, to <paramref name="from"/>'s value (the copy its line wrote): the widgets that disagreed
    /// agree after. A widget that does not hold it is left as it is. Returns how many changed.
    /// </summary>
    public static int SetShared(ViewState view, IEnumerable<string> ids, SharedSetting setting, WidgetConfig from)
    {
        ArgumentNullException.ThrowIfNull(setting);
        ArgumentNullException.ThrowIfNull(from);
        return Apply(view, ids, w => setting.Copy(from, w.Config));
    }

    private static List<WidgetInstance> Selected(ViewState view, IEnumerable<string> ids)
    {
        var picked = new HashSet<string>(ids, StringComparer.Ordinal);
        // In the drawing order of the view's arrangement: the
        // first of them is the one a single choice names.
        return [.. view.Arrangement.Widgets.Where(w => picked.Contains(w.Id))];
    }

    private static int Apply(ViewState view, IEnumerable<string> ids, Func<WidgetInstance, bool> change)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(ids);

        var changed = 0;
        foreach (var widget in Selected(view, ids))
        {
            if (change(widget))
            {
                changed++;
            }
        }

        return changed;
    }

    private static bool Set(Action write)
    {
        write();
        return true;
    }
}
