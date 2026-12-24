# Drive lists (drives)

The module `drives` ([S-6911]): a list of the drives of one kind (its config's choice, [S-17423]), every drive a device item ([S-16630]); it replaced Removable drives (owner, 2026-11-23: "the usb sticks should actually not be a widget
anymore, it should be called list of drives or similar and should show all of the drives. you should be able to filter
them out or rearrange to your liking"; refined the same day: "there should be individual widgets for the drive, bluetooth
device, usb stick, network drive and then for all of those there should also be the list version of it that basically
shows the list of them ... they should still try to share the same structure in the backen"). Its tags are this file's
alone; the root `SPEC.md` holds the device family's ([S-16630]..[S-16640]) and the drives' walk and rules ([S-4650]..
[S-4657]), the drives coming from the host's one walk (`IWidgetHost.Drives`, [S-4655]), Eject the host's launcher's
([S-4661]).

Owning files: everything in this folder: `DriveRows.cs` (a drive as an item, the phrase, the graph's course), `DrivesRules.cs` (what a list shows as data, `DriveListKind`, its presets and
merges, and which drives a list shows), `DrivesModule.cs` (the descriptor, its page, the JSON context), `DrivesConfig.cs`
(the one config, `DrivesConfig`, with what it lists), `DrivesView.cs` (an `ItemList` over the walk), `DrivesView.Course.cs` (the rates and the graph), `DriveItemMenu.cs`, `Preview/`
(Debug renders: `--state sample|devices|full|none`), `Localization/Locales/` (its own `DrivesStr`). Tests: `Tests/DriveRowsTests.cs`, `Tests/DrivesTests.cs`, `Tests/DrivesShowsTests.cs`.

- **[S-16650]** Three lists, one shape, each choice data (`DriveListKinds`): **Drives** (the PC's own disks and discs:
  fixed, RAM, a disc in its drive), **USB sticks** (removable drives and hot-plug external disks), **Network drives**
  (mapped shares, connected or not); each lists every drive of its kind there in the order of [S-22162], an empty reader left out as
  Explorer hides empty drives (`DriveRules.OfGroup`). Add menu: Devices, each after its one-drive widget. Tests
  `DrivesTests.S16650_`.
- **[S-16651]** **Shown**: a switch a drive of the kind (the checklist); a hidden drive stays hidden while it comes and
  goes (by its root). Tests `DrivesTests.S16651_`.
- **[S-16652]** **Order**: the shown drives dragged up and down; the ordered ones first, every other after them as [S-22162] orders them;
  a stick not plugged in keeps its place for when it is back (`ItemOrder.Reordered`).
- **[S-16653]** Transparent, each drive stands as a card of its own, one block from the next (root [S-20054]).
- **[S-16654]** *(Retired 2026-12-22, WR-124: no Rows setting, [S-19972].)*
- **[S-16655]** Its Content tab: Shows ([S-17423]), Shown and order ([S-16671]). A hand-edited root
  that is no drive or is there twice is dropped, loudly. Tests `DrivesTests.S16655_`, `DrivesShowsTests.S16655_`.
- **[S-16656]** A placed Removable drives widget becomes the USB sticks' list in place (`MergeFrom`; discs,
  which it also showed, are the Drives list's now). Tests `DrivesTests.S16656_`.
- **[S-19972]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]): `DrivesConfig` is
  an `IItemListLayout`. Its Layout tab: List type (List, Horizontal list, Grid, Table), then a List's Density (Regular on a new one, [S-22160]) and Each item shows, a Horizontal list's and a Grid's Item style and Item size, a table's
  Columns and Column titles. In the icon cells the used share stands under the name (`IListIcons.ShowsValue`, root
  [S-19941]); its bar is drawn in a Large one. No Rows: its card decides how many drives are seen, a new one stands two over the graph
  ([S-22165]), three where there is none. Tests
  `DrivesTests.S19972_`, `DrivesShowsTests.S16655_`.
- **[S-17423]** **One kind, what it lists a setting** (owner, 2026-12-08: "By subject, shape as style"): the three lists
  were one kind each (`drives`, `usbSticks`, `networkDrives`); they are the one kind `drives` whose config says what it
  lists (`DrivesConfig.Shows`: `local`, `usbSticks`, `networkDrives`; an unknown one is the PC's drives, loudly), each a
  preset (`drives/drives`, `drives/usbSticks`, `drives/networkDrives`: the old kind's name, words, glyph and place on
  Devices) and each looking exactly as its kind did. Its page starts with **Shows** (another choice starts with no drive
  hidden, in their own order). Tests `DrivesShowsTests.S17423_`.
- **[S-17424]** A placed USB sticks or Network drives list becomes the drive list showing them, alone, in its box with its
  settings; a placed Removable drives widget the list of the USB sticks ([S-16656]) (`MergeFrom`, `MergeFold.Alone`).
  Tests `DrivesShowsTests.S17424_`.
- **[S-16657]** A click opens a drive in File Explorer; its menu: Open in Explorer, Eject (a removable drive: the shell's
  own, [S-4661]), Refresh; Delete ejects the one under the keyboard cursor. A list with no drive keeps the face: placeholders of
  the kind's glyph and "--", why inside the first ("No drive to show", "Nothing plugged in", "No network drive"; WR-10, WR-41, root [S-16959]); in a card too small for it "No drives" or "Nothing" (root [S-22523]). Tests `DriveFaceTests.S16657_`.
- **[S-4661]** Eject is the shell's own verb on the drive root (`ShellExecute` "eject", as in Karpo and
  Explorer): Windows flushes the volume and says how it went in its own notice. Only a drive root is
  accepted, and it runs on the pool. A render never ejects.
