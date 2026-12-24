using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;
using Themia.Sdk.Readings;

namespace Themia.Widget.NetworkFacts;

/// <summary>[S-22320] What a network fact is said from: the hub's one throughput sample, the addresses, and the card's adapter.</summary>
/// <param name="Sample">Every counted adapter, the busiest first; null: not read yet.</param>
/// <param name="Addresses">Each adapter's local address by its id.</param>
/// <param name="Public">Where the public lookup stands.</param>
/// <param name="Adapter">The chosen adapter's id; null: Automatic.</param>
/// <param name="AdapterName">Its name as last seen.</param>
internal sealed record NetworkRead(ThroughputSample? Sample, IReadOnlyDictionary<string, string> Addresses, PublicAddressReading Public, string? Adapter = null, string? AdapterName = null)
{
    /// <summary>The last hour of the direction the card counts, of the same adapters as its figure; null: the box shows none of it.</summary>
    public MeterSpan? Span { get; init; }

    /// <summary>How long Themia runs: the time an amount since its start is of.</summary>
    public TimeSpan Running { get; init; }
}

/// <summary>
/// [S-22320]..[S-22327] What each network fact says on the one card: an amount moved and what of it is of the last hour, a link's speed and how
/// much of it is in use, an address and the adapter it is on. Pure.
/// </summary>
internal static class NetworkCards
{
    private const double Giga = 1024d * 1024 * 1024;

    /// <summary>[S-22327] The widest an amount is written, below a gigabyte and above it.</summary>
    private static readonly double[] Widest = [888d * 1024 * 1024, 88.8 * Giga];

    public static FactCard Of(Locale locale, string key, NetworkRead read)
    {
        ArgumentNullException.ThrowIfNull(read);
        if (read.Sample is not { } all)
        {
            return Unread(locale, key, Strings.Get(locale, Str.Facts_Reading));
        }

        if (NetworkAdapterRules.Narrow(all, read.Adapter) is not { } sample)
        {
            return Unread(locale, key, new FactWords(NetworkAdapterRules.Gone(locale, read.AdapterName), NetworkFactsStr.NetworkFacts_Card_NotConnected.Text(locale)));
        }

        // What was moved stays true without a connection.
        if (key is "received" or "sent")
        {
            return Moved(locale, key, read, sample);
        }

        if (sample.Interfaces is not [var top, ..])
        {
            return Unread(locale, key, Strings.Get(locale, Str.Details_Network_NoConnection));
        }

        return key switch
        {
            "linkSpeed" => Link(locale, key, read, top),
            "localAddress" => Local(locale, key, read, all, top),
            NetworkDetailRules.PublicAddressKey => Public(locale, key, read, all, top),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no such network fact"),
        };
    }

