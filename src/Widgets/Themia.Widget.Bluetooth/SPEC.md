# Bluetooth

The module `bluetooth` ([S-6911]): the paired Bluetooth devices, which are connected, their battery
and signal; port of `main`'s Bluetooth (`widgets/system/bluetooth`, [S-01]..[S-16]) plus the round-3
ladder. Its tags are this file's alone; the root `SPEC.md` holds the host's sections (the shared
widget settings [S-3790], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `BluetoothModule.cs` (descriptor, view factory, menu
lines, JSON context), `BluetoothConfig.cs` (an `IKitLocalConfig`), `BluetoothSpec.cs` (its kit spec, a device as a kit item),
`BluetoothRules.cs` (the wording, the fold and the order), `BluetoothLayout.cs`, `BluetoothView.cs` (a kit list,
[S-7074], over the host's one pass, [S-4474]: the kind's glyph as the rich look's lead, every empty state inside the list's first item, root [S-16959]), `BluetoothMenu.cs` (its properties-menu lines), `Preview/` (Debug
renders), `Localization/Locales/` (its own `BluetoothStr`, 30 languages). Tests: `Tests/` (run by
`tests/Themia.Modules.Tests`).

The rules a list is drawn by (`BluetoothRules`; written down at the move from the tests that pinned
them, `BluetoothRulesTests`, which carried these tags with no SPEC line):

- **[S-240]** A device's icon comes from its name (headphones and buds are audio, then mouse,
  keyboard, phone, controller, pen, watch; anything else the generic device), ignoring case; no name
  is the generic device.
- **[S-241]** A device that advertises no name still gets a readable row ("Unknown device"); a name
  off the radio is collapsed to one line and capped at 64 characters.
- **[S-242]** A battery the device will not report (none, 255, out of 0–100) is no column at all;
  the connection state is carried by words ("Connected", "Paired") as well as by the icon's colour.
- **[S-243]** The same device seen by both radios (Classic and LE, one name) is one row keeping the
  richer answer of each (the connection of one, the battery of the other); nameless devices are never
  folded into each other. Connected devices come first, the rest alphabetical, the same order on two
  identical polls; Connected only drops the rest; every device is listed (more than the card holds scroll inside it, [S-19929]).
- **[S-244]** Every empty list says which it is: no radio, the radio off, no paired devices,
  reading, no access to the radios, or a failed read, as the Status row at the top ([S-6714]): the
  Bluetooth glyph and the sentence; no access and a failed read are problems (the warning), a failed
  read with Retry. Debug renders: `--state off` is the radio switched off.

- **[S-1254]** Bluetooth's rows (`BluetoothLayout`) on the family's rows ([S-6711], [S-6712]): a device
  is a Row block, [kind glyph 16] 8 [name, primary] 12 [battery %, the value], 28 tall, 40 with its
  second line; one column of the config's rows ([S-11310]), the rest scrolls. Battery % the value
  ([S-3253]); a busy ring over the content's top end turns while a pass is out ([S-12481]; the "2 connected"
  words went with the header). Retired with the move (G5, 2026-10-29): the 40 and 56 rows and the compact rows under a 200
  list, the status word's column (260) and the signal's (400) with the wide two-line row's fact
  columns: a row has one value, the battery; the connection and the signal are its second line.
- **[S-1255]** Where Lines is two ([S-11310]): name, then kind · connection · signal (each only when
  enabled and reported).
- **[S-11310]** *(Retired: Lines with the device items, [S-16660]; Rows on 2026-12-22, WR-124: the card decides how many devices
  are seen, [S-19970].)* No device cap: every device is listed and more than the card holds scroll.
- **[S-1256]** The signal, its detail `BluetoothDetail.Signal` (left out on a new card, [S-19013]): RSSI from the association endpoint's
  `System.Devices.Aep.SignalStrength`, plus a passive 3 s LE advertisement scan per refresh matched by
  device address. Shown as "-67 dBm"; no reading or an implausible one (≥ 0, < -127) is no column
  (orig. [S-16]).
