# Fence (fence)

The module `fence` ([S-6911]). Its tags are [S-10900]..[S-10999], [S-19955], [S-19956], [S-19959], [S-19960], [S-20212], [S-20213] and [S-20217], this file's alone; the root `SPEC.md` holds the
host's sections, the desktop's rules for fences among them (FENCES, [S-13000]..[S-13014]).

Stardock Fences' feature, not its look (the owner, 2026-11-19: "think about how we could integrate something like fences
... to create a group of icons with a header. it should also be build as a widget that can be created like fences does
it"): a box of real desktop items with a title bar of its own.

Owning files: everything in this folder. Tests: `Tests/FenceTests.cs` (run by `tests/Themia.Modules.Tests`); the rules
it stands on are Core's and the SDK's (`DesktopFencesTests`, `FenceGridTests`, `FenceRulesTests`, `DesktopFileUndoTests`).

A fence is a region of the desktop's grid (the owner, 2026-11-19: "the fence should basically just be a helper to align
the icon on the underlying engine without this transition in between", root [S-13040]..[S-13044]): its items are the
desktop's own icons, laid by the host on the cells of its body; the view draws its title bar and what is no desktop icon.

- **[S-10900]** **What it remembers** (`FenceConfig`, the SDK's `IHoldsDesktopItems`): its title (`Name`, empty for the
  kind's word "Fence"), the desktop items it holds by their keys in its order (`Items`, [S-13000]), its title bar's settings
  and whether it is rolled up (`Head`, root [S-20160]: rolling up on in a new one, no height, each layout keeps its open box), the first row its body shows (`Scroll`, [S-13043]),
  its standing sort (`Sort`, null for as placed, [S-13013]), its rules for new items (`Rules`, [S-13004]), what it shows (`Source`, [S-13022]) and a search's
  query (`Query`: folder, recency, count, [S-13023]), its kind of list (`Style`) with a List's row density (`Density`,
  [S-19960]), and its own item style and size (`IconLayout`, `IconSize`, root
  [S-19950]: the name below and Medium in a new fence and in a stored one that names none). A clone copies all of it, the lists anew. Tests `FenceTests.S10900_`.
- **[S-10901]** **Its size is the user's** (the kind's sizing, relaxed, [S-12411]): at least two icon boxes across and one
  under its title bar, naturally the size that shows six items without scrolling (`FenceGrid.Around`), both its title bar
  and its boxes on the grid's whole cells as a picture lays them (`FenceGrid.OnGrid`, [S-14500]: 160 x 130 and 240 x 230
  at Medium with the name below; its own item size and style, never the desktop's, root [S-19950]; a List's and a Horizontal list's own, [S-19960]), as large as the work area holds, every whole cell between ([S-20845]); a small one takes the
  forms of [S-20844]. Rolled up its sizing is the same (its
  layouts keep its open box, [S-13012]); the host stands it in that box's title bar rows (`FenceGrid.TitleCells`, three on
  every display) and a gesture on it takes those rows' height alone, its width as it was. It joins no widget it touches (`WidgetTraits.NeverJoins`): its title bar is its own edge. The title bar
  is the card's top edge (`IWidgetTopEdge`): the card adds no inset above it. Its tile is in Add widget's Files, beside the
  desktop icon. Tests `FenceTests.S10901_`, `FenceTests.S10901_S14501_`.
- **[S-10902]** **Its body is cells on the desktop's grid** (`FenceGrid.Layout`, the SDK's one layout, tested in
  `FenceRulesTests`): under the title bar (`IDesktopFences.Cells`: whole grid rows, and the icon box of the fence's own item
  size and style on the widget grid of its display, root [S-19950], [S-11875]) the items stand in reading order, as many to a row as the body holds,
  box against box from the body's corner, with nothing round them ([S-13019]), a block of the grid between two on a Transparent
  fence (root [S-20210]); a List one row under another, a Horizontal
  list one line of them ([S-19960]). On the desktop they are the desktop's icons,
  laid there by the host ([S-13040]); the view draws only what is no desktop icon (a search's files, a picture's items) in
  the same cells. More items than it shows: whole rows from its scroll, the mouse wheel a row a notch, a thin thumb at the
  body's right edge ([S-13043]; a Horizontal list by an item, its thumb along the foot, root [S-19958]); "Drag desktop icons here" stands in an empty one.
