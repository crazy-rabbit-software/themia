using Themia.Core.Localization;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;

namespace Themia.Sdk.Devices;

/// <summary>[S-22124] What a list of devices and their batteries says in a card too small for its title bar and items. Pure.</summary>
public static class BatteryFaces
{
    /// <summary>
    /// The first of <paramref name="devices"/>, in the list's own order: its battery with its bar and its state, named by its type where its name has no
    /// room. One that shows no battery leaves the list's <paramref name="answer"/>, where it has one, over its name and why; with no device yet the glyph stands alone.
    /// </summary>
    public static ListFace Of(IReadOnlyList<BatteryFacts> devices, ItemStyle style, IReadOnlyCollection<ItemPart> hidden, ListAnswer? answer, string glyph, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(devices);
        ArgumentNullException.ThrowIfNull(hidden);
        var compact = style is ItemStyle.ColumnList or ItemStyle.Table;

        // An icon's cell says the name and the battery, and a card as low as a small form's shows one line of them: the small forms say no more. In
        // Compact, which has no word under the battery, the next device's name would read as that word.
        var cell = style is ItemStyle.Grid or ItemStyle.RowList || (ItemShares.Is(style) && style != ItemStyle.Standing);
        var face = new ListFace
        {
            Glyph = glyph,
            Others = cell || compact ? [] : [.. devices.Skip(1).Select(d => d.Name)],
            Row = compact ? 30 : style == ItemStyle.DenseList ? 40 : 60,
        };
        if (devices.Count == 0)
        {
            return face;
        }

        var first = devices[0];
        IReadOnlyList<string> type = first.Type.Length > 0 && first.Type.Length < first.Name.Length ? [first.Type] : [];
        if (first is { Away.Length: 0, Percent: { } percent } && !hidden.Contains(ItemPart.End))
        {
            var end = ItemEnd.Percent(locale, percent / 100.0);

            // Only a word the narrowest list of this item size still says beside the battery: "Low", in Compact and in an icon's cell none.
            var noted = first.State.Length > 0 && !hidden.Contains(ItemPart.Subtitle) && first.Low && !compact && !cell;
            return face with
            {
                Reading = new ListReading(first.Name, ItemRows.EndFact(end)!.Text, end.Value, first.Low ? ColourRole.Critical : ColourRole.TextPrimary)
                {
                    Short = type,
                    Hold = end.Hold,
                    Level = hidden.Contains(ItemPart.Bar) ? null : percent / 100.0,
                    LevelRole = first.Low ? ColourRole.Critical : ColourRole.Accent,
                    Note = noted ? first.State : null,
                },
            };
        }

        return face with
        {
            Answer = answer,
            First = new ListFaceItem(first.Name) { Short = type, End = ItemFact.Of(first.Away.Length == 0 ? first.Connected : cell ? first.AwayShort : first.Away), EndFrom = compact ? ItemRows.Narrow : ItemRows.Slim },
        };
    }
}
