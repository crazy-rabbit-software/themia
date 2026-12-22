using System.Text.Json.Serialization.Metadata;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Kit;

namespace Themia.Sdk;

/// <summary>
/// [S-6901] Declares a widget module: its id and the class the host creates. Read at build time by
/// the registry generator, never at run time.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ThemiaWidgetAttribute(string id, Type module) : Attribute
{
    public string Id { get; } = id;

    public Type Module { get; } = module;
}

/// <summary>
/// [S-6901] Marks a widget module project as a family (owner, 2026-11-19: widgets split into smaller pieces, one
/// reading each): it declares several widgets, each a kind of its own with its own id, sharing the project's code
/// (the weather facts: one kind per fact). Without it a module project declares the one widget its name says.
/// </summary>
[AttributeUsage(AttributeTargets.Assembly)]
public sealed class ThemiaWidgetFamilyAttribute : Attribute;

/// <summary>[S-6901] Declares a provider module (an account or data service).</summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
public sealed class ThemiaProviderAttribute(string id, Type module) : Attribute
{
    public string Id { get; } = id;

    public Type Module { get; } = module;
}

/// <summary>
/// [S-14713] A removed graph kind a single metric stands in for (owner, 2026-11-21: "i think it would be good if we merge all
/// the different graph types into the general metric widget"; a placed one is replaced in place, as the facts cards were,
/// owner 2026-11-20: "Replace in place"): the removed kind's id and, where several metrics share it out by what it drew, the
/// config's key and the value it held for this one (<see cref="When"/>, compared ignoring case; null: every one the others
/// do not take). A placed one becomes this kind in its spot with its graph shown (its trend Line), its place, drive, adapter
/// or host, its chart look and its span (the graph's window or span, renamed to the metric's).
/// </summary>
public sealed record MergeFrom(string Kind)
{
    /// <summary>The config's key and the value it held for this kind; null for the rest.</summary>
    public (string Key, string Value)? When { get; init; }

    /// <summary>
    /// [S-16230] The removed kind was a part of this one, which is back: a placed one folds into it in place (the load's
    /// <c>KindFolds</c>), never replaced one for one. Null: it is replaced.
    /// </summary>
    public MergeFold? Fold { get; init; }

    /// <summary>
    /// [S-16690] What a placed one of the removed kind sets on its config as it becomes this kind (<see cref="MergeFold.Alone"/>):
    /// the config's key and the value it is given (a quick setting's <c>target</c> and <c>wifi</c>). Null: nothing.
    /// </summary>
    public (string Key, string Value)? Sets { get; init; }

    /// <summary>
    /// [S-16511] [S-19000] What the folded part showed, kept on the widget it folds into: the parts it showed of the kind's
    /// whole set (the cover, the times and the bar of the now-playing parts). The card a group of touching parts becomes shows
    /// the union of its members' and hides the rest (<c>KindFolds</c> writes its <see cref="MergeParts.Key"/>). An entry naming
    /// the declaring kind itself says what a card of it without that key showed. Null: the part adds nothing.
    /// </summary>
    public MergeParts? Shows { get; init; }

    /// <summary>
    /// [S-16638] The config keys a placed one takes in this kind when it is replaced (a JSON object: a single metric's
    /// <c>{"trend":"Line"}</c>, its graph shown; the drives list's <c>{"kinds":["External","Optical"]}</c>, the removable
    /// drives it showed), over what it held; null: none. Read once at the load's kind pass, a bad one logged and skipped.
    /// </summary>
    public string? Writes { get; init; }
}

/// <summary>
/// [S-16511] [S-19005] What a folded part showed: its parts' wire names (<paramref name="Shows"/>) of every part the kind has
/// (<paramref name="All"/>), so the fold can write the parts left out.
/// </summary>
public sealed record MergeParts(IReadOnlyList<string> Shows, IReadOnlyList<string> All)
{
    /// <summary>The config's key of the parts left out, the same on every kind ([S-19005]).</summary>
    public const string Key = "hiddenParts";
}

/// <summary>[S-16230] How a placed part of a removed kind folds back into the widget it was split from.</summary>
public enum MergeFold
{
    /// <summary>With the parts and cards of the kind it touches: one card at the union of their boxes, once per group.</summary>
    Touching,

