using System.Text.Json.Nodes;

namespace Themia.Core.Storage;

/// <summary>
/// [S-19600] A raw view's layouts as the passes before the typed read see them (<see cref="StateDocument"/>,
/// <see cref="KindFolds"/>): a view holds its widgets once (<c>widgets</c>: id, config, look) and each layout a box for
/// every one by id (<c>layouts[].boxes[]</c>: id, column, row, columns, rows: whole cells of the layout's <c>grid</c> or
/// <c>design</c>, [S-19601]).
/// </summary>
internal static class StateArrangements
{
    /// <summary>The id a raw widget or box names, or null.</summary>
    public static string? IdOf(JsonNode? node)
        => node is JsonObject fields && fields["id"] is JsonValue value && value.TryGetValue<string>(out var id) ? id : null;

    /// <summary>The boxes of every layout of <paramref name="view"/>.</summary>
    private static IEnumerable<JsonArray> Boxes(JsonObject view)
        => (view["layouts"] as JsonArray ?? []).OfType<JsonObject>().Select(l => l["boxes"]).OfType<JsonArray>();

    /// <summary>Take the box of every widget of <paramref name="ids"/> out of every layout of <paramref name="view"/>.</summary>
    public static void DropBoxes(JsonObject view, IReadOnlyCollection<string> ids)
    {
        if (ids.Count == 0)
        {
            return;
        }

        var gone = new HashSet<string>(ids, StringComparer.Ordinal);
        foreach (var boxes in Boxes(view))
        {
            foreach (var box in boxes.Where(b => IdOf(b) is { } id && gone.Contains(id)).ToList())
            {
                boxes.Remove(box);
            }
        }
    }

    /// <summary>
    /// The first layout's box of each widget of <paramref name="view"/> written onto the widget as fractions of the layout's
    /// screen (x, y, w, h): what a pass that reads a widget's place with its config works on. <see cref="Unflatten"/> puts
    /// them back as cells.
    /// </summary>
    public static HashSet<string> Flatten(JsonObject view)
    {
        var flat = new HashSet<string>(StringComparer.Ordinal);
        if (view["widgets"] is not JsonArray widgets || Boxes(view).FirstOrDefault() is not { } boxes)
        {
            return flat;
        }

        var (cols, rows) = GridOf(view);
        foreach (var widget in widgets.OfType<JsonObject>())
        {
            if (IdOf(widget) is { } id && boxes.OfType<JsonObject>().FirstOrDefault(b => IdOf(b) == id) is { } box)
            {
                widget["x"] = Number(box, "column") / cols;
                widget["y"] = Number(box, "row") / rows;
                widget["w"] = Number(box, "columns") / cols;
                widget["h"] = Number(box, "rows") / rows;
                flat.Add(id);
            }
        }

        return flat;
    }

    /// <summary>[S-19620] The first layout's grid (its <c>grid</c>, else its <c>design</c>), the design's where it names none of a size: the typed read says that.</summary>
    private static (double Cols, double Rows) GridOf(JsonObject view)
    {
        var layout = (view["layouts"] as JsonArray ?? []).OfType<JsonObject>().FirstOrDefault();
        var grid = layout?["grid"] as JsonObject ?? layout?["design"] as JsonObject;
        var (cols, rows) = (grid is null ? 0 : Number(grid, "columns"), grid is null ? 0 : Number(grid, "rows"));
        return cols >= 1 && rows >= 1 ? (cols, rows) : (Model.Arrangement.DesignGrid.Cols, Model.Arrangement.DesignGrid.Rows);
    }

    /// <summary>Whether a pass moved or sized the widget off the box it was flattened from: a box it left is left as the file held it, for the typed read to judge.</summary>
    private static bool Moved(JsonObject widget, JsonObject box, double cols, double rows)
        => Number(widget, "x") != Number(box, "column") / cols || Number(widget, "y") != Number(box, "row") / rows
            || Number(widget, "w") != Number(box, "columns") / cols || Number(widget, "h") != Number(box, "rows") / rows;

    private static double Number(JsonObject node, string key)
        => node[key] is JsonValue value && value.TryGetValue<double>(out var number) && double.IsFinite(number) ? number : 0;

    /// <summary>
    /// Undo <see cref="Flatten"/>: each widget's x, y, w, h back into the first layout's box of it and off the widget;
    /// the box of a widget the pass took out of the view, out of every layout. Ids the pass kept keep their boxes in every
    /// other layout as they were.
    /// </summary>
    public static void Unflatten(JsonObject view, IReadOnlyCollection<string> before, IReadOnlySet<string> flat)
    {
        if (view["widgets"] is not JsonArray widgets)
        {
            return;
        }

        var kept = new HashSet<string>(StringComparer.Ordinal);
        var boxes = Boxes(view).FirstOrDefault();
        var (cols, rows) = GridOf(view);
        foreach (var widget in widgets.OfType<JsonObject>())
        {
            if (IdOf(widget) is not { } id)
            {
                continue;
            }

            kept.Add(id);
            if (flat.Contains(id))
            {
                if (boxes?.OfType<JsonObject>().FirstOrDefault(b => IdOf(b) == id) is { } box && Moved(widget, box, cols, rows))
                {
                    // [S-19601] Back on whole cells of the layout's grid: a fold's union of touching boxes is on them already.
                    var cells = Geometry.GridBoxes.Cells(
                        new Geometry.FracRect(Number(widget, "x"), Number(widget, "y"), Number(widget, "w"), Number(widget, "h")),
                        new Geometry.GridSpace((int)cols, (int)rows)).Box;
                    box["column"] = cells.X;
                    box["row"] = cells.Y;
                    box["columns"] = cells.W;
                    box["rows"] = cells.H;
                }

                foreach (var key in Rect)
                {
                    widget.Remove(key);
                }
            }
        }

        DropBoxes(view, [.. before.Where(id => !kept.Contains(id))]);
    }

    /// <summary>The ids of <paramref name="view"/>'s widgets.</summary>
    public static List<string> Ids(JsonObject view)
        => [.. (view["widgets"] as JsonArray ?? []).Select(IdOf).OfType<string>()];

    private static readonly string[] Rect = ["x", "y", "w", "h"];
}