- **[S-1257]** The lead (the item base's part) and the connection word (its detail `BluetoothDetail.Connection`,
  shown on a new card, [S-19013]) are the original's `type` and `connection` metrics; the name is always shown (orig. [S-14]/[S-15]).
- **[S-1258]** *(Retired: the debug widget gallery and its fixtures are gone, [S-1863].)*
- **[S-3255]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Connected only** (paired but not connected
  left out), a divider, and what a row shows (the item base's parts: the icon, the name, **Battery** ([S-3252]: slower, it
  connects to each device) and its bar); under its looks the Details card ([S-19013]): **Connection** ([S-1257]; not with
  Connected only, [S-3256]) and **Signal strength** ([S-1256]: a short scan), switches. The gap stays with the devices on the Content tab; what an item
  shows is on the Layout tab ([S-19970]). (Tests `BluetoothMenuTests`.)
- **[S-3256]** With **Connected only** on, every row is a connected device, so the connection word
  of the second line would say "Connected" on every row: it is not drawn
  (the detail is not offered, `IHasDetails.Offers`, [S-19002]; the icon's colour still says it, [S-3961]) and the
  **Connection** switch is not on the page. Its value is kept: with every
  paired device listed again the switch is back as it was (user request 2026-10-19: no option that
  changes nothing).
- **[S-19013]** **Bluetooth and the Bluetooth device:** `BluetoothDetail` Connection (shown) and Signal (left out on a new
  card: a short LE scan a refresh), both in the item's line after its kind; the list does not offer Connection while it
  lists connected devices only ([S-3256]). (SPEC PARTS, [S-19010], [S-19011].)
- **[S-1259]** Context menu "Refresh" enumerates now (orig. [S-09]).
- **[S-3252]** `ShowBattery` (default on): each **connected** device's battery, refreshed with the
  list on its interval. First the level Windows itself holds (`DEVPKEY_Bluetooth_Battery`,
  `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2`, a byte): the paired endpoints are enumerated with
  `System.Devices.Aep.ContainerId`, and one `DeviceInformation` query over the device nodes of those
  containers reads the property (the highest valid reading per container; hands-free headsets carry
  it on a service node). This is what was missing: only a GATT read was tried, which Classic headsets
  never answer. Then, within the 8 s budget, a GATT Battery Service read for a connected LE device the
  property left without one. A disconnected device shows none (the property keeps a stale value);
  255, out-of-range or a non-integer value is no reading. No reading is no column and nothing in the
  second line, never "–" or 0%. A failed property query is logged and the list still shows.
- **[S-3253]** The battery % is every row's value (the list is at least 220 wide): the name
  ellipsises first.
- **[S-3254]** 20% and below is low: the battery number is in the Critical role, as the tray draws
  it (`BluetoothRules.IsLowBattery`).
  Debug renders: `--render widget Bluetooth <out> --state sample` draws a fixed set of devices.
- **[S-3961]** No battery bar and no connection dot: the battery is its percentage as text, and the
  state is the device icon's colour (primary connected, secondary paired), the second line and the
  tooltip. The connection detail governs the second line's state. No count badge: the icons' colours say
  which are connected ([S-12481]).
- **[S-1569]** *(Retired: no Bluetooth detail panel. A short list on a large tile stays the list;
  the rows' second line and tooltip carry each device's facts.)*
- **[S-1988]** *(Retired with the detail panel: the Bluetooth list takes no lease keys.)*
- **[S-3794]** Bluetooth: no device-count and no refresh setting; the list holds at most 30 devices
  and fills the tile.
- **[S-2024]** A click on the card ([S-2000]) opens Windows' Bluetooth & devices page
  (`ms-settings:bluetooth`); the module decides it (`BluetoothModule.Opens`).

- **[S-16660]** **On the device design** ([S-16630], owner, 2026-11-23): the list is every paired device as a device
  item (`BluetoothItems`): the kind's glyph (primary connected, secondary paired), the name, the battery the reading with
  its bar (Critical at or below 20 %; a device that reports none has neither, [S-16670]; none read with both left out, [S-16672]), the kind,
  connection and signal its line. Its rows are device items (three on a new card; [S-1254]'s rows, the Lines choice and the
  Device icon and Battery switches went with them: the parts are the section's, [S-16672]). Every empty list keeps the face: the devices as "--" placeholders to the card's foot, the first saying which
  empty list it is inside it at every size ([S-244], WR-10, WR-41, root [S-16959]). Read-only: its menu is Refresh. Tests `BluetoothLadderTests.S16660_`.
- **[S-16661]** Its Content tab after Connected only: Shown and order (one checklist, [S-16671]) and Gap between items in blocks
  ([S-16673]; not in a table); the paired devices it lists are the host's last pass (`BluetoothList`, installed at start).
- **[S-19970]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]): `BluetoothConfig`
  is an `IItemListLayout`. Its Layout tab: List type (List, Horizontal list, Grid, Table), then a List's Density (Regular, the
  device item, on a new one) and Each item shows, a Horizontal list's and a Grid's Item style and Item size, a table's Columns
  and Column titles, and last the Details card ([S-19013]). In the icon cells the battery stands under the name
  (`IListIcons.ShowsValue`, root [S-19941]). No Rows: every device is in the list, its card decides how many are seen, a new
  one stands three. Tests `BluetoothLadderTests.S19970_`, `BluetoothMenuTests.S3255_`.
