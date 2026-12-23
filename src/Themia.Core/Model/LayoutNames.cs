using Themia.Core.Geometry;
using Themia.Core.Localization;

namespace Themia.Core.Model;

/// <summary>
/// [S-19611] What the edit bar says of the layout a display shows: its words (<see cref="Text"/>: the layout's name, or
/// "Preview from" and its source's), what they mean (<see cref="Tip"/>) and whether it is a preview.
/// </summary>
public sealed record LayoutStatus(string Text, string Tip, bool Preview);

/// <summary>
/// [S-19611] A layout's name: its screen size in DIPs, "2,560 × 1,440" (its grid's columns × 10 by rows × 10, [S-19621]), the
/// numbers through <see cref="LocaleFormat"/> as the Display page writes a display's size. A design, bound to no screen
/// yet ([S-19620]), has none: it is named once its first display binds it. Every word of the layouts' lines is in one place,
/// the <c>settingsPages.layouts.*</c> keys.
/// </summary>
public static class LayoutNames
{
    /// <summary>[S-19611] The name of the layout of <paramref name="grid"/>: its size in DIPs.</summary>
    public static string Of(GridSpace grid)
        => Str.SettingsPages_Layouts_Size.Format(
            ("width", LocaleFormat.Integer((long)(grid.Cols * GridGeometry.CellDip))),
            ("height", LocaleFormat.Integer((long)(grid.Rows * GridGeometry.CellDip))));

    /// <summary>[S-19611] <paramref name="layout"/>'s name, or null for a design (no screen's yet).</summary>
    public static string? Of(Arrangement layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        return layout.Bound ? Of(layout.Grid) : null;
    }

    /// <summary>
    /// [S-19611] What the edit bar on a display of <paramref name="grid"/> showing <paramref name="view"/> says: the name of
    /// the view's layout of that grid, or, where it has none, "Preview from" and the name of the layout the preview is made
    /// from (<see cref="LayoutPreviews.Source"/>); null while that is a design (it binds at its first show, [S-19613]).
    /// </summary>
    public static LayoutStatus? Status(ViewState view, GridSpace grid)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (LayoutPreviews.Saved(view, grid) is { } saved)
        {
            return new LayoutStatus(Of(saved.Grid), Str.SettingsPages_Layouts_OwnTip.Text(), Preview: false);
        }

        if (view.Layouts.Count == 0 || Of(LayoutPreviews.Source(view, grid)) is not { } source)
        {
            return null;
        }

        return new LayoutStatus(
            Str.SettingsPages_Layouts_PreviewFrom.Format(("size", source)),
            Str.SettingsPages_Layouts_PreviewTip.Format(("size", source)),
            Preview: true);
    }
}
