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

    /// <summary>The title bar and the files' icons, without their names, of a Grid no named cell fits in ([S-20849]).</summary>
    TitledMarks,

    /// <summary>The files alone, of a list whose title bar the user has hidden.</summary>
    Items,

    /// <summary>The files' icons alone, of a Grid whose title bar the user has hidden.</summary>
    Marks,
}

/// <summary>
/// [S-20842] The forms of every file list (<see cref="FolderForm"/>): rows and cells keep their one size ([S-14810]), so a smaller card gives
/// up the bands over them one by one, and under the size of a list (<see cref="HeadForms.IsList"/>) the lists' small face stands over it all. Pure.
/// </summary>
public static class FolderForms
{
    /// <summary>The form for a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static FolderForm Fit(FileListConfig config, double width, double height, ItemGrid grid) => Stands(config, width, height, grid).Form;

    /// <summary>
    /// [S-20857] The form, and the size a Grid's items have in it: the folder's own, or in a card without room for a row of those with
    /// their names the largest smaller one with room, before the names go.
    /// </summary>
    public static (FolderForm Form, DesktopIconSize Size) Stands(FileListConfig config, double width, double height, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        var bare = config.Head.Place == HeadPlace.Hidden;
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

        return (config.Style != FolderStyle.Grid ? bare ? FolderForm.Items : FolderForm.Titled : bare ? FolderForm.Marks : FolderForm.TitledMarks, config.IconSize);
    }

    /// <summary>The item sizes from <paramref name="own"/> down.</summary>
    private static DesktopIconSize[] Sizes(DesktopIconSize own) => own switch
    {
        DesktopIconSize.Large => [DesktopIconSize.Large, DesktopIconSize.Medium, DesktopIconSize.Small],
        DesktopIconSize.Medium => [DesktopIconSize.Medium, DesktopIconSize.Small],
        _ => [own],
    };

    /// <summary>Whether the title bar stands in <paramref name="form"/>, where the config has one.</summary>
    public static bool HasBar(FolderForm form) => form <= FolderForm.TitledMarks;

    /// <summary>Whether the files are drawn as icons without names in <paramref name="form"/>.</summary>
    public static bool IsMarks(FolderForm form) => form is FolderForm.TitledMarks or FolderForm.Marks;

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

    /// <summary>The side of an icon's cell where the files are icons alone: a row's height.</summary>
    public static double Mark(ItemGrid grid) => grid.Whole(FolderLayout.RowHeight);
}
