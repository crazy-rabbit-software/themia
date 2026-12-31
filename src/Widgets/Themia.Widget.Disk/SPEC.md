# Disk (reading)

The module `disk` ([S-6911]), a family of three ([S-6901]): `disk`, a drive's reads and writes per second, and `diskRead` and
`diskWrite`, its reads and its writes alone ([S-1165]). Its tags are this file's alone; the root `SPEC.md` holds the host's
sections and what the meters share (the card [S-20950]..[S-20966], the meter framework [S-1120]..[S-1126], [S-1762], [S-1167],
the system hub [S-2500]..[S-2513]); the disk's rules are the SDK's `DiskRules` with their root tags ([S-1160] the drive's root,
[S-1161] a drive's name, [S-1162] the counters, [S-1163] all drives, [S-1820] throughput never space, [S-1821] the scale's
floor, [S-1822] the scope), and the drives come from the host's walk ([S-4655]).

Owning files: everything in this folder: `DiskModule.cs` (the three descriptors, one view, menu lines, JSON context),
`DiskConfig.cs` (the three configs on one base, `DiskRateConfig`: their drive and scope over the meters' title bar and span),
`DiskSource.cs` (what is read of the hub, the links, Open in Explorer), `DiskCard.cs` (pure: what is read as the meters'
facts, `MeterFacts`), `DiskMenu.cs` (the drive, the SDK's `DiskMenuLines`), `Localization/Locales/` (its own `DiskStr`). The
module has no view: the card is the system meters' (`MeterCard`). Tests: its config under the host's disk rules is the module
host's `DiskHostTests`.

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-1166]** The card's "Open C: in Explorer" opens the drive through `ShellLauncher`; all drives
  offers no such command.
- **[S-1168]** Its options are on the properties menu ([S-3719], user request 2026-10-19), no settings page: Drive (system
  drive / all drives / each drive Windows lists, a removed one offered as "not connected", the one held with the dot), then the
  meters' Time span ([S-20965]).
- **[S-1165]** **Reads and writes apart** (owner, 2026-12-08: "there should be separate widgets as well for upload, download,
  read and write, and the combined ones that are read/write and up/download."): **Disk read** (`diskRead`) and **Disk write**
  (`diskWrite`) are whole widgets beside `disk` on the add page (System), with Disk's settings, links and click.
- **[S-21412]** **One design, no styles** (WR-173): the three have no style and no graph type. A saved widget that still
  names one (Value, Graph behind, Graph below, a graph type) loads as the one design with its drive kept; the two keys are
  dropped, one log line each ([S-1050]). Tests `SystemStateFixtureTests.S21412_`.
- **[S-21413]** **The title is the kind with its drive** as Windows writes it, "Disk (C:)", "Disk read (C:)", "Disk write
  (C:)"; every drive together is the kind alone, "Disk". A narrow title bar
  says "Read (C:)", then "Read"; the drive's label ("System") is the tooltip's. Tests `DiskCardTests`.
- **[S-24833]** **IOPS** (owner, 2026-12-31: "bring back the IOPS"; `DiskOperations`): **IOPS**, **Read IOPS** and **Write IOPS** are the metrics a disk card can have
  under its graph (root [S-24835]): operations per second of its drive, or of all drives together, from `\LogicalDisk(*)\Disk Reads/sec` and `Disk Writes/sec` in the same
  collection as the bytes; "--" where Windows does not count them. Test `DiskCardTests.S24833_`.
- **[S-21414]** **One card, what of the drive it shows as data** (`DiskSource` with its `DiskRole`, `DiskCard`). `disk` shows
  the two directions ([S-20954]), never their sum: each its rate, its peak, its average, what it moved in the span and its own
  graph on its own scale, the writes in the second series' shade; a graph that fits a box stands in every larger one. `diskRead` and `diskWrite` lead with their rate and what was moved in the span, at rest with how long it has been
  quiet, the peak at the end; the amount never without its span ([S-20956]), in the least room "11.3 GB in 1h", the title says which way; then their average, the other direction now, and each other drive. Tests `DiskCardTests.S21414_`.
- **[S-21415]** **The other drives** with a direction's rate now, as Explorer names them, in Windows' order: they never change
  places by the second. Every drive together lists each drive, under "By drive". One the counters do not read is left out.
  Tests `DiskCardTests.S21415_`.
- **[S-21416]** **A graph's top is its span's peak, never under 1 MB/s** (`DiskCard.Floor`, [S-1821]): Windows' own murmur
  stays a line at the foot. Tests `DiskCardTests.S21416_`.
- **[S-21417]** **Without a rate** the card keeps its name over "--" and says why: the reading's own reason (a drive the counters
  do not list), or that the first reading is still out. Tests `DiskCardTests.S21417_`.
- **[S-21418]** Debug renders ([S-1917]) can show what the sample machine never comes to (`MeterSource.Made`): the first, second
  and third sample after a start, both rates at three digits, both at rest, and counters that stopped answering.
- **[S-1164]** **The disk series carries the writes**: a point of the hub's disk series is the drive's total (its first
  value, what `disk` reads) and its writes (its second, `MeterReading.Second`;
  `DiskRules.Reading`), so the reads are the one less the other and one series serves all three widgets. A reading
  without a rate has no second value.
- **[S-15166]** A direction's span, graph and value at a moment pointed at are its own rate out of the series' points
  (`DiskCard.RateIn`): the reads the total less the writes (never under 0), the writes the second value; a point without its
  second is a gap. Tests `DiskCardTests.S15166_`.
- **[S-2016]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`); the module decides it (`DiskSource.Opens`).
- View links: a reading of one drive is that drive as a card: the pointer on it publishes the drive and the card
  takes the hover fill, over its whole box; every drive together
  takes no part ([S-11950], [S-11953], [S-11962], [S-24533]).

Needs a manual pass: the meter on a live desktop (a copy moving the chart, a USB drive chosen then
removed, all drives).
