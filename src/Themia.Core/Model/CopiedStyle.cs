using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-24992] One thing a copied style holds: the stored fields it is kept in, and how it goes from one widget to another.</summary>
/// <param name="Fields">The stored fields, as <c>Type.field</c> in the state file: what the guard test counts as decided.</param>
/// <param name="Copy">Onto the second widget from the first, where both have it; whether the second changed.</param>
public sealed record StylePart(IReadOnlyList<string> Fields, Func<WidgetInstance, WidgetInstance, bool> Copy);

/// <summary>
/// [S-24990]..[S-24993] What "Copy style" takes from one widget to another of any kind: <see cref="Parts"/>, the one list of it,
/// beside the look's own fields (<see cref="ViewWidget.CopyLookFrom"/>). A part both have is carried, one the other lacks is
/// left out. What a widget shows, its data, its size and its place are never in it.
/// <para>
/// A field added to a widget's look, its head or a fence belongs either here or in <see cref="NotStyle"/>:
/// <c>CopiedStyleTests</c> fails on one that is in neither.
/// </para>
/// </summary>
public static class CopiedStyle
{
    public static IReadOnlyList<StylePart> Parts { get; } =
    [
        // What it stands on and the card's colour and opacity: one fill ([S-20050]).
        new(["ViewWidget.background"], (from, to) => !to.Background.SameAs(from.Background) && Set(() => to.Background = from.Background.Clone())),

        new(["ViewWidget.backgroundImage", "ViewWidget.backgroundImageOpacity"], (from, to) =>
            (!string.Equals(from.BackgroundImage, to.BackgroundImage, StringComparison.Ordinal) || !from.BackgroundImageOpacity.Equals(to.BackgroundImageOpacity))
            && Set(() =>
            {
                to.BackgroundImage = from.BackgroundImage;
                to.BackgroundImageOpacity = from.BackgroundImageOpacity;
            })),

        // [S-6571] The items' colours, between widgets that draw items now.
        new(["ViewWidget.itemBackground"], (from, to) => ItemKinds.Draws(from) && ItemKinds.Draws(to)
            && !to.ItemBackground.SameAs(from.ItemBackground) && Set(() => to.ItemBackground = from.ItemBackground.Clone())),
        new(["ViewWidget.itemTextColours"], (from, to) => ItemKinds.Draws(from) && ItemKinds.Draws(to)
            && !to.ItemTextColours.SameAs(from.ItemTextColours) && Set(() => to.ItemTextColours = from.ItemTextColours)),

        // [S-25016] The tone of its file icons, between widgets that show some.
        new(["ViewWidget.iconTint"], (from, to) => ItemKinds.ShowsFileIcons(from.Kind) && ItemKinds.ShowsFileIcons(to.Kind)
            && !to.IconTint.SameAs(from.IconTint) && Set(() => to.IconTint = from.IconTint.Clone())),

        // [S-25020] Whether it stays whole while the others fade; a desktop icon has no say in it.
        new(["ViewWidget.neverFades"], (from, to) => QuickSet.HasFade(from) && QuickSet.HasFade(to)
            && to.NeverFades != from.NeverFades && Set(() => to.NeverFades = from.NeverFades)),

        // [S-25025] [S-25026] The title's font and colour between widgets with a title bar, whether it stands now or not ([S-25027]: and how its buttons show, where there are some).
        new(["ViewWidget.titleFont"], (from, to) => TitleLook.Has(from) && TitleLook.Has(to)
            && !string.Equals(from.TitleFont, to.TitleFont, StringComparison.OrdinalIgnoreCase) && Set(() => to.TitleFont = from.TitleFont)),
        new(["ViewWidget.titleColours"], (from, to) => TitleLook.Has(from) && TitleLook.Has(to)
            && !to.TitleColours.SameAs(from.TitleColours) && Set(() => to.TitleColours = from.TitleColours)),
        new(["ViewWidget.titleButtonsOnHover"], (from, to) => TitleLook.HasButtons(from) && TitleLook.HasButtons(to)
            && to.TitleButtonsOnHover != from.TitleButtonsOnHover && Set(() => to.TitleButtonsOnHover = from.TitleButtonsOnHover)),

        // [S-24915] The colours of its own parts, role by role.
        new(["ViewWidget.colours"], CopyColours),

        // [S-6532] A desktop icon has no scale of its own.
        new(["ViewWidget.scale"], (from, to) => WidgetScale.Applies(from.Config) && WidgetScale.Applies(to.Config)
            && !to.Scale.Equals(from.Scale) && Set(() => to.Scale = from.Scale)),

        // [S-6581] Where both align, as it is drawn: a widget that never chose stands where its kind does.
        new(["ViewWidget.align"], (from, to) => ContentAlignment.Applies(from) && ContentAlignment.Applies(to)
            && ContentAlignment.Shown(from) != ContentAlignment.Shown(to) && Set(() => to.Align = ContentAlignment.Shown(from))),

        // [S-20293] Where the title bar stands, or that there is none.
        new(["HeadConfig.place"], (from, to) => SharedSettings.HeadPlacement.Copy(from.Config, to.Config)),
    ];

