using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Sdk.Devices;

/// <summary>[S-22120] What a list says of one device with a battery, in words, before its list type and item size are known.</summary>
/// <param name="Type">What it is ("Pen"); empty where nobody knows.</param>
/// <param name="Percent">Its battery, 0..100; null where none is read.</param>
/// <param name="Low">Whether that is low.</param>
public sealed record BatteryFacts(string Id, string Name, DeviceKind Kind, string Type, int? Percent, bool Low)
{
    /// <summary>The one thing to know of it past its battery ("Low", else "Charging", else "Weak signal"); empty for nothing.</summary>
    public string State { get; init; } = string.Empty;

    /// <summary><see cref="State"/> where a line of its own has room for more ("Low, under 20%"); empty: the same.</summary>
    public string StateLong { get; init; } = string.Empty;

    /// <summary>"Not connected"; empty while it is connected. It stands in the figure's place (a table's, in the state's), whatever parts are left out.</summary>
    public string Away { get; init; } = string.Empty;

    /// <summary><see cref="Away"/> in one word ("Offline"), for an icon's cell, in which the whole has no room.</summary>
    public string AwayShort { get; init; } = string.Empty;

    /// <summary>"Connected", for a device that tells no battery; empty where that is not said.</summary>
    public string Connected { get; init; } = string.Empty;

    /// <summary>Everything it says, in words.</summary>
    public string Tooltip { get; init; } = string.Empty;
}

/// <summary>
/// [S-22120] The one item of a list of devices and their batteries (Bluetooth devices, Device batteries), in every list type and item size:
/// what stands on which line, in a cell and in a table's columns. Pure; <see cref="ItemRows"/> lays it.
/// </summary>
public static class BatteryItems
{
    /// <summary>
    /// The width a Compact item says a fact behind its name from: a name of 32 characters stands whole beside it and the longest state. A rule of the
    /// width alone, so every item of a list says as much.
    /// </summary>
    public const double FactFrom = 380;

    /// <summary>[S-22125] What a device's cell offers in a Grid and a Horizontal list: its name with its glyph, never the glyph alone.</summary>
    public static IReadOnlyList<DesktopIconLayout> IconLayouts { get; } = [DesktopIconLayout.Below, DesktopIconLayout.Beside];

    /// <summary>
    /// How the items stand: a Compact list splits into columns only where each still says the fact behind the name (<see cref="FactFrom"/>), the others at the
    /// shared width.
    /// </summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden, ItemStyle style)
        => DeviceItems.Shape(hidden) with { ColumnLeast = style == ItemStyle.ColumnList ? FactFrom : ItemLayout.ColumnLeast };

    /// <summary>[S-22123] What a device's name keeps in a table before more than its battery stands beside it: some twenty letters.</summary>
    private const double NameFrom = 150;

    /// <summary>The table's cells, by their place in <see cref="Item.Cells"/>.</summary>
    private const int StateCell = 0, TypeCell = 1;

    /// <summary>
    /// [S-22123] A table's columns in the order they matter: the device, its battery, its state, its type. A name gives way to the battery alone, whether
    /// or not that has its bar (<see cref="ItemField.Bare"/>); the others wait until it has the room of <see cref="NameFrom"/>. [S-24470] Each is as wide as
    /// the widest of what it can say, whatever the devices are now.
    /// </summary>
    /// <param name="states">Every word the state can have.</param>
    /// <param name="types">Every word the type can have.</param>
    public static IReadOnlyList<ItemField> Fields(string device, Locale locale, IReadOnlyList<string> states, IReadOnlyList<string> types) =>
    [
        new(ItemPart.Title, Title: device) { Least = NameFrom },
        new(ItemPart.End, Title: Strings.Get(locale, Str.WidgetsC_Power_Battery), Right: true) { Hold = Formatting.Percent(locale, 1), Bare = double.PositiveInfinity },
        new(ItemPart.Subtitle, StateCell, Strings.Get(locale, Str.Details_Battery_Status)) { Others = states },
        new(ItemPart.Subtitle, TypeCell, Strings.Get(locale, Str.Details_Drive_Type)) { Others = types },
    ];

    /// <summary>[S-22120] <paramref name="facts"/> as the item a list in <paramref name="style"/> draws, the parts in <paramref name="hidden"/> left out.</summary>
    public static Item Of(BatteryFacts facts, ItemStyle style, IReadOnlyCollection<ItemPart> hidden, Locale locale)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(hidden);
        var away = facts.Away.Length > 0;
        var percent = away ? null : facts.Percent;
        var table = style == ItemStyle.Table;
        var connected = percent is null && !away ? facts.Connected : string.Empty;

