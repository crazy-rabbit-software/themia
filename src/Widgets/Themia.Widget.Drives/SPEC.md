# Drive lists (drives)

The module `drives` ([S-6911]): a list of the drives of one kind (its config's choice, [S-17423]), every drive a device item ([S-16630]); it replaced Removable drives (owner, 2026-11-23: "the usb sticks should actually not be a widget
anymore, it should be called list of drives or similar and should show all of the drives. you should be able to filter
them out or rearrange to your liking"; refined the same day: "there should be individual widgets for the drive, bluetooth
device, usb stick, network drive and then for all of those there should also be the list version of it that basically
shows the list of them ... they should still try to share the same structure in the backen"). Its tags are this file's
alone; the root `SPEC.md` holds the device family's ([S-16630]..[S-16640]) and the drives' walk and rules ([S-4650]..
[S-4657]), the drives coming from the host's one walk (`IWidgetHost.Drives`, [S-4655]), Eject the host's launcher's
([S-4661]).

Owning files: everything in this folder: `DrivesRules.cs` (what a list shows as data, `DriveListKind`, its presets and
merges, and which drives a list shows), `DrivesModule.cs` (the descriptor, its page, the JSON context), `DrivesConfig.cs`
(the one config, `DrivesConfig`, with what it lists), `DrivesView.cs` (an `ItemList` over the walk), `DriveItemMenu.cs`, `Preview/`
(Debug renders: `--state sample|devices|none`), `Localization/Locales/` (its own `DrivesStr`). Tests: `Tests/DrivesTests.cs`, `Tests/DrivesShowsTests.cs`.

- **[S-16650]** Three lists, one shape, each choice data (`DriveListKinds`): **Drives** (the PC's own disks and discs:
  fixed, RAM, a disc in its drive), **USB sticks** (removable drives and hot-plug external disks), **Network drives**
  (mapped shares, connected or not); each lists every drive of its kind there by letter, an empty reader left out as
  Explorer hides empty drives (`DriveRules.OfGroup`). Add menu: Devices, each after its one-drive widget. Tests
  `DrivesTests.S16650_`.
- **[S-16651]** **Shown**: a switch a drive of the kind (the checklist); a hidden drive stays hidden while it comes and
  goes (by its root). Tests `DrivesTests.S16651_`.
- **[S-16652]** **Order**: the shown drives dragged up and down; the ordered ones first, every other after them by letter;
  a stick not plugged in keeps its place for when it is back (`ItemOrder.Reordered`).
- **[S-16653]** Transparent, each drive stands as a card of its own, one block from the next (root [S-20054]).
- **[S-16654]** *(Retired 2026-12-22, WR-124: no Rows setting, [S-19972].)*
- **[S-16655]** Its Content tab: Shows ([S-17423]), Shown and order ([S-16671]). A hand-edited root
  that is no drive or is there twice is dropped, loudly. Tests `DrivesTests.S16655_`, `DrivesShowsTests.S16655_`.
- **[S-16656]** A placed Removable drives widget becomes the USB sticks' list in place (`MergeFrom`; discs,
  which it also showed, are the Drives list's now). Tests `DrivesTests.S16656_`.
- **[S-19972]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]): `DrivesConfig` is
  an `IItemListLayout`. Its Layout tab: List type (List, Horizontal list, Grid, Table), then a List's Density (Regular, the
  device item, on a new one) and Each item shows, a Horizontal list's and a Grid's Item style and Item size, a table's
  Columns and Column titles. In the icon cells the used share stands under the name (`IListIcons.ShowsValue`, root
  [S-19941]); its bar is not drawn there. No Rows: its card decides how many drives are seen, a new one stands three. Tests
  `DrivesTests.S19972_`, `DrivesShowsTests.S16655_`.
- **[S-17423]** **One kind, what it lists a setting** (owner, 2026-12-08: "By subject, shape as style"): the three lists
  were one kind each (`drives`, `usbSticks`, `networkDrives`); they are the one kind `drives` whose config says what it
  lists (`DrivesConfig.Shows`: `local`, `usbSticks`, `networkDrives`; an unknown one is the PC's drives, loudly), each a
  preset (`drives/drives`, `drives/usbSticks`, `drives/networkDrives`: the old kind's name, words, glyph and place on
  Devices) and each looking exactly as its kind did. Its page starts with **Shows** (another choice starts with no drive
  hidden, in letter order). Tests `DrivesShowsTests.S17423_`.
- **[S-17424]** A placed USB sticks or Network drives list becomes the drive list showing them, alone, in its box with its
  settings; a placed Removable drives widget the list of the USB sticks ([S-16656]) (`MergeFrom`, `MergeFold.Alone`).
  Tests `DrivesShowsTests.S17424_`.
- **[S-16657]** A click opens a drive in File Explorer; its menu: Open in Explorer, Eject (a removable drive: the shell's
  own, [S-4661]), Refresh; Delete ejects the one under the keyboard cursor. A list with no drive keeps the face: placeholders of
  the kind's glyph and "--", why inside the first ("No drive to show", "Nothing plugged in", "No network drive"; WR-10, WR-41, root [S-16959]).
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
  it lists ("Drives", "USB sticks", "Network drives") until renamed. Rolled up, its overview is how many drives it lists. The
  head's band is counted in every size. Tests `DrivesTests.S19972_`.
