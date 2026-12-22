# Network (readings)

The family project `Themia.Widget.Network` ([S-6911], `[assembly: ThemiaWidgetFamily]` since 2026-12-08): the machine's network
throughput as three whole widgets, `network` (download and upload together), `networkDownload` and `networkUpload` (its facts are
`networkFacts`' kinds, its adapters `networkAdapters`, and the old cards' looks the ready-made groups "Network" and "Network
details"). Its tags are this file's alone; the root `SPEC.md` holds what the system atoms share ([S-11000]..[S-11009]) and the
throughput's rules, the SDK's `NetworkRules` ([S-1190] per adapter, [S-1192] the counted adapters).

Owning files: everything in this folder: `NetworkModule.cs` (the three descriptors over one module base, sizing, view factory,
JSON context), `NetworkConfig.cs` (the configs over one base, what they ask the hub, `IReadsSystem`), `NetworkMeter.cs` (their
readings on the SDK's `MeterSource`: the total's and one parameterised part for download and upload), `NetworkView.cs`
(their own view on the item base, [S-17862]), `Localization/Locales/` (its own
`NetworkStr`). Tests: `Tests/NetworkTests.cs`, `Tests/NetworkOpenTests.cs`.

The owner, 2026-12-08: "i like how base 1 looks, i like how base 2 looks, but for both the up and download should be combined
like the read and write of the disk is, not that there are two header lines for them. there should be separate widgets as well
for upload, download, read and write, and the combined ones that are read/write and up/download."

- **[S-1191]** *(Removed 2026-12-08 by [S-1193]: download over upload as two items of one list; the network is one item now, and
  download and upload are widgets of their own, [S-1194].)*
- **[S-1193]** **Network is one item**, as the disk's reads and writes are (`NetworkMeter`, the device item, [S-17190]): led by the
  kind's glyph, its name "Network" (`MeterSource.ReadingName`) over download and upload apart, "↓ 4.2 MB/s · ↑ 310 KB/s"
  (`styles.network.downUp`; an upload not read "--"), download and upload together at its end (`Formatting.Rate` of the sum, its
  number over its unit, [S-17600]; an upload not read is the download alone), no bar (a rate is no share). No reading: "--" and
  why in the detail's place (WR-10). One item tall (60, `MeterSizing.Item`, one item), a new one 300: Memory's card in every
  style. Was (until 2026-12-08): two items, download over upload, 120 tall ([S-1191]). Tests `NetworkTests.S1193_`.
- **[S-1194]** **Download and Upload are widgets of their own** (`networkDownload` "Download speed", `networkUpload` "Upload
  speed"; whole widgets under System, `AddFolderId.System`, never a family's part): each one item (`NetworkDirectionMeter`), its
  arrow (`Glyphs.Download`, `Glyphs.Upload`), its name ("Download", "Upload") over what it has moved since Themia started
  ("6.9 GB received", "638 MB sent"; the chosen adapter's where there is one, `NetworkAdapterRules.Narrow`), its own rate at
  the end, no bar; "--" and why without a reading. The same styles as Network (Value, Graph behind, Graph below, [S-17603]), the
  graph's type ([S-17720]) and the Adapter ([S-14960]); one config base (`NetworkReadingConfig`), Memory's card in every style.
  They took the ids of the single metrics Download speed and Upload speed, removed from Network facts the same day (no
  migration: their trend and span are not theirs). Tests `NetworkTests.S1194_`.
- **[S-18905]** **Their items' texts** (WR-77, root [S-18900], [S-18901]): the title the kind's name with the chosen adapter's
  name in brackets, "Network (Wi-Fi)", "Download (Ethernet)" (its name as last seen; Automatic: no brackets); the subtitle its
  values: Network download and upload apart ([S-1193]), Download what it received since Themia started and the upload's rate
  now, "6.9 GB received · ↑ 310 KB/s", Upload what it sent and the download's rate, "638 MB sent · ↓ 4.2 MB/s"
  (`NetworkDirectionMeter.Values`). Tests `NetworkTextsTests.S18905_`.
- **[S-1195]** **Each graph draws its reading** ([S-17721], `MeterSource.GraphValue` over the throughput's series, download its
  first value, upload its second): Network the two together in two shades (the download in full, the upload lighter on it,
  `NetworkMeter.GraphSecond`, [S-20104], root [S-20103]; an upload not read is the download alone), Download the first,
  Upload the second (not read: a gap); a moment pointed at reads the same (`ValueAt`, [S-11912]). One scale for the three, the
  rate's against the span's peak ([S-1124]). Tests `NetworkTests.S1195_`.
- **[S-6270]** *(Retired: Network has no styles; its reading is both numbers, its history an atom of its own.)*
- Their options are on the properties menu ([S-3719]): their Adapter, the network kinds' shared line ([S-14960]..[S-14964],
  Network facts' SPEC: Automatic, every counted adapter together; or one adapter's own download and upload), then the graph's
  type while the style draws the graph, then Appearance.
- **[S-2018]** A click on the card ([S-2000]) opens Windows' network status page
  (`ms-settings:network-status`), the three alike; the module decides it (`NetworkReadingModule.Opens`, through its part's
  `Opens`).

Needs a manual pass: the readings on a live desktop (a download and an upload moving them).