    /// <summary>Into each card of the kind right under it, which grows up over it; with none, it becomes the kind in its box.</summary>
    Under,

    /// <summary>
    /// [S-16200] A kind that stays (a single metric that was one of the parts): folded in with the parts it touches, as one of
    /// them, but never a group's start or a link between parts; a card of it no part touches stays what it is.
    /// </summary>
    Joins,

    /// <summary>
    /// [S-16690] A kind merged into one kind of presets (a quick setting's toggle, owner 2026-11-23: "they should actually be
    /// merged into one widget"; "Toggles should stay apart"): each placed one becomes the kind alone, in its own box, with
    /// its id, settings and look, its <see cref="MergeFrom.Sets"/> written; never joined with another.
    /// </summary>
    Alone,
}

/// <summary>
/// [S-6902] What the host knows of a widget without its UI: one record per widget, in place of the
/// per-kind tables the host used to keep (docs/WIDGET-KIT.md section 4.3). A member is added here
/// when a table moves onto it, and the table goes in the same commit.
/// </summary>
public sealed record WidgetDescriptor
{
    /// <summary>The widget's id ([S-6900]): its config's discriminator in state.json.</summary>
    public required WidgetId Id { get; init; }

    /// <summary>[S-6903] Its config's type: the member of the config union written with <see cref="Id"/> as its discriminator.</summary>
    public required Type ConfigType { get; init; }

    /// <summary>A new config with the widget's defaults; always a <see cref="ConfigType"/>.</summary>
    public required Func<WidgetConfig> CreateDefault { get; init; }

    /// <summary>[S-6903] The source-generated JSON metadata that knows <see cref="ConfigType"/> (AOT: no reflection).</summary>
    public required IJsonTypeInfoResolver Json { get; init; }

    /// <summary>[S-6909] Its name, from its own string table: read in the current language each time.</summary>
    public required LocalText Label { get; init; }

    /// <summary>
    /// [S-11709] Its tile's name on the add page where that is not the kind's own: a kind of two sources
    /// whose tile makes one of them (the desktop icon's tile makes an own icon, "Shortcut"). Null, the
    /// rule: the tile is called what the kind is.
    /// </summary>
    public LocalText? AddLabel { get; init; }

    /// <summary>[S-11709] What its tile on the add page is called, in the current language.</summary>
    public string TileName => (AddLabel ?? Label).Text();

    /// <summary>The picker's one line under the name.</summary>
    public required LocalText Description { get; init; }

    /// <summary>[S-1115] The facts its description's placeholders take ("15-minute steps"), written in the language's digits.</summary>
    public IReadOnlyList<StringArg> DescriptionFacts { get; init; } = [];

    /// <summary>Segoe Fluent Icons code point: the picker, the Set up prompt, the settings search.</summary>
    public required string Glyph { get; init; }

    private readonly Func<WidgetConfig, WidgetSizing> _sizing = static _ => throw new InvalidOperationException("no sizing");

