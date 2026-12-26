using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk.Devices;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;

namespace Themia.Widget.NetworkAdapters;

/// <summary>
/// [S-22170]..[S-22174] What a network adapter says in the list, for each item size and a table's row: how fast it is right now, at which
/// address, and what it has moved. Pure.
/// </summary>
public static class AdapterRows
{
    /// <summary>[S-22171] From here on a link's share in use is said (one percent).</summary>
    public const double InUseFrom = 0.01;

    /// <summary>[S-22177] From here on a Compact item has room for a rate's whole unit beside a name; under it the unit is its first letter ("42 K").</summary>
    public const double UnitFrom = 140;

    /// <summary>[S-22173] An adapter's parts: no lead (a column of one glyph is filler), no bar (a rate has no whole); the rate before the facts, as the table's columns stand.</summary>
    public static IReadOnlyList<ItemPart> Parts { get; } = [ItemPart.Title, ItemPart.End, ItemPart.Subtitle];

    /// <summary>[S-22174] How the items stand: a List in one column at every width, as it says more in a wider one; the graphs' rows in as many as fit.</summary>
    public static ItemShape Shape(IReadOnlyCollection<ItemPart> hidden, ItemStyle style)
        => DeviceItems.AdapterShape(hidden) with { Flow = ItemShares.Is(style) ? ItemFlow.Across : ItemFlow.One };

    /// <summary>[S-22170] Whether nothing moves over it: both directions under half a kilobyte a second.</summary>
    public static bool Idle(InterfaceRate adapter) => !(adapter.Down >= MeterWords.AtRest) && !(adapter.Up >= MeterWords.AtRest);

    /// <summary>
    /// [S-22170] [S-22171] <paramref name="adapter"/> as an item of a list in <paramref name="style"/>: its name and its download now ("Idle" while nothing
    /// moves); from Dense on its address and its link with the upload; at Regular the address, the link with its share in use, and what the
    /// session has moved.
    /// </summary>
    /// <param name="address">Its local address; null for none.</param>
    /// <param name="width">The item's width: from <see cref="ItemRows.Roomy"/> the session has its long wording, under <see cref="UnitFrom"/> a Compact item's unit is its first letter.</param>
    public static Item Of(Locale locale, InterfaceRate adapter, string? address, ItemStyle style, double width = ItemLayout.ColumnLeast, IReadOnlyCollection<ItemPart>? hidden = null)
    {
        var idle = Idle(adapter);
        var up = idle ? null : new ItemFact(Up(locale, MeterWords.Rate(locale, adapter.Up))) { Hold = Up(locale, MeterWords.RateHeld(locale)) };
        var speed = adapter.LinkBitsPerSecond > 0 ? NetworkDetailRules.LinkSpeed(locale, adapter.LinkBitsPerSecond) : null;
        var link = speed is null ? null : NetworkAdaptersStr.NetworkAdapters_Row_Link.Format(locale, ("speed", speed));
        var lines = style switch
        {
            ItemStyle.ColumnList => new ItemLines(),
            ItemStyle.DenseList => new ItemLines { Second = new ItemLine([.. link is null ? [] : Whole(ItemFact.Join(address, link)), .. Addresses(address)], up) },
            _ => new ItemLines
            {
                Second = new ItemLine(Addresses(address), up),
                Third = new ItemLine(Wordings(ItemFact.Join(link, InUse(locale, adapter)), ItemFact.Of(link)), ItemFact.Of(Session(locale, adapter, width >= ItemRows.Roomy))),
            },
        };
        return DeviceItems.Without(
            DeviceItems.Adapter(locale, adapter, address) with
            {
                Lead = null,
                End = End(locale, adapter, style, width),
                Lines = lines with { Lead = ItemLeadKind.None },
                Cells = Cells(locale, adapter, address, speed),
                Facts = ItemShares.Is(style) && hidden?.Contains(ItemPart.End) != true ? Rates(locale, adapter) : null,
            },
            // The rates are its reading, whatever of the address and the link is left out.
            ItemShares.Is(style) ? null : hidden);
    }

    /// <summary>[S-22708] What an adapter with its graph says under its name: "↓ 3.4 MB/s ↑ 286 KB/s", the download alone where both have no room, "Idle" at rest.</summary>
    public static IReadOnlyList<ItemFact> Rates(Locale locale, InterfaceRate adapter)
    {
        if (Idle(adapter))
        {
            return [new ItemFact(NetworkAdaptersStr.NetworkAdapters_Row_Idle.Text(locale))];
        }

        string Down(string rate) => Strings.Format(locale, Str.Details_Network_DownRate, ("rate", rate));
        var held = MeterWords.RateHeld(locale);
        var down = Down(MeterWords.Rate(locale, adapter.Down));
        return
        [
            new ItemFact(down + "  " + Up(locale, MeterWords.Rate(locale, adapter.Up))) { Uncut = true, Hold = Down(held) + "  " + Up(locale, held) },
            new ItemFact(down) { Hold = Down(held) },
        ];
    }

