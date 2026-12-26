# Top processes

The module `topProcesses` ([S-6911]): the busiest processes, by processor or by memory. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections and what the lists share (the item bases
[S-18640]..[S-18645], the item list [S-16940]..[S-16955], the message base [S-18670]..[S-18675], the system hub
[S-2500]..[S-2513]); the process rules are the SDK's `ProcessTable` with their root tags ([S-2410] the snapshot,
[S-2411] the ranking, [S-2413] grouping, [S-2414] the share, [S-2433] the icons, [S-2437] End task).

Owning files: everything in this folder: `TopProcessesModule.cs` (descriptor, view factory, menu
lines, JSON context), `TopProcessesConfig.cs` (the item list's config, the ranking, the grouping, what it asks the
hub), `TopProcessesRules.cs` (the read as items, the list's state, which items End task; pure),
`TopProcessesView.cs` (the items over `ItemList`, each with its program's icon through the host's `AppIconSource`
and `ProcessPaths`; End task), `TopProcessesView.Links.cs` (its view links), `TopProcessesMenu.cs` (its
properties menu), `Preview/` (its render states, Debug), `Localization/Locales/` (its own `TopProcessesStr`, 40
languages). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-9700]** Top processes as a module: it reads the hub's process snapshot
  (`SystemSource.Processes`) with the whole its phrase says ([S-22183]) and charts nothing; it ranks by processor, shows seven items on a new card and groups a
  program's processes into one item by default, and a clone keeps every setting. Its options are on the
  properties menu ([S-3719]), no settings page: Rank by and Group by app, then
  the Layout tab's ([S-19974]).
- **[S-9701]** **On the item base, in its styles** (owner, 2026-12-11, WR-57: "the top processes dont have our
  standardized looks yet. they just have a density selector which does not do anything. they should also have the
  different styles as well. possibly not even a density selector"): its config is an item list as the other system
  lists' (`networkAdapters`, `drives`), its layout every list's ([S-19974]), the parts hidden and ordered.
  Its sizing is the item list's (`ItemLayout.Sizing`), every process in the list and the ones past the card scrolling inside it ([S-14810]). Its tiles'
  value is one size per kind (WR-51): the widest whole percentage by processor, the widest size by memory.
- **[S-19974]** **On the shared list layout** (owner, 2026-12-22, WR-122, WR-124; root [S-19925]..[S-19929]):
  `TopProcessesConfig` is an `IItemListLayout`. Its Layout tab: List type (List, Horizontal list, Grid, Table), then a
  List's Density (Compact or Dense, Dense on a new one: [S-22180]) and Each item shows, a Horizontal list's and a Grid's Item
  style and Item size, a table's Columns and Column titles. The Density is WR-122's, the later word than WR-57's "possibly
  not even a density selector", and it stands under a List, where it changes the row, alone. In the icon cells the ranked
  figure stands under the name (`IListIcons.ShowsValue`, root [S-19941]). No Rows: the list holds every process that does something ([S-22182]), heaviest
  first, and its card decides how many are seen, a new one seven in a Table and a List, five else. Tests `TopProcessesTests.S9701_`, `.S19974_`, `TopProcessesMenuTests.S9701_`.
- **[S-24472]** **A new one is a table** (owner, 2026-12-26: "the top processes as a default should be shown as table"), 320 wide with its titles and seven
  programs, and the Style line offers the table first ([S-6001]). A style is always written to the state file, so one that is a list stays a list. Tests `TopProcessesTests.S24472_`.
- **[S-9702]** **A process as an item** (`TopProcessesRules.Items`): its id the row key
  (`ProcessTable.RowKey`); its lead its program's own icon (`ItemLead.Key` the executable's path, the view drawing it
  through `AppIconLead`, [S-2433]), the program glyph without one; its title its name; its end the figure it is ranked by, the other
  one under the name ([S-22180]). Grouped, an item is its app ([S-11932]); one item per process is none ([S-11965]).
