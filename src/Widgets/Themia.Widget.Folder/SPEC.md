# Folder, Recent files, File query, Apps

A family ([S-6901]): the kinds that list files, one view over a source each ([S-20250]): `folder`,
`recentFiles`, `fileQuery` and `apps` (a section each at the end).

The kind `folder` ([S-6911]): a folder on this PC as a small Windows 11 file browser, in three kinds of list,
with Explorer's selection, keys, menus, file operations, clipboard and drag and drop. Original:
`widgets/office/folder` on `main` (SPEC S-01..S-67). Its tags are this file's alone; the root `SPEC.md`
holds what it shares and reads of the host, with their root tags: the search's extensions and the
columns' and counts' formatting ([S-1321], [S-1322], the SDK's `FileNames` and `FolderFormatting`),
the icons, thumbnails, type names and cloud states ([S-1324], [S-5175], the host's `FileIcons` behind
`IWidgetHost.FileIcons`, the SDK's `CloudBadges`), the git badge ([S-1325], `IWidgetHost.Folders`), the
clipboard chords and selection keys ([S-1327]), the file clipboard ([S-1329], `IWidgetHost.FileClipboard`),
the shell's operations ([S-1330], [S-1331], `IWidgetHost.FileOps`), drops and virtual files ([S-1332],
`IWidgetDropTarget`, the SDK's `FileDrops`), the folder watch ([S-1333], `IWidgetHost.Folders`) and the
tests' rule ([S-1336]).

Owning files: everything in this folder: `FolderModule.cs` (descriptor, view factory, menu lines,
JSON context), `FileListConfig.cs` (every file list's settings: styles, sizes, sort, columns, parts, what may be done with
its files) and `FolderConfig.cs` (the folder's own), `FileListSource.cs` (where the files come from) with `FolderSource.cs`
(the listing, the watch and git through `IWidgetHost.Folders`, navigation) and `RecentSource.cs` (Recent Items through
`IWidgetHost.RecentFiles`), `RecentFilesModule.cs` and `RecentFilesConfig.cs`, `FileQuerySource.cs`, `FileQueryModule.cs` and
`FileQueryConfig.cs`, `AppsSource.cs`, `AppsModule.cs` and `AppsConfig.cs`, `FolderView.cs` (the one view) with
`.Render.cs` (the ladder, rows,
tiles, icons through `IWidgetHost.FileIcons`), `.Input.cs` (pointer, keys, selection, drag
out through `IWidgetHost.FileOps`), `.Drop.cs` (drops into a folder) and `.Commands.cs` (Explorer's menus through
`IWidgetHost.ExplorerMenus`, the file operations and clipboard through `IWidgetHost.FileOps` and
`IWidgetHost.FileClipboard`), its rules (`FolderColumns`, `FolderFilter`, `FolderGesture`, `FolderHistory`,
`FolderLayout`, `FolderMenu`, `FolderRules`, `FolderSelection`), `FileListMenu.cs` (the page's lines every file list has)
and `FolderPropertiesMenu.cs` (the folder's own: the folder through the SDK's `PickFolder`), `Preview/` (Debug renders: `--state
web|wallpapers`, Windows' own folders; `--render menu`'s folder menus through `IWidgetPreviewMenus`),
`Localization/Locales/` (its own `FolderStr`, 40 languages, its style names included). Tests:
`Tests/FolderBrowserTests.cs`, `FolderPressTests.cs`, `FolderMenuTests.cs`, `FolderPropertiesMenuTests.cs`, `FolderRulesTests.cs` (run
by `tests/Themia.Modules.Tests`); its config and rules under the root's tags are the module host's
`FolderKindsTests` and `FolderHostTests`.

- **[S-20250]** **One file list over a source** (owner, 2026-12-22: "recent files should be very similarly designed to folder,
  just showing a query of files."; "try to make them more similar, with maybe differnt base settings. i want this so it makes
  it easier for the user and also easier in terms of that it has the same look and feel for the whole application."). The
  view (`FolderView`), its layout, its settings (`FileListConfig`) and its page's lines (`FileListMenu`) are one for every
  kind that lists files; which files is its **source** (`FileListSource`), what may be done with them its config's
  `FileListUse`: **Place** (one folder: paste, drop, new items, ZIP, Up, the folder's own Explorer window, path and
  properties, dragging out moves), **Edit** (Cut, Rename, Delete), **Remove** (off the list). What a source cannot do is not
  offered (WR-136): its line, key, column and setting are not there, never greyed; a list that is no folder takes no drop at
  all. Every file list has: open, Open with, Open file location, Copy, Share, Copy as path, Properties, Windows' own menu,
  the selection and its keys, dragging out (a copy or a link where the list is no folder), the head's search, List type,
  Density, Item style and size, Columns, Column titles, extensions, Sort by, Always open with one click. The head and the body are laid by the
  head base's container (`HeadFrame`, root [S-20290]); rolled up, each shows the icons of its files in their order (root [S-20166]). Tests
  `FolderMenuTests.S20250_`.
- **[S-1320]** Settings (orig. S-14..S-24, S-58), one config for every style ([S-4121]): `Path` (empty = profile),
  `Columns` (ordered; default Cloud, Size, Modified, [S-22206]; `Repair` drops unknown/repeats loudly),
  `Navigation` Explorer/Navigate, `ClickMode` (`ItemClickMode`, default Double), `Sort`/`Descending`,
  `ShowHidden`, `ShowExtensions` (default off), `Style`, a Grid's `IconLayout` and `IconSize` ([S-19962]). `ShowDetail`/`MaxCount`, and since [S-4121] `View`, `StretchTiles`,
  `Filter` and `FoldersFirst`, are gone (no compatibility); so are `ItemSize` (rows of 24/28/32/40) and `TileSize`
  (tiles of 80/110/150) since the family's rows and cells decide their size ([S-6704], [S-6713]; group G6 2026-10-29).
- **[S-1323]** Layout (`FolderLayout.Plan`, on the family's blocks): over the items, as the config says
  ([S-11203]), under the head ([S-18820]), the path as a row of 28 (tail first, clickable: the folders above in Body secondary, the shown one
  primary, 16 chevrons tertiary, 4 apart) and the details column titles (a Caption line and 8, as the kit's table,
  [S-7034]); no status footer ("24 items · 2 selected", retired [S-666]). List's rows are the one list item (root [S-21590]) in the
  list's Density, Compact by default, saying what [S-22200] says; the date only where its part Date modified shows ([S-19017]). Details' rows are the item base's table row, one line of 30
  (root [S-16976], `ItemView` in Table): the file's own 16 icon as the lead, the name primary as its title, the chosen columns that stand its cells
  ([S-22206]), the titles over the same columns. No row of the widget's own. The Grid's are desktop icon cells
  ([S-19962]): the icon (or the picture's thumbnail) at the folder's item size, its name by its item style (the whole name on
  selection, [S-6629]); each cell's box one size (60 × 90 in a new Grid) from the card's left edge, touching; the entries run into lines, so only the whole columns the
  width holds, the room past the last (less than a cell) left at the right edge ([S-16438], owner 2026-11-23: "Fixed size,
  gap at right"; never a column cut on every line), the lines from the items' top to the card's foot, the last in sight
  cut by it ([S-14816]); the rest scrolls under the fade.
  Over 1000 items: the first 1000 and a "N more in Explorer…" row (one Caption line of 30, secondary, where the names start; lit under the pointer). Retired with group G6: the list's unlabelled Size and Type columns (Details is the table), XL's one-size-up
  tiles and the tiles' two- and three-line names.
- **[S-11203]** Converted to the sizing ([S-2438]), not split: a file browser keeps a **free size**, 220..800
  wide and 160..640 high (`FolderLayout.Sizing`; the list and the table step by a row of whole cells, [S-14102]), and is the one kind where more room shows more of the user's
  own entries, as a window does (more rows, more columns of cells; the rest scrolls). What stood or fell with
  the box is a setting on the Layout tab, each on or off: **Path** (its part `path`, off) and in List **Date modified** (its part `date`, on; the other
  kinds do not offer it), both in the Details card over it ([S-19017]), and in Details **Column
  titles** (on). Each style states its own natural size and least: the
  list and the grid 300 wide (a grid of wider cells its one cell at least), Details as wide as the insets, the 16
  lead, a name of 160 and every chosen column with its 12 need in whole cells, 300 at least (410 for Cloud, Size, Modified); a new
  one's height what stands over the items (`FolderLayout.OverOf`, whole cells) and the whole items at their pitch
  (`FolderLayout.ItemPitch`: a row of 30, a Regular row of 60, a new Grid's cell of 90) nearest 280 (the list 270,
  the grid 300); its least height what stands over the items and one item. Every size of
  every style is whole grid cells (WR-6: "incrementable in steps of one"; the audit of 2026-12-09 found 300 × 276 and
  492 × 100). What a
  small card leaves out is [S-20842] and [S-20843]; the path at Expanded × Expanded, the columns that fit, the 48 cells and the list's date
  from 180 are gone (`FolderColumns.Fit` with them).
- **[S-20842]** **A small folder, recent files or file query** (`FolderForms`, root [S-20840]), the richest first: everything the config
  stands over the files, and the files; without the column titles; without the path too. A band comes in only where two whole rows (two
  cells) stand under it, one band at a time, so a card made taller never shows fewer files. Under the size a list stands in: [S-22210]; a
  Grid without room for a named cell: [S-22212]. Rows and cells keep their size at every one. Tests `FolderFormsTests.S20842_`.
- **[S-22210]** **Under a list's size** the lists' one small face stands (`ListFaces`), over this list's words (`FileFaces`), through the frame (`HeadFrame.SmallFace`): the
  first file and the names after it, no count over them. Its first file is the list's first in the list's own order, with its picture and
  what the list says of it in its item size, a folder's without the size, for which the narrowest list has no room. Tests `FileFacesTests.S22210_`.
- **[S-22212]** **A Grid begins where a whole cell with its name fits** (`FolderForms.IsSmall`): the title bar and one Small cell, 120 high with the
  name under the icon. In a smaller card the small face stands ([S-22210]), laid as high as the most a list's size leaves it and in the card's
  middle (`FolderForms.FaceTall`), so 300 × 100 names the first file as 240 × 80 does. Item style "Icon only" is the exception: its icons stand
  from a list's size on, and a rename opens its box beside the icon. The height is counted in whole cells: divided and multiplied back it
  stayed the same on some displays' grids, and Themia stood still for good (2026-12-25). Tests `FileFacesTests.S22212_`.
- **[S-20843]** **Columns leave a narrow table** in one order, the least first (`FolderColumns.Matters`): cloud, git, type (the
  icon says it), size, folder, date modified; the name stays. The user's own choice of columns is untouched. A List's own parts leave by the
  one list item's rules. Tests `FolderFormsTests.S20843_`.
- **[S-20857]** **Items too large for a small card are drawn smaller** (`FolderForms.Stands`; a Grid): where no two whole cells of the folder's
  own item size stand under the title bar, they are Medium ones, else Small ones, before the small face stands ([S-22212]). The setting
  is untouched. Tests `FolderFormsTests.S20857_`.
- **[S-20851]** **A Transparent file list keeps its cells in the card**: only rows run their inset past its edges, so their words line up with the
  card's; a Grid's cells have no such inset and stay inside, the first on the edge.
- **[S-14102]** **The folder's rows reach its foot** ([S-14500]): in the list and the table the path and
  the titles are bands of whole cells under the head (`FolderLayout.CrumbBand`, `HeaderBand`,
  `Over`), the rows run from right under them to the card's foot edge, as many as the room holds at their optimal,
  stretched to fill it, and the card takes every grid cell (how many show is the box's, as a window's). The grid's cells keep
  their inset. Tests the folder's `S14102_`.
- **[S-6411]** The rightmost column ends at the row's right inset, the same as the head's search icon, at
  every width and in every style (user report 2026-10-16: from 400 DIPs the list put Size last, blank for
  every folder, so the dates stopped a column short of the edge). The list has one value, the date modified,
  end-aligned as every item's end; in Details the last column, whatever it is, is drawn from the right
  of its slot, its title included (`FolderColumns.AlignsRight(column, last)`). The Grid's cells keep their size ([S-1323]).
- **[S-1326]** The head's parts ([S-6710], [S-18820], `FolderLayout.Header`): after the folder's name at most two 24 buttons —
  Back and Up in navigate mode (the disabled role when they cannot go), else Sort (none in Details, whose column titles
  sort) — the git badge as its informing label (List and Details) and the busy ring, folded by the tool line's rule, then
  the search icon, always there. Forward and Home (navigate mode, where they can act) are on the card menu ([S-1335]).
  Navigate mode keeps a 50-deep history restoring each place's scroll offset; Backspace and mouse X1/X2 go back/forward;
  a `.lnk` to a folder opens inside the widget. Explorer mode opens folders in Explorer.
- **[S-18820]** **The folder's head** (owner, 2026-12-17, WR-108: "same with search for fences and folder portals"): the
  head base on the card's top edge (root [S-18800], `HeadFrame`), counted in the sizing (`FolderLayout.Over`: its band and what
  the config stands under it, [S-18801]); its title the folder on screen in Body Strong (its name, never renamed there: a
  folder's name is the file system's), the parts of [S-1326] after it, the search icon at its end. The icon turns the head
  into the search (root [S-18803]): the items filter as the words are typed in (`FolderFilter`), Enter or Down opens the first
  shown ([S-13606]), nothing found says so in the state row ([S-15779]); Escape, the icon again, or the box left empty closes
  it; a new place closes it too. It is the folder's one search: the **Search box** part, the field over the items, the tool
  line's Search button and the card menu's Search are gone. Renders `--state search`, `searching`, `searchClosed`. Tests
  `FolderBrowserTests.S1326_S18820_`, `FolderPropertiesMenuTests.S11203_S19017_S18820_`.
- **[S-1993]** Type-ahead ([S-1980]) over the shown names: the match is selected alone and focused,
  realised if it is past the built rows, and scrolled into view. Not while renaming.
- **[S-1328]** Press -> click | drag is the pure `FolderGesture` (orig. `gesture.ts`, S-65/#58): 5 DIP dead
  zone, every exit resets, each press wipes prior state, a generation token cancels a drag whose press is gone. The
  drag out is XAML's own, started inside the pointer handler from the pressed row or tile (`ItemDrag.StartAsync`,
  [S-1332]: a drag loop posted after the handler never saw the mouse until the button was let go), its paths offered as
  storage items when a target asks. The folder draws no rubber band ([S-6412]).
- **[S-6412]** Where a press lands (`FolderPress`, `FolderGesture.Classify`), as Explorer's full-row Details view: only an
  item's icon and name carry the item (click selects, drag carries it out, [S-1332]); a click on the rest of a row or
  tile selects that item (never opens), on the background it clears. **The folder draws no rubber band of its own**
  (user decision 2026-11-13): since the surface is the whole desktop, the one band is the desktop's ([S-5544]), which
  selects desktop items; a drag from the folder's empty space does nothing. Several files are selected with Ctrl, Shift
  and the keys ([S-6620], [S-6623]). The content is at least the viewport tall, so the empty space under a short
  listing takes the click and the background menu.
- [S-6413], [S-6414], [S-6415] *(Retired with the folder's band, 2026-11-13: how it combined, what it covered, its edge scroll.)*
- **[S-6416]** The item menu is Windows 11 File Explorer's (user report 2026-10-16: it did not look like it), its
  commands per selection from `FolderMenu.Item`, which is the SDK's one file menu rule (`FileMenu.Item`, tested; the desktop icons'
  menu is the same rule on the desktop, [S-5582]), each line's icon, words and key from the SDK's one builder (`FileMenuEntries`,
  the desktop's too: the widget only says what each command does here), drawn by `ItemMenu` ([S-1740]). Icon row: Cut, Copy,
  Paste (a single folder, the paste target; greyed with nothing to paste), Rename (greyed for several, root [S-23695]), Share (files only, the
  shell's `Windows.ModernShare`), Delete. List: Open (a file's glyph, an open folder's), Open with > (one file: the apps
  `SHAssocEnumHandlers` recommends, at most 8, with their icons when the icon is an exe on disk, then Choose another app),
  Open in new window (one folder, navigate mode: Explorer), Open file location (the item in Explorer; one shortcut's target, as
  Explorer's line on a shortcut), Pin to Quick access (folders, shell
  verb `pintohome`), Pin to Start (one folder, exe or shortcut, `pintostartscreen`, Explorer's own picture), Compress to ZIP file, Copy as path
  (quoted), Properties (Explorer's wrench); the cloud pins (a cloud item selected); Show more options. A shell verb the
  shell does not offer here (an already pinned folder) says so at the widget. The row's tooltips are the plain command
  ("Cut (Ctrl+X)"), as Explorer's, whatever the count selected. Not ported, as not Explorer's built-ins:
  Open in Terminal, Open in new tab; app-added lines live under Show more options.
- **[S-6417]** Keys beside the lines are Explorer's, and only keys the widget answers through the lease ([S-1327]):
  Enter, Ctrl+X/C/V/A, F2, Delete, Ctrl+Shift+C on Copy as path (the selection's quoted paths), Alt+Enter on Properties
  (the selection's, or the shown folder's with nothing selected, so the background menu's Properties shows it too; its Copy as
  path shows no key, Ctrl+Shift+C copying nothing with nothing selected), and Shift+F10 on Show more options, which opens the
  shell's full menu as in Explorer (the Menu key opens ours). Written by [S-1753] (user report 2026-10-16: the
  shortcut naming did not match Explorer's).
- **[S-6418]** Background menu (`FolderMenu.Background`): Paste, Refresh and the widget's Settings in the bar (root [S-23693]);
  Select all, Up (navigate mode); New >; Open in Explorer, Copy as path, Properties; Show more options (a real folder's). No View or
  Sort submenus, though Explorer has them: how a widget looks is its settings' ([S-1746]).
- **[S-6419]** Compress to ZIP file (`ZipFiles`, `System.IO.Compression`, off the UI thread): one new ZIP beside the
  items, folders with all they hold (hidden files too; directory links not followed), named after the item the menu was
  opened on without its extension, made unique ("a (2).zip", `FolderMenu.ZipName`), then renamed in place as Explorer
  does. A failure removes the half-written ZIP (its own output, nothing of the user's) and says so at the widget.
- **[S-1334]** Every rowless state says which it is in the Status row at the top of the content ([S-6714]): the
  folder's glyph for loading, an empty folder and "Nothing here matches" under a filter; the warning for a folder
  that cannot be read (missing, denied, not a path). A list without a file says its source's own reason (`FileListSource.Message`,
  one rule for every kind, [S-20250]): "This folder is empty" of a folder, "Nothing opened recently" of the recent files,
  "No file matches" of a query. Tests `FileListMessageTests.S1334_`.
- **[S-1335]** Card menu: in navigate mode Forward (when there is one) and Home (away from the widget's
  folder), the head having room for two buttons only ([S-1326]; its search icon is always there, [S-18820]); then Open in Explorer, Refresh. The views, the
  columns, hidden items and file extensions are settings only ([S-1746]).
- **[S-1338]** Sort by name is Explorer's order (`FolderRules.CompareNatural`, issue 194): a run of digits
  compares by its value, so "Week 2" comes before "Week 10", and the rest ignores case; names that still tie
  ("7" and "007", "README" and "readme") get one fixed ordinal order. Folders stay first, and the name is the
  tie-break of the date and size sorts too.
- **[S-24870]** **Sort by has Date created** (issue 211): Name, Date modified, Date created, Size, for a Folder and a file search, folders
  first and the name breaking ties as ever; a List sorted by it says that date in place of the date modified. Recent files has none: Windows'
  list knows only when a file was opened. Tests `FolderRulesTests.S24870_`, `FolderPropertiesMenuTests.S24870_`.
- **[S-4121]** Each style shows only what it draws (user decision 2026-10-12;
  `FolderConfig.ShownSettings`, [S-6070]), and the config holds the union, a style ignoring the rest (`Extensions`,
  `DetailColumns` read a neutral value where the style draws none). Every
  kind: the folder, Open files with (double / single click), Open folders (Explorer / inside the
  widget), Show hidden items. List: file extensions, Sort by + Reverse. Table: columns, file extensions; no sort
  row (its column titles sort, saved). Grid: file extensions, Sort by + Reverse; with icons alone no
  extensions (it draws no names; a rename there edits the stem). Over these stand the kind's own lines, every list's ([S-19961]). Picking
  another style builds the menu again ([S-6071]); these lines stand on the Layout tab ([S-1337]), Sort by on Content ([S-20218]). Retired for every style: the stored keyword filter (the
  head's search covers it), Folders first (always on), Stretch tiles (tiles keep their height), and with group G6 the
  Row size and the Tile size (the family's rows and cells, [S-1320]).
- **[S-19017]** **The folder:** not on the item base (its own `FolderPart`), so its path row and the list's date modified
  join its parts: `FolderPart.Path` (left out on a new card) and `FolderPart.Date` (shown; offered by the List style
  alone, the table's Modified being a column), both in the Details card. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-1337]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under Style what the style draws ([S-4121]): Details columns (a submenu of switches), Show
  file extensions. On Content **Folder** (one row, root [S-20374]:
  checked by `FolderPath` as it is typed and refused with the reason, never repaired; empty means the user folder) and **Show hidden items**, then **Sort by** (Name / Date
  modified / Date created / Size) and **Reverse order** ([S-20377]); behind a divider **Always open with one click** and **Open folders** (In Explorer / Inside the widget).
  (Tests `FolderPropertiesMenuTests`.)
- **[S-4122]** Debug renders: `--render widget Folder <out> --style list|details|grid --state sample|pictures`
  lists the sample day's folders (`sample`, `pictures`, …; root [S-2056]), written under the temp folder; its menu's
  lines are drawn by `--render editbar` (`props-*-folder-*.png`).
- **[S-20480]** **A picture of the widget lists the sample's folders alone** (`FileListSource.Preview`, from the host): the gallery, a
  render or a preview never reads, watches or names a folder of this PC. A path that is not one of the sample's own
  (`SampleFiles.Holds`) is an empty list, an empty setting is the sample day's user folder. Before, a Folder read the profile
  folder until its sample came, and a render without a sample drew it. Tests `FolderRulesTests.S20480_`, `SampleDayTests.S20480_`.
- **[S-4123]** One kind, **Folder** (`Folder`, 17, `FolderConfig`, `folder`, 300×280, glyph E8B7), with
  three kinds of list as its styles ([S-6000], [S-19961]; `FolderStyle`, stored as `"style"`, menu order): **List** (the
  default), **Table** (stored `details`, its name until 2026-12-22) and **Grid**. The **Icons** style is a Grid whose item style is
  Icon only since then; a stored `icons` is an unknown name and becomes a List at load, said ([S-6004]; no migration).
  One view (`FolderView`) reads the style from its config: a change re-lays and re-draws what is in
  hand, the listing, selection and history kept. Folder details, Folder grid and Folder icons were
  kinds of their own (114..116); a state file holding one drops that widget at load ([S-1050]).
  Their names still find the folder in search ([S-943]).
- **[S-19961]** **Its Layout tab is every list's** (owner, 2026-12-22: "now go ahead and apply this to all the other list widgets as
  well"; `IListLayout`, `ListLayoutLines`): List type (List, Table, Grid, in every list's words and glyphs), under it the kind's
  lines: a List's Density, a Table's Column titles, a Grid's Item style and Item size; then the folder's own: its Details card,
  a Table's columns, Show file extensions. No Horizontal list: its scroll, realising and keys walk down only.
  Tests `FolderPropertiesMenuTests.S11203_S19017_S18820_S19961_`.
- **[S-20218]** **Sort by stands on the Content tab**, after the folder and what of it is listed, as in every list that sorts (the
  fence, tasks, meetings, notifications; owner, 2026-12-22: "try to make them more similar"); it stood on Layout alone here. No
  line on it for a Table, whose column titles sort. Tests `FolderPropertiesMenuTests.S1337_S20218_`.
- **[S-20377]** **Reverse order is a switch of its own** under Sort by, on every file list; Sort by is a plain choice again (WR-131: a choice
  is a choice). Tests `FolderPropertiesMenuTests.S1337_S20377_`.
- **[S-19962]** **A Grid's cells are desktop icon cells** (`FolderLayout.Look`, `DesktopCell`, `DesktopCellLayout`) at the folder's
  own item style (`IconLayout`: the name below, beside, or none) and item size (`IconSize`: 32, 48, 96; **Small** in a new
  folder, the 32 its icons had), never the desktop's. Two name lines, where the Grid had one in a cell 80 × 70: a new Grid's
  is 60 × 90, icons alone 50 × 50 as before. An unknown stored size is Small again. Tests `FolderBrowserTests.S19962_`,
  `FolderPropertiesMenuTests.S19962_`.
- **[S-2031]** A click on the card ([S-2000]) opens the folder it shows now (where it navigated to,
  else its own) in File Explorer (`FolderModule.Opens`). The file area is the widget's own: a click
  there selects, starts a band or clears the selection and never reaches the card ([S-2004]), so the
  click that opens is on the head (the folder's name).
- **[S-11608]** A folder's path may name the environment's variables (`%USERPROFILE%\Documents`, as the
  My files group names the user's own Documents, [S-11209]): they are read as they stand when the path is
  resolved, and the result is checked as any path (`FolderPath.Resolve(…, expand)`); a variable the
  environment lacks stays as written and is refused as not rooted, never guessed. The stored value
  keeps the variable. Tests `FolderPathTests.S11608_`.

Not ported: a double-click that opens Explorer (orig. S-07; a single click on the head does,
[S-2031], and "Open in Explorer" is in the card menu); image-item inline toggles (orig. S-29).
- View links: each entry (a row or a cell, every style) is its file; the pointer or the keyboard cursor on it
  publishes the file pointed at, and an entry pointed at in another widget stays while the others step back ([S-11945], [S-11948]).
- View links: a folder at a drive's root is that drive: pointing at the head or the path crumb publishes it; a folder under the root is no
  drive ([S-11950], [S-11954], [S-11965]).

Needs a live pass: a real folder (navigation, double-click and Enter opening, rename,
New, Delete to the Recycle Bin), drag in and out with Explorer and Outlook, the Explorer menu's
two-tone icons and Show more options, the clipboard both ways with Explorer, a ZIP, OneDrive pin
states, edit mode leaving it inert, multi-monitor and mixed DPI.
- **[S-12451]** **The list reaches the foot's inset** ([S-12807]): the List and Details rows are the whole
  rows of 28 that fit the items' room, grown until they touch and fill it from the items' top to the foot's inset
  (`FolderLayout.Reach`); the Grid's cells keep their size and the inset their marks stand in.
  Tests `FolderPitchTests.S12451_`.
- **[S-15777]** **Scrolled into sight on whole lines** (docs/WIDGET-RULES.md WR-4: "the last item will be cutoff"): the
  keys' cursor, a type-ahead and a rename bring an item into sight by the least scroll that shows its line whole on a whole
  line (`FolderRules.ScrollTo`), so the first line in sight stands whole under the head and only the last is cut by
  the card's foot; before, the platform's bring-into-view left the first row cut at the top (the `fullname` render).
  Tests `FolderRulesTests.S15777_`.
- **[S-15778]** **The item under the pointer lights in a render too, and the rename box draws its words' face**
  (WR-13, WR-12): every item registers its hover for the renders' `--hover`/`--pressed` (`PointerPreview`); the
  one inline box (`InlineBox`, every widget's) draws the words' face as DirectWrite draws it (Segoe UI Variable at the
  optical size its size takes, `InkMeter.FaceOf`): the platform's box drew the variable font's default instance, 2.7
  DIP wider over "Northwind". The `renaming` render opens the box in every card without the keys (one box holds the
  focus at a time; the focus moving on closed the others' boxes).
- **[S-15779]** **A folder with nothing to show keeps its rows** (WR-10): the state (empty, no matches, missing,
  unreadable, loading) is said inside the list's first row (`KitStatePanel`, root [S-16959]: the folder's glyph, in
  the caution role for a problem), the list's rows kept "--" after it at their one size; renders `empty` (an empty folder)
  and `missing` (a folder that is not there).
- **[S-15790]** **A folder's least is one row** (WR-14: "a list's least is one item"): the least height is what stands over
  the items in whole cells (the head, 30; a path, column titles) and one row of them, or
  one line of cells (`FolderLayout.LeastHeight`: 60 for a new list), no longer 160. Tests `FolderBrowserTests.S11203_`.
- **[S-24305]** **A folder is drawn again only for what its list shows, and only for somebody to see.** Windows writes hidden files in
  the user's own folder, the one a new folder widget lists, all day long, and each write built every row again. A change to a hidden
  file is none where hidden files are not listed (`FolderRules.SameContent`), and what changes while the display is covered or nobody is
  at the PC ([S-23906], [S-23908]) is drawn once when it is in sight again (`Ticker.Guard`).

## What the lists say

- **[S-22200]** **A file as the one list item** (`FileItems`, root [S-21590]). A folder's: Compact the name and when it was changed (its size from 400
  wide); Dense the size or the item count under the name, "Online only" at that line's end; Regular the name, the size and the date under it, beside
  the larger picture. Under 160 wide, where an item has no end, the date stands in the size's place. Files from several folders (recent files, a query): Compact the name and its age (its folder from 400); Dense the folder under the name (its path
  from 400) and the size; Regular the path, then the size and the clock time. A folder says "14 items", "Empty" or "999+ items", counted off the
  UI thread and written in when it comes: its line is held, so nothing moves. The first item stands at 600 where the list is the last opened first.
  Columns stand from 600, but each 400 wide where an item says more from there (`FileItems.Columns`): no item says less for a second column.
- **[S-22201]** **A path** is the last three folders below what the list looks in ("Documents › Onboarding"; `FilePaths`): below the user's own
  folder in recent files, below the folder over each it looks in in a query. A drive is named where nothing is left out.
- **[S-22202]** **An age** is the lists' own ("18m", "3h", "Dec 14"; `FileTimes`), in recent files and a query; a folder says the time of today and
  the date before it. Which parts of an item stand goes by the widest age, date and size there can be, never by one file's.
- **[S-22203]** **A query's title** (`QueryTitle`): the kind of file where it looks for one ending ("PowerPoint files", ".blend files"), else the
  patterns as typed; its own label until it is set up.
- **[S-22204]** **The title bar's phrase** (`FilePhrases`): a folder's "7 changed today", none on a day without a change and none in a bar too
  narrow for the words ([S-22488]: a "7" alone reads as its files), the git badge in its place where that shows; a query's "8 in 3 folders", "8+" at its bound; recent files none. None while the list is read or has nothing.
- **[S-22205]** **Ages go on** (`FileListSource.Aged`): on the source's own tick the rows whose words read otherwise are written again, with the phrase;
  nothing is built, moved or loaded, and never while a name is being edited.
- **[S-22206]** **The table's columns** (`FolderColumns.Lay` over `ItemTable`): each as wide as its title and the widest it can ever say, whole or not there,
  the last at the right edge, whatever files are listed (root [S-24470]); a type's or a folder's longer name is cut. Git has no room in a folder of no repository;
  the cloud's marks have 16 and no title. The item count is the Size
  column's for a folder, no column of its own; Folder says the path from 560 wide where it fits. Tests `FolderFormsTests.S22206_`.
- **[S-22207]** **A picture file leads with its picture** in a List too: a square cut from the middle with round corners. A file online only is never
  downloaded for it.
- **[S-22208]** **A list that is read** shows its title bar alone for a second, then "Loading", the same word for
  every kind. One that failed says what did in one plain sentence ("Could not read that folder", "Windows' recent items could not be read",
  "The search failed"), never where the log is, and offers Retry, which reads it again (`FileMessages.Way`). No message ends in a full stop. One
  without files says why, in a small card in a word ("Empty", "Nothing", "Missing", "Failed"; `FileMessages`); a folder that is not there offers
  to choose another: its settings open at the folder's line ([S-22211]). Tests `FileQueryListTests.S22208_`, `FileItemsTests.S22208_`,
  `FileListMessageTests.S22208_`.

## Recent files

The kind `recentFiles`: the files opened last, as Windows lists them in Recent Items. The root `SPEC.md` holds what it reads
of the host: the Recent Items source and its rules ([S-4841], the host's `RecentItems` behind `IWidgetHost.RecentFiles`, the
SDK's `RecentFileRules`) and the live list ([S-4843]). Tests `Tests/RecentFilesListTests.cs`, `RecentFilesOpenTests.cs`; its
config beside Next meeting's is the module host's `DeskInfoHostTests`.

- **[S-4840]** `RecentFiles` (126): the files opened last, as Windows lists them, at most 40.
- **[S-20252]** **The Folder's design over that list** (owner, 2026-12-22: "recent files as well, recent files should be very
  similarly designed to folder, just showing a query of files."; [S-20250]): the head with its name and the search, the three
  kinds of list, every setting of the Folder's Layout tab, the Folder's sizes, items, selection and menus. Its base settings
  are its own: a List in the **Dense** row (its density since [S-17470], so a placed one keeps its rows), the name over the
  folder it is in, when it was opened at the end (its part **Date opened**), the last opened first; the
  table's columns Folder, Size and Opened (Type and Cloud offered; no Git and no Items, which are one folder's). Sort by
  offers Date opened in the place of Date modified. Its Content tab says whose list it is and holds Always open with one click; it has no
  count (WR-124: its size decides how many are seen). It replaces the kit list it was ([S-4842], [S-4844], [S-4845],
  [S-11200], [S-20011] retired): what changes on a placed one is the head over its rows, the Folder's selection and menus, and
  what its items say ([S-22200]). A stored one holds its density alone; the rest is new. Tests
  `RecentFilesListTests.S20252_`.
- **[S-20253]** **Remove from list** (the item menu after Open file location, and the Delete key): deletes the file's Recent
  Items shortcut as Explorer's "Remove from Recent" does; the file is never touched from here, so Cut, Rename and Delete are
  greyed in the bar, and nothing outside the Recent Items folder is ever deleted. Opening one that is gone reads the list again.
  Nothing opened, or the folder unread, is the head's message base, as a folder's. A debug render and the gallery never read
  the user's list. Tests `FolderMenuTests.S20253_`.
- **[S-2033]** A click on the card ([S-2000]) opens File Explorer at Windows' Recent items (`shell:Recent`); a click on a
  file is the file's; the module decides it (`RecentFilesModule.Opens`).
- View links: an item is its file, as a folder's ([S-11945], [S-11948]); the list is no drive.

Needs a live pass: opening files from Explorer and Office (the list updating), Remove from list (and Explorer's Home
agreeing), a file on a disconnected share.

## File query

The kind `fileQuery` (`Themia.Core.Model.FileQueryConfig`), experimental (root [S-20280]). The root `SPEC.md` holds the query and
how the host searches (FILE-QUERY, [S-20260]..[S-20264]). Tests `Tests/FileQueryListTests.cs`.

- **[S-20265]** The files whose names match, in the folders the user chose (owner, 2026-12-22: "add a widget with which you can
  show a query of files. like all pptx files for example. mark this as experimental."): the file list ([S-20250]) over that
  search, with Recent files' base settings (a List in the Dense row, the name over its folder, the last changed first,
  the columns Folder, Size and Modified). Its head is titled with what it looks for ([S-22203]), as a folder's with its name. The files are the user's own: Cut, Copy, Rename and Delete as in a folder; no place to drop, paste or make
  anything in. A click on the card opens the folder it looks in, where that is one. A file is its view link, as a folder's.
- **[S-24246]** **While it searches** (owner, 2026-12-26: "for the file query widget it should show the loading progress as well because it can
  take quite a while for it to finish loading") the files are listed as they are found, in the list's order (root [S-24243]), a ring turns in the
  title bar and its phrase is "42 so far, 1,204 folders searched"; the last row says "Searching…". Until the first file is found the first
  row says "1,204 folders searched" over the rows of a search (root [S-24101]). Never a percentage. A later search leaves the list as it is,
  the ring alone turning. Tests `FileQueryListTests.S24246_`; states `searching`, `found`.
- **[S-20266]** Until it has a folder and a pattern it waits for setup on the message base: what is missing in its sentence, and
  Set up opens the first of the two rows that is.
- **[S-20267]** Its Content tab: **Look in**, the folders as the menu's list (Add a folder with Windows' picker,
  each folder's path in its row, root [S-20374], at most 12, their names at the line's end; no order); **Include subfolders**, on in a new one; **Files**, the patterns
  in a box ("*.pptx; *.pdf"), refused with its reason under it ([S-20260]); **Show hidden items**; **Sort by** ([S-20218]); Always open with one click. The order is
  every file list's line, on Content. A stored folder that is no full path, or stands twice, is dropped and said in the log by
  number; a stored pattern that cannot match stays for its row to explain.
- **[S-20268]** What the list lacks is said in its last row, one Caption line: "The search reached its limit: there may be more" for a search that
  reached its bound ([S-20262]; the count then has a plus), "Projects was not found" for a folder that is not there ("2 folders not found" for
  several), both in one row, the bounds in its tooltip. None of the folders there: the message base, "The folder Projects was not found", with
  Choose a folder, as a folder's own ([S-22211]). Folders
  Windows refuses are not said (every drive has some); none that could be read is the message base's. A folder's name is never logged.
- **[S-20269]** `--state sample` is every .pptx of the sample day, in three of Robin's folders; `empty`, `capped`, `missing` (its one folder), `some` (one of its
  folders), `searching`, `found`, `loading`, `failed`. A
  debug render and the gallery search nothing. Its page: `--render editbar <dir> --only select --case file-query`,
  `setup-file-query`.

Needs a live pass: a large tree (a whole drive: the time, the limit said), a network folder and one that goes away and returns,
OneDrive folders with online-only files (none is downloaded), files arriving while it is on screen.

## Apps

The kind `apps` (`Themia.Core.Model.AppsConfig`), Themia 1's Apps. The host reads the apps (`IWidgetHost`'s `IInstalledApps`, root [S-24893]). Tests `Tests/AppsTests.cs`.

- **[S-24891]** Every app of this PC, the Start menu's and the Store's (owner, 2026-12-31: "implement and add the apps widget again where you can see all
  the windows apps."): the file list ([S-20250]) over them, by name, each with its own icon, as a Grid in a new one, else a List or Details. One click starts an app (Always open with one click is the user's, as in every
  file list). It is a list of shortcuts, not a folder: no cut, copy, rename, delete, drop or paste, so nothing done here removes an app. A Store app is started by its id and has no file: none of Explorer's menu (no Show more options either, and Shift+F10 opens its own menu), not dragged out.
- **[S-24892]** **Hide from list** in an app's menu takes it out of this widget; **Hidden apps** on the Content tab names them, each brought back by its row. The config holds what was hidden by its target and name
  (`HiddenApp`), so one that is uninstalled still has its name there. The app itself is never touched.
- `--state sample` is a set of apps every PC has; `empty`, `loading`. Its page: `--render editbar <dir> --only select --case apps`.

Needs a live pass: starting apps of both sorts, an app installed and removed while the widget is on screen, Hide from list and back.
