using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>
/// [S-1326] [S-18820] The head's own parts before its search icon (the head base, root [S-18800]): Back and Up in navigate
/// mode, else Sort (none in Details, whose column titles sort), and the git badge as its informing label (list and details,
/// inside a repository).
/// </summary>
public readonly record struct FolderHeaderPlan(bool Back, bool Up, bool Sort, bool Git)
{
    public static FolderHeaderPlan None => default;

    /// <summary>The buttons the head holds before its search icon (never more than two, [S-6710]).</summary>
    public int Buttons => (Back ? 1 : 0) + (Up ? 1 : 0) + (Sort ? 1 : 0);
}

/// <summary>[S-1323] One layout pass of the folder widget: what the body and the tool line show, from the config.</summary>
/// <param name="Breadcrumb">The path as a row of 28 above the items (the Path setting).</param>
/// <param name="ColumnHeader">The details table's column titles (the Column titles setting).</param>
/// <param name="Columns">The details table's columns after Name: the chosen ones the card has room for beside the name ([S-20843]).</param>
/// <param name="Modified">The list's one value, the date modified (the Date modified setting), where the name keeps its room beside it.</param>
/// <param name="Grid">The Grid's desktop icon cells ([S-19962]); null for the rows.</param>
/// <param name="Header">The head's own parts.</param>
/// <param name="Form">[S-20842] How the list stands in its card.</param>
/// <param name="Place">Where the head stands in that form: hidden where it gives way.</param>
/// <param name="Start">How far the icons without names stand from the card's left edge ([S-20849]).</param>
/// <param name="Look">How a Grid's cells are drawn: the folder's own, at the largest size whose cells the card holds ([S-20857]).</param>
public sealed record FolderPlan(
    bool Breadcrumb,
    bool ColumnHeader,
    IReadOnlyList<FolderColumn> Columns,
    bool Modified,
    CellGrid? Grid,
    FolderHeaderPlan Header,
    FolderForm Form = FolderForm.Whole,
    HeadPlace Place = HeadPlace.Top,
    double Start = 0,
    DesktopLook Look = default)
{
    /// <summary>[S-21600] The columns its list's rows stand in: more than one from 600 on; a table and a grid state their own.</summary>
    public int Lanes { get; init; } = 1;
}

/// <summary>
/// [S-1323] [S-11203] Every file list's layout ([S-20250]) on the family's blocks ([S-6711], [S-6713]): rows of 28
/// (one line, the file's own 16 icon as the lead) or a grid of desktop icon cells. What stands over the items is
/// the config's (the search box, the path, the details' titles, the list's date), never the box's; the
/// box only decides how many of the folder's entries show, as a window does (the rest scrolls). The
/// heights are the family's: the head ([S-18820], root [S-18800]), a row 28, the column titles a Caption line and 8, the
/// path 28; the card's bottom inset is kept. [S-20842] In a card too small for all of that and one item, what stands over the
/// items gives way (<see cref="FolderForms"/>).
/// </summary>
public static class FolderLayout
{
    /// <summary>A row: the Row block's one line ([S-6712]).</summary>
    public const double RowHeight = FamilyShape.Row1;

    /// <summary>A row's lead: the file's own icon at the family's 16.</summary>
    public const double Lead = FamilyShape.Icon;

    /// <summary>The path's row.</summary>
    public const double BreadcrumbHeight = FamilyShape.Row1;

    /// <summary>
    /// [S-14102] The path's band under the head on <paramref name="grid"/>: its row of 28 grown to end on a grid line, so
    /// what stands under it starts on one (WR-6; owner, 2026-11-20: no cell left over under the last row).
    /// </summary>
    public static double CrumbBand(ItemGrid grid, HeadPlace head = HeadPlace.Top) => LineRules.Under(grid, HeadOver(grid, head), BreadcrumbHeight);

    /// <summary>[S-20290] The head's band over the rest: none where it stands at the foot or not at all.</summary>
    private static double HeadOver(ItemGrid grid, HeadPlace head) => head == HeadPlace.Top ? HeadLayout.Height(grid) : 0;

    /// <summary>[S-14102] The details table's titles' band under what stands over them (<paramref name="top"/> from the card's top edge), grown to end on a grid line.</summary>
    public static double HeaderBand(ItemGrid grid, double top) => LineRules.Under(grid, top, ColumnHeaderHeight);

