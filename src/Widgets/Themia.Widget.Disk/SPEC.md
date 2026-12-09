# Disk (reading)

The module `disk` ([S-6911]), a family of three ([S-6901]): `disk`, a drive's activity, reads and writes per second, the
reading alone, and `diskRead` and `diskWrite`, its reads and its writes alone ([S-1165]) (the `disk` id
stays the reading's; its history is the drive activity metric's graph (`driveActivity`, [S-14713]), and the old card's look the ready-made group
"Disk"). Its tags are this
file's alone; the root `SPEC.md` holds the host's sections and what the meters share (the meter
framework [S-1120]..[S-1126], [S-1762], [S-1167], the readouts' rule [S-6330], the system hub [S-2500]..[S-2513],
the header the meters start with [S-700]); the disk's rules are the SDK's `DiskRules` with their root
tags ([S-1160] the drive's root, [S-1161] the header's title and no drive in the body, [S-1162] the
counters, [S-1163] all drives, [S-1820] throughput never space, [S-1821] the doubling top, [S-1822] the
scope, [S-6265] and [S-6271] the bars), and the drives come from the host's walk ([S-4655]).

Owning files: everything in this folder: `DiskModule.cs` (the three descriptors, view factories, menu lines,
JSON context), `DiskConfig.cs` (the three configs on one base, `DiskRateConfig`, with their styles, their drive and scope,
and what they ask the hub, `IReadsSystem`), `DiskSideMeter.cs` (the reads' and the writes' part on `DiskPart`), `DiskMeter.cs` (its half of the shared `MeterView` on the SDK's `DiskPart`, which the
disk history shares: the rate, the bars' window, the header's title from the host's drives, Open in
Explorer through the host's launcher), `DiskMenu.cs` (its properties menu: the drive, the SDK's
`DiskMenuLines`),
`Localization/Locales/` (its own `DiskStr`, 30 languages, its style names included). Tests: its
config under the host's disk rules is the module host's `DiskHostTests`; its styles beside the other
I/O meters' are `IoStylesHostTests`.

- **[S-1166]** The card's "Open C: in Explorer" opens the drive through `ShellLauncher`; all drives
  offers no such command.
- **[S-1168]** Its options are on the properties menu ([S-3719], user request 2026-10-19), no settings
  page: Appearance, then Drive (system drive / all drives / each drive Windows lists, a removed one
  offered as "not connected", the one held with the dot). Its styles (`DiskStyle`): **Number** (the device
  item, [S-17190]: the drive glyph, "Disk" over its reads and writes apart, "R 13 MB/s · W 3.1 MB/s" (short: both rates stand in an item 270 wide), the rate at 28
  at the end, no bar: a rate is no share; one item tall, 60, 288 wide at least) and **Bars** (the rate over reads and writes as two rows, [S-6271]: one height, 100, its head 40 over two rows of 30 ([S-17843]),
  240..480 wide); the old Graph style is the drive activity metric's graph. No tier ladder is left.
- **[S-1164]** **The disk series carries the writes**: a point of the hub's disk series is the drive's total (its first
  value, what `disk` and the drive activity metric read) and its writes (its second, `MeterReading.Second`;
  `DiskRules.Reading`), so the reads are the one less the other and one series serves all three widgets. A reading
  without a rate has no second value.
- **[S-1165]** **Reads and writes apart** (owner, 2026-12-08: "i like how base 1 looks, i like how base 2 looks, but for both
  the up and download should be combined like the read and write of the disk is, not that there are two header lines for
  them. there should be separate widgets as well for upload, download, read and write, and the combined ones that are
  read/write and up/download."): `disk` stays the combined one (one item, "Disk", "R … · W …", the total), and
  **Disk read** (`diskRead`) and **Disk write** (`diskWrite`) are whole widgets beside it on the add page (System), each a
  `MeterView` over `DiskSideMeter`: one item, the disk glyph, "Read" or "Write" over the drive it is about as Explorer
  names it ("System (C:)", "All drives"; before a rate why there is none, [S-15167]), its own rate at the end ("--" before
  one), no bar. Their styles are the
  readings' three, **Value**, **Graph behind** and **Graph below** (`DiskRateStyle`; no Bars: one rate is one item), with
  the graph's type ([S-17720]), sized as Memory's; their settings the drive (Disk's line, the shared `diskScope`); their
  links, their drive's and a moment's, and their click (Task Manager) Disk's.
- **[S-15166]** The reads' and the writes' graph and a moment pointed at are their own rate out of the series' points
  (`MeterPart.GraphValue`, `ValueAt`, [S-17721]): the reads the total less the writes (never under 0), the writes the
  second value; a point without its second is a gap. Tests `DiskSideTests`.
- **[S-15164]** Before a rate (the counters' first collection, a drive they do not list) the Bars style's two rows stand,
  Read and Write, each "--" without a bar (`DiskPart.WaitingItems`, the root's [S-15161]); it drew its glyph and "--"
  alone over an empty card.
- **[S-15167]** Before a rate the item (Disk, Disk read, Disk write) keeps its title over a line saying why there is none
  (WR-10): the reading's own reason where the hub gives one (a drive the counters do not list), else "Loading…" (the
  counters' first collection, the hub's first read), as the other kinds' waiting lines say; the value "--"
  (`DiskWaiting.Why`). Before, Disk's title stood alone and moved to the item's middle, and Read and Write named their
  drive over "--" with nothing saying why.
- **[S-2016]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`DiskModule.Opens`, through its part's `Opens`).
- View links: a reading of one drive is that drive as a card: the pointer on it publishes the drive and the card
  takes the hover fill, over its whole box, under the pointer and while it is pointed at elsewhere; every drive together
  takes no part ([S-11950], [S-11953], [S-11962], [S-11963]).

Needs a manual pass: the meter on a live desktop (a copy moving the chart, a USB drive chosen then
removed, all drives, both styles, the header switched off).
