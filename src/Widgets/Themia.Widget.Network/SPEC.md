# Network (readings)

The family project `Themia.Widget.Network` ([S-6911], `[assembly: ThemiaWidgetFamily]` since 2026-12-08): the machine's network
throughput as three whole widgets, `network` (download and upload), `networkDownload` and `networkUpload` (its facts are
`networkFacts`' kinds, its adapters `networkAdapters`). Its tags are this file's alone; the root `SPEC.md` holds the meters' card
([S-20950]..[S-20966]), which decides what stands where at every size, the title bar ([S-20290]) and the throughput's rules, the SDK's
`NetworkRules` ([S-1190] per adapter, [S-1192] the counted adapters).

Owning files: everything in this folder: `NetworkModule.cs` (the three descriptors over one module base, JSON context),
`NetworkConfig.cs` (the configs over one base, what they ask the hub), `NetworkMeter.cs` (the readings as the card's facts,
`NetworkMeter.Say`, pure: one source, its role handed in as `NetworkRole`), `Localization/Locales/` (its own `NetworkStr`). There is no view
of its own: `MeterCard` over `NetworkMeter`. Tests: `Tests/NetworkTests.cs`, `Tests/NetworkOpenTests.cs`.

The owner, 2026-12-08: "there should be separate widgets as well for upload, download, read and write, and the combined ones that are
read/write and up/download."

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-1193]** **Network says download and upload each for itself**, never their sum ([S-20954]): its rate, its peak in the span on a graph
  of its own scale, what it moved in the span and since Themia started, and by connection. No card names one
  connection for the sum of several; the one that carries all of it (a tunnel over it does not count) stands under the name in a low row ("Network", "Wi-Fi"), whose graph shows
  the download over the middle line and the upload under it ([S-20963]).
  Tests `NetworkTests.S1193_`. Was (until 2026-12-23): one item with the two added up.
- **[S-1194]** **Download and Upload are widgets of their own** (`networkDownload` "Download speed", `networkUpload` "Upload speed"; whole
  widgets under System, `AddFolderId.System`, never a family's part): the rate, what it moved in the span ("4.1 GB received in the last
  hour"; at rest for how long, "Quiet for 3m"), its peak; then its average, the other direction now, what it moved since Themia
  started, the busiest connection with its link speed. The two stand side by side, so they take one form in one box, the one the wider of
  the two has room for (`MeterFacts.Twin`). Tests `NetworkTests.S1194_`.
- **[S-18905]** The title is the kind's name with the chosen adapter's name in brackets, "Network (Wi-Fi)" (its name as last seen;
  Automatic: no brackets). Tests `NetworkTests.S18905_`.
- **[S-1195]** **Each graph draws its reading** (`MeterSource.SpanValue` over the throughput's one series, download its first value, upload its
  second; not read: a gap); a moment pointed at reads the same (`ValueAt`, [S-11912]). Tests `NetworkTests.S1195_`.
- Their styles Value, Graph behind and Graph below ([S-17603]) and the graph's type are gone since 2026-12-23 ([S-20959], WR-171): the box
  decides. A saved one loads as it is now, said in the log.
- Their options are on the properties menu ([S-3719]): their Adapter, the network kinds' shared line ([S-14960]..[S-14964],
  Network facts' SPEC: Automatic, every counted adapter together; or one adapter's own download and upload), the time span
  ([S-20965]), the title bar's and the card's.
- **[S-2018]** A click on the card ([S-2000]) opens Windows' network status page
  (`ms-settings:network-status`), the three alike; the module decides it (`NetworkReadingModule.Opens`, through its part's
  `Opens`).

Needs a manual pass: the readings on a live desktop (a download and an upload moving them).

## Network facts (NETWORK-FACTS)

The family project `Themia.Widget.Network` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the connection's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the sheet's rules, the SDK's `NetworkDetailRules` ([S-2415], [S-2418], [S-2419]) and the throughput's `NetworkRules` ([S-1190], [S-1192]).

Owning files: everything in this folder: `NetworkKinds.cs`, `NetworkMetric.cs` (module and config bases, the part over the
hub's addresses, public address and throughput, the JSON context), `NetworkCards.cs` (what each kind says on the card), `Localization/Locales/` (its own `NetworkStr`).
Tests: `Tests/NetworkMetricTests.cs`, `Tests/NetworkCardsTests.cs`, `Tests/NetworkAdapterTests.cs` (the Adapter setting over every kind that holds it).

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself.
- **[S-14640]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `networkLocalAddress` "Local address", `networkReceived` "Data received", `networkSent` "Data sent", `networkLinkSpeed` "Link speed", `networkPublicAddress` "Public address", the family **Network facts** under System
  (`AddFolderId.NetworkFacts`). The addresses are read before the throughput on a tick ([S-2501]), so the throughput's read
  is a new reading of one tick. *(Removed 2026-12-08:
  the single metrics `networkDownload` "Download speed" and `networkUpload` "Upload speed", their arrow and their line; the ids
  are the Network project's Download and Upload widgets now, whole widgets on the item base (the Network widget's SPEC,
  [S-1194]; owner, 2026-12-08: "there should be separate widgets as well for upload, download").)*
