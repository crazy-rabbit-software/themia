using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Widget.Folder;

namespace Themia.Core.Widgets;

/// <summary>[S-20842] How a file list stands in its card, the richest first.</summary>
public enum FolderForm
{
    /// <summary>The title bar, the path and the column titles as the config has them, and the files.</summary>
    Whole,

    /// <summary>The title bar, the path and the files, of a table that has titles as well.</summary>
    Pathed,

    /// <summary>The title bar and the files.</summary>
    Titled,

    /// <summary>The files alone, of a list whose title bar the user has hidden.</summary>
    Items,
}

/// <summary>
/// [S-20842] The forms of every file list (<see cref="FolderForm"/>): rows and cells keep their one size ([S-14810]), so a smaller card gives
/// up the bands over them one by one, and where no list stands (<see cref="IsSmall"/>) the lists' small face stands over it all. Pure.
/// </summary>
public static class FolderForms
{
    /// <summary>The form for a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static FolderForm Fit(FileListConfig config, double width, double height, ItemGrid grid) => Stands(config, width, height, grid).Form;

    /// <summary>
    /// [S-20857] The form, and the size a Grid's items have in it: the folder's own, or in a card without room for a row of those with
    /// their names the largest smaller one with room. Where none has any, the smallest under the title bar: what a search shows in a card
    /// that <see cref="IsSmall"/>.
    /// </summary>
    public static (FolderForm Form, DesktopIconSize Size) Stands(FileListConfig config, double width, double height, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        return Fits(config, width, height, grid)
            ?? (config.Head.Place == HeadPlace.Hidden ? FolderForm.Items : FolderForm.Titled, config.Style == FolderStyle.Grid ? DesktopIconSize.Small : config.IconSize);
    }

    /// <summary>
    /// [S-22212] Whether the small face stands in a card <paramref name="width"/> by <paramref name="height"/>: under the size of a list ([S-24471]), and for a
    /// Grid until a whole cell with its name fits. Icons alone, where the user chose them, need no more than a list's size.
    /// </summary>
    public static bool IsSmall(FileListConfig config, double width, double height, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        var least = FolderLayout.Over(grid, header: false, breadcrumb: false, config.Head.Place) + FolderLayout.ItemPitch(config, grid);
        return !HeadForms.IsList(width, height, least: least) || (config.Style == FolderStyle.Grid && !config.IconsAlone && Fits(config, width, height, grid) is null);
    }

    /// <summary>
    /// [S-22212] How tall the small face is laid in a card <paramref name="width"/> by <paramref name="height"/>: the card's height, or where a list
    /// would stand in that the most whole cells under it, in the card's middle, so it says what the lower card says.
    /// </summary>
    public static double FaceTall(double width, double height, ItemGrid grid)
    {
        if (!double.IsFinite(height) || !HeadForms.IsList(width, height))
        {
            return height;
        }

        // Counted in whole cells: a height divided by its pitch can come back a hair over its cells, and the same height came out without end.
        var cells = (int)Math.Ceiling(height / grid.Pitch) - 1;
        while (cells > 0 && HeadForms.IsList(width, cells * grid.Pitch))
        {
            cells--;
        }

        return cells * grid.Pitch;
    }

    /// <summary>The richest form a whole item fits in, and the size of a Grid's; null where none does.</summary>
    private static (FolderForm Form, DesktopIconSize Size)? Fits(FileListConfig config, double width, double height, ItemGrid grid)
    {
        foreach (var size in config.Style == FolderStyle.Grid ? Sizes(config.IconSize) : [config.IconSize])
        {
            foreach (var (form, over, lines) in Forms(config, grid))
            {
                if (width >= ItemLeast(config, size, grid) && height >= over + (lines * FolderLayout.ItemPitch(config, grid, size)))
                {
                    return (form, size);
                }
            }
        }

        return null;
    }

    /// <summary>The item sizes from <paramref name="own"/> down.</summary>
    private static DesktopIconSize[] Sizes(DesktopIconSize own) => own switch
    {
        DesktopIconSize.Large => [DesktopIconSize.Large, DesktopIconSize.Medium, DesktopIconSize.Small],
        DesktopIconSize.Medium => [DesktopIconSize.Medium, DesktopIconSize.Small],
        _ => [own],
    };

    /// <summary>The list's forms, the richest first: what stands over the files, and how many whole lines of them it needs under it.</summary>
    private static IEnumerable<(FolderForm Form, double Over, int Lines)> Forms(FileListConfig config, ItemGrid grid)
    {
        var bare = config.Head.Place == HeadPlace.Hidden;
        var titles = config.Style == FolderStyle.Details && config.ColumnTitles;

        // A band over the files comes in only where two rows stay whole under it, one at a time: it takes the row that has just come in.
        if (titles || config.StandsPath)
        {
            yield return (FolderForm.Whole, FolderLayout.OverOf(config, grid), 2);
        }

        if (titles && config.StandsPath)
        {
            yield return (FolderForm.Pathed, FolderLayout.Over(grid, header: false, breadcrumb: true, config.Head.Place), 2);
        }

        var plain = bare ? FolderForm.Items : titles || config.StandsPath ? FolderForm.Titled : FolderForm.Whole;
        yield return (plain, FolderLayout.Over(grid, header: false, breadcrumb: false, config.Head.Place), 1);
    }

    /// <summary>The narrowest one item still reads in: a whole cell, or a row's icon and the start of its name.</summary>
    public static double ItemLeast(FileListConfig config, DesktopIconSize size, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Style == FolderStyle.Grid
            ? grid.Whole((FolderLayout.Look(config) with { Size = size }).Cell.Width)
            : (2 * FamilySpace.Inset) + FolderLayout.NameStartOf(config) + Themia.Sdk.Bases.RowForms.NameStart;
    }
}
