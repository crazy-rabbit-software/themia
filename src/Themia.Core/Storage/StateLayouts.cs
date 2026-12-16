using System.Text.Json.Nodes;

namespace Themia.Core.Storage;

/// <summary>
/// [S-19600] A raw view's layouts as the passes before the typed read see them (<see cref="StateDocument"/>,
/// <see cref="KindFolds"/>): a view holds its widgets once (<c>widgets</c>: id, config, look) and each layout a box for
/// every one by id (<c>layouts[].boxes[]</c>: id, x, y, w, h).
/// </summary>
internal static class StateLayouts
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
    /// The first layout's box of each widget of <paramref name="view"/> written onto the widget (x, y, w, h): what a pass
    /// that reads a widget's place with its config works on. <see cref="Unflatten"/> puts them back.
    /// </summary>
    public static HashSet<string> Flatten(JsonObject view)
    {
        var flat = new HashSet<string>(StringComparer.Ordinal);
        if (view["widgets"] is not JsonArray widgets || Boxes(view).FirstOrDefault() is not { } boxes)
        {
            return flat;
        }

        foreach (var widget in widgets.OfType<JsonObject>())
        {
            if (IdOf(widget) is { } id && boxes.OfType<JsonObject>().FirstOrDefault(b => IdOf(b) == id) is { } box)
            {
                foreach (var key in Rect)
                {
                    widget[key] = box[key]?.DeepClone();
                }

                flat.Add(id);
            }
        }

        return flat;
    }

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
        foreach (var widget in widgets.OfType<JsonObject>())
        {
            if (IdOf(widget) is not { } id)
            {
                continue;
            }

            kept.Add(id);
            if (flat.Contains(id))
            {
                if (boxes?.OfType<JsonObject>().FirstOrDefault(b => IdOf(b) == id) is { } box)
                {
                    foreach (var key in Rect.Where(widget.ContainsKey))
                    {
                        box[key] = widget[key]?.DeepClone();
                    }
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