    /// <summary>
    /// [S-22176] An address, whole or not at all: the start of one names a network and no PC. A long one (IPv6) stands by its two ends where it does not fit
    /// ("fe80:…:3c4d").
    /// </summary>
    public static IReadOnlyList<ItemFact> Addresses(string? address)
        => address is { Length: > 0 } && address.Split('%')[0].Split(':', StringSplitOptions.RemoveEmptyEntries) is { Length: > 2 } parts
            ? [.. Whole(ItemFact.Of(address)), .. Whole(ItemFact.Of($"{parts[0]}:\u2026:{parts[^1]}"))]
            : Whole(ItemFact.Of(address));

    private static ItemFact[] Whole(ItemFact? fact) => fact is null ? [] : [fact with { Uncut = true }];

    /// <summary>"1.2 Gbps link · 2% in use", and the link alone where that does not fit; one wording where they are the same.</summary>
    private static ItemFact[] Wordings(ItemFact? full, ItemFact? brief)
        => full is null ? [] : brief is null || brief.Equals(full) ? [full] : [full, brief];

    /// <summary>
    /// The download as a reading behind its quiet arrow, none in a table, whose column says what it is; "Idle" at rest, in a narrow item in a
    /// reading's place, so it is said at every width a rate is. [S-22177] A Compact item under <see cref="ItemRows.Slim"/> has no arrow, and under
    /// <see cref="UnitFrom"/> the unit's first letter: never a figure without one.
    /// </summary>
    private static ItemEnd End(Locale locale, InterfaceRate adapter, ItemStyle style, double width)
    {
        var held = MeterWords.RateHeld(locale);
        var small = style == ItemStyle.ColumnList && width < ItemRows.Slim;
        if (small && width < UnitFrom)
        {
            held = Brief(MeterWords.RateFigure(locale, HeldRate));
        }

        if (Idle(adapter))
        {
            var idle = NetworkAdaptersStr.NetworkAdapters_Row_Idle.Text(locale);
            return width >= ItemRows.Narrow ? ItemEnd.Text(idle) with { Large = true, Hold = held } : ItemEnd.Reading(idle, string.Empty) with { Role = ColourRole.TextSecondary, Hold = held };
        }

        var word = MeterWords.RateFigure(locale, adapter.Down);
        return ItemEnd.Reading(word.Value, small && width < UnitFrom ? word.Brief ?? word.Unit : word.Unit) with { Arrow = small || style == ItemStyle.Table ? null : Glyphs.TrendDown, Hold = held };
    }

    /// <summary>The rate <see cref="MeterWords.RateHeld"/> writes.</summary>
    private const double HeldRate = 888.0 * (1 << 20);

    private static string Brief(MeterWord word) => word.Value + (word.Brief ?? word.Unit);

    /// <summary>
    /// [S-22178] What the rolled-up bar says beside its title, longest first, and the same at the widest it can become: the adapter that is connected and its download
    /// ("Wi-Fi 3.4 MB/s", "3.4 MB/s"; "Idle" at rest), the first of the list that has an address, else the first. Nothing for no adapter.
    /// </summary>
    /// <param name="shown">The adapters shown, in the list's order.</param>
    public static (IReadOnlyList<IReadOnlyList<MeterRun>> Words, IReadOnlyList<IReadOnlyList<MeterRun>> Held) Rolled(Locale locale, IReadOnlyList<InterfaceRate> shown, IReadOnlyDictionary<string, string> addresses)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(addresses);
        if (shown.Count == 0)
        {
            return ([], []);
        }

        var adapter = shown.FirstOrDefault(a => addresses.ContainsKey(a.Id));
        adapter = adapter.Id is null ? shown[0] : adapter;
        var idle = Idle(adapter);
        var figure = idle ? NetworkAdaptersStr.NetworkAdapters_Row_Idle.Text(locale) : MeterWords.Rate(locale, adapter.Down);
        MeterRun[][] Said(string rate)
        {
            var strong = new MeterRun(rate, MeterStep.CaptionStrong, idle ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            return [[new MeterRun(adapter.Name + " ", MeterStep.Caption, ColourRole.TextSecondary), strong], [strong]];
        }

        return (Said(figure), Said(MeterWords.RateHeld(locale)));
    }

    /// <summary>"↑ 286 KB/s".</summary>
    private static string Up(Locale locale, string rate) => Strings.Format(locale, Str.Details_Network_UpRate, ("rate", rate));

    /// <summary>[S-22171] "2% in use": the busier direction over the link's speed; null under one percent, and where no speed is known.</summary>
    public static string? InUse(Locale locale, InterfaceRate adapter)
    {
        var share = adapter.LinkBitsPerSecond > 0 ? Math.Max(adapter.Down, adapter.Up) * 8 / adapter.LinkBitsPerSecond : 0;
        return share >= InUseFrom ? NetworkAdaptersStr.NetworkAdapters_Row_InUse.Format(locale, ("percent", Formatting.Percent(locale, share))) : null;
    }

