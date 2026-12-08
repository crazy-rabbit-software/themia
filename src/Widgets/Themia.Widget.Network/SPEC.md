# Network (reading)

The module `network` ([S-6911]): the machine's network throughput, the reading alone (the id stays the
reading's; its history is the download metric's graph (`networkDownload`, [S-14713]), its facts `networkFacts`, its adapters `networkAdapters`,
and the old cards' looks the ready-made groups "Network" and "Network details"). Its tags are this
file's alone; the root `SPEC.md` holds what the system atoms share ([S-11000]..[S-11009]) and the
throughput's rules, the SDK's `NetworkRules` ([S-1190] per adapter, [S-1192] the counted adapters).

Owning files: everything in this folder: `NetworkModule.cs` (descriptor, sizing, view factory, JSON
context), `NetworkConfig.cs` (what it asks the hub, `IReadsSystem`), `NetworkMeter.cs` (its half of
the shared `MeterView`), `Localization/Locales/` (its own `NetworkStr`). Tests: `Tests/NetworkTests.cs`.

- **[S-1191]** Download over upload, two items of one list (the device item, [S-17190]; no face of their own): each led by
  its arrow, its name ("Download", "Upload") over what it has moved since Themia started ("6.9 GB received", "638 MB sent";
  the chosen adapter's where there is one, `NetworkAdapterRules.Narrow`), its rate at 28 at the end, no bar; the two ends
  one width. Two items tall (120), 288 wide at least, a new one 300 (`MeterSizing.Item`, two items). It has no style: the
  old Graph style is the download metric's graph. Was (until 2026-12-08): both readings on one line at 28, 344..480 wide
  ([S-6264]). Tests `NetworkTests.S1191_`.
- **[S-6270]** *(Retired: Network has no styles; its reading is both numbers, its history an atom of its own.)*
- Its options are on the properties menu ([S-3719]): its Adapter, the network kinds' shared line ([S-14960]..[S-14964],
  Network facts' SPEC: Automatic, every counted adapter together; or one adapter's own download and upload), then Appearance.
- **[S-2018]** A click on the card ([S-2000]) opens Windows' network status page
  (`ms-settings:network-status`); the module decides it (`NetworkModule.Opens`, through its part's
  `Opens`).

Needs a manual pass: the reading on a live desktop (a download and an upload moving it).
