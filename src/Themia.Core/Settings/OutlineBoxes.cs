using Themia.Core.Geometry;

namespace Themia.Core.Settings;

/// <summary>[S-24361] The boxes drawn round what a setting changes: parts that nearly touch share one, and the smallest go where there would be too many to read.</summary>
public static class OutlineBoxes
{
    /// <summary>The most boxes drawn for one setting.</summary>
    public const int Most = 8;

    /// <summary>
    /// <paramref name="parts"/> with every two that are no further apart than <paramref name="near"/> made one box round both, until
    /// none are; empty ones left out; of more than <see cref="Most"/> the largest. In reading order: the first carries the label.
    /// </summary>
    public static IReadOnlyList<DipRect> Merged(IEnumerable<DipRect> parts, double near)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var boxes = new List<DipRect>();
        foreach (var part in parts.Where(p => p.Width > 0 && p.Height > 0))
        {
            var box = part;
            for (var i = 0; i < boxes.Count; i++)
            {
                if (Near(box, boxes[i], near))
                {
                    box = Round(box, boxes[i]);
                    boxes.RemoveAt(i);

                    // Grown, it may reach one it did not before.
                    i = -1;
                }
            }

            boxes.Add(box);
        }

        return [.. boxes.OrderByDescending(b => b.Width * b.Height).Take(Most).OrderBy(b => b.Y).ThenBy(b => b.X)];
    }

    /// <summary>
    /// Where the label of <paramref name="width"/> × <paramref name="height"/> stands: over the start of the first of
    /// <paramref name="boxes"/> with free room over it, or inside the first box's top; never past the end of the
    /// <paramref name="room"/> it is in.
    /// </summary>
    public static DipPoint Label(IReadOnlyList<DipRect> boxes, double width, double height, double room)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        double At(DipRect box) => Math.Clamp(box.X, 0, Math.Max(0, room - width));
        foreach (var box in boxes.Where(b => b.Y >= height))
        {
            var label = new DipRect(At(box), box.Y - height, width, height);
            if (!boxes.Any(o => o != box && Near(o, label, 0)))
            {
                return new DipPoint(label.X, label.Y);
            }
        }

        return new DipPoint(At(boxes[0]), boxes[0].Y);
    }

    private static bool Near(DipRect a, DipRect b, double near)
        => a.X - near <= b.Right && b.X - near <= a.Right && a.Y - near <= b.Bottom && b.Y - near <= a.Bottom;

    private static DipRect Round(DipRect a, DipRect b)
        => DipRect.FromEdges(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.Right, b.Right), Math.Max(a.Bottom, b.Bottom));
}