    /// <summary>[S-22171] "↓ 2.8 GB ↑ 318 MB", with "this session" after it where the item is <paramref name="roomy"/>; null while nothing has moved.</summary>
    public static string? Session(Locale locale, InterfaceRate adapter, bool roomy)
    {
        if (adapter.SessionDown <= 0 && adapter.SessionUp <= 0)
        {
            return null;
        }

        var moved = Strings.Format(locale, Str.Details_Network_DownRate, ("rate", MeterWords.Amount(locale, adapter.SessionDown)))
            + " " + Strings.Format(locale, Str.Details_Network_UpRate, ("rate", MeterWords.Amount(locale, adapter.SessionUp)));
        return roomy ? NetworkAdaptersStr.NetworkAdapters_Row_Session.Format(locale, ("moved", moved)) : moved;
    }

    /// <summary>[S-22173] A table's columns in the order they matter: Adapter, Download, Upload, Local address, Link speed, Received, Sent. The download
    /// has no bar to leave (<see cref="ItemField.Bare"/>), so a name gives way to it.</summary>
    public static IReadOnlyList<ItemField> Fields(Locale locale) =>
    [
        new(ItemPart.Title, Title: NetworkAdaptersStr.NetworkAdapters_Col_Adapter.Text(locale)),
        new(ItemPart.End, Title: Strings.Get(locale, Str.Details_Network_Download), Right: true) { Hold = MeterWords.RateHeld(locale), Bare = double.PositiveInfinity },
        new(ItemPart.Subtitle, 0, Strings.Get(locale, Str.Details_Network_Upload), Right: true) { Hold = MeterWords.RateHeld(locale) },
        new(ItemPart.Subtitle, 1, Strings.Get(locale, Str.Details_Network_LocalAddress)) { Hold = "188.188.188.188" },
        new(ItemPart.Subtitle, 2, Strings.Get(locale, Str.Details_Network_LinkSpeed), Right: true) { Hold = NetworkDetailRules.LinkSpeed(locale, 888_800_000) },
        new(ItemPart.Subtitle, 3, NetworkAdaptersStr.NetworkAdapters_Col_Received.Text(locale), Right: true) { Hold = MeterWords.AmountHeld(locale) },
        new(ItemPart.Subtitle, 4, NetworkAdaptersStr.NetworkAdapters_Col_Sent.Text(locale), Right: true) { Hold = MeterWords.AmountHeld(locale) },
    ];

    /// <summary>An upload at rest is an empty place: its column keeps its width (<see cref="ItemField.Hold"/>).</summary>
    private static IReadOnlyList<ItemCell> Cells(Locale locale, InterfaceRate adapter, string? address, string? speed) =>
    [
        new(adapter.Up >= MeterWords.AtRest ? MeterWords.Rate(locale, adapter.Up) : string.Empty, End: true),
        new(address ?? string.Empty),
        new(speed ?? string.Empty, End: true),
        new(adapter.SessionDown > 0 ? MeterWords.Amount(locale, adapter.SessionDown) : string.Empty, End: true),
        new(adapter.SessionUp > 0 ? MeterWords.Amount(locale, adapter.SessionUp) : string.Empty, End: true),
    ];

    /// <summary>[S-22172] By what moves over them now, the busiest first; the idle ones last, by name.</summary>
    public static IReadOnlyList<InterfaceRate> BusiestFirst(IEnumerable<InterfaceRate> adapters)
        => [.. (adapters ?? []).OrderByDescending(a => Idle(a) ? 0 : a.Total).ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)];
}

/// <summary>
/// [S-22172] Which adapter stands first in a list that ranks itself: another takes the place only after it has been the busiest for
/// <see cref="Holds"/> without a break, so the rows do not change places with every burst.
/// </summary>
public sealed class FirstPlace
{
    /// <summary>How long another must be busier before it takes the place.</summary>
    public static readonly TimeSpan Holds = TimeSpan.FromSeconds(5);

    private string? _first;
    private string? _rival;
    private TimeSpan _since;

    /// <summary><paramref name="ranked"/> with the one that holds the place first; one that is gone gives it up at once.</summary>
    /// <param name="now">A clock that only runs forward.</param>
    public IReadOnlyList<InterfaceRate> Hold(IReadOnlyList<InterfaceRate> ranked, TimeSpan now)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        if (ranked.Count == 0)
        {
            (_first, _rival) = (null, null);
            return ranked;
        }

        var top = ranked[0].Id;
        var held = ranked.FirstOrDefault(a => a.Id == _first);
        if (held.Id is null || top == _first)
        {
            (_first, _rival) = (top, null);
            return ranked;
        }

        if (_rival != top)
        {
            (_rival, _since) = (top, now);
        }

        if (now - _since >= Holds)
        {
            (_first, _rival) = (top, null);
            return ranked;
        }

        return [held, .. ranked.Where(a => a.Id != held.Id)];
    }
}

/// <summary>[S-22174] An adapter's history as the graph stacks it. Pure.</summary>
public static class AdapterCourse
{
    /// <summary>Both directions together, oldest first, and the uploads' part of each; a point the adapter was not read at is a gap.</summary>
    public static (IReadOnlyList<double> Total, IReadOnlyList<double> Up) Of(IReadOnlyList<SeriesPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        return ([.. points.Select(p => p.First + (double.IsFinite(p.Second) ? p.Second : 0))], [.. points.Select(p => p.Second)]);
    }
}
