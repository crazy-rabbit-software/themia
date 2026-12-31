using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Model;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-19927] A list widget's Layout tab (<see cref="WidgetMenuLines.StyleLines"/>), the same for every list (owner, 2026-12-22,
/// WR-122): under the page's own "List type" ([S-19926]) the lines of the kind of list held. A widget's own layout lines (its
/// details' card, a folder's columns and sort) it adds to the same lines after these.
/// </summary>
public static class ListLayoutLines
{
    /// <summary>
    /// A List: Density, Each item shows. A Horizontal list and a Grid: Item style, Item size (where they stand icon cells, else
    /// Each item shows). A Table: Columns, Column titles. A line stands only where <paramref name="config"/> holds its contract (<see cref="IListLayout"/>).
    /// </summary>
    /// <param name="parts">The parts the kind's items have, in its own order; null: a list without the item base's parts (<see cref="IItemParts"/>).</param>
    /// <param name="partName">The kind's word for a part; null for the base's.</param>
    /// <param name="details">[S-20115] The kind's own details that stand among the parts (<see cref="ItemMenuLines.Details"/>); null: none, or on a card of their own.</param>
    public static void Add(WidgetMenuLines menu, IListLayout config, IReadOnlyList<ItemPart>? parts = null, Func<ItemPart, string>? partName = null, IReadOnlyList<ItemDetailRow>? details = null)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);

        var lines = menu.StyleLines;
        var shows = parts is null ? null : config as IItemParts;
        if (config.StandsIcons() && config is IListIcons icons)
        {
            if (icons.IconLayouts.Count > 1)
            {
                lines.Add(ItemMenuLines.IconLayout(menu, icons.IconLayouts, icons.IconLayout, value => icons.IconLayout = value));
            }

            lines.Add(ItemMenuLines.IconSize(menu, icons.IconSize, value => icons.IconSize = value));
        }
        else if (config.ListKind == ItemStyle.Table)
        {
            if (shows is not null)
            {
                lines.Add(ItemMenuLines.Columns(menu, shows, parts!, partName, details));
            }

            if (config is IListTitles titles)
            {
                lines.Add(menu.Toggle(Glyphs.View, Str.Items_ColumnTitles.Text(), titles.ColumnTitles, on => titles.ColumnTitles = on));
            }
        }
        else if (config.ListKind is not null)
        {
            if (config is IListDensity { OffersDensity: true, Densities.Count: > 1 } dense)
            {
                lines.Add(KitMenuLines.Density(menu, dense));
            }

            if (shows is not null)
            {
                lines.Add(ItemMenuLines.Parts(menu, shows, parts!, partName, details: details));
            }
        }
    }

    /// <summary>
    /// [S-24837] The words of the title bar, the first line of the Content tab: typed, they stand in place of what the kind says there; empty, the
    /// kind's own again. A kind whose module has a line for its name ("Name", "Title") has that one alone. Each widget's own, never several's.
    /// </summary>
    public static void HeadTitle(WidgetMenuLines menu, IHeaded config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        if (config.HasTitleLine)
        {
            return;
        }

        var line = menu.Text(Glyphs.Rename, Str.Kit_HeadTitle.Text(), config.OwnTitle, typed => config.OwnTitle = HeadLayout.CleanTitle(typed, string.Empty), Str.Kit_HeadTitleOwn.Text());
        menu.Lines.Insert(0, config.Head.Place == HeadPlace.Hidden ? line with { Disabled = true, Why = Str.Kit_HeadHiddenWhy.Text() } : line);
    }

    /// <summary>
    /// [S-20293] [S-20161] [S-10914] The head's lines, on the Layout tab after the kind's own (the host adds them, no kind does): where it stands (Top, Bottom, Hidden; "Title bar",
    /// never "Header", which is a widget of its own), the icon before its title, whether a click on it rolls the widget up (greyed with why while it is
    /// hidden). Each but the icon is a shared setting (the page of several).
    /// </summary>
    public static void Head(WidgetMenuLines menu, IHeaded config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        var head = config.Head;
        var hidden = head.Place == HeadPlace.Hidden;
        menu.StyleLines.Add(WidgetMenuLines.Shared(SharedSettings.HeadPlacement, menu.Choice(
            Glyphs.HeaderBottom,
            Str.Kit_HeadPlace.Text(),
            [(HeadPlace.Top, Str.Kit_HeadPlaceTop.Text()), (HeadPlace.Bottom, Str.Kit_HeadPlaceBottom.Text()), (HeadPlace.Hidden, Str.Kit_HeadPlaceHidden.Text())],
            head.Place,
            place => RollUps.Stand(head, place)) with { Look = ChoiceLook.Buttons }));

        // [S-23800] By where the title stands. Like the title ([S-24837]) it is each widget's, never several's.
        var icon = menu.Icon(Str.Kit_HeadIcon.Text(), head.Icon, Str.Common_None.Text(), glyph => head.Icon = glyph ?? string.Empty);
        menu.StyleLines.Add(hidden ? icon with { Disabled = true, Why = Str.Kit_HeadHiddenWhy.Text() } : icon);
        var roll = menu.Toggle(Glyphs.ChevronUp, Str.Kit_HeadRollUpOnClick.Text(), head.RollUp && !hidden, on => RollUps.Allow(head, on));
        menu.StyleLines.Add(WidgetMenuLines.Shared(SharedSettings.HeadRollUp, hidden ? roll with { Disabled = true, Why = Str.Kit_HeadHiddenWhy.Text() } : roll));
    }
}
