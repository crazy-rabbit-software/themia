# DeviceBatteries (deviceBatteries)

The module `deviceBatteries` ([S-6911]): one list of the battery of every connected peripheral
Windows reports one for (issue 146). Its tags are [S-10000]..[S-10099], this file's alone; the root
`SPEC.md` holds the host's battery source (Peripheral batteries (DEVICE-BATTERIES), [S-4470]..[S-4473])
and the kit ([S-7000]..[S-7073]).

Owning files: everything in this folder: `DeviceBatteriesModule.cs` (descriptor, view factory, menu
lines, JSON context), `DeviceBatteriesConfig.cs` (an `IKitConfig`), `DeviceBatteriesRules.cs` (the
fold, the order, the threshold), `DeviceBatteriesSpec.cs` (the kit spec, a device as a kit item, a
row's actions), `DeviceBatteriesView.cs` (a kit view over its `BatterySource` on
`IWidgetHost.DeviceBatteries`), `DeviceBatteriesMenu.cs`, `Preview/` (Debug renders: `--state
sample|empty|failed|loading`; without a state this PC's own devices), `Localization/Locales/` (its
own `DeviceBatteriesStr`, English only for now). Tests: `Tests/DeviceBatteriesTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-10000]** Device batteries lists every connected peripheral Windows reports a battery for
  (the host's one read, [S-4470]: Bluetooth Classic and LE, device containers carrying a level,
  game controllers); a device that reports none is not listed. It needs no setup. With none the
  Status row says "No connected device reports its battery"; a failed read "Couldn't read the
  batteries" (the warning); before the first read "Loading": the list's state, inside the first of the list's
  placeholders at every size (the item base's, WR-41, root SPEC [S-16959]). Add menu: Devices, after Bluetooth.
- **[S-10001]** Each device on the item it shares with the Bluetooth list (root [S-22120]); all of it in the tooltip. Ordered
  lowest battery first, then by name, then by id: two identical reads give one order. Every device
  is in the list; more than the card holds scroll ([S-19929]).
- **[S-10002]** One row per device: readings of one container fold, and a reading without a
  container folds into one of the same name (ignoring case); two containers are two devices whatever
  they are called, and a nameless device never folds. The most trusted source's level wins
  (Bluetooth's property, then the device container, then GATT, then the controller's report,
  `DeviceBatterySource`); the charging state, the kind and the name fill in from the others. A name
  is one line of at most 64 characters; none is "Unknown device".
- **[S-10003]** At or below the low threshold (10, 15, 20, 25 or 30 %; 20 by default, where Windows
  calls a battery low) the figure and the bar are in the Critical role. A hand-edited threshold off those steps is
  repaired to 20 and logged.
- **[S-22140]** **What it says of a device** (`DeviceBatteriesItems.Facts`): its type where one is known, its battery, and "Low", in a
  Regular item "Low, under 20%" with the user's threshold (at the threshold itself only "Low": it is not under it); not low, "Charging" where
  its source says so. A source that does not tell whether it charges says nothing.
- **[S-22711]** **Its list types** (owner, 2026-12-25, WR-193): Columns (a new one's), Standing bar first, Cells with bar, Table and One line, then List, Horizontal
  list and Grid as before. Root [S-22700]. Test `DeviceBatteriesTests.S22711_`.
- **[S-22141]** Its title bar's phrase: "1 low" in the critical colour while one is, else nothing; whole or not at all, and in a narrow bar the title is
  "Batteries" (root [S-22126]). Tests `DeviceBatteriesTests.S2214x_`.
- **[S-22142]** **In a small card** (`DeviceBatteriesItems.Face`, root [S-22124]): the first device's battery, with "Low" while it is; with the
  percentage left out "1 low" over that device, its name alone while none is.
- **[S-22143]** A stored Icon only is repaired to the name below the glyph (root [S-22125]): a glyph alone does not say which device it is.
- **[S-22144]** **Why there is none, said shorter** (`DeviceBatteriesItems.State`, root [S-22523]): "No batteries", "Could not
  load" then "Failed"; loading says "Loading". A failed read has Retry, which reads Windows again. Tests `DeviceBatteriesTests.S22144_`.
- **[S-10004]** **Show charging devices** (on by default): off, a device whose source says it is
  charging is left out.
- **[S-10005]** A click focuses a row; double-click or Enter opens Windows' Bluetooth & devices page
  (`ms-settings:bluetooth`, through the host's launcher; a preview opens nothing). A row's menu: Open
  Bluetooth & devices, Show as desktop icon. Refresh, in the bar (root [S-23693]), reads Windows again now; the kit status's ring ([S-12481])
  turns while a read is out.
- **[S-10006]** Its options are on the properties menu ([S-3719]) after Appearance: **Low battery
  at** (the five thresholds, [S-20382]), **Show charging devices** (a switch), the devices shown ([S-17623]), and the Layout tab's ([S-19971]). Nothing else: how
  often Windows is asked is the host's ([S-4472], [S-4473]).
- **[S-20382]** **Low battery at** is an amount: the slider with the steps (root [S-20122]). Test `DeviceBatteriesTests.S10006_S19971_`.

Verified live on the development PC (2026-11-07): a Sony WH-1000XM4 headset over Bluetooth Classic
(its level, 50 %, from `DEVPKEY_Bluetooth_Battery`; listed while connected, gone when it
disconnected). Not verified live (no such device here): Bluetooth LE GATT levels, device containers
with `System.Devices.BatteryLife` (and their charging state), game controllers. A Logitech Unifying
receiver here reports no battery to Windows and is correctly not listed.
- **[S-11028]** *(Retired 2026-12-22, WR-124: no Rows setting, [S-19971].)*
- **[S-16665]** A list with no battery to show keeps the face: "--" placeholders, why inside the first (WR-10, WR-41, root [S-16959]).
  A new list is Regular and stands three devices, 300 x 210. A click opens Bluetooth & devices, its menu that and Refresh.
- **[S-16666]** Transparent, each device stands as a card of its own, one block from the next (root [S-20054]).
- **[S-19971]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]):
  `DeviceBatteriesConfig` is an `IItemListLayout`. Its Layout tab: List type ([S-22711]), then a
  List's Density (Regular, the device item, on a new one) and Each item shows, a Horizontal list's and a Grid's Item style
  and Item size, a table's Columns and Column titles. In the icon cells the battery stands under the name
  (`IListIcons.ShowsValue`, root [S-19941]). No Rows: its card decides how many devices are seen, a new one stands three.
  Tests `DeviceBatteriesTests.S19971_`, `.S10006_`.
- **[S-17620]** **Its devices are chosen** (owner, 2026-12-08: "the widgets like network drives or usb sticks i should be able
  to select the ones shown"; WIDGET-RULES "a device list's items are chosen"). Its page reads the devices there now from
  the SDK's `DeviceBatteryList.Now()`, the host's last read installed at start (`App()`, as `BluetoothList` and `DriveList`
  are; a list of its own, since it holds device containers and game controllers no Bluetooth pass sees).
- **[S-17621]** Its config is an `IItemChoice`: `hidden` and `order`, the device ids (a Bluetooth device's its endpoint id, as
  the Bluetooth list's; a container's `container:{guid}`, a controller's `controller:{id}`; all stable across restarts),
  copied by `Clone`, repaired by `ItemOrder` (an id empty or there twice dropped, a note each).
- **[S-17622]** The list leaves out the hidden devices and puts the ones the order names first, as it names them; every
  other, a new device too, after them lowest battery first (`DeviceBatteriesRules.Arrange` with the choice). A hidden
  device that is gone stays hidden when it comes back; an ordered one keeps its place. A folded device is known by its most trusted reading's id ([S-10002]).
- **[S-17623]** Its page offers them as the device list's one checklist (Shown, `ItemMenuLines.Checklist`, [S-16671]) after
  Show charging devices: every device there now, hidden ones too, in the list's order, each with its kind's glyph and its
  name ("Unknown device" for none); a box shows or hides it, a drag (or Ctrl+Up/Down) orders it. Before the first read it
  says there is none. Tests `DeviceBatteriesChoiceTests`.
- **[S-17624]** The page follows the host's reads while it is shown (`DeviceBatteryList.Watch`, `MenuFollow`, [S-3746]): one
  built before the first read is built again, once, when a read offers other devices (WR-73's cause on the Bluetooth device,
  [S-16664]). Tests `DeviceBatteriesChoiceTests.S17624_`.
- View links: a row read through a Bluetooth endpoint is that device by its address (a container's or a
  controller's reading none); the pointer on it publishes the device, and a row takes the hover fill while its device
  is pointed at elsewhere on the view ([S-11955], [S-11958]).

Needs a manual pass: every size tier on the live desktop (showcase views, [S-1810]), with a headset
connecting and disconnecting while the widget shows (the device watchers, [S-4472]).
- **[S-20410]** The list has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, "Device batteries" its
  title until renamed. Rolled up it says the open bar's phrase ([S-22141]): how many of the devices listed are low (at or below the
  threshold, a charging one too, as their numbers are drawn), nothing while none is. The head's band is counted in every
  size. Tests `DeviceBatteriesTests.S20410_`.
