using Themia.Core.Model;
using Themia.Sdk;
using Themia.Sdk.Bases;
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

    /// <summary>The title bar and the files' icons, without their names ([S-20849]).</summary>
    TitledMarks,

    /// <summary>The files alone, of a list whose title bar the user has hidden.</summary>
    Items,

    /// <summary>The files' icons alone.</summary>
    Marks,

    /// <summary>The list's name, its files' icons and their count in one line.</summary>
    Strip,

    /// <summary>The list as one item: its picture, its name and how many files it has.</summary>
    Alone,
}

/// <summary>
/// [S-20842] The forms of every file list (<see cref="FolderForm"/>), over <see cref="FormFit"/>: rows and cells keep their one size
/// ([S-14810]), so a smaller card gives up the bands over them one by one, then their names, and last the list itself. The files'
/// names stand only under the list's own: a card that says a file and not whose it is reads as that file's. Pure.
/// </summary>
public static class FolderForms
{
    /// <summary>The form for a card of <paramref name="width"/> by <paramref name="height"/>.</summary>
    public static FolderForm Fit(FileListConfig config, double width, double height, ItemGrid grid)
    {
        var forms = Forms(config, grid).ToArray();
        return forms[Math.Max(0, FormFit.Fit([.. forms.Select(f => f.Need)], width, height).Index)].Form;
    }

    /// <summary>Whether the title bar stands in <paramref name="form"/>, where the config has one.</summary>
    public static bool HasBar(FolderForm form) => form <= FolderForm.TitledMarks;

    /// <summary>Whether the files are drawn as icons without names in <paramref name="form"/>.</summary>
    public static bool IsMarks(FolderForm form) => form is FolderForm.TitledMarks or FolderForm.Marks;

    /// <summary>What each form needs of its card.</summary>
    private static IEnumerable<(FolderForm Form, FormNeed Need)> Forms(FileListConfig config, ItemGrid grid)
    {
        ArgumentNullException.ThrowIfNull(config);
        var bare = config.Head.Place == HeadPlace.Hidden;
        var titles = config.Style == FolderStyle.Details && config.ColumnTitles;
        var bar = FolderLayout.Over(grid, header: false, breadcrumb: false, config.Head.Place);

        // A band over the files comes in only where two rows stay whole under it, one at a time: it takes the row that has just come in.
        if (titles || config.StandsPath)
        {
            foreach (var need in Holding(7, FolderLayout.OverOf(config, grid), lines: 2))
            {
                yield return (FolderForm.Whole, need);
            }
        }

        if (titles && config.StandsPath)
        {
            foreach (var need in Holding(6, FolderLayout.Over(grid, header: false, breadcrumb: true, config.Head.Place), lines: 2))
            {
                yield return (FolderForm.Pathed, need);
            }
        }

        var plain = bare ? FolderForm.Items : titles || config.StandsPath ? FolderForm.Titled : FolderForm.Whole;
        foreach (var need in Holding(5, bar, lines: 1))
        {
            yield return (plain, need);
        }

        if (!bare)
        {
            yield return (FolderForm.TitledMarks, MarkForms.Titled(4, bar, Mark(grid)));
        }

        foreach (var marks in MarkForms.Alone(3, bare, Mark(grid)))
        {
            yield return (FolderForm.Marks, marks);
        }

        if (!bare)
        {
            yield return (FolderForm.Strip, MarkForms.Strip(2));
        }

        yield return (FolderForm.Alone, new FormNeed(0, 0, 0, 0));

        // The files under what stands over them: so many whole rows, or two cells, beside each other or under each other.
        IEnumerable<FormNeed> Holding(int detail, double over, int lines)
        {
            var pitch = FolderLayout.ItemPitch(config, grid);
            var across = bare ? ItemLeast(config, grid) : Math.Max(ItemLeast(config, grid), OneSize.BarLeast);
            if (config.Style != FolderStyle.Grid)
            {
                yield return OneSize.Need(detail, across, over + (lines * pitch));
                yield break;
            }

            yield return OneSize.Need(detail, Math.Max(across, 2 * ItemLeast(config, grid)), over + pitch);
            yield return OneSize.Need(detail, across, over + (2 * pitch));
        }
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
}