        // An icon's cell is too narrow for the words: it says them in one. A table says them in the state's column, or the battery's would be as wide as
        // they are and stand in no narrow card.
        var cell = style is ItemStyle.Grid or ItemStyle.RowList || ItemShares.Is(style);
        var details = !hidden.Contains(ItemPart.Subtitle);
        var end = percent is { } read ? ItemEnd.Percent(locale, read / 100.0)
            : table && (details || !away) ? ItemEnd.Text(LevelTold.Unknown)
            : away ? ItemEnd.Text(cell ? facts.AwayShort : facts.Away)
            : connected.Length > 0 ? ItemEnd.Text(connected) : null;

        // With the figure left out, why there is none still stands: on the line of facts.
        var why = away && hidden.Contains(ItemPart.End) ? facts.Away : string.Empty;
        var (type, state) = details ? (facts.Type, away ? string.Empty : facts.State) : (string.Empty, string.Empty);
        var own = string.Equals(type, facts.Name, StringComparison.CurrentCultureIgnoreCase) ? string.Empty : type;
        return new Item(
            facts.Id,
            facts.Name,
            new ItemLead(DeviceItems.Glyph(facts.Kind), away ? ColourRole.TextTertiary : ColourRole.TextSecondary),
            string.Empty,
            end,
            percent is { } share ? new ItemBar(share / 100.0, 0, facts.Low ? ColourRole.Critical : ColourRole.Accent) : null,
            Tooltip: facts.Tooltip,
            Muted: away)
        {
            Lines = Lines(own, away ? facts.Away : string.Empty, state, details && facts.StateLong.Length > 0 && !away ? facts.StateLong : state, why, ItemDensities.Of(style), percent is not null && !hidden.Contains(ItemPart.Bar)),
            Facts = [.. new[] { ItemFact.Of(why) is { } reason ? reason with { Uncut = true } : null, ItemFact.Of(state), ItemFact.Of(own) }.OfType<ItemFact>()],
            Cells = table ? [new(state.Length > 0 ? state : !details ? string.Empty : away ? facts.Away : facts.Connected), new(type)] : [],
        };
    }

    /// <summary>
    /// [S-22121] What stands on the lines of a List's item: one fact in Compact, all of them on line 2 in Dense, the state at the right under a Regular's
    /// bar. Under <see cref="ItemRows.Narrow"/> the battery takes the last line's right, so the facts stand together at its left.
    /// </summary>
    private static ItemLines Lines(string type, string away, string state, string stateLong, string why, ItemDensity density, bool bar)
    {
        var lines = new ItemLines { Lead = ItemLeadKind.Mark };
        if (density == ItemDensity.Compact)
        {
            return lines with { Also = ItemFact.Of(why) ?? ItemFact.Of(state) ?? ItemFact.Of(type), AlsoFrom = FactFrom };
        }

        if (away.Length > 0)
        {
            // Narrow, the words have no room at the right: they stand on the line, and the type goes before them.
            IReadOnlyList<ItemFact> said = [.. new[] { ItemFact.Join(type, away), type.Length > 0 ? ItemFact.Of(away) : null }.OfType<ItemFact>()];
            var own = why.Length == 0 && type.Length == 0 ? null : new ItemLine(ItemFact.Of(type), ItemFact.Of(why));
            return lines with { Second = own, Slim = lines with { Second = new ItemLine(said), SaysEnd = true } };
        }

        // Too narrow for both, the state stands and the type goes.
        IReadOnlyList<ItemFact> left = [.. new[] { ItemFact.Join(type, state), type.Length > 0 ? ItemFact.Of(state) : null }.OfType<ItemFact>()];
        var line = left.Count == 0 && why.Length == 0 ? null : new ItemLine(left, ItemFact.Of(why));
        if (density == ItemDensity.Dense || !bar)
        {
            // Beside a bar line 2 has less room than without it just before: what it could not keep is not said narrower.
            var one = ItemFact.Of(why) ?? ItemFact.Of(state) ?? ItemFact.Of(type);
            return lines with { Second = line, Slim = lines with { Second = one is null ? null : new ItemLine(one) } };
        }

        var third = new ItemLine(ItemFact.Of(type), ItemFact.Of(stateLong));
        return lines with { Third = third.IsEmpty ? null : third, Slim = lines with { Third = line } };
    }

    /// <summary>[S-22126] What the title bar says rolled up: the open bar's <paramref name="phrase"/> in its own colour; nothing where that is nothing.</summary>
    public static IReadOnlyList<IReadOnlyList<MeterRun>> Rolled(ItemFact? phrase)
        => phrase is null ? [] : [[.. phrase.Runs.Select(r => new MeterRun(r.Text, MeterStep.Caption, r.Role))]];

    /// <summary>
    /// [S-22122] The order of a list of devices by what matters: connected ones by their battery, the emptiest first, then those that tell
    /// none, last those not connected; alike, as they came.
    /// </summary>
    public static IEnumerable<T> Order<T>(IEnumerable<T> devices, Func<T, bool> connected, Func<T, int?> percent)
        => devices.OrderBy(d => !connected(d) ? 2 : percent(d) is null ? 1 : 0).ThenBy(d => connected(d) ? percent(d) ?? 0 : 0);
}