- **[S-14264]** **An empty fence's sentence is its first row** (owner, 2026-11-19, WR-1: "there should not be a space at
  the top"; WR-5). "Drag desktop icons here" stands centred in the body's first row of boxes, edge to edge (one of its
  items, `ItemMark`), so the room of an empty fence stands under it as whole rows, as a list's empty sentence is its first
  row (one line in a List's; the box has no padding of its own over it); before, it stood in the middle of the whole body. Renders `--render widget fence --state empty --sizes range`.
- **[S-10903]** **An item is a desktop icon**: on the desktop each item is the desktop's own icon card ([S-13042]), so its
  icon, name, highlight, hover, focus cue, cut and hidden fades are a free icon's, drawn at the
  fence's own item size and style (root [S-19951]). What the fence draws itself (a
  search's files, a picture's items) looks the same: the shell's icon with its overlay ([S-5512], at the display's pixels,
  [S-5563]) over its name in two lines, the highlight on the whole box in the desktop icon's palette
  (`SelectionLook.DesktopIcon`), its white wash in black on a light card (`SelectionLook.DesktopIconOver`, [S-13019]), its
  name the card's text colour; the fence's own item background and text draw both alike ([S-20213]).
- **[S-10904]** **Every gesture on an item is a desktop icon's** ([S-13011]): its icon is the desktop's (press, Ctrl, Shift,
  double-click, right-click, F2, the move). A press in the body between its icons never moves the fence: a left press there
  starts the desktop's own band ([S-13020]); a press on the title bar is the card's (its click rolls it up); the fence
  moves in edit mode alone, its icons with it ([S-12950]), where the card has every press.
- **[S-10905]** **The keys with the fence's lease are the desktop's** ([S-5541]..[S-5545]), sent from the fence: arrows,
  Enter, F2, Delete, Ctrl+C/X, Alt+Enter, F5, the Menu key, type-to-find; Ctrl+V and Ctrl+Shift+N land what they bring in
  this fence ([S-13005], [S-13101]), from one of its icons too. F2 with no item of it focused renames the fence ([S-10910]).
  Escape ends the lease and keeps the selection.
- **[S-10906]** **A move of its items** is the desktop's one move of icons ([S-13041]): within the fence to another place,
  onto empty desktop of any display (a free icon where it lands), onto another fence (into it); dragged off the desktop
  (Explorer, a folder, an app, the Recycle Bin) it is the shell's drag of the selection, as any icon's ([S-11878]).
- **[S-10907]** **Drops on a fence** ([S-13005]): the desktop's own icons land on its cells by the move ([S-13041]), never
  through it; files from outside go through the shell into the desktop folder and arrive in the fence (those there already are only placed in it, root [S-24490]); over one of its
  folder icons the drop is that icon's own ([S-5587]). The caption names the fence ("Move to Work"). Never in edit mode,
  never on a search fence.
- **[S-10910]** **The title bar**: the fence's name (its title, else "Fence"), cut with an ellipsis, then, while it may roll
  up, a chevron (up while open, down while rolled up), before it rolled up some of its icons (root [S-20165]); no count ([S-20168]); a hairline as root [S-20167]. A
  double-click on it, F2 with no item focused, or the menu's Rename fence turns the name into a box: Enter or a click
  elsewhere keeps it (trimmed, no control character, at most 80 characters; the kind's own word or nothing clears it),
  Escape takes it back. It is the fence's own title, never the Header widget ([S-12480]). The bar is the head base (root
  [S-18800]): the same row every kind with a head draws, the search icon at its end ([S-10921]); the rename box is the head's
  (root [S-18802]).
- **[S-24899]** **Its filter stands at the title bar's end** (owner, 2027-01-01: "if a fence only allows items that match it should show the filter on the topright"): a fence of
  desktop items that match, or of files that match, says its rules as the bar's phrase (root [S-21603]), as their page names them ("Images, Documents, .psd, “invoice”"; "All items");
  in a narrower bar the first and how many more ("Images +3"), then nothing. One of what is put in it says none, whatever its rules for new items. Test `FenceTests.S24899_`.
