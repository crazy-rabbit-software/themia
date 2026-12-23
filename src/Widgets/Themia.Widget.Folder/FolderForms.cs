using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Core.Widgets;

/// <summary>[S-20842] How a file list stands in its card, the richest first.</summary>
public enum FolderForm
{
    /// <summary>The title bar, the path and the column titles as the config has them, and the files.</summary>
    Whole,

    /// <summary>The title bar and the files.</summary>
    Titled,

    /// <summary>The files alone: the card holds one item, and an item goes before the bar.</summary>
    Items,

    /// <summary>The files' icons alone, in a tall card narrower than one item.</summary>
    Marks,

    /// <summary>The list as one item: a folder's icon, name and count, the newest recent file.</summary>
    Alone,
}

/// <summary>
/// [S-20842] The forms of every file list (<see cref="FolderForm"/>), over <see cref="FormFit"/>: rows and cells keep their one size
/// ([S-14810]), so a smaller card gives up what stands over them, then their names, and last the list itself. Pure.
/// </summary>
public static class FolderForms
{
    /// <summary>The fewest icons a column of them is worth: under it the list as one item says more.</summary>
    public const int MarksLeast = 4;

    /// <summary>The form for a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static FolderForm Fit(FileListConfig config, double width, double height, ItemGrid grid)
    {
        var forms = Enum.GetValues<FolderForm>();
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(form => Need(config, form, grid))], width, height).Index)];
    }

    /// <summary>What <paramref name="form"/> needs of its card.</summary>
    public static FormNeed Need(FileListConfig config, FolderForm form, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        var pitch = FolderLayout.ItemPitch(config, grid);
        var across = ItemLeast(config, grid);
        var barred = config.Head.Place == HeadPlace.Hidden ? across : Math.Max(across, OneSize.BarLeast);
        return form switch
        {
            FolderForm.Whole => OneSize.Need(4, barred, FolderLayout.OverOf(config, grid) + pitch),
            FolderForm.Titled => OneSize.Need(3, barred, FolderLayout.Over(grid, header: false, breadcrumb: false, config.Head.Place) + pitch),
            FolderForm.Items => OneSize.Need(2, across, pitch),
            FolderForm.Marks => OneSize.Need(1, FamilyShape.Icon + (2 * FamilySpace.LeastInset), MarksLeast * Mark(grid)),
            _ => new FormNeed(0, 0, 0, 0),
        };
    }

    /// <summary>The narrowest one item still reads in: a whole cell, or a row's icon and the start of its name.</summary>
    public static double ItemLeast(FileListConfig config, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == FolderStyle.Grid
            ? grid.Whole(FolderLayout.Look(config).Cell.Width)
            : (2 * FamilySpace.Inset) + FolderLayout.NameStartOf(config) + Themia.Sdk.Bases.RowForms.NameStart;
    }

    /// <summary>The side of an icon's cell where the files are icons alone: a row's height.</summary>
    public static double Mark(ItemGrid grid) => grid.Whole(FolderLayout.RowHeight);

    /// <summary>The icons alone in a card <paramref name="width"/> wide: whole cells from its left edge, one column centred in a card narrower than two.</summary>
    public static CellGrid Marks(double width, double height, ItemGrid grid)
    {
        var side = Mark(grid);
        var columns = Math.Max(1, (int)Math.Floor((width + LayoutMath.Tolerance) / side));
        return new CellGrid(columns, ItemSize.Count(height, side, grid), columns == 1 ? width : side, side, FamilyShape.Icon, Named: false) { Scale = grid.Raster };
    }
}