    /// <summary>
    /// [S-2438] The sizes the widget may take, from its config alone: a pure function, so the host, the
    /// renders and the tests ask it as often as they like. [S-10] A new widget lands at its Natural.
    /// [S-12411] A kind sets the range its content needs; what this hands out is that range relaxed
    /// (<see cref="SizeStretch.Relax"/>): the one sizing every caller sees.
    /// </summary>
    public required Func<WidgetConfig, WidgetSizing> Sizing
    {
        get => _sizing;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _sizing = Handed(value);
        }
    }

    /// <summary>What a kind's own range is handed out as: relaxed ([S-12411]), its least holding the message it can show ([S-18674]).</summary>
    private Func<WidgetConfig, WidgetSizing> Handed(Func<WidgetConfig, WidgetSizing> own)
        => config => HoldsMessage(config) ? MessageLayout.Holding(SizeStretch.Relax(own(config))) : SizeStretch.Relax(own(config));

    private readonly Func<WidgetConfig, WidgetSizing>? _transparentSizing;

    /// <summary>
    /// [S-20059] The sizes the widget may take while it is Transparent (<see cref="WidgetGround"/>), where they are not
    /// <see cref="Sizing"/>'s: a list whose items then stand apart as cards of their own. Null for every other kind, which
    /// never sees its ground. Relaxed as <see cref="Sizing"/> is.
    /// </summary>
    public Func<WidgetConfig, WidgetSizing>? TransparentSizing
    {
        get => _transparentSizing;
        init => _transparentSizing = value is null ? null : Handed(value);
    }

    /// <summary>[S-20059] The sizing of <paramref name="config"/> on <paramref name="ground"/>.</summary>
    public WidgetSizing SizingOn(WidgetGround ground, WidgetConfig config)
        => (ground == WidgetGround.Transparent ? TransparentSizing ?? Sizing : Sizing)(config);

    /// <summary>
    /// [S-18674] The kind's own view shows the message base with an action when its load fails (an online face: Retry), whatever
    /// its config; its least then holds the message whole (<see cref="MessageLayout.Holding"/>).
    /// </summary>
    public bool ShowsMessage { get; init; }

    /// <summary>
    /// [S-18674] Whether a widget of <paramref name="config"/> can show the message with its action: its own view's
    /// (<see cref="ShowsMessage"/>), a kit list's states, or the card's Set up while it waits for setup.
    /// </summary>
    public bool HoldsMessage(WidgetConfig config)
        => ShowsMessage || config is IKitConfig || (config is ISetupRule { SetsUpInPlace: false } setup && setup.NeedsSetup(FeatureSet.None));

    /// <summary>[S-2438] The sizing of <paramref name="config"/> (the defaults when null).</summary>
    public WidgetSizing SizingOf(WidgetConfig? config = null) => Sizing(config ?? CreateDefault());

    /// <summary>[S-10] Where a new widget of the kind lands, in DIPs: its default config's Natural.</summary>
    public SizeDip Natural => SizingOf().Natural;

    /// <summary>[S-6907] Its home in the add menu's tree, and its place among Popular's rows if it is one.</summary>
    public required AddPlacement Add { get; init; }

    /// <summary>[S-6905] What its card offers; stated in full by every widget.</summary>
    public required WidgetTraits Traits { get; init; }

    /// <summary>
    /// [S-943] Curated search words, English only on purpose (search indexes the translated name and
    /// description beside the English ones): what the widget shows ("wifi"), the vendor or protocol
    /// behind it ("outlook", "imap"), the job it does ("timer") and the other common spelling ("todo").
    /// </summary>
    public IReadOnlyList<string> Keywords { get; init; } = [];

    /// <summary>
    /// [S-943] [S-6910] The providers whose accounts it reads, by id: each is a registered provider,
    /// and their ids are searched as their own field, so "google" finds every widget that can show a
    /// Google account.
    /// </summary>
    public IReadOnlyList<ProviderId> Providers { get; init; } = [];

    /// <summary>
    /// [S-11905] What the kind takes part in on its view's links: the topics it publishes and those it
    /// follows. Its code names exactly these (the conformance test); SPEC's topic table is made from them.
    /// </summary>
    public Themia.Core.Links.LinkUse Links { get; init; } = Themia.Core.Links.LinkUse.None;

    /// <summary>
    /// [S-14713] The removed graph kinds this kind stands in for (the wind graph is the Wind metric with its graph): a placed
    /// one is replaced in place on load by this kind, its graph shown. Empty for every other kind.
    /// </summary>
    public IReadOnlyList<MergeFrom> Merges { get; init; } = [];

    /// <summary>
    /// [S-16680] The entries the kind is offered as, each as if a widget of its own (<see cref="WidgetPreset"/>): the add
    /// page, its search, the gallery, the ready-made groups and the first-run seed list one per preset in place of the
    /// kind's one. Empty, the rule: the kind is offered as itself.
    /// </summary>
    public IReadOnlyList<WidgetPreset> Presets { get; init; } = [];

    /// <summary>[S-16680] What the add page and the gallery offer of it: one pick per preset, or the kind itself.</summary>
    public IReadOnlyList<WidgetPick> Picks => Presets.Count == 0 ? [new WidgetPick(Id)] : [.. Presets.Select(p => new WidgetPick(Id, p.Key))];

    /// <summary>The name in the current language, read each time so a language switch reaches every caller.</summary>
    public string Name => Label.Text();

    /// <summary>The description in the current language, its facts filled.</summary>
    public string Describe() => Describe(Strings.Current);

    /// <summary>The description in <paramref name="locale"/>, its facts filled.</summary>
    public string Describe(Locale locale) => Description.Format(locale, [.. DescriptionFacts]);
}
