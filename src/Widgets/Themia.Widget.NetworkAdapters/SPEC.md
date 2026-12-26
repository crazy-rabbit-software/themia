# Network adapters (networkAdapters)

The module `networkAdapters` ([S-6911]): every counted network adapter as an item of the shared list. Its
tags are this file's alone; the root `SPEC.md` holds the item base ([S-16940]..[S-16954]), the device family's
([S-16630]..[S-16640]) and the adapters' rules, the SDK's `NetworkDetailRules` ([S-2416] which adapters are counted,
[S-2419] the local address).

Owning files: everything in this folder: `NetworkAdaptersModule.cs` (descriptor, its page, the JSON context),
`NetworkAdaptersConfig.cs` (the one config), `AdapterRows.cs` (an adapter as an item, the first place, a graph's course),
`NetworkAdaptersRules.cs` (which adapters it shows), `NetworkAdaptersView.cs` (an `ItemList` over the hub's feeds), `Preview/`
(Debug renders: `--state sample|idle|none`), `Localization/Locales/` (its own `NetworkAdaptersStr`).
Tests: `Tests/AdapterRowsTests.cs`, `Tests/NetworkAdaptersTests.cs`.

- **[S-11021]** Network adapters: the network reading's own feeds (the throughput and the local addresses), one adapter for
  every counted adapter with an address or traffic, busiest first ([S-2416]). A click opens Windows' network status page.
- **[S-17472]** **On the shared list, as the drives are** (owner, 2026-12-08: "network adaptors should have the same design as the usb
  sticks for example."; the item itself since 2026-12-23 [S-22170]): one adapter is one item, no bar (an adapter has no share of a
  whole), both rates in its tooltip. No adapter to show is the message "No connection" (WR-46). Tests `NetworkAdaptersTests.S17472_`.
- **[S-17473]** **Its page, the device list's** (its Content tab; owner, 2026-12-08: "the widgets like network drives or usb sticks i should
  be able to select the ones shown"): **Shown**, every adapter Windows has (`AdapterList`, connected
  first) ticked until unticked and dragged into the user's order (`Hidden`, `Order` by Windows' GUIDs); an adapter hidden
  and gone is not shown, a new one is shown. Ids empty or twice are dropped, loudly. Tests
  `NetworkAdaptersTests.S17473_`.
- **[S-19973]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]):
  `NetworkAdaptersConfig` is an `IItemListLayout`. Its Layout tab: List type ([S-22713]), then a List's Density (Dense on
  a new one) and Each item shows, a table's Columns and Column titles. No Rows: its card decides how many adapters are seen, a new one
  stands three. Tests `NetworkAdaptersTests.S17473_`, `.S22173_`.

Needs a manual pass: a machine with Wi-Fi, Ethernet and a VPN adapter; a Transparent list with a frosted design.
- **[S-20412]** The list has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, "Network adapters" its
  title until renamed ([S-22179]). Rolled up it says what the connected one downloads ([S-22178]). The head's band is counted in every size. Tests `AdapterRowsTests.S22178_`.
- **[S-22170]** **An adapter as an item of the shared list** (owner, 2026-12-23, WR-170..174; root [S-21591]..[S-21608]; `AdapterRows.Of`), no
  lead: a column of one glyph is filler. Compact: name | "↓ 3.4 MB/s". Dense: name | "↓ 3.4 MB/s" / "192.168.1.42 · 1.2 Gbps link" |
  "↑ 286 KB/s". Regular: name | download / address | upload / link with its share in use | what the session moved. Both directions under
  half a kilobyte a second: "Idle" in the secondary role, no upload. What an adapter has not (an address, a link speed) leaves no trace.
  Under 160 wide a Compact item has no arrow ([S-22177]). Tests `AdapterRowsTests.S22170_`, `AdapterFaceTests.S22170_`.
- **[S-22171]** "2% in use" is the busier direction over the link's speed, from 1 % on. The session is "↓ 2.8 GB ↑ 318 MB", in an item 400 wide
  and more with "this session" after it: the width's rule, never a text's. Tests `AdapterRowsTests.S22171_`.
- **[S-22172]** **The order**: the user's first, then by what moves over them, the busiest first, the idle ones last by name. Another adapter
  takes the first place only after it has been the busiest for 5 s without a break (`FirstPlace`), so the rows do not change places
  with every burst; one that is gone gives it up at once. Tests `AdapterRowsTests.S22172_`.
- **[S-22173]** **List and Table** (two rates and an address do not fit an icon's cell, and an adapter has no picture): a stored Grid or
  Horizontal list draws the List and stays in the file. The table's columns, in the order they matter: Adapter, Download, Upload, Local
  address, Link speed, Received, Sent; the two rates keep the width of the widest one and are empty at rest, so no column moves. Tests `AdapterRowsTests.S22173_`,
  `NetworkAdaptersTests.S22173_`.
- **[S-22174]** **Each adapter's graph** (owner, 2026-12-25, WR-193; before, the first one's stood under the list): its newest seconds, a minute at most ([S-24120]), as bars, its downloads and its uploads
  on them in the second shade, over the scale of its own peak. `NetworkAdaptersView.CourseOf` holds the history of the adapters shown and lets go of the others.
  Test `AdapterRowsTests.S22174_`.
- **[S-22713]** **Its list types**: Chart beside the name (a new one's), Charts side by side, then List and Table as before. Root [S-22700]. Test `AdapterRowsTests.S22713_`.
- **[S-22708]** **What an adapter says with its graph**: "↓ 3.4 MB/s  ↑ 286 KB/s", the download alone where both have no room, "Idle" at rest; the address and the link
  are the List's and the Table's. Test `AdapterRowsTests.S22708_`.
- **[S-22175]** **In a card too small for its title bar and items** (`AdapterFace`; the shared small forms, [S-22110]): the first adapter's name and
  download; "Idle" at rest; a larger card never says less of it ([S-22111]). Tests `AdapterFaceTests.S22175_`.
- **[S-22176]** **An address stands whole or not at all**: the start of one names a network and no PC. A long one (IPv6) stands by its two ends
  where it does not fit ("fe80:…:3c4d"). Tests `AdapterRowsTests.S22176_`.
- **[S-22177]** **A rate always has its unit**, in the unit that fits it ("42 KB/s"): in a Compact item under 140 wide, which has no room for both a name and the whole
  unit, its first letter ("42 K"). Tests `AdapterRowsTests.S22177_`.
- **[S-22178]** **Rolled up the bar says what the connected adapter downloads**: "Wi-Fi 3.4 MB/s", narrower "3.4 MB/s", "Idle" at rest. It is the first of the
  list that has an address (one listed for its traffic alone has none now), else the first. Tests `AdapterRowsTests.S22178_`.
- **[S-22179]** A narrow title bar says "Network" whole before the title goes down in type; a name of the user's stays.