    /// <summary>
    /// [S-14102] [S-18820] What stands beside the items, down the card, on <paramref name="grid"/>: the head on its edge (root
    /// [S-18800], [S-20290]), the path, the titles, each a band of whole cells.
    /// </summary>
    public static double Over(ItemGrid grid, bool header, bool breadcrumb, HeadPlace head = HeadPlace.Top)
        => OverTitles(grid, breadcrumb, head) + (header ? HeaderBand(grid, OverTitles(grid, breadcrumb, head)) : 0) + (head == HeadPlace.Bottom ? HeadLayout.Height(grid) : 0);

    /// <summary>What stands over the titles' band: the head where it is on top, the path.</summary>
    public static double OverTitles(ItemGrid grid, bool breadcrumb, HeadPlace head = HeadPlace.Top)
        => HeadOver(grid, head) + (breadcrumb ? CrumbBand(grid, head) : 0);

    /// <summary>The details table's titles: a Caption line and 8, as the kit's table ([S-7034]).</summary>
    public static double ColumnHeaderHeight => KitPlanner.ColumnHeaderHeight;

    /// <summary>Where a row's name starts inside its own inset: after the 16 lead and its gap.</summary>
    public static double NameStart => RowRules.NameStart(Lead);

    /// <summary>
    /// One layout pass. <paramref name="area"/> is the view's slot (the card less its top inset);
    /// <paramref name="anyFile"/> whether anything shown is a file ([S-6411]). <paramref name="form"/>: the form it stands in
    /// (none given: the one its size holds, <see cref="FormOf"/>). <paramref name="type"/>: how wide its longest type is ([S-20843]).
    /// </summary>
    public static FolderPlan Plan(WidgetArea area, FileListConfig config, int count, bool anyFile, bool navigate, bool hasGit, FolderForm? form = null, double type = 0)
    {
        ArgumentNullException.ThrowIfNull(config);

        var fits = FolderForms.Stands(config, area.Width, area.Height + FamilySpace.Inset, area.Grid());
        var stands = form ?? fits.Form;
        var look = Look(config) with { Size = fits.Size };
        var whole = stands == FolderForm.Whole;
        var place = FolderForms.HasBar(stands) ? config.Head.Place : HeadPlace.Hidden;
        var header = whole && config.Style == FolderStyle.Details && config.ColumnTitles;
        var path = (whole || stands == FolderForm.Pathed) && config.StandsPath;
        var marks = FolderForms.IsMarks(stands);

        // [S-14816] The cells from the card's left edge and the items' top to the card's foot, the last line cut by it.
        var height = ItemsHeight(area, header, path, rows: true, place);
        CellGrid? grid = marks ? MarkForms.Cells(stands == FolderForm.TitledMarks ? area.Width - FamilySpace.Inset : area.Width, height, FolderForms.Mark(area.Grid()), area.Grid().Raster)
            : config.Style == FolderStyle.Grid ? Cells(config, look, area.Width, height, area.Grid())
            : null;

        return new FolderPlan(
            path,
            header,
            grid is null ? ColumnsIn(config.DetailColumns, area.Width, type) : [],
            grid is null && config.DrawsDate && NameRoom(config, area.Width) - FolderColumns.Gap - FolderColumns.Width(FolderColumn.Modified) >= FolderColumns.NameMinWidth,
            grid,
            Header(config, navigate, hasGit),
            stands,
            place,
            marks && grid is { } cells ? MarkForms.Start(cells, area.Width, stands == FolderForm.TitledMarks) : 0,
            marks ? new DesktopLook(DesktopIconSize.Small, DesktopIconLayout.IconOnly) : look)
        {
            Lanes = grid is null && config.Style == FolderStyle.List ? ItemLayout.Columns(area.Width, ItemFlow.Across) : 1,
        };
    }

    /// <summary>[S-20842] The form <paramref name="area"/> (the card less its top inset) holds.</summary>
    public static FolderForm FormOf(WidgetArea area, FileListConfig config)
        => FolderForms.Fit(config, area.Width, area.Height + FamilySpace.Inset, area.Grid());

