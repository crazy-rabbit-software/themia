# Clipboard

The module `clipboard` ([S-6911]): what has been copied recently, most recent first. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections and what is shared: the app's one
history ([S-1458], the host's `ClipboardHistoryService` behind `IWidgetHost.ClipboardHistory`, kept
while a config asks for it through `IKeepsClipboardHistory`), its bounds and text rules (the SDK's
`ClipboardHistory` and `ClipboardFormatting`), the list cursor ([S-1457], the SDK's `ItemCursor`) and
the widgets' one confirmation ([S-1500]).

Owning files: everything in this folder: `ClipboardModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `ClipboardConfig.cs` (capacity and timestamps; an `IKitConfig`), `ClipboardSpec.cs` (its kit spec, an entry as a kit
item and its actions), `ClipboardView.cs` (a kit list, [S-7074]: the binding over the shared history as its source, the
marker as the rich look's lead), `ClipboardLayout.cs` (the previews, how a row is marked), `ClipboardMenu.cs` (its
properties-menu lines), `Preview/` (Debug renders: `--state sample|search|searching|searchClosed|confirm`), `Localization/Locales/` (its own
`ClipboardStr`, 30 languages). Tests: `Tests/ClipboardTests.cs`, `Tests/ClipboardMenuTests.cs` (run by `tests/Themia.Modules.Tests`);
the host's history under its config is the module host's `ClipboardHostTests`.

- **[S-1440]** Clipboard keeps 1–200 entries, default 50 (original `maxItems`), in steps of 1.
- **[S-1441]** An entry's text stands on one line (`ClipboardFormatting.Preview`: whitespace and line
  breaks collapsed, ending in an ellipsis), trimmed by the row; how much it is ("32 characters", "3 lines") is its tooltip.
- **[S-1442]** What an entry looks like it is (`ClipboardLayout.Classify`): link (http/https/ftp), address, number (leading digit/sign), colour (`#hex`, `rgb()`,
  `hsl()`), several lines, else text. Display only, never opened. A colour is drawn ([S-22106]).
- **[S-20430]** **The head** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc. should
  get the header"; asked about the clipboard too: "yes"; root [S-18800], [S-20290]): "Clipboard" its title until the user
  renames it, its search, and rolled up how many entries it keeps ([S-1440]; nothing with none), whatever a search finds.
  A new card is 30 taller with it, 60 at least; a stored one keeps its box and shows a row less. Tests `ClipboardTests.S20430_`.
- **[S-20431]** **Its search** finds an entry by every word typed anywhere in the copied text, past the 120 characters its row
  shows ([S-1441]), and not by how much it is ("32 characters"; `KitItem.Search`, root [S-20452]); neither the words typed nor an entry
  is ever logged or stored by it. Tests `ClipboardTests.S20431_`.
- **[S-20010]** **One layout with every list, and no Rows** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the
  other list widgets as well."; WR-124: "the amount visible is always just dictated by the size of the container/widget."): an
  `IListLayout` of one kind, its rows, so its Layout tab has no "List type" (root [S-19926]) but **Density** and its Details
  card (`ListLayoutLines`, `PartLines`). It stores no rows (`IKitRows`, root [S-19929]): a new card stands seven entries, the
  compact lists' one natural (WR-19), and its size decides how many are seen; the last it reaches is cut by its foot and the
  rest scroll in. **Entries** ([S-1440]) is how many are kept, not how many show, and stays. Tests `ClipboardTests.S20010_`,
  `ClipboardMenuTests`.
- **[S-11405]** **Its rows** ([S-2440]): entries in its **Density** ([S-17330], in the Lines per entry's place): Compact by default, or Regular; a new one
  300 x 240, its head's 30 with it ([S-20430]), seven entries ([S-20010]); each keeps its one size and a resize stores none ([S-14500], [S-14502],
  [S-14810]). Tests `ClipboardTests.S11405_`, `ClipboardMenuTests`.
- **[S-22105]** **What an entry says** (`ClipboardSpec.Lines`, on the list item of root [S-21592]): Compact, 30: its text, when it was copied. Regular, 60: up to
  two lines of the text (of a text with line breaks its first two), the time on the first. Every entry looks alike, the one on the clipboard now too: it is the first (owner, 2026-12-25, WR-194).
  A link leaves out its "https://". Dense would add no line of a
  text: a stored one draws Compact and stays stored (root [S-21607]). One column at every width, as any sentence (root [S-21600]). Tests `ClipboardTests.S22105_`.
- **[S-22106]** **Only a colour has a lead**: a 16 disc of it (a data colour, [S-6705]); any other text starts on the inset, as a glyph for "text" says
  nothing. Tests `ClipboardTests.S22106_`.
- **[S-22107]** **The same list down to one row** (root [S-24220]; WR-194), its title bar from 110 x 100 (root [S-22720]) saying how many entries there are ("10 items", "10" where that has no room).
  Under 100 wide the rows are a step smaller; under 60 wide or 30 high (root [S-22110], `ClipboardSpec.Face`) the text on the clipboard now; where no text fits how many there are, the widget's glyph for none. Test
  `ClipboardTests.S22107_`.
- **[S-1443]** *(Its ladder retired by [S-11405].)* Clipboard ladder (`ClipboardLayout.Plan`) on the family's rows ([S-6711], [S-6712]): one
  row per entry, the preview the name, when it was copied the value (when shown), how much it is on the
  second line from a regular tile (M, Tall, L, XL); the marker and the time from a column of 180; as
  many whole rows as fit, the rest a scroll away under the fade; no count footer (concise: the entries
  only). Clear history is the card menu's line ([S-12481]), there only while there is something to clear.
  An empty or unwatched history says so inside the first of its "--" rows (root [S-16959]). A preview card never subscribes
  to the real clipboard; its `sample` state is a fixed history.
- **[S-1444]** It is a kit list on the item base ([S-16958], `ClipboardSpec`): a row's menu is the kit's (`KitMenu`): Copy, then Remove
  (its Delete); Clear history is the card menu's line alone, confirmed ([S-1500]). A click copies the entry back
  ([S-7075]), as does Enter; an entry's id is its text's fingerprint
  (`ClipboardSpec.Id`), never the text. Its time is the kit's compact age ("4m", "3h", "2d"). Needs a live pass.
- **[S-1561]** Clipboard takes the lease with the kit's one key map ([S-7020]): Up/Down/PgUp/PgDn/Home/End move a
  cursor, Enter copies the entry back, Ctrl+C copies it, Delete removes it from the history (the cursor stays on the
  row that moved up), Menu opens its menu, Escape drops the cursor.
- **[S-1450]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. The Layout tab ([S-20010]): Density, then its part `timestamp`, **Show when it was copied**, in the
  Details card ([S-19003]). The Content tab (what is kept, apart from how it reads, user request 2026-10-19): **Entries**
  (typed, 1–200, [S-3726]; the number at the end of its line) and the privacy sentence as a note ([S-3728]: copied text stays in memory only, files and images are never
  read). No switch writes the history to disk, and clearing is the widget's own (its card menu's Clear history and
  row menu, [S-1444]), so the menu has no Clear line. (Tests `ClipboardMenuTests`.)

Needs a manual pass: the widget on a live desktop (text copied in another app arriving, a row
clicked and pasted back exactly, Remove and Clear history on two Clipboard widgets at once, the keys
through the lease), never in a render or a test, which never read the real clipboard.