- **[S-2417]** The public address asks `api.ipify.org` through the host's one lookup only for the public address's own card,
  a widget the user adds for it; whom it asks stands in About with every data source (root [S-23849]), not on its page (owner, 2026-12-25).
- **[S-22320]** **What the cards say** (`NetworkCards`, pure, from the hub's one sample): "Reading…" before the first read; a chosen
  adapter that is gone has no reading and says so ("Ethernet is not connected"), never another adapter's.
- **[S-22321]** **Data received and sent**: the amount since Themia started, of it what the last hour moved ("4.1 GB in the last hour", "4.1 GB in 1h", the
  meters' words, [S-20956]; after a later start the time there is, "in 12m"), and that direction's graph over the same time on its own peak. While both amounts are one, the
  rate now stands there instead. Every counted adapter adds up, so no adapter is named but a chosen one. The hour is the throughput's
  own series. Without a connection the amount stays and
  "No connection" ("offline" in the least room) comes before the rest.
- **[S-22322]** **Link speed**: one adapter's link, its name, how much of it the busier direction uses ("2% in use", "idle" while
  nothing moves).
- **[S-22323]** **Local address**: the adapter's address, its link and name.
- **[S-22324]** **Public address**: the adapter it goes out by, and an adapter of no known medium
  that has an address said to be on ("Work VPN is on"): that it is a VPN, or carries the traffic, is not known and not said. "Reading…"
  while it is asked; no answer from the service has no reading and says that.
- **[S-22325]** An address is a name: whole, never a made-up short form ("2M"). A long
  one that a small card cannot hold has its end ("…:7334").
- **[S-22327]** Every card holds the one card's rules in every box, state and language; every number is the meters' or the app's
  formatters'.
- **[S-2019]** A click on the card ([S-2000]) opens Windows' network status page (`ms-settings:network-status`); every kind declares it (`NetworkKinds`, `MetricKind.Opens`, [S-14706]), as do the card menu's first line and Enter ([S-14707]).

- **[S-14960]** **The Adapter setting** (owner, 2026-11-21: "local address you should be able to select the network adapter, for
  the similar widgets the same"): every network kind that reads one adapter's figures holds it, one setting over one config
  contract (`IHoldsAdapter`: the adapter's id, Windows' GUID, and its name as last seen) and one shared line
  (`SharedSettings.NetworkAdapter`, [S-11752]): the local address, data received, data sent and link speed, and the three
  network readings (`network`, `networkDownload`, `networkUpload`, [S-1194]; their graphs the chosen adapter's own series). Not the public address (the
  machine's address on the internet, whatever adapter it leaves by), not Network adapters (every adapter, a row each), not
  Ping (a host, and it binds to no adapter). **Automatic** (no id, the default) is what these kinds always read: the busiest
  adapter's address and link speed, every counted adapter's traffic together ([S-2415], [S-1190]).
- **[S-14961]** **Which adapters**: the machine's adapters as Windows' network connections name them ("Wi-Fi", "Ethernet 2"),
  up or not, without what the throughput never counts ([S-1192]: loopback, tunnels, capture mirrors, filter bindings), a
  Wi-Fi Direct virtual adapter or one not present (`NetworkAdapterRules.Offered`); connected first, then by name. Installed
  at start like the drive list (`AdapterList`, the host's walk, `NetworkAdapterWalk`), read from the machine the hub reads:
  this PC, or the sample PC's Wi-Fi and its dock's unplugged Ethernet under a render's `--machine sample`
  (`SamplePc.Adapters`).
- **[S-14962]** **The line** (`AdapterMenuLines.Adapter`, marked shared, [S-11753]): Adapter, a choice of Automatic, then each
  adapter by its name ("Ethernet (not connected)" while it is down); picking one stores its id and its name. A chosen adapter
  the list has not stays offered by the name it was chosen under, "(not connected)": the choice is never silently lost. While
  the page shows it the line follows Windows (an address change: an adapter came, went, connected or dropped) and is built
  again when the list it showed differs; the host's notice is held only while a page waits on it. Several network widgets
  selected set it once for all of them ([S-11751]). It is the first line of each holder's page (the history's before its span).
- **[S-14963]** **The hub reads the chosen adapter** from its one throughput feed (one read a tick for every network widget,
  [S-2501]): its facts are that adapter's own rates, session totals, address and link speed (`NetworkCards` over
  `NetworkAdapterRules.Narrow`); a reading's graph is the feed's series of that adapter (`SeriesInterest` instance: the adapter's
  id, empty for Automatic; `NetworkAdapterRules.Reading`). A chosen adapter the sample has not (unplugged, disabled, gone)
  never shows another adapter's figures: every fact is "--", dimmed, its reason the tooltip ("Ethernet is not connected";
  the readings and their graphs, which know the id alone: "The chosen adapter is not connected"), no point on the chart.
- **[S-14964]** **Repair at load**: an adapter id this PC has not is kept as it is (a dock away, an adapter unplugged), shown
  "--" with the reason until it is back; a blank id is Automatic and a name kept without an id is dropped, both logged.

Needs a manual pass: the cards on a live desktop (an adapter coming and going, a chosen adapter unplugged and back, the Adapter line following it while open, the public address card, offline).
