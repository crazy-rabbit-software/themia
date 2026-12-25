using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Shell;

/// <summary>[S-2342] [S-11754] A section of the selection's page, in its order under the header card.</summary>
public enum SelectionSection
{
    /// <summary>What it shows: the widget's own lines.</summary>
    Shows,

    /// <summary>[S-2378] Style: [S-20067] first what the widget stands on ([S-20051]), then every look it offers as a picture of it and what the look held draws.</summary>
    Style,

    /// <summary>[S-11751] For all of them: every setting two or more of the widgets share, once.</summary>
    Shared,

    /// <summary>Appearance: background, item background, item text, background image, scale.</summary>
    Appearance,
}

/// <summary>[S-3723] The lines the Appearance tab can hold, in order (<see cref="SelectionPage.AppearanceLines"/>).</summary>
public enum AppearanceLine
{
    /// <summary>[S-6566] The card's colour and its opacity.</summary>
    Background,

    /// <summary>[S-6521] Item background.</summary>
    Items,

    /// <summary>[S-6544] Item text.</summary>
    ItemText,

    /// <summary>[S-6593] Background image.</summary>
    Image,

    /// <summary>[S-6531] Scale.</summary>
    Scale,
}

/// <summary>[S-23430] What the Layout tab can hold, in order (<see cref="SelectionPage.LayoutLines"/>).</summary>
public enum LayoutLine
{
    /// <summary>[S-20051] Background: what the widget stands on.</summary>
    Ground,

    /// <summary>[S-2378] Every look as a picture; [S-19926] a list's its kinds of list in a dropdown.</summary>
    Looks,

    /// <summary>[S-6584] Alignment.</summary>
    Align,

    /// <summary>[S-3735] What the look held draws: the widget's own lines.</summary>
    Own,
}

/// <summary>
/// [S-2345] The selection page's tabs under its header card, Karpo's tab strip (§592: WinUI's SelectorBar): what
/// the widgets show and hold, and how they look.
/// </summary>
public enum SelectionTab
{
    /// <summary>Content: What it shows, For all of them.</summary>
    Settings,

    /// <summary>[S-2378] [S-19920] Layout: the looks to choose or the list type, what the one held draws, Background; second (owner, 2026-12-11: "style should be the second tab").</summary>
    Style,

    /// <summary>Appearance: the Appearance section alone.</summary>
    Appearance,
}

/// <summary>[S-11754] What is selected, as the page is built for it.</summary>
public enum SelectionKind
{
    /// <summary>One lone widget.</summary>
    One,

    /// <summary>Several widgets.</summary>
    Several,
}

/// <summary>[S-11751] A shared setting as the page shows it: the widgets that hold it (two or more) and whether they disagree.</summary>
public sealed record SharedRow(SharedSetting Setting, IReadOnlyList<string> Holders, bool Mixed);

/// <summary>
/// [S-11754] The selection's page as a model: what is selected, what it offers (<see cref="QuickSetOffer"/>:
/// the header, the look) and the settings its widgets share. Several widgets' page shows no widget one by
/// one ([S-11755]): what they share, and how they look.
/// </summary>
public sealed record SelectionModel(SelectionKind Kind, QuickSetOffer Offer, IReadOnlyList<SharedRow> Shared);

/// <summary>
/// [S-2340]..[S-2343] [S-11754] [S-11755] The selection's entry on the edit bar and its page, after
/// Karpo's widget page (karpo-app, docs/widgets.md §529, §575, §596): the entry is the kind's glyph and
/// name, "2 × Clock" for several of one kind, "3 widgets" for several kinds;
/// the page a header card, then the sections the selection shares. Pure: the page's rows are the
/// properties' lines ([S-3719]), the host's to build.
/// </summary>
public static class SelectionPage
{
    /// <summary>
    /// [S-2343] What a selection that has its entry on the bar does to its flyout: it opens it once, when
    /// the selection is new (<paramref name="selection"/>, its key, is not <paramref name="shown"/>, the
    /// one the flyout was last opened for), and never while a ghost is being placed. While a widget is
    /// held by the pointer (<paramref name="held"/>: a press, a drag, a resize, the drag that unlocks the
    /// desktop, [S-2007]) nothing opens over the widget that is still moving, and the selection stays
    /// new: the gesture's end opens its page (<see cref="OpensWhenReleased"/>).
    /// Returns the key now shown and whether the flyout opens.
    /// </summary>
    public static (string? Shown, bool Opens) Flyout(string? shown, string selection, bool placing, bool held)
    {
        ArgumentNullException.ThrowIfNull(selection);
        return held
            ? (shown, false)
            : (selection, !string.Equals(shown, selection, StringComparison.Ordinal) && !placing);
    }