    /// <summary>
    /// [S-20843] The chosen columns a table <paramref name="width"/> wide shows, in their own order: they leave one after the other
    /// (<see cref="FolderColumns.Leaves"/>) until the name keeps <see cref="FolderColumns.NameMinWidth"/>.
    /// </summary>
    public static IReadOnlyList<FolderColumn> ColumnsIn(IReadOnlyList<FolderColumn> chosen, double width, double type = 0)
    {
        ArgumentNullException.ThrowIfNull(chosen);
        var room = width - (2 * FamilySpace.Inset) - NameStart - FolderColumns.NameMinWidth + LayoutMath.Tolerance;
        var kept = chosen.ToList();
        foreach (var column in FolderColumns.Leaves)
        {
            if (kept.Sum(c => FolderColumns.Width(c, type) + FolderColumns.Gap) <= room)
            {
                break;
            }

            kept.Remove(column);
        }

        return kept.Count == chosen.Count ? chosen : kept;
    }

    /// <summary>Where a row's name starts inside its inset, in the config's style and density.</summary>
    public static double NameStartOf(FileListConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == FolderStyle.List ? ItemLeads.TextStart(ItemLeads.Side(ItemLeadKind.Picture, config.Drawn())) - FamilySpace.Inset : NameStart;
    }

    /// <summary>What a list's row <paramref name="width"/> wide leaves its name with no date beside it.</summary>
    private static double NameRoom(FileListConfig config, double width) => width - (2 * FamilySpace.Inset) - NameStartOf(config);

    /// <summary>[S-19962] How a cell of the Grid is drawn: a desktop icon at the folder's own item size and style.</summary>
    public static DesktopLook Look(FileListConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return new DesktopLook(config.IconSize, config.IconLayout);
    }

    /// <summary>
    /// [S-19962] [S-16438] The Grid's cells in a box <paramref name="width"/> x <paramref name="height"/>: desktop icon cells
    /// (<see cref="DesktopCell"/>) in whole grid cells, one size, only the whole columns the width holds, the last line cut.
    /// </summary>
    private static CellGrid Cells(FileListConfig config, DesktopLook look, double width, double height, ItemGrid grid)
    {
        var reach = ItemSize.Wrapped(width, height, look.Cell.Width, look.Cell.Height, grid);
        return new CellGrid(reach.Columns, reach.Lines, reach.Across.Pitch, reach.Down.Pitch, look.IconSide, !config.IconsAlone) { Scale = grid.Raster };
    }

    /// <summary>[S-11203] The widest and tallest a folder grows: past them a desktop widget is a window.</summary>
    public static readonly SizeDip Largest = new(800, 640);

    /// <summary>[S-11203] The least a folder is: room for a short name and its date, and a few entries.</summary>
    public static readonly SizeDip Least = new(220, 160);

    /// <summary>
    /// [S-11203] The details table's least width: the insets, the lead, a name of 120 and every chosen
    /// column with its gap: narrower, columns leave ([S-20843]). [S-11203] A new card is this in whole cells and a little more
    /// (<see cref="Sizing"/>).
    /// </summary>
    public static double DetailsLeast(FileListConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return (2 * FamilySpace.Inset) + NameStart + FolderColumns.NameMinWidth
            + config.DetailColumns.Sum(column => FolderColumns.Width(column) + FolderColumns.Gap);
    }

    /// <summary>
    /// [S-11203] One item's pitch down on <paramref name="grid"/>, the one fixed size the view lays them at: a list's row
    /// (its density's), a table's row of 28, or an icon cell (<see cref="Look"/>), each in whole cells.
    /// </summary>
    public static double ItemPitch(FileListConfig config, ItemGrid grid, DesktopIconSize? size = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        return ItemSize.Optimal(config.Style == FolderStyle.Grid ? (Look(config) with { Size = size ?? config.IconSize }).Cell.Height : RowOf(config), grid);
    }

    /// <summary>[S-11203] What stands over the items for <paramref name="config"/>, from the card's top edge, in whole cells (<see cref="Over"/>).</summary>
    public static double OverOf(FileListConfig config, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Over(grid, config.Style == FolderStyle.Details && config.ColumnTitles, config.StandsPath, config.Head.Place);
    }

    /// <summary>
    /// [S-11203] [S-15790] The least height: what stands over the items (the head and what the
    /// config stands there, each a band of whole cells) and one item at its pitch (WR-14: "a list's least is one item"):
    /// the card the view lays, in whole cells.
    /// </summary>
    public static double LeastHeight(FileListConfig config)
    {
        var grid = ItemGrid.Default();
        return OverOf(config, grid) + ItemPitch(config, grid);
    }

