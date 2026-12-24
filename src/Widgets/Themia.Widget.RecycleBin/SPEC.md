# Recycle Bin (RECYCLE-BIN)

The module `recycleBin` ([S-6911]): how much the Recycle Bin holds and what makes it so large, with Empty. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections: the host's one answer, its items, Empty and Put back (the
Recycle Bin section, [S-4863], [S-4864], [S-21690], [S-21691]; a shortcut pointing at the bin, [S-9510]), the host's
services on `IWidgetHost` ([S-6913]), the title bar ([S-18800], [S-20290]), the cards' shared parts ([S-21000]..[S-21006]).

Owning files: everything in this folder: `RecycleBinModule.cs` (descriptor, view factory, JSON context), `RecycleBinConfig.cs`,
`BinFacts.cs` (what it says, which items), `BinCard.cs` (which parts where, pure), `BinPanel.cs` (the parts drawn),
`RecycleBinView.cs`, `Samples/`, `Preview/` (Debug renders), `Localization/Locales/` (its own `RecycleBinStr`). Tests: `Tests/`
(run by `tests/Themia.Modules.Tests`).

- **[S-4860]** `RecycleBin` (127): how much the Recycle Bin holds, how many items, what makes it so large, with Empty. Its only settings
  are its title bar's.
- **[S-4861]** The answer is the host's one answer (`IWidgetHost.RecycleBin`, the shared `RecycleBinStatus` a shortcut pointing at the bin reads too, [S-9510]):
  `SHQueryRecycleBinW` over every drive on the thread pool, single-flight, asked when the shell says the bin changed while a
  widget shows it. An older answer stays while a new one is read.
- **[S-4862]** **Empty** is the title bar's one button (the bin glyph) and a line of the card's menu, beside Open Recycle Bin: there while there is
  something to empty, off while an empty is out. Windows asks, once ([S-4863]); the widget asks nothing itself.
- **[S-21692]** **What it says** (`BinFacts.Words`): the size ("1.2 GB") and the count ("37 items"); the oldest ("Oldest from Nov 12", another year's
  with its year); the cause, the largest item from a third of the whole up: "a third of it", from 45 % "half of it", from 60 %
  "most of it" (none among fewer than two items). The cause leads and the oldest stands after it where both
  fit, under it in a block beside the rows; without a cause the oldest alone. Empty it is "Empty", the title bar then
  without its button, and "The Recycle Bin is empty" on a large card with no title bar, never "0 B"; before the first answer "Counting…". Not listed yet, it says no context.
- **[S-21693]** **Which items** (`BinFacts.Largest`, `Latest`, `Split`): the largest first (alike: the one deleted last, then by name); in two
  columns the largest, as many as the column begins and at most half of all, and every other one by when it was deleted: no item
  in both. A folder counts with all it holds. A row (`BinRows`) is the shared list item in Dense: the file's own icon, its name
  without the extension (a folder's whole), the folder it was deleted from; one of the largest says its size at the end and the day
  it went under it, one of the last deleted its age and under it its size. No recorded size: none said. A list has 100 rows at most.
- **[S-21694]** **The card by its box** (`BinCard.Lay`), its form chosen by the widest size and count it can have (1023 MB, 9,999 items), so none
  changes with the figure: 20 x 20 the size's figure in two digits ("1.2", 640 MB as "0.6"; over its unit from 40 high; never cut: where larger
  text leaves it no room the bin's glyph; "…" while counting), 40 x 20 those with the unit, whole ones in MB ("5 MB"), then the whole size; 80 x 20 the bin's glyph and the size, from
  there on "Bin" and the size; from 30 high the name Strong, the count beside it where it fits, the size Strong at the end; under 100 wide a
  stack halfway down, at the top of a higher box, its lines
  at the left as the tile's from 80 wide and centred in a narrower one; from 60 high the name over the count, the size a Title at the end (Strong under 200 wide,
  the name in Caption where that needs the room); 100 to 179 wide from 90 high a tile on the inset: name, size at Big 28 (a Title or Strong
  where it does not fit), count. From 180 by 90 the title bar, and under it the block, 60 high, which does not scroll: the size, the count on
  its base line (under it where the line is full), the context. Elsewhere the bin's glyph is the button's alone. A larger card never says less
  nor says it smaller; on no card the sides have no inset. Natural 300 x 60.
- **[S-21695]** **The rows** stand under the block from 130 high; from 600 wide with
  180 under the title bar in two columns headed "Largest" and "Deleted last"; from 760 wide and under 300 high the block stands
  beside them, 240 wide. A row lights under the pointer and opens the bin as the card does; its menu is **Put back**, that one
  item to its folder ([S-21691]); why it could not is said in a notice, without the item's name. The arrows walk the rows, Left and Right
  change the list. Transparent, every row is a card of its own, the two columns one block apart. The ages follow the clock each minute, while rows can show.
- **[S-21696]** **One design**: the item bases Row, Thin and Tile are gone. A placed bin that still names one (`base`) loads as the one design, the key
  dropped with one repair line ([S-1050]).
- **[S-21697]** The sample is the sample day's: 37 invented items, 1.2 GB. A preview reads neither the bin's answer nor its items.
- **[S-21698]** **What lights under the pointer** (`BinCard.LightsWhole`): the whole card while it is one item, so without rows; with rows on it
  each row lights for itself and the card never lights behind them, though a click beside them opens the bin too.
- **[S-2034]** A click on the card ([S-2000]) opens the Recycle Bin in File Explorer
  (`shell:RecycleBinFolder`); the module decides it (`RecycleBinModule.Opens`).

Needs a live pass: Empty with Windows' dialog (Yes and No), deleting a file from Explorer (the size and the rows following).
