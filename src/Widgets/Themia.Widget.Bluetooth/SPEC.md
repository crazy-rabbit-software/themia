# Bluetooth

The module `bluetooth` ([S-6911]): the paired Bluetooth devices, which are connected, their battery
and signal; port of `main`'s Bluetooth (`widgets/system/bluetooth`, [S-01]..[S-16]) plus the round-3
ladder. Its tags are this file's alone; the root `SPEC.md` holds the host's sections (the shared
widget settings [S-3790], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `BluetoothModule.cs` (descriptor, view factory, menu
lines, JSON context), `BluetoothConfig.cs`, `BluetoothItems.cs` (what it says of a device, its phrase),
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
- **[S-242]** A battery the device will not report (none, 255, out of 0–100) is no figure and no bar; a device that is not
  connected is said in words ("Not connected") as well as by its quieter name and glyph.
- **[S-243]** The same device seen by both radios (Classic and LE, one name) is one row keeping the
  richer answer of each (the connection of one, the battery of the other); nameless devices are never
  folded into each other. The same order on two identical polls ([S-22131]); Connected only drops the rest; every device is listed (more than the card holds scroll inside it, [S-19929]).
- **[S-244]** Every empty list says which it is: no radio, the radio off, no paired devices,
  reading, no access to the radios, or a failed read, as the Status row at the top ([S-6714]): the
  Bluetooth glyph and the sentence; no access and a failed read are problems (the warning), a failed
  read with Retry. Debug renders: `--state off` is the radio switched off.

- **[S-1254]** Bluetooth lists the paired devices on the item it shares with Device batteries (root [S-22120]): 30, 40 or 60 high by
  what "Each item shows" says, in every list type; more than the card holds scroll. A busy ring over the content's top end turns
  while a pass is out ([S-12481]).
- **[S-1255]** The tooltip says all of a device: its name, type, "Connected" or "Not connected", battery and, asked for, "Weak signal".
- **[S-11310]** *(Retired: Lines with the device items, [S-16660]; Rows on 2026-12-22, WR-124: the card decides how many devices
  are seen, [S-19970].)* No device cap: every device is listed and more than the card holds scroll.
- **[S-1256]** The signal, its detail `BluetoothDetail.Signal` (left out on a new card, [S-19013]): RSSI from the association endpoint's
  `System.Devices.Aep.SignalStrength`, plus a passive 3 s LE advertisement scan per refresh matched by
  device address. An implausible reading (≥ 0, < -127) is none (orig. [S-16]).
- **[S-1257]** The connection word (its detail `BluetoothDetail.Connection`, shown on a new card, [S-19013]) is "Connected", in the
  battery's place of a device that tells none and in a table's Status; off, neither says it. "Not connected" is always said.
- **[S-1258]** *(Retired: the debug widget gallery and its fixtures are gone, [S-1863].)*
- **[S-3255]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Connected only** (paired but not connected
  left out), a divider, and what a row shows (the item base's parts: the icon, the name, **Battery** ([S-3252]: slower, it
  connects to each device) and its bar); under its looks the Details card ([S-19013]): **Connection** ([S-1257]; not with
  Connected only, [S-3256]) and **Signal strength** ([S-1256]: a short scan), switches. The devices stay on the Content tab; what an item
  shows is on the Layout tab ([S-19970]). (Tests `BluetoothMenuTests`.)
- **[S-3256]** With **Connected only** on, every item is a connected device, so "Connected" says nothing: it is not drawn
  (the detail is not offered, `IHasDetails.Offers`, [S-19002]) and the
  **Connection** switch is not on the page. Its value is kept: with every
  paired device listed again the switch is back as it was (user request 2026-10-19: no option that
  changes nothing).
- **[S-19013]** **Bluetooth and the Bluetooth device:** `BluetoothDetail` Connection (shown) and Signal (left out on a new
  card: a short LE scan a refresh); the list does not offer Connection while it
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
  255, out-of-range or a non-integer value is no reading. No reading is no figure and no bar, never "–" or 0%. A failed property query is logged and the list still shows.
