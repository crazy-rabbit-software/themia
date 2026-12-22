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
/// <param name="SetItemTextColor">[S-6544] The widgets' own item text colour, or empty for the app-wide one.</param>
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
    Action<string> SetItemTextColor,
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

    /// <summary>[S-2380] The widget the Layout tab pictures (the first selected, as it is now); null: the looks are named alone.</summary>
    public Func<WidgetInstance?>? Subject { get; init; }

    /// <summary>[S-2380] What the Layout tab's pictures are drawn on; null: the looks are named alone.</summary>
    public StyleGround? Looks { get; init; }
}

/// <summary>[S-3731] What the selected cards show while a value is tried: a scale or a fill not yet kept.</summary>
internal sealed record CardPreview(double? Scale = null, FillChoice? Background = null, FillChoice? Items = null);

/// <summary>
/// [S-2340]..[S-2343] [S-11754] [S-11755] The selection's page as rows, after Karpo's widget page
/// (karpo-app, docs/widgets.md §529): the header card (the kind's glyph on a tile, the widget's name over
/// its kind, Cut / Copy / Remove); then What it shows (the widget's own lines), Style ([S-2378]: every look pictured, what
/// the look held draws under them) and Appearance (alignment, background, item background, item text, background image, scale). Several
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

        // [S-2378] [S-3590] The base line, where the item's base is the look, is the Layout tab's alone: out of the widget's lines.
        var baseLine = offer.BaseKind is null ? null : widget?.Lines.OfType<SettingsChoice>().FirstOrDefault(l => l.Shares == SharedSettings.ItemBase.Key);
        var own = widget is null ? [] : Without(widget.Lines, baseLine);
        var sections = new List<PageSection>();
        var shown = SelectionPage.Sections(model, own.Any(l => l is not SettingsSeparator));
        foreach (var section in shown)
        {
            var rows = section switch
            {
                SelectionSection.Shows => PageRows.Of(own, "w"),
                SelectionSection.Shared => Shared(model, commands),
                // [S-20051] [S-20067] What the widget stands on is every page's, the first line, before its looks and their lines.
                SelectionSection.Style =>
                [
                    Ground(offer, commands),
                    .. offer.HasLooks ? Style(model, commands, widget, baseLine) : PageRows.Of(widget?.StyleLines ?? [], "style/w"),
                ],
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

    /// <summary><paramref name="lines"/> without <paramref name="gone"/>, a separator it leaves at an end or twice in a row gone with it.</summary>
    private static List<SettingsLine> Without(IReadOnlyList<SettingsLine> lines, SettingsLine? gone)
    {
        if (gone is null)
        {
            return [.. lines];
        }

        var kept = new List<SettingsLine>(lines.Count);
        foreach (var line in lines)
        {
            if (ReferenceEquals(line, gone) || (line is SettingsSeparator && (kept.Count == 0 || kept[^1] is SettingsSeparator)))
            {
                continue;
            }

            kept.Add(line);
        }

        if (kept.Count > 0 && kept[^1] is SettingsSeparator)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        return kept;
    }

    /// <summary>[S-2340] [S-11754] The header card: the kind, the name, its tools (their words with their keys).</summary>
    private static PageHeader HeaderCard(SelectionModel model, SelectionCommands commands, IReadOnlyList<WidgetPick> kinds)
    {
        var offer = model.Offer;
        string Verb(Str one, Str many) => offer.Count > 1 ? many.Plural(offer.Count) : one.Text();
        PageTool Tool(string key, string glyphOf, string words, KeyChord chord, Action? run) => new(
            key,
            glyphOf,
            Str.Shell_Menu_LabelWithShortcut.Format(("label", words), ("shortcut", KeyChordText.Format(chord))),
            null,
            run ?? (() => { }),
            run is null);

        List<PageTool> tools = [];

        if (commands.Cut is not null || commands.Copy is not null || commands.Delete is not null)
        {
            tools.Add(Tool("cut", Glyphs.Cut, Verb(Str.CtxMenu_Cut, Str.Shell_Card_CutMany), KeyChord.Ctrl(ChordKey.X), commands.Cut));
            tools.Add(Tool("copy", Glyphs.Copy, Verb(Str.CtxMenu_Copy, Str.Shell_Card_CopyMany), KeyChord.Ctrl(ChordKey.C), commands.Copy));

            // [S-5524] Desktop items' widgets leave this view only: the files stay on the desktop.
            tools.Add(Tool("remove", Glyphs.Delete, offer.RemovesFromView ? Str.Desktop_Delete_FromView.Text() : Verb(Str.Common_Delete, Str.Shell_Card_DeleteMany), KeyChord.Plain(ChordKey.Delete), commands.Delete));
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

    /// <summary>
    /// [S-20051] Background (owner, 2026-12-22, WR-126): the widget on its Card, or Transparent; Mixed while the selected
    /// widgets differ. The one place a widget's card is taken away or given back: Appearance dresses the card it has ([S-20053]).
    /// </summary>
    private static PageRow Ground(QuickSetOffer offer, SelectionCommands commands)
    {
        (WidgetGround Value, string Name)[] grounds =
        [
            (WidgetGround.Card, Str.Shell_Ground_Card.Text()),
            (WidgetGround.Transparent, Str.Shell_Fill_Transparent.Text()),
        ];
        return new PageRow("ground", SettingsRowKind.Choice)
        {
            Text = Str.Settings_Style_BgLabel.Text(),
            Icon = PageRows.IconOf(Glyphs.Surface, null),
            IconKey = Glyphs.Surface,
            Value = offer.Ground is { } held ? grounds.Single(g => g.Value == held).Name : Mixed,
            Rows =
            [
                .. grounds.Select(g => new PageRow("ground/" + g.Value, SettingsRowKind.Radio)
                {
                    Text = g.Name,
                    Holds = offer.Ground == g.Value,
                    Run = () => commands.SetGround?.Invoke(g.Value),
                }),
            ],
        };
    }

    /// <summary>
    /// [S-2378] [S-2379] [S-2380] Style: every look as a picture of the widget in it (<see cref="StyleGallery"/>), its option
    /// row picking it as the Style picker did (the style through <see cref="SelectionCommands.SetStyle"/>; the base through
    /// the module's own base line, or the shared one setting every holder); under them what the look held draws ([S-3719]).
    /// [S-19926] A list widget's looks are its kinds of list: the dropdown "List type" in place of the pictures.
    /// </summary>
    private static List<PageRow> Style(SelectionModel model, SelectionCommands commands, WidgetMenuLines? widget, SettingsChoice? baseLine)
    {
        var offer = model.Offer;
        if (offer.IsList)
        {
            List<SettingsLine> lines = [.. widget?.StyleLines ?? []];
            if (SelectionPage.ListType(offer, commands.SetStyle) is { } type)
            {
                lines.Insert(0, type);
            }

            return PageRows.Of(lines, "style/w");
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
        else if (offer.BaseKind is not null)
        {
            // The base line's options are the bases' in their order (ItemMenuLines.Base): the one's own, or the several's shared.
            var line = baseLine ?? (model.BaseRow is { } shared ? commands.SharedLines?.Invoke(shared).OfType<SettingsChoice>().FirstOrDefault(l => l.Shares == SharedSettings.ItemBase.Key) : null);
            if (line is { } choice && choice.Options.Count == ItemBases.All.Count)
            {
                for (var i = 0; i < choice.Options.Count; i++)
                {
                    var itemBase = ItemBases.All[i];
                    var radio = choice.Options[i];
                    Add("style/" + itemBase, radio.Text, offer.Base == itemBase, radio.Pick, config => ((IItemBase)config).Base = itemBase);
                }
            }
        }

        var rows = new List<PageRow>
        {
            new("style/looks", SettingsRowKind.Preview)
            {
                Text = Str.Styles_Label.Text(),
                Rows = options,
                Looks = looks,
                Picker = () => new StyleGallery(new PageRow("style/looks", SettingsRowKind.Preview) { Text = Str.Styles_Label.Text() }, commands.Looks),
                // [S-2361] What the pictures draw: a look's widget changed (another setting of it) draws them again.
                PickerKey = string.Join('\u001f', looks.Select(l => System.Text.Json.JsonSerializer.Serialize(l.Widget, Themia.Core.Storage.StateJson.WidgetInstance))),
            },
        };

        // [S-3735] Under the looks what the one held draws, as under the Style picker before.
        if (widget is { StyleLines.Count: > 0 })
        {
            rows.AddRange(PageRows.Of(widget.StyleLines, "style/w"));
        }

        return rows;
    }

    /// <summary>
    /// [S-3723] Appearance: the lines <see cref="SelectionPage.AppearanceLines"/> names, in its order; [S-20064] one that reaches
    /// nothing on the selected widgets now is greyed and says what it needs.
    /// </summary>
    private static List<PageRow> Appearance(QuickSetOffer offer, SelectionCommands commands) =>
    [
        .. SelectionPage.AppearanceLines(offer).Select(l =>
        {
            var row = l.Line switch
            {
                AppearanceLine.Align => AlignRow(offer, commands),
                AppearanceLine.Background => BackgroundRow(offer, commands),
                AppearanceLine.Items => ItemsRow(offer, commands),
                AppearanceLine.ItemText => ItemTextRow(offer, commands),
                AppearanceLine.Image => ImageRow(offer, commands),
                AppearanceLine.Scale => ScaleRow(offer, commands),
                _ => throw new ArgumentOutOfRangeException(nameof(offer), l.Line, "not a line of the Appearance tab"),
            };
            return l.Works ? row : row with { Disabled = true, Caption = Str.Shell_Ground_NeedsCard.Text() };
        }),
    ];

    private static PageRow AlignRow(QuickSetOffer offer, SelectionCommands commands)
    {
        (ContentAlign Value, string Glyph, Str Name)[] align =
        [
            (ContentAlign.Left, Glyphs.AlignLeft, Str.Widget_Align_Left),
            (ContentAlign.Center, Glyphs.AlignCenter, Str.Widget_Align_Center),
            (ContentAlign.Right, Glyphs.AlignRight, Str.Widget_Align_Right),
        ];
        var at = Array.FindIndex(align, o => o.Value == offer.Align);
        return new PageRow("align", SettingsRowKind.Choice)
        {
            Text = Str.Widget_Align_Label.Text(),
            Value = at >= 0 ? align[at].Name.Text() : Mixed,
            Icon = PageRows.IconOf(at >= 0 ? align[at].Glyph : Glyphs.AlignLeft, null),
            IconKey = at >= 0 ? align[at].Glyph : Glyphs.AlignLeft,
            Rows =
            [
                .. align.Select(o => new PageRow("align/" + o.Value, SettingsRowKind.Radio)
                {
                    Text = o.Name.Text(),
                    Icon = PageRows.IconOf(o.Glyph, null),
                    IconKey = o.Glyph,
                    Holds = offer.Align == o.Value,
                    Run = () => commands.SetAlign?.Invoke(o.Value),
                }),
            ],
        };
    }

    /// <summary>[S-20053] The card's colour: no Transparent here, that is Background's on the Layout tab.</summary>
    private static PageRow BackgroundRow(QuickSetOffer offer, SelectionCommands commands) => new("background", SettingsRowKind.Colour)
    {
        Text = Str.Shell_Fill_BackgroundColour.Text(),
        Colour = MenuColour.OfFill(offer.Background, commands.SetBackground,
            new FillChoiceOptions { DefaultLabel = Str.Common_Default.Text(), DefaultColor = AppBackgroundColour, AllowTransparent = false },
            fill => commands.Preview?.Invoke(fill is null ? null : new CardPreview(Background: fill))),
    };

    private static PageRow ItemsRow(QuickSetOffer offer, SelectionCommands commands) => new("items", SettingsRowKind.Colour)
    {
        Text = Str.Shell_Items_Background.Text(),
        Colour = MenuColour.OfFill(offer.Items, commands.SetItemBackground,
            new FillChoiceOptions { DefaultLabel = Str.Common_Default.Text(), DefaultColor = AppItemColour },
            fill => commands.Preview?.Invoke(fill is null ? null : new CardPreview(Items: fill))),
    };

    private static PageRow ItemTextRow(QuickSetOffer offer, SelectionCommands commands) => new("itemText", SettingsRowKind.Colour)
    {
        Text = Str.Shell_Items_TextShort.Text(),
        Colour = MenuColour.Of(offer.ItemText, commands.SetItemTextColor,
            new ColorChoiceOptions { DefaultLabel = Str.Common_Default.Text(), Presets = ColorPresets.Surfaces, DefaultColor = AppItemTextColour }),
    };

    /// <summary>[S-6593] The background image, under the content; Windows' picker chooses one.</summary>
    private static PageRow ImageRow(QuickSetOffer offer, SelectionCommands commands)
    {
        var image = offer.BackgroundImage;
        return new PageRow("image", SettingsRowKind.Expander)
        {
            Text = Str.Shell_Fill_Image.Text(),
            Value = image is null ? Mixed : BackgroundImage.Name(image),
            Icon = PageRows.IconOf(Glyphs.Photo, null),
            IconKey = Glyphs.Photo,
            Rows =
            [
                new PageRow("image/choose", SettingsRowKind.Action)
                {
                    Text = Str.Shell_Fill_ImageChoose.Text(),
                    Run = () => _ = FolderBrowse.PickFileAsync(BackgroundImage.Extensions, path => commands.SetBackgroundImage?.Invoke(path)),
                },
                new PageRow("image/remove", SettingsRowKind.Action)
                {
                    Text = Str.Shell_Fill_ImageRemove.Text(),
                    Disabled = image is { Length: 0 },
                    Run = () => commands.SetBackgroundImage?.Invoke(string.Empty),
                },
            ],
        };
    }

    /// <summary>[S-6531] The widgets' own content scale, a number on the stored grain.</summary>
    private static PageRow ScaleRow(QuickSetOffer offer, SelectionCommands commands) => new("scale", SettingsRowKind.Number)
    {
        Text = Str.Widget_Scale_Label.Text(),
        Value = offer.Scale is { } scale ? ScaleText(scale) : Mixed,
        Icon = PageRows.IconOf(Glyphs.Scale, null),
        IconKey = Glyphs.Scale,
        Number = new MenuSlider(offer.Scale, WidgetScale.Min, WidgetScale.Max, WidgetScale.Step, ScaleText, commands.SetScale),
    };

    /// <summary>What the item text's "Default" paints its swatch with: the app-wide colour, or the theme's.</summary>
    private static Windows.UI.Color? AppItemTextColour() => HexBrush.Colour(DesignApplier.Current?.ItemTextColor);

    private static Windows.UI.Color? AppBackgroundColour() => AppColour(DesignApplier.Current?.Background);

    private static Windows.UI.Color? AppItemColour() => AppColour(DesignApplier.Current?.ItemBackground);

    private static Windows.UI.Color? AppColour(FillChoice? fill)
        => fill is { Kind: FillKind.Colour } ? HexBrush.Colour(fill.Colour, FillChoice.Alpha(fill.Opacity) / 255.0) : null;

    private static string ScaleText(double scale) => LocaleFormat.Percent(Strings.Current, WidgetScale.Percent(scale));
}