    /// <summary>[S-24992] The stored fields of the same types that are no style, each with why.</summary>
    public static IReadOnlyDictionary<string, string> NotStyle { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["ViewWidget.id"] = "which widget it is",
        ["ViewWidget.config"] = "what it shows; a part that takes something from it names its own field",
        ["HeadConfig.rollUp"] = "what a click does",
        ["HeadConfig.rolledUp"] = "how it stands now",
        ["HeadConfig.title"] = "its words",
        ["HeadConfig.icon"] = "its words' mark",
        ["FenceConfig.name"] = "its words",
        ["FenceConfig.items"] = "its icons",
        ["FenceConfig.rules"] = "which icons it takes",
        ["FenceConfig.head"] = "a type of its own in this list",
        ["FenceConfig.scroll"] = "where it is read",
        ["FenceConfig.sort"] = "its icons' order",
        ["FenceConfig.source"] = "what it shows",
        ["FenceConfig.query"] = "what it shows",
        ["FenceConfig.everyView"] = "where it stands",
        ["FenceConfig.everyViewId"] = "where it stands",
        ["FenceConfig.tabs"] = "what it shows",
        ["FenceConfig.tabAt"] = "what it shows",
        ["FenceConfig.tabId"] = "what it shows",
        ["FenceConfig.tabColour"] = "its words' mark",
        ["FenceConfig.style"] = "the Layout tab's: how its icons are laid out",
        ["FenceConfig.density"] = "the Layout tab's: how its icons are laid out",
        ["FenceConfig.iconLayout"] = "the Layout tab's: how its icons are laid out",
        ["FenceConfig.iconSize"] = "the Layout tab's: how its icons are laid out",
    };

    /// <summary>Give <paramref name="to"/> the style of <paramref name="from"/>. Whether anything of it changed; itself never does.</summary>
    public static bool Apply(WidgetInstance from, WidgetInstance to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        var changed = false;
        foreach (var part in Parts)
        {
            changed |= part.Copy(from, to);
        }

        return changed;
    }

    /// <summary>Whether <see cref="Apply"/> would change <paramref name="to"/>: a click that changes nothing is no undo step.</summary>
    public static bool Changes(WidgetInstance from, WidgetInstance to)
    {
        ArgumentNullException.ThrowIfNull(to);
        return Apply(from, to.Clone());
    }

    /// <summary>
    /// [S-24993] Every colour both have a slot for, by its role: the first one's own, or the theme's again where it follows that.
    /// A slot only the second has keeps what it was given.
    /// </summary>
    private static bool CopyColours(WidgetInstance from, WidgetInstance to)
    {
        var has = ModuleCatalog.Of(from.Kind).Colours(from.Config).Select(s => s.Role).ToHashSet();
        var colours = to.Colours;
        foreach (var role in ModuleCatalog.Of(to.Kind).Colours(to.Config).Select(s => s.Role).Where(has.Contains))
        {
            colours = colours.With(role, from.Colours.Of(role));
        }

        return !colours.SameAs(to.Colours) && Set(() => to.Colours = colours);
    }

    private static bool Set(Action write)
    {
        write();
        return true;
    }
}
