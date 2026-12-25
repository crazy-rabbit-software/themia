# Recycle Bin (RECYCLE-BIN)

The module `recycleBin` ([S-6911]): how full the Recycle Bin is, with Empty. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections: the host's one answer, what the bin may hold and Empty (the
Recycle Bin section, [S-4863], [S-4864], [S-21690]; a shortcut pointing at the bin, [S-9510]), the host's
services on `IWidgetHost` ([S-6913]), the title bar ([S-18800], [S-20290]), the cards' shared parts ([S-21000]..[S-21006]).

Owning files: everything in this folder: `RecycleBinModule.cs` (descriptor, view factory, JSON context), `RecycleBinConfig.cs`,
`BinFacts.cs` (what it says),
`RecycleBinView.cs`, `Samples/`, `Preview/` (Debug renders), `Localization/Locales/` (its own `RecycleBinStr`). Tests: `Tests/`
(run by `tests/Themia.Modules.Tests`).

- **[S-4860]** `RecycleBin` (127): how full the Recycle Bin is, how much it holds and how many items, with Empty (owner, 2026-12-25, WR-194). Its only settings are its title bar's.
- **[S-4861]** The answer is the host's one answer (`IWidgetHost.RecycleBin`, the shared `RecycleBinStatus` a shortcut pointing at the bin reads too, [S-9510]):
  `SHQueryRecycleBinW` over every drive on the thread pool, single-flight, asked when the shell says the bin changed while a
  widget shows it. An older answer stays while a new one is read.
- **[S-4862]** **Empty** is the title bar's one button (the bin glyph, from 160 wide) and a line of the card's menu (a click opens the bin, no line says it again, root [S-23694]): there while there is
  something to empty, off while an empty is out. Windows asks, once ([S-4863]); the widget asks nothing itself.
- **[S-21692]** **What it says** (`BinFacts.Of`, on the meters' card, root [S-22600]): "37 items" and "1.2 GB" in the title bar, the count leaving first (root [S-22724]); the name shorter,
  "Bin", where the whole one has no room. The bar is its share of what Windows lets the bin hold ([S-21690]), with the meters' regions: from 70 % Caution, from 90 % Critical, the size in
  that colour. Empty it is "Empty", never "0 B", without its button; before the first answer "Counting…". Where the limit is not known there is no bar: the size stands in
  the body. Tests `BinFactsTests.S21692_`.
- **[S-21693]** *(Retired 2026-12-25, WR-194: no list of items; a click opens the bin.)*
- **[S-21694]** **The card is the system meters' in their Bar style** (`MeterFrame`, root [S-22600]..[S-22613]): the title bar with the figures and one thick bar filling the body; with the title bar
  hidden the bar alone; a larger card is the same, larger. 300 x 130 when new.
- **[S-21695]** *(Retired 2026-12-25 with [S-21693]: no rows, no Put back.)*
- **[S-21696]** **One design**: the item bases Row, Thin and Tile are gone. A placed bin that still names one (`base`) loads as the one design, the key
  dropped with one repair line ([S-1050]).
- **[S-21697]** The sample is invented: 37 items, 1.2 of 5 GB. A preview never reads the bin.
- **[S-21698]** **The whole card lights under the pointer**, as every card that opens something (root [S-15745]).
- **[S-2034]** A click on the card ([S-2000]) opens the Recycle Bin in File Explorer
  (`shell:RecycleBinFolder`); the module decides it (`RecycleBinModule.Opens`).

Needs a live pass: Empty with Windows' dialog (Yes and No), deleting a file from Explorer (the size and the bar following).