    /// <summary>
    /// [S-11203] A folder keeps a free size, as a file browser's window does: 220..800 wide (the details
    /// table from the width its columns need) and its least..640 high; more room shows more of the folder's entries and the
    /// rest scrolls. A new one: the list and the grid 300 wide; the details table its least width and 60 more;
    /// the whole items nearest 280 high ([S-11203]: every size whole cells, WR-6). [S-14500] Every cell between: the items keep
    /// their one size, the last cut by the foot.
    /// </summary>
    public static WidgetSizing Sizing(FileListConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var grid = ItemGrid.Default();
        var leastWidth = config.Style switch
        {
            FolderStyle.Details => Math.Max(Least.Width, grid.Whole(DetailsLeast(config))),

            // [S-19962] As every grid of icon cells: at least the fence's fewest across, whole.
            FolderStyle.Grid => Math.Max(Least.Width, FenceGrid.MinAcross(Look(config).Cell) * grid.Whole(Look(config).Cell.Width)),
            _ => Least.Width,
        };
        var natural = config.Style == FolderStyle.Details ? leastWidth + 60 : Math.Max(leastWidth, 300);
        return WidgetSizing.Of(Math.Min(natural, Largest.Width), Math.Max(NaturalHeight(config), LeastHeight(config)));
    }

    /// <summary>
    /// [S-11203] A new folder's height: what stands over the items and the whole items (rows, or lines of cells,
    /// at their pitch) that come nearest 280, so the card ends on the last one's foot, in whole cells.
    /// </summary>
    public static double NaturalHeight(FileListConfig config)
    {
        var grid = ItemGrid.Default();
        var over = OverOf(config, grid);
        var pitch = ItemPitch(config, grid);
        var rows = Math.Max(1, (int)Math.Round((280 - over) / pitch));
        return over + (rows * pitch);
    }

    /// <summary>
    /// The height the items have: the view's area less what stands above them (the head first) and, for the grid's
    /// cells, the card's bottom inset (their marks stand inside it). [S-14102] A list's or a table's rows run to
    /// the card's foot edge (<paramref name="rows"/>). <see cref="Rows"/> of it are whole rows.
    /// </summary>
    public static double ItemsHeight(WidgetArea area, bool header, bool breadcrumb, bool rows = false, HeadPlace head = HeadPlace.Top)
        => Math.Max(0, area.Height + FamilySpace.Inset - Over(area.Grid(), header, breadcrumb, head) - (rows ? 0 : FamilySpace.Inset));

    /// <summary>[S-6712] The whole rows of 28 in <paramref name="height"/>, at least one.</summary>
    public static int Rows(double height) => Math.Max(1, RowRules.Fit(height, 1));

    /// <summary>
    /// [S-12807] [S-14810] The list's rows in the items' <paramref name="height"/> (<see cref="ItemsHeight"/>, down to the
    /// card's foot): rows of 28 at their one fixed size (three cells), touching, as many as it reaches, the last cut by the
    /// card's foot (the grid's cells keep the inset: their marks stand inside it).
    /// </summary>
    public static RowReach Reach(double height, ItemGrid grid, double row = RowHeight)
        => ItemSize.Reach(height, row, grid);

    /// <summary>
    /// [S-17330] A row's natural height: the list's is its density's (the item base's one row: Compact 28, Regular 60), the
    /// table's the Row block's 28.
    /// </summary>
    public static double RowOf(FileListConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == FolderStyle.List ? ItemLayout.RowNatural(config.Drawn()) : RowHeight;
    }

    /// <summary>
    /// [S-1326] [S-18820] The head's own parts ([S-6710]: at most two buttons) before its search icon, which is always there:
    /// Back and Up in navigate mode, else Sort but in Details (its column titles sort); the git badge as the informing label
    /// in list and details. The head folds them by the tool line's rule; Forward and Home are on the card menu.
    /// </summary>
    public static FolderHeaderPlan Header(FileListConfig config, bool navigate, bool hasGit)
    {
        ArgumentNullException.ThrowIfNull(config);
        var view = config.Style;
        return new(
            Back: navigate,
            Up: navigate,
            Sort: !navigate && view != FolderStyle.Details,
            Git: hasGit && view is FolderStyle.List or FolderStyle.Details);
    }
}