- **[S-16662]** **Bluetooth device** (`bluetoothDevice`; owner, 2026-11-23: "there should be individual widgets for the
  drive, bluetooth device, usb stick, network drive"): one paired device on the device family's face ([S-16637]): its glyph
  and its battery over the bar, its kind, connection and signal as the line; the device named, else the first (a connected
  one first); one paired no more keeps the face, "Not connected"; no radio, off or no access is the face with why. Its
  page: the device (the first connected, or one by name), Battery, Connection, Signal strength. A click opens Bluetooth &
  devices; Refresh on its card menu. The same family as the list (one module project, its kinds' data and rules shared).
- **[S-16663]** **No device keeps the item's two lines** (WR-10: "the item keeps its icon, its name and its details saying
  why"; WR-11): paired no more, the radio off, no radio or no access, the Bluetooth device's item is its glyph, the chosen
  device's name as its title over why as its line ("Keychron K3" / "Bluetooth is turned off"), no battery drawn (a part it
  has none of is not drawn). The name is the one the radio gave when the device was chosen on its page (the config's
  `deviceName`, kept while the device is paired no more; `BluetoothMenu.Choose`); with no device chosen the title is the
  widget's own name. `BluetoothItems.Unread`. Before, the glyph and one centred status line stood alone.
- **[S-16664]** **Every paired device can be chosen** (WR-73, owner, 2026-12-11: "in the bluetooth device widget i am not able
  to select what device it should show. it only shows first one connected but i should be able to select my headphones for
  example."): the Device line (and the list's checklist, [S-16661]) offers the host's last pass, and the page follows the
  host's passes while it is shown (`BluetoothList.Watch`, `MenuFollow`, [S-3746]): a page built before the radios were read
  (it offered "The first connected" alone) is built again, once, when a pass offers other devices. A device chosen by name
  is stored with its name and shown, connected or not ([S-16663]). Before, the page read one snapshot and was never built
  again. Tests `BluetoothDeviceMenuTests.S16664_`; `--render editbar --only select --case bluetooth-device`.

Not ported: Bluetooth's 1–30 s refresh choices (kept 5–300 s: enumeration and GATT reads take
seconds); per-metric `visibleMetrics` ordering (fixed ladder order).
- View links: a row is its device by its endpoint's address; the pointer on it publishes the device pointed at,
  and a row takes the hover fill while its device is pointed at elsewhere on the view ([S-11955], [S-11958]).

Needs a manual pass: a live list with a Classic headset and an LE device (battery and signal), the
radio off and no radio, at every tier on the live desktop (showcase views, [S-1810]).