    /// <summary>[S-22321] What came in or went out since Themia started: every counted adapter's together, so no adapter is named but a chosen one.</summary>
    private static FactCard Moved(Locale locale, string key, NetworkRead read, ThroughputSample sample)
    {
        var down = key == "received";
        var total = down ? sample.SessionDown : sample.SessionUp;
        var figure = MeterWords.Amount(locale, total);
        var span = read.Span is { HasReadings: true } held ? held : null;
        var recent = span is null ? null : MeterWords.Amount(locale, span.Moved);
        var rate = MeterWords.Rate(locale, down ? sample.Down : sample.Up);
        string[] amounts = [.. Widest.Select(w => MeterWords.Amount(locale, w))];

        // Since a start of less than an hour the two amounts are one: then how fast it moves now is what is new.
        var partly = recent is not null && recent != figure;
        FactWords note = sample.Interfaces.Count == 0 ? new FactWords(Strings.Get(locale, Str.Details_Network_NoConnection), NetworkFactsStr.NetworkFacts_Card_Offline.Text(locale))
            : partly ? Recent(recent!)
            : new FactWords(At(rate)) { Held = [new FactWords(At(MeterWords.RateHeld(locale)))] };
        var rows = new List<FactLine>();
        if (partly)
        {
            rows.Add(FactLine.Of(
                Over(locale, span!, NetworkFactsStr.NetworkFacts_Card_RowHour, NetworkFactsStr.NetworkFacts_Card_RowLength),
                recent!,
                Over(locale, span!, NetworkFactsStr.NetworkFacts_Card_RowHourShort, NetworkFactsStr.NetworkFacts_Card_RowLengthShort)) with { Held = amounts[1] });
        }

        if (sample.Interfaces.Count > 0)
        {
            rows.Add(Now(locale, down, rate));
        }

        rows.Add(FactLine.Of((down ? NetworkFactsStr.NetworkFacts_Card_SentShort : NetworkFactsStr.NetworkFacts_Card_ReceivedShort).Text(locale), MeterWords.Amount(locale, down ? sample.SessionUp : sample.SessionDown)) with { Keeps = true, Held = amounts[1] });
        var graph = FactHistories.Of(span, Strings.Get(locale, down ? Str.Details_Network_Download : Str.Details_Network_Upload), top: null, r => MeterWords.Rate(locale, r));
        FactWords since = new(Since(read.Running)) { Held = [new FactWords(Since(TimeSpan.FromDays(88)))] };
        FactWords[] whole = NetworkAdapterRules.Normalise(read.Adapter) is not null && sample.Interfaces is [{ Name: { Length: > 0 } name }] ? [since, Adapter(name)] : [since];

        // The figure is the total's, so its time comes first; without a connection that is what a small card has to say.
        IReadOnlyList<FactWords> small = sample.Interfaces.Count == 0 ? [note, .. whole] : [since, note, .. whole.Skip(1)];
        return new FactCard(FactClass.Live, Names(locale, key), [FactFigure.Read(figure) with { Held = [.. amounts.Select(FactFigure.Read)] }])
        {
            Tags = [Tag(locale, key)],
            Dot = Whole(locale, total / Giga),
            Note = note,
            NoteInContext = false,
            Context = whole,
            ContextTall = sample.Interfaces.Count == 0 ? small : [.. whole, note],
            Line = small,
            Tile = small,
            Stack = small,
            Rows = rows,
            Graph = graph is null ? null : graph with
            {
                Plot = graph.Plot with { Floor = Sources.NetworkChartFloor },
                Peak = span!.Highest <= 0 ? null : new FactWords(graph.Peak!.Ways) { Held = [new FactWords(Strings.Format(locale, Str.Facts_Peak, ("value", MeterWords.RateHeld(locale))))] },
            },
        };

        // [S-20956] In the meters' own words, "4.1 GB in the last hour", "4.1 GB in 1h".
        FactWords Recent(string amount) => new(Ways(amount)) { Held = [.. amounts.Select(a => new FactWords(Ways(a)))] };
        string[] Ways(string amount) => [.. MeterWords.During(locale, span!, amount).Where(w => w.Span).Select(w => w.Text)];
        string[] Since(TimeSpan running) =>
        [
            NetworkFactsStr.NetworkFacts_Card_SinceStart.Text(locale), NetworkFactsStr.NetworkFacts_Card_SinceStartShort.Text(locale),
            NetworkFactsStr.NetworkFacts_Card_InLength.Format(locale, ("length", Formatting.Duration(locale, running < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : running, 1))),
        ];
        string At(string speed) => NetworkFactsStr.NetworkFacts_Card_Now.Format(locale, ("rate", speed));
    }

