using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.Core.Settings;

/// <summary>
/// [S-24848] The colours in use, as a colour's row offers them (owner, 2026-12-31: "the colors that other widgets already have set for
/// that", then those "set for other properties").
/// </summary>
public static class UsedColours
{
    /// <summary>
    /// The colours set for <paramref name="use"/>, then those set for anything else, each once and the most used of its half first, as they
    /// show in the mode in sight. Left out, so that a pick does not move the row's dots: what the widgets in
    /// <paramref name="picked"/> hold for this use (the row shows it itself), and the app's own colour for it (a widget's Default).
    /// </summary>
    public static IReadOnlyList<string> Of(AppState state, ColourUse use, bool dark, IReadOnlyCollection<string> picked)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(picked);

        var held = state.Views
            .SelectMany(view => view.Widgets
                .SelectMany(widget => OfWidget(widget, dark).Where(c => c.Use != use || !picked.Contains(widget.Id)))
                .Append((Use: ColourUse.View, Hex: view.Color ?? string.Empty)))
            .Concat(OfApp(state.Design, dark).Where(c => c.Use != use))
            .Select(c => (c.Use, Hex: HexColor.Normalise(c.Hex)))
            .Where(c => c.Hex.Length > 0)
            .ToList();
        return [.. MostUsed(held.Where(c => c.Use == use)).Concat(MostUsed(held.Where(c => c.Use != use))).Distinct(StringComparer.Ordinal)];
    }

    private static IEnumerable<string> MostUsed(IEnumerable<(ColourUse Use, string Hex)> colours)
        => colours.GroupBy(c => c.Hex, StringComparer.Ordinal).OrderByDescending(g => g.Count()).Select(g => g.Key);

    private static IEnumerable<(ColourUse Use, string Hex)> OfWidget(ViewWidget widget, bool dark) =>
    [
        (ColourUse.Card, OfFill(widget.Background, dark)),
        (ColourUse.Item, OfFill(widget.ItemBackground, dark)),
        (ColourUse.ItemText, widget.ItemTextColours.In(dark)),
        (ColourUse.IconTint, OfFill(widget.IconTint, dark)),
        (ColourUse.Title, widget.TitleColours.Shared(dark)),
        .. widget.Colours.Set.Select(s => (ColourUse.Part, s.Colours.Shared(dark))),
        .. (widget.Config as IColoured)?.SetColours() ?? [],
    ];

    private static IEnumerable<(ColourUse Use, string Hex)> OfApp(DesignState design, bool dark) =>
    [
        (ColourUse.Accent, design.AccentColours.Shared(dark)),
        (ColourUse.Card, OfFill(design.Background, dark)),
        (ColourUse.Item, OfFill(design.ItemBackground, dark)),
        (ColourUse.ItemText, design.ItemTextColours.In(dark)),
        (ColourUse.IconTint, OfFill(design.IconTint, dark)),
        (ColourUse.Border, design.BorderColours.In(dark)),
    ];

    private static string OfFill(FillChoice fill, bool dark) => fill.Kind == FillKind.Colour ? fill.Colours.Ground(dark) : string.Empty;
}