- **[S-3253]** *(Retired: where the battery stands is the shared item's, root [S-22121].)*
- **[S-3254]** 20% and below is low: the battery's figure and its bar are in the Critical role, as the tray draws it, and the item says
  "Low" (`DeviceRules.IsLowBattery`).
- **[S-3961]** No connection dot and no count badge: a device not connected is quieter and says so; every other one is connected, and the
  title bar counts them ([S-22132]).
- **[S-1569]** *(Retired: no Bluetooth detail panel. A short list on a large tile stays the list;
  the rows' second line and tooltip carry each device's facts.)*
- **[S-1988]** *(Retired with the detail panel: the Bluetooth list takes no lease keys.)*
- **[S-3794]** Bluetooth: no device-count and no refresh setting; the list holds at most 30 devices
  and fills the tile.
- **[S-2024]** A click on the card ([S-2000]) opens Windows' Bluetooth & devices page
  (`ms-settings:bluetooth`); the module decides it (`BluetoothModule.Opens`).

- **[S-16660]** **Every empty list keeps the face**: the first of the list's placeholders says which empty list it is, inside it at every
  size ([S-244], WR-10, WR-41, root [S-16959]). Read-only: its menu is Refresh.
- **[S-22130]** **What it says of a device** (`BluetoothItems.Facts`, drawn by `BatteryItems`, root [S-22120]): its type where one is known,
  its battery only while it is connected (Windows keeps the last level it saw), "Low", else "Weak signal" ([S-22133]), "Not connected"
  whatever the Connection switch says. A type the pass already knows is kept; only an unknown one is guessed from the name ([S-240]).
- **[S-22131]** **Its order**: the emptiest battery first, then the connected that tell none, then those not connected, alike by name; the
  user's own order before all ([S-16661]). With both battery parts left out none is read, and it is connected first, by name. The
  checklist on its page has the same order.
- **[S-22132]** **Its title bar's phrase**: "1 low" in the critical colour while one is; with none low "4 of 5 connected", "4 connected" where that is all of
  them; nothing with none connected or no device. Whole or not at all; in a narrow bar
  the title is "Bluetooth", and rolled up the bar says the same phrase (root [S-22126]).
- **[S-22133]** **The signal**, where it is asked for: "Weak signal" as the state at one bar or none ([S-1256]). The list never says
  the number, in no list type and no tooltip.
- **[S-22134]** **A new list** is Dense and stands five devices: 300 x 230 with its title bar; a Grid of them 240 x 230 (three over two), a Horizontal list
  400 x 130. A stored density stays. Tests
  `BluetoothLadderTests.S2213x_`, `BluetoothRulesTests.S22131_`, `ListDensityKindsTests.S17470_`.
- **[S-22135]** **In a small card** (`BluetoothItems.Face`, root [S-22124]): the first device's battery; where it tells none, "4 connected" over
  that device; with none connected its name alone, never a count of none. Tests `BluetoothLadderTests.S22135_`.
- **[S-22136]** **Which empty list it is, said shorter** (`BluetoothItems.State`, root [S-22523]): "Loading", "No Bluetooth", "Bluetooth off" then
  "Off", "Not allowed" then "Denied", "Could not load" then "Failed", "No devices". A failed read has Retry, which reads the
  radios again. Tests `BluetoothRulesTests.S22136_`.
- **[S-16661]** Its Content tab after Connected only: Shown and order (one checklist, [S-16671]); the paired devices it lists are the host's last pass (`BluetoothList`, installed at start).
- **[S-19970]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]): `BluetoothConfig`
  is an `IItemListLayout`. Its Layout tab: List type (List, Horizontal list, Grid, Table), then a List's item size (Dense on a new
  one, [S-22134]) and Each item shows, a Horizontal list's and a Grid's Item style and Item size, a table's Columns
  and Column titles, and last the Details card ([S-19013]). In the icon cells the battery stands under the name
  (`IListIcons.ShowsValue`, root [S-19941]). No Rows: every device is in the list, its card decides how many are seen.
  Tests `BluetoothLadderTests.S19970_`, `BluetoothMenuTests.S3255_`.
