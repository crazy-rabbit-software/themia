using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI;
using Windows.Foundation;

namespace Themia.App.Shell;

/// <summary>What the selection's page does, given by the surface (or a render's stand-in), for the widgets it is about.</summary>
/// <param name="SetBackground">[S-3703] [S-6566] The widgets' background.</param>
/// <param name="SetStyle">[S-6008] The widgets' style, by the style enum's value.</param>
/// <param name="SetItemBackground">[S-6521] The widgets' own item background.</param>
/// <param name="SetItemText">[S-6544] The widgets' own item text colours, or none for the app-wide ones.</param>
/// <param name="SetScale">[S-6531] The widgets' own content scale, as a factor.</param>
/// <param name="SetAlign">[S-6584] Where the widgets that can align draw their content.</param>
/// <param name="Cut">[S-2340] Cut the selection, as Ctrl+X does; null: no Cut on this page.</param>
/// <param name="Copy">[S-2340] Copy the selection, as Ctrl+C does.</param>
/// <param name="Delete">[S-2340] Remove the selection, as the Delete key does.</param>
/// <param name="WidgetLines">[S-3719] One widget's own lines, by id, over its live config (asking on pages of their own); null for none.</param>
/// <param name="Preview">[S-3731] Shows the widgets at a value not yet kept (a fill's opacity); null ends it.</param>
/// <param name="SetBackgroundImage">[S-6593] The widgets' background image, a picture's full path or empty to remove it.</param>
/// <param name="SetGround">[S-20051] What the widgets stand on: their card, or nothing.</param>
internal sealed record SelectionCommands(
    Action<FillChoice> SetBackground,
    Action<int> SetStyle,
    Action<FillChoice> SetItemBackground,
    Action<ColourPair> SetItemText,
    Action<double> SetScale,
    Action<ContentAlign>? SetAlign = null,
    Action? Cut = null,
    Action? Copy = null,
    Action? Delete = null,
    Func<string, WidgetMenuLines?>? WidgetLines = null,
    Action<CardPreview?>? Preview = null,
    Action<string>? SetBackgroundImage = null,
    Action<WidgetGround>? SetGround = null)
{
    /// <summary>[S-11751] A shared setting's lines, wired to every widget that holds it (<see cref="SharedRowLines"/>); null: none.</summary>
    public Func<SharedRow, IReadOnlyList<SettingsLine>>? SharedLines { get; init; }

    /// <summary>[S-24994] Take the widget's style and begin painting; null with several selected.</summary>
    public Action? CopyStyle { get; init; }

    /// <summary>[S-25016] The tone of the widgets' file icons: Default the app's, Transparent none.</summary>
    public Action<FillChoice>? SetIconTint { get; init; }

    /// <summary>[S-25020] Whether the widgets stay whole while the others fade unused.</summary>
    public Action<bool>? SetNeverFades { get; init; }

    /// <summary>[S-25025] The font of the widgets' titles; empty for their card's.</summary>
    public Action<string>? SetTitleFont { get; init; }

    /// <summary>[S-25026] The colour of their titles, or none for the theme's.</summary>
    public Action<ColourPair>? SetTitleColour { get; init; }

    /// <summary>[S-25027] Whether their title bars show their buttons only while they are used.</summary>
    public Action<bool>? SetTitleButtonsOnHover { get; init; }

    /// <summary>[S-24919] One colour of the widgets' own, or none for the theme's.</summary>
    public Action<Themia.Sdk.Kit.ColourRole, ColourPair>? SetColour { get; init; }

    /// <summary>[S-24919] All of the widgets' own colours back to the theme's.</summary>
    public Action? ResetColours { get; init; }

    /// <summary>[S-24839] How much of the widgets' background image shows.</summary>
    public Action<double>? SetBackgroundImageOpacity { get; init; }

    /// <summary>[S-24434] Whether a picture that is chosen cannot be shown now; null: not asked.</summary>
    public Func<string, bool>? ImageUnusable { get; init; }

    /// <summary>[S-2380] The widget the Layout tab pictures (the first selected, as it is now); null: the looks are named alone.</summary>
    public Func<WidgetInstance?>? Subject { get; init; }

    /// <summary>[S-2380] What the Layout tab's pictures are drawn on; null: the looks are named alone.</summary>
    public StyleGround? Looks { get; init; }
}