    /// <summary>[S-22322] One adapter's link, so its name and its own rates stand with it.</summary>
    private static FactCard Link(Locale locale, string key, NetworkRead read, InterfaceRate top)
    {
        if (top.LinkBitsPerSecond <= 0)
        {
            return Unread(locale, key, new FactWords(NetworkFactsStr.NetworkFacts_Card_AdapterNoSpeed.Format(locale, ("adapter", top.Name)), NetworkFactsStr.NetworkFacts_Card_NoSpeed.Text(locale)));
        }

        // Each direction has the whole link, so the busier one says how full it is.
        var busier = Math.Max(top.Down, top.Up);
        var rows = new List<FactLine> { Now(locale, down: true, MeterWords.Rate(locale, top.Down)), Now(locale, down: false, MeterWords.Rate(locale, top.Up)) with { Keeps = true } };
        if (read.Addresses.TryGetValue(top.Id, out var address))
        {
            rows.Add(FactLine.Of(NetworkFactsStr.NetworkFacts_NetworkLocalAddress_Label.Text(locale), address, NetworkFactsStr.NetworkFacts_Card_LocalShort.Text(locale)));
        }

        return new FactCard(FactClass.Live, Names(locale, key), [FactFigure.Read(NetworkDetailRules.LinkSpeed(locale, top.LinkBitsPerSecond))])
        {
            Tags = [Tag(locale, key)],
            Dot = top.LinkBitsPerSecond < 100_000_000 ? null : Whole(locale, top.LinkBitsPerSecond / 1e9),
            Note = new FactWords(busier < MeterWords.AtRest ? NetworkFactsStr.NetworkFacts_Card_Idle.Text(locale) : Used(busier * 8 / top.LinkBitsPerSecond)) { Held = [new FactWords(Used(1))] },
            Context = [Adapter(top.Name)],
            Rows = rows,
        };

        string Used(double share) => NetworkFactsStr.NetworkFacts_Card_InUse.Format(locale, ("share", Formatting.Percent(locale, share)));
    }

    /// <summary>[S-22323] The busiest adapter's address (or the chosen one's), the adapter and its link; the other adapters' as rows.</summary>
    private static FactCard Local(Locale locale, string key, NetworkRead read, ThroughputSample all, InterfaceRate top)
    {
        if (!read.Addresses.TryGetValue(top.Id, out var address))
        {
            return Unread(locale, key, new FactWords(NetworkFactsStr.NetworkFacts_Card_AdapterNoAddress.Format(locale, ("adapter", top.Name)), NetworkFactsStr.NetworkFacts_Card_NoAddress.Text(locale)));
        }

        return Address(locale, key, address) with
        {
            Note = top.LinkBitsPerSecond > 0 && NetworkDetailRules.LinkSpeed(locale, top.LinkBitsPerSecond) is var speed
                ? new FactWords(NetworkFactsStr.NetworkFacts_Card_Link.Format(locale, ("speed", speed)), speed) : null,
            Context = [Adapter(top.Name)],
            Rows = [.. Others(read, all, top)],
        };
    }

    /// <summary>[S-22324] This connection's address on the internet, over which adapter, and whether another way out is on (a VPN).</summary>
    private static FactCard Public(Locale locale, string key, NetworkRead read, ThroughputSample all, InterfaceRate top)
    {
        if (read.Public is not { State: PublicAddressState.Known, Address: { } address })
        {
            return Unread(locale, key, read.Public.State is PublicAddressState.Failed or PublicAddressState.Known
                ? new FactWords(NetworkFactsStr.NetworkFacts_Card_ServiceSilent.Text(locale), NetworkFactsStr.NetworkFacts_Card_NoAnswer.Text(locale))
                : Strings.Get(locale, Str.Facts_Reading));
        }

        var rows = new List<FactLine>();
        if (read.Addresses.TryGetValue(top.Id, out var local))
        {
            rows.Add(FactLine.Of(NetworkFactsStr.NetworkFacts_NetworkLocalAddress_Label.Text(locale), local, NetworkFactsStr.NetworkFacts_Card_LocalShort.Text(locale)));
        }

        var way = all.Interfaces.FirstOrDefault(i => i.Id != top.Id && i.Medium == AdapterMedium.Other && i.Name.Length > 0 && read.Addresses.ContainsKey(i.Id));
        return Address(locale, key, address) with
        {
            Note = Adapter(top.Name),
            Context = way.Name is { } name ? [new FactWords([.. Adapter(name).Ways.Select(way => NetworkFactsStr.NetworkFacts_Card_AdapterOn.Format(locale, ("adapter", way)))])] : [],
            Rows = [.. rows, .. Others(read, all, top)],
        };
    }