- **[S-16662]** **Bluetooth device** (`bluetoothDevice`; owner, 2026-11-23: "there should be individual widgets for the
  drive, bluetooth device, usb stick, network drive"): one paired device, how full it is and whether it is connected; the device
  named, else the first (a connected one first). Its page: the device (the first connected, or one by name), Other devices ([S-21674]),
  Connection, Signal strength, its title bar. A click opens Bluetooth & devices ([S-2024]); Refresh on its card menu. One module project with the
  list, their data and rules shared.
- **[S-16663]** **No device keeps the device's name** (WR-10, WR-11): paired no more, the radio off, no radio or no access, the card is the
  chosen device's name over why ("Keychron K3" / "Bluetooth is turned off"), no battery drawn. The name is the one the radio gave when the device
  was chosen on its page (the config's `deviceName`, kept while the device is paired no more; `BluetoothMenu.Choose`); with no
  device chosen it is the widget's own name. Tests `DeviceFaceTests.S16663_`.
- **[S-21670]** **What it says of a device** (`DeviceFacts`): its name, what it is, its battery, its connection; a kind that is not known is not said. A device that is not connected says "Not connected" whatever the Connection switch says, and no battery:
  Windows keeps the last level it saw. Why there is nothing to read is never cut: a card too small for the sentence says a shorter one that is as true
  (`BluetoothRules.StatusShorter`: "Bluetooth is off", "Off"; while the devices are read "Reading…", never "Off"). Tests `DeviceFaceTests.S21670_`.
- **[S-21671]** **One design; the box picks its form** (owner, 2026-12-23, WR-171; `DeviceFace`, pure; natural 300 x 60). Tests walk
  every box from 20 to 800 on both axes: all whole, nothing over another, a larger card never says less nor smaller.
- **[S-21672]** **A title bar with the device's name from 130 high and 100 wide** ([S-20290]'s, without a search), below that the face names it
  itself. The Style choice (Row, Thin row, Tile) and the parts it could leave out are gone: a stored `base`, `hiddenParts` or `partOrder` is
  dropped on load and said in the log ([S-1050]).
- **[S-21673]** **The forms**, each with the mark of what it is at 16 beside the name, never larger:
  under 60 high one line (the percentage alone under 80 wide; then the mark; then the name and the connection), in Caption under 30 high;
  under 100 wide (under 130 where it is lower than 80, too narrow for a name beside the percentage) the type, the percentage and the bar under one another, from 72 high its state in a word under them;
  to 100 high the name and the percentage (20, from 80 high 28) on one line over the bar, under it the type and at the end the connection; from 80 high
  a name that is not whole beside the percentage stands over it, at 20;
  larger the percentage at 28 under the name, the bar, that line, then the other devices.
  Under the bar how it is comes before what it is where both are not whole. A name is cut, never what the device is in its place, but on the tile of
  110 x 100, which has no room for one: that says the type once.
  A device without a battery says its connection in the figure's place, in Caption, and the other devices follow its last line; no bar. The room a percentage takes is always that of 100 %, so no form
  changes with a reading; a name that is whole only without the glyph stands without it.
- **[S-21674]** **Other devices** (a switch, on on a new card): from 200 high the other paired devices stand under the device, a rule and a label of 24
  over them, from 600 wide on a low card beside it, in columns of 220 at least; 40 high with their connection where all stand so, else 30.
  Order: a low battery first, then the connected by their battery, then those that report none, then those not connected. No list: none is
  clicked, whole or not there, no scrolling.
- **[S-21675]** **Low** (20 % and under, [S-3254]) colours the figure and the bar's filled part and says "Low" after the type; nothing else takes a
  colour, and a device that is not connected is a state, never a warning. On a Transparent card the device's own low battery brings the plate of
  root [S-20969] under the whole card, with the card's own corners ([S-11883]), another device's one under its figure, 4 wider at each side, whose room every figure there keeps. Tests `DeviceFaceTests.S21675_`.
- **[S-21676]** **The signal** (its switch, off on a new card): in words only where it matters, "Weak signal" in the connection's place from one bar
  down ([S-1256]); its strength ("−52 dBm") is a row of its own under the reading of a larger card, never in the line. Tests `DeviceFaceTests.S21670_`.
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