/// <summary>[S-3731] What the selected cards show while a fill, [S-24824] their scale or [S-24839] their picture's opacity is tried, not yet kept.</summary>
internal sealed record CardPreview(FillChoice? Background = null, FillChoice? Items = null, double? Scale = null, double? ImageOpacity = null);

/// <summary>
/// [S-2340]..[S-2343] [S-11754] [S-11755] The selection's page as rows, after Karpo's widget page
/// (karpo-app, docs/widgets.md §529): the header card (the kind's glyph on a tile, the widget's name over
/// its kind, Cut / Copy / Remove); then What it shows (the widget's own lines), Style ([S-2378]: every look pictured, what
/// the look held draws and, for one block of content, Alignment under them) and Appearance (background, the card's colour, item background, item text, background image, scale). Several
/// selected: their count, For all of them (each setting two or more share, once) and what else they share
/// ([S-3702]), never a widget one by one ([S-11755]). [S-2345] Style and Appearance tabs of their own after the rest's Settings. It is where a
/// widget's options are: there is no widget settings page ([S-6536]).
/// </summary>
internal static class SelectionRows
{
    /// <summary>[S-2376] What a mixed selection's value reads: Mixed, as Karpo's (its §528) and the shared lines say it.</summary>
    private static string Mixed => Str.Groups_Page_Mixed.Text();

    /// <summary>
    /// [S-2340] [S-2345] The page for <paramref name="model"/>, <paramref name="kinds"/> what the selected widgets are offered as
    /// (their kinds, [S-16684] or presets): its sections on their tabs.
    /// </summary>
    public static PageModel Of(SelectionModel model, SelectionCommands commands, IReadOnlyList<WidgetPick> kinds)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(commands);

        var offer = model.Offer;
        var widget = offer.TitleWidgetId is { } one ? commands.WidgetLines?.Invoke(one) : null;

        IReadOnlyList<SettingsLine> own = widget?.Lines ?? [];
        var sections = new List<PageSection>();
        var styleLines = widget?.StyleLines.Any(l => l is not SettingsSeparator) == true;
        var shown = SelectionPage.Sections(model, own.Any(l => l is not SettingsSeparator), styleLines);
        foreach (var section in shown)
        {
            var rows = section switch
            {
                SelectionSection.Shows => PageRows.Of(own, "w"),
                SelectionSection.Shared => Shared(model, commands),
                SelectionSection.Style => [.. SelectionPage.LayoutLines(offer, styleLines).SelectMany(line => Layout(line, offer, commands, widget))],
                SelectionSection.Colours => Colours(offer, commands),
                _ => Appearance(offer, commands),
            };

            sections.Add(new PageSection(KeyOf(section), SelectionPage.Heading(section), rows));
        }