    /// <summary>
    /// [S-2343] A pointer gesture on a widget ended (a click on it, a drag or a resize of it, the drag
    /// that unlocked the desktop): the selection's page is open afterwards. Whether it has to be opened
    /// now: the selection has a page (<paramref name="shows"/>), it is not open already, and no ghost is
    /// being placed. This is the one opening that does not ask whether the selection is new: a click on
    /// a widget whose page the user closed opens it again.
    /// </summary>
    public static bool OpensWhenReleased(bool shows, bool open, bool placing) => shows && !open && !placing;

    /// <summary>
    /// [S-23425] Whether the selection's page may take the place of <paramref name="open"/>, the bar's open flyout. Its entry
    /// pressed (<paramref name="asked"/>): always, as every other entry's page does. On its own, never over the widget gallery
    /// ([S-14916]: widgets dropped off it land selected under it) nor over a page that stays open ([S-13715]).
    /// </summary>
    public static bool MayReplace(OpenFlyout open, bool asked)
    {
        ArgumentNullException.ThrowIfNull(open);
        return asked || !(open.IsGallery || open.StaysOpen);
    }

    /// <summary>
    /// [S-11754] The page's model for the selection on the display showing <paramref name="shown"/> (the layout it shows, its
    /// widgets in that layout's order: the first holder is the first there): null while nothing of it is in that view.
    /// </summary>
    public static SelectionModel? Of(AppState state, WidgetSelection selection, Arrangement? shown)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(selection);

        var offer = QuickSet.For(state, selection, shown?.View.Id);
        if (!offer.Shows || shown is null || state.FindView(shown.View.Id) is null)
        {
            return null;
        }

        var picked = new HashSet<string>(selection.Ids, StringComparer.Ordinal);
        var widgets = shown.Widgets.Where(w => picked.Contains(w.Id)).ToList();
        if (widgets.Count == 1)
        {
            return new SelectionModel(SelectionKind.One, offer, []);
        }

