# Drive facts (DRIVE-FACTS)

The family project `Themia.Widget.DriveFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): one drive's facts, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the drive's rules, the SDK's `DriveRules` ([S-4650]..[S-4657], the pick of the named or system drive [S-4670]); the drives come from the host's one walk (`IWidgetHost.Drives`, [S-4655]).

Owning files: everything in this folder: `DriveKinds.cs`, `DriveFactRules.cs` (what each kind says, pure), `DriveMetric.cs` (module, config base, view over the drive walk,
the JSON context), `Samples/` (the sample PC's drives), `Preview/` (Debug renders: `--state local|filling|full|stick|network|disconnected|nomedia|missing|waiting`),
`Localization/Locales/` (its own `DriveFactsStr`). Tests: `Tests/DriveMetricTests.cs`.

- Drawn on the system meters' card ([S-22611], owner 2026-12-25): the name, the figure, one line, a graph only of the fact itself. The rows, causes
  and pictures named below are not drawn.
- **[S-11026]** *(Retired by [S-14670]: no card of picked facts.)*
- **[S-14670]** **A widget a fact** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `driveUsed` "Drive used", `driveFree` "Drive free", `driveCapacity` "Drive capacity", `driveFileSystem` "File system", `driveType` "Drive type", the family **Drive facts** under Devices & power
  (`AddFolderId.DriveFacts`). Each draws its fact of its drive (a Header widget over a group names the drive, [S-12481]); a
  drive without figures (gone, disconnected, an empty reader) is "--" and why; an empty reader and a lost share still say their kind. Each walk is a new reading. Its options: which drive (the drive atoms' shared line, [S-4674]). View links:
  the card is its drive; the pointer on it publishes the drive pointed at, and the whole card takes the hover fill under the
  pointer and while its drive is pointed at elsewhere on the view ([S-11950], [S-11962], [S-11963]). That fill is the metric's one
  item's ([S-14705]): one fill, never two over each other. A click on the card, Enter and the card menu's first line ("Open
  in File Explorer") open its drive (the system drive while none is chosen), as the Drive widget's ([S-2032], [S-14706],
  `MetricOpens.Drive`).
- **[S-22300]** **What each says** is one record (`DriveFactRules.Of`) of the drive and the walk's others. Used and free are said of the whole ("419 of 931 GB");
  a card too small for that leads with the share ("45%"), never with bytes alone, and says the bytes of the whole under it where a line is free. It stands under the drive's own name ("Free on System (C:)", then "Free on C:"), which on one line has the room before the other half; a drive without a name of
  its own has its letter alone. The rail's ends say the share and the other half. Test `DriveMetricTests.S22300_`.
- **[S-22301]** Every amount on a card is said the one way of [S-22240]: beside the whole in the drive's unit ("0.04 of 1.8 TB"), alone in its own ("38 GB"). Test `DriveMetricTests.S22301_`.
- **[S-22302]** From 70% used the figure and the bars take caution, from 90% critical, with "filling up" and "nearly full" ([S-21968], [S-4653]). Test `DriveMetricTests.S22302_`.
- **[S-22303]** **Free (or used) on other drives**: a tall card lists the PC's other fixed disks, the fullest first, then by letter; sticks and shares are not listed.
  Test `DriveMetricTests.S22303_`.
- **[S-22304]** Size, file system and kind say their partner facts; the kind is Explorer's word, on a small card its short one ("Local", "USB"). A file system and a drive's own name keep their writing at the start of a line ("exFAT"). Before the
  first walk every kind says "Reading…", a drive without a file system "Not reported". Test `DriveMetricTests.S22304_`.
- **[S-22305]** Every kind is held to the shared check of the card's plan ([S-21974]) in every state, in English and German, and keeps the room of the whole
  drive in every amount and of 100% in every share ([S-21976]). Tests `DriveMetricTests.S22305_`.
- **[S-14675]** **Drive activity** (`driveActivity`) *(retired 2026-12-11)*: owner, 2026-12-11, WR-58: "cpu load, memory in use, these "old" widgets are not needed anymore as they dont match the design properly anymore", "only remove the ones that have a replacement implemented already". The disk reading (`disk`) shows a
  drive's reads and writes, its graph the graph on its card; a state file that still holds one drops it loudly as an unknown kind (owner: "Drop them"), and the old history it stood in for with it.

Needs a manual pass: a USB drive chosen then removed, a mapped share disconnected.