- **[S-9703]** **Its states through the one rule** (`MessageRules`, WR-44, WR-54): Windows not listing the
  processes with no read shown is the problem message in place of the items ("Windows would not list the
  processes", in a small card "Could not load", then "Failed" ([S-22523]), with Retry, `TopProcessesRules.Unavailable`); with a read shown its items stay. Before the hub's first read the
  list stands empty, as the other system lists do. No "--" items of its own.
- **[S-2017]** A click on the card ([S-2000]) opens Task Manager (`CardOpen.TaskManager`, the system
  folder's `Taskmgr.exe`), a click on an item too; the module decides it (`TopProcessesModule.Opens`, the view's
  `IWidgetOpens`).

- **[S-9704]** End task (root [S-2437], issue 197): an item's right-click menu (or the Menu key on the item under the keyboard
  cursor) has End task, drawn as a destructive line, which ends what the item stands for (`TopProcessesView.Menu`
  over `ProcessTable.Members`): the program's every process when grouped, else that one process. A refused end (a
  system or elevated process) is a warning notice; the list reads again at once. Themia's own item, and an item
  whose processes have gone, have no menu of their own (`TopProcessesRules.Ends`; the card's opens).
- View links: grouped, an item is its program (one item per process is none, [S-11965]); the pointer or the
  keyboard cursor on it publishes the app pointed at, and an item stays, and the others step back, for the app pointed at in another widget, and lights for the app picked,
  never picking it ([S-11930], [S-11932]).

Render states (`--render states topProcesses`): `sample` (the sample PC's processes, `--machine sample`: the view has
no sample of its own), `unavailable` (the problem message), `focus` (the keyboard cursor on the second item).

Needs a manual pass: the widget on a live desktop (a busy program rising, sort by memory, grouping
off, a list of 50 scrolled; End task on a program of one and of several processes, grouped and not,
and on a system process for the notice).
- **[S-20413]** The list has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, "Top processes" its
  title until renamed, "Processes" where that does not fit whole. Rolled up it says all programs together ([S-22185]). The head's band is counted in every size. Tests `TopProcessesTests.S9701_`.
- **[S-20797]** **Its small forms name the busiest process** ([S-22184]): how many run is no news there either.
- **[S-22180]** **What an item says** (owner, 2026-12-23, WR-170..174; root [S-21591]..[S-21608]). Compact: name, "212 MB" | "6.1%". Dense:
  name | "6.1%" / "410 MB · 74 processes" (the count of a group of several, the first thing left out where there is no room). By memory the
  figures swap: name | "410 MB" / "3.2% CPU · 74 processes". The processor's share has a decimal under ten percent, where most programs stand; "23%" from there. No
  bar (four percent of a bar says nothing) and no Regular, which has nothing more to say: a stored Regular draws Dense and stays in the
  file. Every figure keeps the room of its widest; beside the memory a narrow item says the share alone ("3.2%"). A Compact list splits
  into columns from 760, where each still says both figures (`TopProcessesRules.Shape`). Tests `ProcessItemsTests.S9702_`, `ProcessFaceTests.S22180_`, `TopProcessesTests.S9701_`.
- **[S-22181]** **A table's columns**: Program, CPU, Memory, Processes; by memory Memory before CPU. One item per process has no count. A name gives way
  to the ranked figure, which a table never leaves out. No column title stands over the message that Windows would not list them. Tests
  `ProcessItemsTests.S22181_`.
- **[S-22182]** Ranked by processor only programs from 0.1 % on are listed, the busiest always; by memory every one. Tests
  `ProcessItemsTests.S22182_`.
- **[S-22183]** **The title bar's phrase** is the whole: "31% CPU", ranked by memory "17 of 32 GB" (`SystemSource.Cpu`,
  `SystemSource.Memory`, the one it needs); nothing until it is read. A narrow bar keeps the word, for a percentage alone does not say of what: "31% CPU"
  stands before the title's letters; by memory "17 GB". Tests `ProcessItemsTests.S22183_`.
- **[S-22184]** **In a card too small for its title bar and items** (`ProcessFace`; the shared small forms, [S-22110]): the heaviest program and the figure
  it is ranked by, in Dense the other figure under them; a larger card never says less of it ([S-22111]). No title bar says what the percentage is of, so the
  card does wherever there is room: "6.1% CPU" from 160 wide and in Dense's tile, else "CPU" under the figure (by memory "Memory" there in Compact and Table). The least card at a widget scale over 1 says the share in two digits or the glyph. Tests
  `ProcessFaceTests.S22184_`.
- **[S-22185]** **Rolled up the bar says all programs together**, one meaning at every width: "31% CPU", narrower "31%"; by memory "17 of 32 GB",
  "17 GB". Tests `ProcessItemsTests.S22185_`.
- **[S-22186]** **A render's processes are made up and nobody is asked about them**: a sample has no process id and says that it has no executable
  (`SampleRows`), for `ProcessApps` asks Windows for the program behind an id and would draw this PC's. Tests `ProcessItemsTests.S22186_`.
