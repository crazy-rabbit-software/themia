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