        return new SelectionModel(SelectionKind.Several, offer, Shared(widgets));
    }

    /// <summary>[S-11751] The settings two or more of <paramref name="widgets"/> share, each with its holders and whether they disagree.</summary>
    public static IReadOnlyList<SharedRow> Shared(IReadOnlyList<WidgetInstance> widgets)
    {
        ArgumentNullException.ThrowIfNull(widgets);

        var configs = widgets.Select(w => w.Config).ToList();
        return
        [
            .. SharedSettings.Among(configs).Select(setting => new SharedRow(
                setting,
                [.. widgets.Where(w => setting.Holds(w.Config)).Select(w => w.Id)],
                SharedSettings.Read(setting, configs).Mixed)),
        ];
    }

    /// <summary>[S-2341] The entry's words for <paramref name="model"/>, as <see cref="Words(QuickSetOffer, Func{WidgetId, string})"/>.</summary>
    public static string? Words(SelectionModel? model, Func<WidgetId, string> name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return model is null ? null : Words(model.Offer, name);
    }

    /// <summary>[S-2341] The entry's glyph: the one kind's, or the apps glyph for several kinds.</summary>
    public static string Glyph(SelectionModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Offer.CommonPick is { } pick ? pick.Glyph
            : (model.Offer.TitleKind ?? model.Offer.CommonKind) is { } kind ? ModuleCatalog.Of(kind).Glyph : Glyphs.Apps;
    }

    /// <summary>[S-2341] The entry's words for <paramref name="offer"/>, the kinds named by <paramref name="name"/>; null while nothing is selected.</summary>
    public static string? Words(QuickSetOffer offer, Func<WidgetId, string> name)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(name);

        return offer switch
        {
            { Shows: false } => null,
            // [S-16684] A preset's widgets by the preset's name.
            { Count: 1, TitleKind: { } kind } => offer.CommonPick is { Preset: not null } one ? one.Name : name(kind),
            { CommonKind: { } kind } => Str.EditBar_Selection_Same.Format(("count", LocaleFormat.Integer(offer.Count)), ("kind", offer.CommonPick is { Preset: not null } same ? same.Name : name(kind))),
            _ => Str.Shell_Views_WidgetCount.Plural(offer.Count),
        };
    }

    /// <summary>
    /// [S-2342] [S-11754] The sections under the header card. One widget: What it shows where the widget has lines of its own
    /// (<paramref name="ownLines"/>); [S-2378] Style: [S-20067] first what it stands on ([S-20051]), which every widget has, so
    /// every page has the section, then the looks it has to choose (a style; [S-19926] a list's kinds of
    /// list) and what its look draws with; Appearance. Several: For all of them where they share a setting, [S-2379] Style, Appearance ([S-3702]).
    /// [S-12480] No Header section: no card has a header; a title is a Header widget of its own.
    /// </summary>
    public static IReadOnlyList<SelectionSection> Sections(SelectionModel model, bool ownLines)
    {
        ArgumentNullException.ThrowIfNull(model);

        var offer = model.Offer;
        var sections = new List<SelectionSection>(4);
        if (offer.HasTitle && ownLines)
        {
            sections.Add(SelectionSection.Shows);
        }

        if (model.Shared.Count > 0)
        {
            sections.Add(SelectionSection.Shared);
        }

        sections.Add(SelectionSection.Style);
        sections.Add(SelectionSection.Appearance);
        return sections;
    }

    /// <summary>
    /// [S-19926] A list widget's "List type" (owner, 2026-12-22, WR-120: "the list type should also be in a dropdown
    /// selectable."), the first line of its Layout tab in place of the pictures: the kinds of list it offers, each with its
    /// glyph, picked as a picture is (<paramref name="pick"/> takes the style's value). Null for a widget that is no list, or a
    /// list of one kind. Several that differ hold none and read Mixed ([S-2376]).
    /// </summary>
    public static SettingsChoice? ListType(QuickSetOffer offer, Action<int> pick)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(pick);
        if (offer is not { IsList: true, StyleKind: { } kind })
        {
            return null;
        }

        var kinds = WidgetStyles.For(kind).Select(style => new SettingsRadio(style.Name, style.Label.Text(), offer.Style == style.Value, () =>
        {
            if (offer.Style != style.Value)
            {
                pick(style.Value);
            }
        })
        {
            Glyph = char.ConvertFromUtf32(style.Glyph),
        });
        return new SettingsChoice("listType", Str.Items_ListType.Text(), Glyphs.ListLayout, [.. kinds]) { Value = offer.Style is null ? Str.Groups_Page_Mixed.Text() : null };
    }

    /// <summary>
    /// [S-20051] Background (owner, 2026-12-22, WR-126): the widget on its Card, or Transparent; Mixed while the selected
    /// widgets differ. The one place a widget's card is taken away or given back: Appearance dresses the card it has ([S-20053]).
    /// </summary>
    public static SettingsChoice Ground(QuickSetOffer offer, Action<WidgetGround> pick)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return OneOf("ground", Str.Settings_Style_BgLabel, Glyphs.Surface, offer.Ground, pick,
            (WidgetGround.Card, Str.Shell_Ground_Card, null), (WidgetGround.Transparent, Str.Shell_Fill_Transparent, null));
    }

    /// <summary>[S-6584] Alignment: where the widgets that can align draw their content, its icon the one that holds.</summary>
    public static SettingsChoice Align(QuickSetOffer offer, Action<ContentAlign> pick)
    {
        ArgumentNullException.ThrowIfNull(offer);
        var glyph = offer.Align switch
        {
            ContentAlign.Center => Glyphs.AlignCenter,
            ContentAlign.Right => Glyphs.AlignRight,
            _ => Glyphs.AlignLeft,
        };
        return OneOf("align", Str.Widget_Align_Label, glyph, offer.Align, pick,
            (ContentAlign.Left, Str.Widget_Align_Left, Glyphs.AlignLeft),
            (ContentAlign.Center, Str.Widget_Align_Center, Glyphs.AlignCenter),
            (ContentAlign.Right, Str.Widget_Align_Right, Glyphs.AlignRight));
    }

    /// <summary>[S-6593] The background image: its file's name, Choose, and [S-20354] Remove while any selected widget has one.</summary>
    public static SettingsSubmenu Image(QuickSetOffer offer, Action choose, Action remove)
    {
        ArgumentNullException.ThrowIfNull(offer);
        List<SettingsLine> lines = [new SettingsCommand("image/choose", Str.Shell_Fill_ImageChoose.Text(), null, choose)];
        if (offer.BackgroundImage is not "")
        {
            lines.Add(new SettingsCommand("image/remove", Str.Shell_Fill_ImageRemove.Text(), null, remove));
        }

        return new SettingsSubmenu("image", Str.Shell_Fill_Image.Text(), Glyphs.Photo, lines)
        {
            Value = offer.BackgroundImage is { } image ? BackgroundImage.Name(image) : Str.Groups_Page_Mixed.Text(),
        };
    }

    /// <summary>A choice of one the selected widgets share, or differ in (<paramref name="held"/> null: none holds, Mixed); the one that holds picks nothing.</summary>
    private static SettingsChoice OneOf<T>(string key, Str text, string glyph, T? held, Action<T> pick, params (T Value, Str Name, string? Glyph)[] options)
        where T : struct, Enum
        => new(key, text.Text(), glyph,
        [
            .. options.Select(o =>
            {
                var holds = held is { } now && EqualityComparer<T>.Default.Equals(now, o.Value);
                return new SettingsRadio(key + "/" + o.Value, o.Name.Text(), holds, () =>
                {
                    if (!holds)
                    {
                        pick(o.Value);
                    }
                })
                {
                    Glyph = o.Glyph,
                };
            }),
        ])
        {
            Value = held is null ? Str.Groups_Page_Mixed.Text() : null,
        };

    /// <summary>
    /// [S-23430] What the Layout tab holds for <paramref name="offer"/>, in order: Background first ([S-20067]), the looks to
    /// choose, Alignment where the widget's content is one block to place (never on the Appearance tab), then what the look
    /// held draws. Alignment stands under the looks since the look decides whether there is one ([S-20064]).
    /// </summary>
    public static IReadOnlyList<LayoutLine> LayoutLines(QuickSetOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        var lines = new List<LayoutLine> { LayoutLine.Ground };
        if (offer.HasLooks)
        {
            lines.Add(LayoutLine.Looks);
        }

        if (offer.CanAlign)
        {
            lines.Add(LayoutLine.Align);
        }

        lines.Add(LayoutLine.Own);
        return lines;
    }

    /// <summary>
    /// [S-20064] The lines of the Appearance tab for <paramref name="offer"/>, in order, each with whether it reaches a selected
    /// widget as it is now. A line of something the widgets do not have (items, a scale) is not there; one whose
    /// deciding setting, Background, stands on the Layout tab is there and greyed.
    /// </summary>
    public static IReadOnlyList<(AppearanceLine Line, bool Works)> AppearanceLines(QuickSetOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        var lines = new List<(AppearanceLine, bool)>();

        // The colour paints a card, the widget's own or its items'; the picture is drawn on its own alone.
        lines.Add((AppearanceLine.Background, offer.PaintsCard));
        if (offer.HasItems)
        {
            lines.Add((AppearanceLine.Items, true));

            // [S-6574] The text on items: not where every item drawn is a track, which it never reaches.
            if (offer.HasItemText)
            {
                lines.Add((AppearanceLine.ItemText, true));
            }
        }

        lines.Add((AppearanceLine.Image, offer.HasCard));

        // [S-6532] None for desktop icons alone, drawn at 1.
        if (offer.CanScale)
        {
            lines.Add((AppearanceLine.Scale, true));
        }

        return lines;
    }

    /// <summary>[S-2345] [S-2378] The tab a section stands on: Appearance and Style their own, every other Settings.</summary>
    public static SelectionTab TabOf(SelectionSection section) => section switch
    {
        SelectionSection.Appearance => SelectionTab.Appearance,
        SelectionSection.Style => SelectionTab.Style,
        _ => SelectionTab.Settings,
    };

    /// <summary>
    /// [S-2345] The tabs of <paramref name="sections"/>, in order, each with its sections: Settings while one
    /// stands on it, then Style ([S-2378]), then Appearance. One tab alone is no strip: its sections stand under the header card.
    /// </summary>
    public static IReadOnlyList<(SelectionTab Tab, IReadOnlyList<SelectionSection> Sections)> Tabs(IReadOnlyList<SelectionSection> sections)
    {
        ArgumentNullException.ThrowIfNull(sections);
        return
        [
            .. Enum.GetValues<SelectionTab>()
                .Select(tab => (tab, (IReadOnlyList<SelectionSection>)[.. sections.Where(s => TabOf(s) == tab)]))
                .Where(t => t.Item2.Count > 0),
        ];
    }

    /// <summary>[S-2345] [S-19920] A tab's words: Content, Layout, Appearance.</summary>
    public static string TabTitle(SelectionTab tab) => tab switch
    {
        SelectionTab.Settings => Str.EditBar_Page_ContentTab.Text(),
        SelectionTab.Style => Str.EditBar_Page_LayoutTab.Text(),
        SelectionTab.Appearance => Str.Settings_Section_Appearance.Text(),
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, "not a tab"),
    };

    /// <summary>[S-2342] [S-11754] A section's heading; one alone on its tab has the tab's words, which the page says once ([S-19920]).</summary>
    public static string Heading(SelectionSection section) => section switch
    {
        SelectionSection.Shows => Str.EditBar_Page_Shows.Text(),
        SelectionSection.Shared => Str.Groups_Page_Shared.Text(),
        SelectionSection.Style => Str.EditBar_Page_LayoutTab.Text(),
        SelectionSection.Appearance => Str.Settings_Section_Appearance.Text(),
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, "not a section"),
    };
}