- View links: an item is its drive; the pointer or the keyboard cursor on it publishes the drive pointed at, and an item
  takes the hover fill while its drive is pointed at elsewhere on the view ([S-11950]).
- [S-11027], [S-4662], [S-4664], [S-12452]: *(Retired with Removable drives' rows, 2026-11-23: the device item, [S-16631],
  and the list shell's keys, [S-16635].)*

Needs a manual pass: the lists on a live desktop (a stick plugged in and ejected, a card reader with and without a card, a
mapped share disconnected, a Transparent list with a frosted design and Liquid glass).
- **[S-20411]** Every drive list has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, titled by what
  it lists ("Drives", "USB sticks", "Network drives") until renamed. Rolled up it says how the drives stand ([S-22188]). The
  head's band is counted in every size. Tests `DrivesTests.S19972_`.
- **[S-22160]** **A drive as an item of the shared list** (owner, 2026-12-23, WR-170..174; root [S-21591]..[S-21608]; `DriveRows.Of`): its
  picture, its name, how full it is in the load's colour. Compact: name, "92 GB free" | "95%". Dense: name | "95%" / "92 GB free of
  1.8 TB" | bar. Regular: name | "95% full" / bar / "92 GB free of 1.8 TB" | what it does now ([S-22161]); the word "full" stands at
  Regular alone. A space line too long for its room is the free space alone; how full it is stands at every width, by its bar or its figure. Every figure keeps the room of its widest, so no part comes or
  goes as the drive fills. A list with its graph is one column at every width, so a wider card never loses
  the graph; without one (network drives) a Compact list splits into columns from 760, where each still says what is free (`DriveRows.Shape`). A disc says "Disc, 4.4 GB" (narrow "4.4 GB") and never warns. A drive
  without figures says what it is ("Network Drive") and why at the end ("Not connected", "Connecting…"), no bar and no figure; one that is
  away has its name in the secondary role. Tests `DriveRowsTests.S22160_`, `DriveFaceTests.S22160_`.
- **[S-22161]** **What it does now**: "Reading 3.4 MB/s" or "Writing 3.1 MB/s", the larger of the two, from 0.1 MB/s on, at Regular and in
  an icon cell with room for it; at rest and until the counters are read nothing. From the hub's one read of the disk counters
  (`SystemSource.DiskActivity`), not for network drives, which Windows does not count. Tests `DriveRowsTests.S22161_`.
- **[S-22162]** **The order**: the drives past 70 % first, the fullest first (never a disc), the rest by letter; the user's own order lies
  over it ([S-16652]), and the checklist of its page stands in the same order. Tests `DriveRowsTests.S22162_`.
- **[S-22163]** **A table's columns**, in the order they matter: Drive, Full with its bar, Free, Size, Read, Write, File system. Read and Write
  are empty at rest and keep the width of the widest rate, so no column moves. Tests `DriveRowsTests.S22163_`.
- **[S-22164]** **The title bar's phrase**: how many of the drives shown are 90 % full or more ("1 almost full", in the critical colour), nothing for none;
  in a narrow bar "1 full", never the number alone, which reads as one drive. Tests
  `DriveRowsTests.S22164_`.
- **[S-22165]** **The graph** under a List of this PC's drives or the USB sticks (root [S-21605]): the last minute of all drives shown
  together, their reads and their writes on them in the second shade, the key "Read, Write, last minute" (narrower "Disk, last minute") and the peak of both together. A drive's
  history starts when a list first shows it. A new card is 300 x 240: two drives and the least graph. Tests `DriveRowsTests.S22165_`,
  `DrivesTests.S19972_`.
- **[S-22166]** **In a card too small for its title bar and items** (`DriveFace`; the shared small forms, [S-22110]): the first drive's reading, its name
  or its letter, "95%", its bar and at Regular "full"; a larger card never says less of it ([S-22111]); one without figures is named with the reason. Tests `DriveFaceTests.S22166_`.
- **[S-22187]** **A wider item never says less of its space** (`DriveRows.Roomy`): what a Regular item's drive does now, and the bar beside a Dense item's space, wait
  until the longest "419 GB free of 931 GB" of the list stands whole beside them; until then a Dense item's figure wears the load's colour itself. One answer for all
  items of a list, by their width alone. Tests `DriveRowsTests.S22187_`, `DriveFaceTests.S22160_`.
- **[S-22188]** **Rolled up the bar says how the drives stand**, never how many there are: the trouble first in its colour ("2 almost full", narrower "2 full"),
  else the first drive that has a figure ("C: 419 GB free", narrower "C: 55%"; a disc its size); nothing where none has one. Tests `DriveRowsTests.S22188_`.