- **[S-10921]** **The search icon searches the fence** (owner, 2026-12-17, WR-108: "same with search for fences and folder
  portals"): the head's search (root [S-18803]) stands in the title's place; a fence of desktop icons asks the host to lay the
  icons whose name holds every word on its first cells and hide the rest ([S-18810]), a search fence's files and a
  picture's items are filtered in the view in the same cells; a rolled-up fence stands open while searched (root [S-20163]); nothing found, its
  first row says "Nothing matches.". While a search or a rename has the keys the fence's own keys and a click on the title
  (the roll-up) wait. Renders `--state search`, `--state searching`, `--state searchClosed`.
- **[S-18810]** **A fence searched from its head** (root [S-18803]): the host keeps each fence's search in memory
  (`IDesktopFences.Search`, never stored, no undo step) and lays the fence's icons whose name holds every word on its first
  cells in its order, the others tucked and drawn by no card (`DesktopFences.Slots`, `Lay` and `Hidden` with the search;
  the stored order untouched); emptied, every icon is back on its own cell. A searched fence takes no drop
  (`DesktopFences.DropCell`'s `searched`): what it shows is not its order. A search fence's files and a picture's items are
  searched in the view. Tests `FenceTests.S18810_`.
- **[S-10911]** **The card's menu** (its context actions, [S-1746]): Paste into the fence and Rename fence in the bar,
  New folder in it ([S-13005]), Show on every view or Show on this view only where there are several (root [S-25075]), Add tab, with several tabs Separate tab and Remove tab (root [S-25053], [S-25055], [S-25056]), Remove fence. Remove fence never deletes a file: a fence with items asks first, beside
  its title bar, "Put the 3 items back on the desktop?" with Put back (the default) and Cancel; Put back removes it and
  its items stay where it showed them ([S-13009]), one undo step that brings it back with them. An empty fence goes at once.
- **[S-10912]** **A click on the title rolls it up**, as Fences' roll-up ([S-13012]): the fence shrinks to its title bar, gliding ([S-13028]);
  a click again unrolls it to the height it had (its layouts keep its open box; an undo after it leaves it rolled up on the
  box the undo restores). The Layout tab's "Roll up on click" turns that on; off, as in a new fence, nothing rolls it up (root [S-20161]). A double-click renames
  instead: its first click's roll-up is taken back. Every kind's with a head since 2026-12-22 (root [S-20160]..[S-20164]).
- **[S-10913]** **A rolled-up fence opens by a click or its search alone**, never under the pointer (WR-190, root [S-20163]). It takes a desktop
  icon dragged onto its title bar, at its end (root [S-20461]); files dropped on it are taken too.
- **[S-10914]** **Its page** ([S-2340]): Fence name (typed in its box), Show on every view (root [S-25075]), for one of several tabs Tab color (root [S-25057]), Shows (What I put in it, Desktop items that match, Files
  that match from a folder or drive, [S-13022], [S-13023]; for a search: Look in, Changed, At most), Sort by (As placed, Name, Item type, Date modified, Size:
  the fence's standing order, the desktop's own sort rule, [S-13013]), and New items › its rules
  ([S-13004]): All items (root [S-24808]; on, the only line; not for a search), a switch per file type (Images, Documents, Installers, Archives, Videos, Music, Shortcuts, Folders), Other
  extensions ("pdf, docx") and Name contains (typed in their boxes, each empty one with an example), under a note saying new desktop items that match arrive here (a
  collecting fence: that every match stands here; a search fence: that every matching file of its place is shown, the
  files staying where they are; the page is then "Which items"). After it, for what is put in and for desktop items: More rules › (root [S-25000]: a card per rule, named by what it
  says, its condition, its text, size or days, and "Reverse this rule"; the five kinds to add under them; from the second rule on "Items must match": Any rule or All rules, root [S-25004]; not with All items), and once
  there is a rule Matching now (root [S-25007]), Sort the desktop now for a fence of what is put in, with how many it would take (root [S-25006]) and, where the view has more than one fence with rules, If several fences match › their order (root [S-25005]).
- **[S-20389]** **Found files have no sort line** (WR-136): they come newest first whatever the sort says ([S-13023]), so Sort by is there only
  for what is put in and for desktop items (`FenceConfig.OffersSort`). Look in is the one folder row (root [S-20374]). Changed
  stays a choice: its first stop, "Any time", is no amount. Test `FenceTests.S20389_`.
- **[S-19956]** **Its item style and size are its own** (owner, 2026-12-22, WR-123: "fences themselves should not follow the
  desktop icon size or style anymore. they should have their own."; the desktop's rules are root [S-19950]..[S-19954]): stored
  by name (`iconLayout`, `iconSize`), copied by a clone, a number that names none a new fence's, said. Its sizing, the cells it
  draws and the icons it holds are of the cell they make (`DesktopLook.Of`), whatever the desktop's icons are. Tests
  `FenceTests.S19956_`.
- **[S-19955]** **Its Layout tab** is every list's (owner, 2026-12-22: "fences should also get this structure"): List type (the
  page's, [S-19960]), under it the kind's own lines (`ListLayoutLines`): a Grid's and a Horizontal list's Item style (Icon and
  name, Name beside icon, Icon only) and Item size (Small, Medium, Large), a List's Density, then the title bar's lines (root [S-20293]). None of it on the Content tab. Tests
  `FenceTests.S19955_`.
- **[S-19960]** **Its kinds of list** (`FenceConfig`, `IListLayout`): **Grid** (a new fence's, and a stored one's that names
  none), **List** and **Horizontal list**, in the item base's words and glyphs; no Table (its items are widgets of their own:
  columns would have to be the host's). How the desktop's icons stand in each is root [S-19957] and [S-19958]. A List's rows
  have the density every list has (Compact in a new fence), its sizing the item base's widths (220, 300 naturally) and one to
  six rows under the title bar; a Horizontal list is one line of the Grid's cells, a new one that line tall
  (a taller box leaves empty room under it, root [S-20191]), six across naturally. Tests `FenceTests.S19960_`, `ListDensityKindsTests.S17470_`.
- **[S-20212]** **Transparent, its sizing counts the blocks** (`TransparentSizing`, root [S-20059]): as many boxes at its least,
  natural and most as on its card, one block of the grid between two; a List's width stays every list's, a Horizontal list's
  height its one line's. Tests `FenceTests.S20212_`.
- **[S-20213]** **Item background and Item text** stand on its Appearance tab, as on every list's (owner, 2026-12-22: "for the fence item
  background and item text should also be settable for example"; `WidgetTraits.HasItems`): Default is the desktop icon's own look, a
  chosen colour draws the icons it holds in every kind of list and item style (root [S-20214]..[S-20216]). Tests `FenceTests.S20213_`.
- **[S-20217]** **Its title bar over items standing apart** runs edge to edge, as every list's head (root [S-19904]): the name from the
  fence's edge, the search button ending on it; the cards the items stand on are the shared grounds (`IWidgetGrounds`, root
  [S-16640]), so the inset a card with no ground takes back ([S-20062]) is not taken here. In a form without icon
  boxes (root [S-20844]) the fence is one card, and its title bar has that card's insets. Rolled up, there is no card.
- **[S-19959]** *(retired 2026-12-22: the title bar has no count, root [S-20168]; what gives way in a rolled-up one is root [S-20165].)*
- **[S-25008]** **The further rules said in words** (root [S-25000]; `FenceFilter.Say`): "Starts with “Northwind”", "Larger than 10 MB", "Not: Date modified: Newer than 7 days", and "All of: …" before several that all have to match: in the
  title bar ([S-24899]), in the fences' list, as each rule's own name on the page, and beside an icon that can't be dragged out ([S-25128]; there the first three and how many more). Test `FenceTests.S25008_`.
- **[S-25009]** **The further rules on its page** (root [S-25000], [S-25003], [S-25004], [S-25006]; `FenceRuleLines`): a new fence has one more line, More rules, and the rest once it has some; "does not
  contain" is a condition of its own, and every other one can be turned round; how they count together is asked from the second on; only a collecting fence says that its days are checked at midnight;
  Sort the desktop now asks the desktop once and is off while nothing is loose. An old fence has none, and they are stored and read back. Tests `FenceTests.S25009_`.
- **[S-10915]** **Pictures** ([S-11850]): the sample is a fence named "Work" with six of the sample desk's items (names on
  no disk, so the shell draws their type's icons, the same on every machine), drawn in its cells as the desktop's icons are.
  Debug renders' states (`--render widget Fence --state …`): `sample`, `empty`, `selected`, `inactive`, `title`, `rolledUp`,
  `many` (its thumb), `cut`, `sorted`, each in the item style and size of its `--config`. The fence on the desktop beside free icons, its icons laid by Core over the grid:
  `--render drag` (`drag-fences-*`).
- **[S-10916]** **Stored whole**: the config round-trips through the state file (the sort and the file types by name);
  a new one is as placed, rolls up on a click, peeks, and has no rule. Tests `FenceTests.S10916_`.
- **[S-10917]** **Load repair**: a null item list or rule set is empty and the title is cleaned and cut, each said; the
  item style or size that is none is a new fence's ([S-19956]); the items' keys, a repeat across fences and a free twin are the desktop's load rules ([S-13002]). Tests `FenceTests.S10917_`.
- **[S-10918]** **Which items stand in a fence is the arrangement** ([S-13010]): moving items in or out is one undo step
  that puts every icon back where it stood, free or on its fence's cell, and its redo does it again. Tests `FenceTests.S10918_`.
- **[S-10919]** **A removed fence's undo** brings it back with its items on their cells ([S-13009]). Tests `FenceTests.S10919_`.
- **[S-10920]** **No item is both free and in a fence on one view**: its icon is the fence's ([S-13001]); an item held with
  no icon leaves its fence when it is laid (`DesktopFences.Lay`).

Needs a manual pass on the live desktop: its min, natural and max on the showcase views ([S-1810]); an icon moved into a
fence, inside it and out of it with no jump at the edge; the fence moved with its icons; the band reaching into a fence;
F2 in a fence; a drag off the desktop onto Explorer; a drop from Explorer onto it (and a right-drag with the shell's
menu); a folder icon taking a drop; roll-up by a click; the wheel's scroll
and its thumb; a resize landing on any whole cells; Remove fence's question; two displays of different scale; the light
theme's labels over a light card.
