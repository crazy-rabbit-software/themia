# Network adapters (networkAdapters)

The module `networkAdapters` ([S-6911]): every counted network adapter as a device item, the device list's one shape. Its
tags are this file's alone; the root `SPEC.md` holds the item base ([S-16940]..[S-16954]), the device family's
([S-16630]..[S-16640]) and the adapters' rules, the SDK's `NetworkDetailRules` ([S-2416] which adapters are counted,
[S-2419] the local address).

Owning files: everything in this folder: `NetworkAdaptersModule.cs` (descriptor, its page, the JSON context),
`NetworkAdaptersConfig.cs` (the one config), `NetworkAdaptersRules.cs` (which adapters it shows, as items),
`NetworkAdaptersView.cs` (an `ItemList` over the hub's feeds), `Localization/Locales/` (its own `NetworkAdaptersStr`). The
adapter as an item is the SDK's `DeviceItems.Adapter`. Tests: `Tests/NetworkAdaptersTests.cs`.

- **[S-11021]** Network adapters: the network reading's own feeds (the throughput and the local addresses), one adapter for
  every counted adapter with an address or traffic, busiest first ([S-2416]). A click opens Windows' network status page.
- **[S-17472]** **The device item list** (owner, 2026-12-08: "network adaptors should have the same design as the usb sticks
  for example."): the adapters are drawn exactly as the USB sticks' list draws its sticks, on the item base (`ItemList`,
  `ItemView`), in its arrangements (List, Row list, Column list, Grid, Table: `ItemStyles.All`). One adapter is one item
  (`DeviceItems.Adapter`): its kind's glyph as the lead (Wi-Fi, Ethernet, cellular, any other network), its name as the
  title, its address and link speed under it ("192.168.1.42 · 1.2 Gbps"; whichever it has; neither: no line), its download
  now as the reading at the end ("3.4" "MB/s"; an idle adapter "0" "B/s"), both rates in its tooltip. No bar: an adapter has
  no share of a whole (`DeviceItems.AdapterParts`, `AdapterShape`). Its sizing is the USB sticks' list's (`AdapterSizing`;
  a List item 60 tall, three by default: 300 × 180, at least one item). No adapter to show keeps the face: one item, the
  network glyph and "No connection" (WR-10). The upload, which the old row had beside the download on a wide row, is in
  the tooltip only. Tests `NetworkAdaptersTests.S17472_`.
- **[S-17473]** **Its page, the device list's** (owner, 2026-12-08: "the widgets like network drives or usb sticks i should
  be able to select the ones shown"; `ItemMenuLines.List`): **Shown**, every adapter Windows has (`AdapterList`, connected
  first) ticked until unticked and dragged into the user's order (`Hidden`, `Order` by Windows' GUIDs); an adapter hidden
  and gone is not shown, a new one is shown; then the parts, the gap between items (or a table's column titles) and
  **Rows** (1..20; three by default as the drive lists, was four). Ids empty or twice are dropped, loudly. Tests
  `NetworkAdaptersTests.S17473_`.

Needs a manual pass: a machine with Wi-Fi, Ethernet and a VPN adapter; the gap with a frosted design.
