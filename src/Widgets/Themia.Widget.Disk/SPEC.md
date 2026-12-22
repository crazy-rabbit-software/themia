# Disk (reading)

The module `disk` ([S-6911]), a family of three ([S-6901]): `disk`, a drive's activity, reads and writes per second, the
reading alone, and `diskRead` and `diskWrite`, its reads and its writes alone ([S-1165]) (the `disk` id
stays the reading's; its history is its own Graph below and Graph behind styles (the drive activity metric, `driveActivity`, retired 2026-12-11, WR-58), and the old card's look the ready-made group
"Disk"). Its tags are this
file's alone; the root `SPEC.md` holds the host's sections and what the meters share (the meter
framework [S-1120]..[S-1126], [S-1762], [S-1167], the readouts' rule [S-6330], the system hub [S-2500]..[S-2513],
the header the meters start with [S-700]); the disk's rules are the SDK's `DiskRules` with their root
tags ([S-1160] the drive's root, [S-1161] the header's title and no drive in the body, [S-1162] the
counters, [S-1163] all drives, [S-1820] throughput never space, [S-1821] the doubling top, [S-1822] the
scope), and the drives come from the host's walk ([S-4655]).

Owning files: everything in this folder: `DiskModule.cs` (the three descriptors, view factories, menu lines,
JSON context), `DiskConfig.cs` (the three configs on one base, `DiskRateConfig`, with their styles, their drive and scope,
and what they ask the hub, `IReadsSystem`), `DiskSideMeter.cs` (the reads' and the writes' part on `DiskPart`), `DiskMeter.cs` (its reading on `DiskPart`, the SDK's `MeterSource`, which the three share: the rate, the header's title from the host's drives, Open in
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
  item, [S-17190]: the drive glyph, "Disk (C:)" ([S-18902]) over its reads and writes apart, "R 13 MB/s · W 3.1 MB/s" (short: both rates stand in an item 270 wide), the rate at 28
  at the end, no bar: a rate is no share; one item tall, 60, 288 wide at least), **Graph behind** and **Graph below** ([S-17603]); the
  Bars retired 2026-12-09 (owner: "disk bars ... should not be a thing either", WR-28); the old Graph style is Graph below. No tier ladder is left.
- **[S-1164]** **The disk series carries the writes**: a point of the hub's disk series is the drive's total (its first
  value, what `disk` reads) and its writes (its second, `MeterReading.Second`;
  `DiskRules.Reading`), so the reads are the one less the other and one series serves all three widgets. A reading
  without a rate has no second value.
- **[S-20104]** `disk`'s graph draws the two in two shades (WR-134, root [S-20103]): the reads in full, the writes lighter on
  them, their top the total the item says (`DiskMeter.GraphSecond`); `diskRead` and `diskWrite` stay one reading each.
  Tests `DiskSideTests`.
- **[S-1165]** **Reads and writes apart** (owner, 2026-12-08: "i like how base 1 looks, i like how base 2 looks, but for both
  the up and download should be combined like the read and write of the disk is, not that there are two header lines for
  them. there should be separate widgets as well for upload, download, read and write, and the combined ones that are
  read/write and up/download."): `disk` stays the combined one (one item, "Disk", "R … · W …", the total), and
  **Disk read** (`diskRead`) and **Disk write** (`diskWrite`) are whole widgets beside it on the add page (System), each a
  `DiskView` over `DiskSideMeter`: one item, the disk glyph, "Read (C:)" or "Write (C:)" over the other side's rate
  ([S-18902]; before a rate why there is none, [S-15167]), its own rate at the end ("--" before one), no bar. Their styles are the
  readings' three, **Value**, **Graph behind** and **Graph below** (`DiskRateStyle`; no Bars: one rate is one item), with
  the graph's type ([S-17720]), sized as Memory's; their settings the drive (Disk's line, the shared `diskScope`); their
  links, their drive's and a moment's, and their click (Task Manager) Disk's.
- **[S-18902]** **Its items' texts** (WR-77, root [S-18900], [S-18901]): the title the kind's name with the drive as Windows
  writes it in brackets, "Disk (C:)", "Read (C:)", "Write (C:)" (every drive together "Disk (All drives)"); the subtitle its
  values, Disk "R 13 MB/s · W 3.1 MB/s", Read the writes "W 3.1 MB/s", Write the reads "R 13 MB/s" (`DiskTexts`; the drive's
  Explorer name, "System (C:)", stays the reading's tooltip, [S-1161]). Tests `DiskTextsTests.S18902_`.
- **[S-15166]** The reads' and the writes' graph and a moment pointed at are their own rate out of the series' points
  (`MeterSource.GraphValue`, `ValueAt`, [S-17721]): the reads the total less the writes (never under 0), the writes the
  second value; a point without its second is a gap. Tests `DiskSideTests`.
- **[S-15164]** *(Retired 2026-12-09, owner: "disk bars and memoery bars should not be a thing either. additionally drive ring should be removed, ping signal as well, moon phase month should be removed" (WR-28): the disk has no bars; before a rate its item says why ([S-15167]).)*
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