        // [S-2345] Two tabs or more, or none: one tab alone is no strip.
        var tabs = SelectionPage.Tabs(shown);
        return new PageModel("selection", sections)
        {
            Header = HeaderCard(model, commands, kinds),
            Tabs = tabs.Count < 2 ? [] : [.. tabs.Select(t => new PageTab(t.Tab.ToString().ToLowerInvariant(), SelectionPage.TabTitle(t.Tab), [.. t.Sections.Select(KeyOf)]))],
        };
    }

    private static string KeyOf(SelectionSection section) => section.ToString().ToLowerInvariant();

    /// <summary>[S-2340] [S-11754] The header card: the kind, the name, its tools (their words with their keys).</summary>
    private static PageHeader HeaderCard(SelectionModel model, SelectionCommands commands, IReadOnlyList<WidgetPick> kinds)
    {
        var offer = model.Offer;
        string Verb(Str one, Str many) => offer.Count > 1 ? many.Plural(offer.Count) : one.Text();
        PageTool Tool(string key, string glyphOf, string words, KeyChord chord, Action? run, string? said = null) => new(
            key,
            glyphOf,
            Str.Shell_Menu_LabelWithShortcut.Format(("label", words), ("shortcut", KeyChordText.Format(chord))),
            null,
            run ?? (() => { }),
            run is null)
        {
            Said = said,
        };

        List<PageTool> tools = [];

        if (commands.Cut is not null || commands.Copy is not null || commands.Delete is not null)
        {
            tools.Add(Tool("cut", Glyphs.Cut, Verb(Str.CtxMenu_Cut, Str.Shell_Card_CutMany), KeyChord.Ctrl(ChordKey.X), commands.Cut, Str.Common_CutDone.Text()));
            tools.Add(Tool("copy", Glyphs.Copy, Verb(Str.CtxMenu_Copy, Str.Shell_Card_CopyMany), KeyChord.Ctrl(ChordKey.C), commands.Copy, Str.Common_Copied.Text()));

            // [S-24994] It closes the page: the widgets to click are under it.
            tools.Add(Tool("copy-style", Glyphs.Personalize, Str.PaintStyle_Copy.Text(), KeyChord.CtrlShift(ChordKey.C), commands.CopyStyle));

            tools.Add(Tool("remove", Glyphs.Delete, Verb(Str.Common_Delete, Str.Shell_Card_DeleteMany), KeyChord.Plain(ChordKey.Delete), commands.Delete));
        }

        var kind = offer.TitleKind ?? offer.CommonKind;
        // [S-16684] A preset's widgets are named and described as the preset.
        var kindName = offer.CommonPick is { Preset: not null } same ? same.Name : kind is { } named ? ModuleCatalog.Of(named).Name : null;
        var name = kindName ?? Str.Shell_Views_WidgetCount.Plural(offer.Count);

        // Under the kind's name what the kind is; under several of one kind how many, under several kinds which.
        var caption = offer.Count != 1
            ? offer.CommonKind is not null ? SelectionPage.Words(offer, id => ModuleCatalog.Of(id).Name) ?? string.Empty : string.Join(", ", kinds.Select(k => k.Name))
            : offer.CommonPick is { Preset: not null } one ? one.Describe() : kind is { } described ? ModuleCatalog.Of(described).Describe() : string.Empty;

        // [S-20282] An experimental kind says so first: the caption is cut at its end.
        caption = offer.Count == 1 && kind is { } tried && ModuleCatalog.Of(tried).Traits.HasFlag(WidgetTraits.Experimental) ? $"{Str.Shell_Widget_Experimental.Text()} · {caption}" : caption;
        return new PageHeader(SelectionPage.Glyph(model), name, caption, tools);
    }

    /// <summary>
    /// [S-11751] For all of them: each setting two or more of the widgets share, once: the line one of
    /// them builds for it, set on every one that holds it; Mixed while they disagree.
    /// </summary>
    private static List<PageRow> Shared(SelectionModel model, SelectionCommands commands)
    {
        var rows = new List<PageRow>();
        if (commands.SharedLines is not { } lines)
        {
            return rows;
        }

        foreach (var shared in model.Shared)
        {
            var built = lines(shared);
            if (built.Count == 0)
            {
                continue;
            }

            if (rows.Count > 0)
            {
                rows.Add(new PageRow("shared/-" + shared.Setting.Key, SettingsRowKind.Break));
            }

            rows.AddRange(PageRows.Of(built, "shared/" + shared.Setting.Key));
        }

        return rows;
    }

    /// <summary>[S-23430] The Layout tab's rows, line by line as <see cref="SelectionPage.LayoutLines"/> orders them.</summary>
    private static List<PageRow> Layout(LayoutLine line, QuickSetOffer offer, SelectionCommands commands, WidgetMenuLines? widget) => line switch
    {
        LayoutLine.Looks => Looks(offer, commands),
        LayoutLine.Align => [PageRows.Of(SelectionPage.Align(offer, to => commands.SetAlign?.Invoke(to)))],

        // [S-3735] Under the looks what the one held draws, as under the Style picker before.
        LayoutLine.Own => PageRows.Of(widget?.StyleLines ?? [], "style/w"),
        _ => throw new ArgumentOutOfRangeException(nameof(line), line, "not a line of the Layout tab"),
    };

    /// <summary>
    /// [S-2378] [S-2379] [S-2380] The looks: every look as a picture of the widget in it (<see cref="StyleGallery"/>), its option
    /// row picking it as the Style picker did (<see cref="SelectionCommands.SetStyle"/>).
    /// [S-19926] A list widget's looks are its kinds of list: the dropdown "List type" in place of the pictures.
    /// </summary>
    private static List<PageRow> Looks(QuickSetOffer offer, SelectionCommands commands)
    {
        if (offer.IsList)
        {
            return SelectionPage.ListType(offer, commands.SetStyle) is { } type ? PageRows.Of([type], "style/w") : [];
        }

        var subject = commands.Subject?.Invoke();
        var options = new List<PageRow>();
        var looks = new List<StyleLook>();
        void Add(string key, string words, bool holds, Action pick, Action<WidgetConfig> swap)
        {
            options.Add(new PageRow(key, SettingsRowKind.Radio) { Text = words, Holds = holds, Run = pick });
            if (subject?.Clone() is { } look)
            {
                // At no place and at scale 1: the picture sizes it ([S-2380]); its id the look's, so the same look reads the same.
                look.Id = key;
                look.Rect = default;
                look.Scale = 1;
                swap(look.Config);
                looks.Add(new StyleLook(key, look));
            }
        }

        if (offer.StyleKind is { } styled)
        {
            foreach (var style in WidgetStyles.For(styled))
            {
                var value = style.Value;
                Add("style/" + value, style.Label.Text(), offer.Style == value, () => commands.SetStyle(value), config => WidgetStyles.Set(config, value));
            }
        }

        return
        [
            new("style/looks", SettingsRowKind.Looks)
            {
                Text = Str.Styles_Label.Text(),
                Icon = PageRows.IconOf(Glyphs.WidgetGallery, null),
                Value = options.FirstOrDefault(o => o.Holds)?.Text ?? Mixed,
                Rows = options,
                Looks = looks,
                Picker = () => new StyleGallery(new PageRow("style/looks", SettingsRowKind.Looks) { Text = Str.Styles_Label.Text() }, commands.Looks),
                // [S-2361] What the pictures draw: a look's widget changed (another setting of it) draws them again.
                PickerKey = string.Join('\u001f', looks.Select(l => System.Text.Json.JsonSerializer.Serialize(l.Widget, Themia.Core.Storage.StateJson.WidgetInstance))),
            },
        ];
    }

    /// <summary>
    /// [S-3723] Appearance: the lines <see cref="SelectionPage.AppearanceLines"/> names, in its order: [S-25135] Background, and under it
    /// what it leaves something to do.
    /// </summary>
    private static List<PageRow> Appearance(QuickSetOffer offer, SelectionCommands commands) =>
    [
        .. SelectionPage.AppearanceLines(offer).Select(line => line switch
        {
            AppearanceLine.Ground => PageRows.Of(SelectionPage.Ground(offer, ground => commands.SetGround?.Invoke(ground))),
            AppearanceLine.Background => BackgroundRow(offer, commands),
            AppearanceLine.Items => ItemsRow(offer, commands),
            AppearanceLine.ItemText => ItemTextRow(offer, commands),
            AppearanceLine.IconTint => IconTintRow(offer, commands),
            AppearanceLine.IconTintStrength => IconTintStrengthRow(offer, commands),
            AppearanceLine.TitleFont => PageRows.Of(SelectionPage.TitleFont(offer, font => commands.SetTitleFont?.Invoke(font))),
            AppearanceLine.TitleColour => TitleColourRow(offer, commands),
            AppearanceLine.TitleButtons => PageRows.Of(SelectionPage.TitleButtons(offer, onHover => commands.SetTitleButtonsOnHover?.Invoke(onHover))),
            AppearanceLine.Fade => PageRows.Of(SelectionPage.Fade(offer, never => commands.SetNeverFades?.Invoke(never))),
            AppearanceLine.Image => ImageRow(offer, commands),
            AppearanceLine.ImageOpacity => ImageOpacityRow(offer, commands),
            AppearanceLine.Scale => ScaleRow(offer, commands),
            _ => throw new ArgumentOutOfRangeException(nameof(offer), line, "not a line of the Appearance tab"),
        }),
    ];

    /// <summary>[S-20053] [S-24356] [S-24846] The card's colour, picked from dots in the row as the accent is, under the name it has on the Appearance page: no Transparent here, that is Background's, the row over it.</summary>
    private static PageRow BackgroundRow(QuickSetOffer offer, SelectionCommands commands) => new("background", SettingsRowKind.Colour)
    {
        Text = Str.SettingsPages_Appearance_CardColour.Text(),
        Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
        IconKey = Glyphs.Eyedropper,
        Caption = offer.Background is null ? Mixed : null,
        Colour = MenuColour.OfFill(offer.Background, commands.SetBackground,
            new FillChoiceOptions { Use = ColourUse.Card, DefaultLabel = Str.Common_Default.Text(), DefaultColor = AppBackgroundColour, AllowTransparent = false, Dark = DesignApplier.IsDark },
            fill => commands.Preview?.Invoke(fill is null ? null : new CardPreview(Background: fill))),
    };

    private static PageRow ItemsRow(QuickSetOffer offer, SelectionCommands commands) => new("items", SettingsRowKind.Colour)
    {
        Text = Str.Shell_Items_Background.Text(),
        Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
        IconKey = Glyphs.Eyedropper,
        Caption = offer.Items is null ? Mixed : null,
        Colour = MenuColour.OfFill(offer.Items, commands.SetItemBackground,
            new FillChoiceOptions { Use = ColourUse.Item, DefaultLabel = Str.Common_Default.Text(), DefaultColor = AppItemColour, Dark = DesignApplier.IsDark },
            fill => commands.Preview?.Invoke(fill is null ? null : new CardPreview(Items: fill))),
    };

    private static PageRow ItemTextRow(QuickSetOffer offer, SelectionCommands commands) => new("itemText", SettingsRowKind.Colour)
    {
        Text = Str.Shell_Items_Text.Text(),
        Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
        IconKey = Glyphs.Eyedropper,
        Caption = offer.ItemText is null ? Mixed : null,
        Colour = MenuColour.OfPair(offer.ItemText, DesignApplier.IsDark, commands.SetItemText,
            new ColorChoiceOptions { Use = ColourUse.ItemText, DefaultLabel = Str.Common_Default.Text(), Presets = ColorPresets.Surfaces, DefaultColor = AppItemTextColour }),
    };

    /// <summary>[S-25016] The tone of the widgets' file icons: the app's, none, or a colour, the same in light and dark.</summary>
    private static PageRow IconTintRow(QuickSetOffer offer, SelectionCommands commands) => new("iconTint", SettingsRowKind.Colour)
    {
        Text = Str.IconTint_Label.Text(),
        Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
        IconKey = Glyphs.Eyedropper,
        Caption = offer.IconTint is null ? Mixed : null,
        Colour = MenuColour.OfFill(offer.IconTint, tint => commands.SetIconTint?.Invoke(tint.Kind == FillKind.Colour ? FillChoice.Of(tint.Colours.Own(DesignApplier.IsDark), tint.Opacity) : tint),
            new FillChoiceOptions
            {
                Use = ColourUse.IconTint,
                DefaultLabel = Str.Common_Default.Text(),
                DefaultColor = () => AppColour(DesignApplier.Current?.IconTint),
                ClearLabel = Str.Settings_Style_None.Text(),
                HasOpacity = false,
                Presets = ColorPresets.Windows,
                Dark = DesignApplier.IsDark,
            }),
    };

    /// <summary>[S-25026] The colour of the widgets' titles, moved to where it reads on each card.</summary>
    private static PageRow TitleColourRow(QuickSetOffer offer, SelectionCommands commands) => new("titleColour", SettingsRowKind.Colour)
    {
        Text = Str.TitleLook_Colour.Text(),
        Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
        IconKey = Glyphs.Eyedropper,
        Caption = offer.TitleColours is null ? Mixed : null,
        Colour = MenuColour.OfPair(offer.TitleColours, DesignApplier.IsDark, colours => commands.SetTitleColour?.Invoke(colours),
            new ColorChoiceOptions { Use = ColourUse.Title, DefaultLabel = Str.Common_Default.Text(), Presets = ColorPresets.Windows, DefaultColor = () => DesignApplier.RoleColour(Themia.Sdk.Kit.ColourRole.TextPrimary) },
            shared: true),
    };

    /// <summary>[S-25016] How strong that tone is.</summary>
    private static PageRow IconTintStrengthRow(QuickSetOffer offer, SelectionCommands commands)
    {
        var tint = offer.IconTint ?? new FillChoice();
        return new("iconTintStrength", SettingsRowKind.Range)
        {
            Text = Str.IconTint_Strength.Text(),
            Value = ScaleText(tint.Opacity),
            Icon = PageRows.IconOf(Glyphs.Opacity, null),
            IconKey = Glyphs.Opacity,
            Number = new MenuSlider(tint.Opacity, IconTint.StrengthMin, 1, IconTint.StrengthStep, ScaleText, strength => commands.SetIconTint?.Invoke(FillChoice.Of(tint.Colours, strength))),
        };
    }

    /// <summary>
    /// [S-24919] The widgets' own colours, a row a slot as it names it, each with Default (the theme's colour as it is now); under them the way back for all of
    /// them, while one is set.
    /// </summary>
    private static List<PageRow> Colours(QuickSetOffer offer, SelectionCommands commands)
    {
        var rows = offer.Colours.Select(colour =>
        {
            var role = colour.Slot.Role;
            return new PageRow("colour/" + Themia.Sdk.Kit.ColourSlots.Key(role), SettingsRowKind.Colour)
            {
                Text = colour.Slot.Label.Text(),
                Icon = PageRows.IconOf(Glyphs.Eyedropper, null),
                IconKey = Glyphs.Eyedropper,
                Caption = colour.Colours is null ? Mixed : null,
                Colour = MenuColour.OfPair(colour.Colours, DesignApplier.IsDark, pair => commands.SetColour?.Invoke(role, pair),
                    new ColorChoiceOptions { Use = ColourUse.Part, DefaultLabel = Str.Common_Default.Text(), Presets = ColorPresets.Windows, DefaultColor = () => DesignApplier.RoleColour(role) },
                    shared: true),
            };
        }).ToList();

        if (offer.Colours.Any(c => c.Colours is not { IsSet: false }))
        {
            rows.Add(PageRows.Of(new SettingsCommand("colour/reset", Str.Widget_Colours_Reset.Text(), Glyphs.Undo, () => commands.ResetColours?.Invoke())));
        }

        return rows;
    }

    /// <summary>[S-6593] The background image, under the content; Windows' picker chooses one.</summary>
    private static PageRow ImageRow(QuickSetOffer offer, SelectionCommands commands) => PageRows.Of(SelectionPage.Image(
        offer,
        () => _ = FolderBrowse.PickFileAsync(BackgroundImage.Extensions, path => commands.SetBackgroundImage?.Invoke(path)),
        () => commands.SetBackgroundImage?.Invoke(string.Empty),
        offer.BackgroundImage is { Length: > 0 } path && commands.ImageUnusable?.Invoke(path) == true));

    /// <summary>[S-24839] How much of the picture shows, seen on the widgets as it is dragged.</summary>
    private static PageRow ImageOpacityRow(QuickSetOffer offer, SelectionCommands commands) => new("imageOpacity", SettingsRowKind.Range)
    {
        Text = Str.Shell_Fill_ImageOpacity.Text(),
        Value = offer.ImageOpacity is { } opacity ? BackgroundImage.OpacityText(opacity) : Mixed,
        Icon = PageRows.IconOf(Glyphs.Opacity, null),
        IconKey = Glyphs.Opacity,
        Number = new MenuSlider(offer.ImageOpacity, BackgroundImage.OpacityMin, 1, BackgroundImage.OpacityStep, BackgroundImage.OpacityText, opacity => commands.SetBackgroundImageOpacity?.Invoke(opacity),
            opacity => commands.Preview?.Invoke(opacity is null ? null : new CardPreview(ImageOpacity: opacity))),
    };

    /// <summary>[S-6531] The widgets' own content scale, a slider on the stored grain ([S-20123]) that shows on them as it is dragged ([S-24824]).</summary>
    private static PageRow ScaleRow(QuickSetOffer offer, SelectionCommands commands) => new("scale", SettingsRowKind.Range)
    {
        Text = Str.Widget_Scale_Label.Text(),
        Value = offer.Scale is { } scale ? ScaleText(scale) : Mixed,
        Icon = PageRows.IconOf(Glyphs.Scale, null),
        IconKey = Glyphs.Scale,
        Number = new MenuSlider(offer.Scale, WidgetScale.Min, WidgetScale.Max, WidgetScale.Step, ScaleText, commands.SetScale,
            scale => commands.Preview?.Invoke(scale is null ? null : new CardPreview(Scale: scale))),
    };

    /// <summary>What the item text's "Default" paints its swatch with: the app-wide colour, or the theme's.</summary>
    private static Windows.UI.Color? AppItemTextColour() => HexBrush.Colour(DesignApplier.Current?.ItemTextColours.In(DesignApplier.IsDark));

    private static Windows.UI.Color? AppBackgroundColour() => AppColour(DesignApplier.Current?.Background);

    private static Windows.UI.Color? AppItemColour() => AppColour(DesignApplier.Current?.ItemBackground);

    private static Windows.UI.Color? AppColour(FillChoice? fill)
        => fill is { Kind: FillKind.Colour } ? HexBrush.Colour(fill.Colours.Ground(DesignApplier.IsDark), FillChoice.Alpha(fill.Opacity) / 255.0) : null;

    private static string ScaleText(double scale) => LocaleFormat.Percent(Strings.Current, WidgetScale.Percent(scale));
}