    /// <summary>[S-22325] An address is a name: whole, on two or three lines, or not at all; a long one has its two ends where a small card cannot hold it, and the kind's glyph where not even those stand.</summary>
    private static FactCard Address(Locale locale, string key, string address) => new(FactClass.Live, Names(locale, key), [FactFigure.Of(address)])
    {
        Tags = [Tag(locale, key)],
        Kind = FigureKind.Text,
        Address = true,
        ShortFigures = address.Split(':') is { Length: > 3 } parts ? [FactFigure.Of($"{parts[0]}:…:{parts[^1]}"), FactFigure.Of($"…:{parts[^1]}")] : [],
        Glyph = NetworkKinds.Of(key).Glyph,
    };

    /// <summary>[S-22325] An adapter's name, and for a card without the room its start: Windows and its owner may call it anything.</summary>
    private static FactWords Adapter(string name)
    {
        const int Short = 14;
        return new FactWords(name, name.Length > Short + 1 ? name[..Short].TrimEnd() + "…" : string.Empty) { AsIs = true };
    }

    private static IEnumerable<FactLine> Others(NetworkRead read, ThroughputSample all, InterfaceRate top)
        => all.Interfaces.Where(i => i.Id != top.Id && i.Name.Length > 0 && read.Addresses.ContainsKey(i.Id)).Select(i => FactLine.Of(i.Name, read.Addresses[i.Id]));

    private static FactLine Now(Locale locale, bool down, string rate)
        => FactLine.Of(
            (down ? NetworkFactsStr.NetworkFacts_Card_RowDownload : NetworkFactsStr.NetworkFacts_Card_RowUpload).Text(locale),
            rate,
            Strings.Get(locale, down ? Str.Details_Network_Download : Str.Details_Network_Upload)) with { Held = MeterWords.RateHeld(locale) };

    /// <summary>[S-22326] The least card's number in one unit whatever the amount, so 638 MB beside 6.9 GB reads less, not more; something is never "0".</summary>
    private static FactFigure? Whole(Locale locale, double value)
        => value >= 999.5 ? null : FactFigure.Of(LocaleFormat.Number(locale, value > 0 ? Math.Max(0.1, value) : 0, value is > 0 and < 9.95 ? 1 : 0));

    /// <summary>A wording that says the time a span covers, as its graph's label does: an hour, or what there is since a start.</summary>
    private static string Over(Locale locale, MeterSpan span, NetworkFactsStr hour, NetworkFactsStr length, params StringArg[] args)
        => span.Filled >= TimeSpan.FromMinutes(59)
            ? hour.Format(locale, args)
            : length.Format(locale, [.. args, ("length", Formatting.Duration(locale, span.Filled < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : span.Filled))]);

    private static FactCard Unread(Locale locale, string key, FactWords why) => FactCard.Unread(FactClass.Live, Names(locale, key), [Tag(locale, key)], why);

    private static IReadOnlyList<string> Names(Locale locale, string key) => key switch
    {
        "localAddress" => [NetworkFactsStr.NetworkFacts_NetworkLocalAddress_Label.Text(locale), NetworkFactsStr.NetworkFacts_Card_LocalShort.Text(locale)],
        "received" => [NetworkFactsStr.NetworkFacts_NetworkReceived_Label.Text(locale), NetworkFactsStr.NetworkFacts_Card_ReceivedShort.Text(locale)],
        "sent" => [NetworkFactsStr.NetworkFacts_NetworkSent_Label.Text(locale), NetworkFactsStr.NetworkFacts_Card_SentShort.Text(locale)],
        "linkSpeed" => [NetworkFactsStr.NetworkFacts_NetworkLinkSpeed_Label.Text(locale)],
        NetworkDetailRules.PublicAddressKey => [NetworkFactsStr.NetworkFacts_NetworkPublicAddress_Label.Text(locale), NetworkFactsStr.NetworkFacts_Card_PublicShort.Text(locale)],
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no such network fact"),
    };

    private static string Tag(Locale locale, string key) => (key switch
    {
        "localAddress" => NetworkFactsStr.NetworkFacts_Card_TagLocal,
        "received" => NetworkFactsStr.NetworkFacts_Card_TagReceived,
        "sent" => NetworkFactsStr.NetworkFacts_Card_TagSent,
        "linkSpeed" => NetworkFactsStr.NetworkFacts_Card_TagLink,
        _ => NetworkFactsStr.NetworkFacts_Card_TagPublic,
    }).Text(locale);
}
