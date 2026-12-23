# Habit tracker

The module `habitTracker` ([S-6911]): one of the habit lists kept on this PC. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections and what the lists share, with their root tags:
the device-wide lists and `habits.json` ([S-1420], the host's `HabitPool` behind `IWidgetHost.Habits`
and, for the properties menu, `SettingsHost.Habits`), ticking ([S-1421]), the reset periods and their
keys ([S-1422]), the streak and best run ([S-1423], [S-1424]) and the history dots ([S-1426]); the
rules are the SDK's `HabitLists`, `HabitRules` and `HabitPeriods`, the file's store Core's
`HabitListStore`. The add footer is the SDK's `AddFooterRow` ([S-3850]), shared with the task list.

Owning files: everything in this folder: `HabitTrackerModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `HabitTrackerConfig.cs` (the list shown, its parts and
period), `HabitSpec.cs` (a habit as a kit item of the check look, its actions), `HabitTrackerView.cs` (the list through its
host on the kit's check look, [S-7074], [S-7037], as Tasks: the rows, the editors, the drag and the keys are the
kit's, the history dots the look's end part), `HabitLayout.cs` (the rows'
plan), `HabitSizing.cs` (its sizes), `HabitTrackerMenu.cs` (its properties-menu lines: its parts, the
lists and the period through the habit widgets' one `HabitMenuLines` (Sdk.WinUI, shared with the habit history), the data
folder through `SettingsHost.Launcher`), `Samples/` (the SDK's `SampleHabits` in the SDK's `MemoryHabitLists`), `Preview/`
(Debug renders: `--state sample|habits|few|empty`, over lists held in memory),
`Localization/Locales/` (its own `HabitTrackerStr`; the lists', the periods' and the empty states' words are the host's
`Localization/Locales/habits` area, both habit widgets'). The last weeks as a grid are the habit history's, a widget of
its own (`src/Widgets/Themia.Widget.HabitHistory`, WR-85). Tests:
`Tests/` (run by `tests/Themia.Modules.Tests`); its config and ladder under the root's rules are the
module host's `HabitHostTests` and `SettingRulesTests`.

- **[S-1425]** Habits are added, renamed, moved and deleted **in the widget** (original S-13/14/16/22/23):
  an "Add a habit" row at the foot (always shown for an empty list; Enter keeps it open for the
  next habit); rename by double-clicking the name, F2 or the row menu (Enter/leaving commits, Escape
  cancels, blank or unchanged commits nothing, the id and log never change); the row menu (shared
  `ItemMenu`) has Done/Not done, Rename, Delete (danger,
  no dialog). A habit is moved by dragging ([S-1621]) or with Alt+Shift+Up / Down on the focused row
  ([S-3802]); no menu has Move up / Move down.
  The properties menu holds no habit editor (original S-23).
- **[S-20439]** **The head** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc. should
  get the header"; root [S-18800], [S-20290]): "Habits" its title until the user renames it, without a search
  ("not all of the headers have to implement search"): a handful of habits needs none. At the foot it stands under the add
  row. A new card is 30 taller with it, 90 at least; a stored one keeps its box and shows a row less. Tests `HabitSizingTests.S20439_`, `S11530_`.
- **[S-20440]** **Rolled up, the head says how many habits are still to do** in the period the boxes show (`HabitSpec.Open`; "3 to do
  today"), as the task list says what is due and by its glyph (a tick before the number would read as done); all done says nothing, and so does a list that is gone. Tests
  `HabitSizingTests.S20440_`.
- **[S-1427]** A habit is the family's Row block ([S-6711], G6 2026-10-29): its check the lead
  ([S-1421]), the name primary, the history dots its inline meter ([S-1426]), the current run its
  value (Body, secondary), the rate ("Done 5 of the last 7 days", Caption secondary) and, with Show
  streaks, the best run ("Best run: 16 days") its second line where its Lines are two ([S-11531]; the
  size ladder that gave them by tier, and the third line, are retired). The rate
  and the best run are lines, never columns. No summary strip or line ("3 of 5 done today · 71%",
  bar) and no completion chart (user decision, concise widgets [S-666]; both retired; the "3/5" count went with the card header, [S-12481]); with no
  habit to draw the Status row at the top says why ([S-6714]): "Habits are not available." (no
  pool) and "No habits yet." (over the add footer) plainly, a deleted list or lists that could not
  be read as a problem. A focused row wears the Row block's ring ([S-1288]).
- **[S-1428]** Keyboard (original S-17): a click in the widget takes the shell's keyboard lease
  ([S-809]) and a clicked row takes the focus; the keys are the kit's one key map ([S-7020], as Tasks'):
  Up/Down/Left/Right, Home/End, Page Up/Down move, Space ticks, Enter and F2 rename, Delete deletes, the Menu
  key opens the row's menu, Alt+Shift+Up / Down move the habit, Escape gives the keyboard back. In an editor
  Tab commits and opens the next row's editor ([S-788]). Not verified live: needs a manual pass on the desktop.
- **[S-1982]** Space ticks the focused habit (the kit's Toggle); Page Up / Page Down jump ten rows.
- **[S-1429]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under Style its parts in the Details card ([S-19003], [S-11531]): `streak`, **Show streaks**,
  and `history`, **History**; how many
  periods of history is the card's ([S-14410]: no History line). Then Appearance ([S-3723]),
  **Habit list** (the list shown at the end of its line; its submenu: the lists on this PC as a
  choice of one, the pool's problem or "no lists" as a note; then
  the name in its box and Delete this list for the list shown ([S-20375]), and Add a list, which creates one and shows it;
  deleting is always confirmed, empty or not, original S-24, "Delete this list?" with what goes under it ([S-3727]); all
  greyed while the pool is read-only, saying why; without a pool a note says the lists are not available),
  under a divider **Resets** (Every hour / day / week / month, Custom interval) and **Interval**
  (custom only, a length with its unit, 1 minute to a day, [S-20375]), and
  under another the data folder ([S-1430]): the list, its period and its file stand apart (user
  request 2026-10-19). The list and the resets are the habit widgets' one set of lines (`HabitMenuLines`), the habit
  history's too. Renaming a list retitles every widget showing it. (Tests `HabitTrackerMenuTests`.)
- **[S-20375]** **The habit lines by the one input of each** (WR-128; `HabitMenuLines`, the habit history's too): the shown list's name in a
  box, the custom interval a length with its unit (root [S-20125]). Tests `HabitTrackerMenuTests.S1429_S20375_`.
- **[S-6408]**, **[S-6409]**, **[S-6410]** *(Retired 2026-12-12, WR-85: "the style right now gives what it shows, but it
  should say how it shows it"; asked whether the habit tracker's styles become looks only too, the owner said "Yes, both".)*
  The tracker has no style: one look, the rows. What was the Checklist is the rows with both parts hidden ([S-11531]); what
  was the Heatmap is the habit history ([S-19220]..[S-19227] in its module). A stored `style` key is dropped as any unknown
  key; a stored heatmap tracker is the rows.
- **[S-11530]** **The tracker states its sizes** (owner decision 2026-11-12, [S-2438]): a new one
  stands four habits ([S-20015]; more scroll inside them); its natural height is their rows (28, or 40 with two lines) and the add footer (28,
  always there where a habit can be added, [S-3850]) at their optimal, under its head ([S-20439]); the card shows the rows it holds at their one size, and a resize stores none ([S-14500], [S-14502]);
  fewer habits leave their rows empty. 300 wide new, at most 520.
  No ladder, no tiers: what a row shows is the config's at every size (`HabitLayout.Plan`).
- **[S-20015]** **No Rows** (owner, 2026-12-22, WR-124: "the amount visible is always just dictated by the size of the
  container/widget."): a list of one kind (`IListLayout`) that stores no rows (`IKitRows`, root [S-19929]). Every habit is in
  the list, the card's size decides how many are seen, and the add footer stays under them. Its **Lines** are every
  list's one line, shared with the others of a selection (`KitMenuLines.Lines`, [S-2440]). A stored `rows` is an unknown key and is ignored. Tests `HabitSizingTests.S11530_S20015_`,
  `HabitTrackerMenuTests`.
- **[S-11531]** **Its parts and their settings**, on the Layout tab (WR-85): the Details card's **Show streaks** (the run, a number,
  the part `streak`) and **History** (the history dots, the part `history`), each shown by default and hidden alone; both
  hidden, a row is its box and its name (the current period only, what the checklist was), its least width the narrowest a
  row reads at (220), the add footer and the keys as ever. **Run in
  words** (off by default: "12 days" rather than "12", while the run is shown) and **Lines** (1 or 2: the second
  the rate, with the streaks "· Best run: 16 days" after it, [S-6712]). The history is the card's (owner,
  2026-11-20: "Anything that's just 'how many of the same item' (days, hours, weeks, processes) follows the card's
  size", [S-14410]; the History count line is gone): past the check, the name's 120 and the run, the row's width
  holds as many dots as fit, 0..31, fewer than three none (`HabitSizing.HistoryFor`; the view counts its box,
  `ApplySize`). The card's least width holds the check, the name's room and the run (`HabitSizing.DotsChrome`, at
  least 220); the name ends in an ellipsis; with the part `history` hidden the row has no dots at any width. Tests
  `HabitSizingTests.S11531_`, `HabitLayoutTests.S11531_`, `HabitTrackerMenuTests.S11531_`.
- **[S-11532]**, **[S-15770]**: moved with the heatmap to the habit history ([S-19222], [S-19223]).
- **[S-15771]** **A row without a run keeps the run's column** (WR-11: "Rows look like rows everywhere"): while the run
  shows, every row's value column is the run's room (`HabitLayoutPlan.ValueWidth`: 28, or 72 in words; the kit's
  `KitCheckLook.ValueWidth` over `RowBlock.ValueColumn`), so a habit with no run yet has its history dots in the same
  columns as one with a run; with no run shown the value takes no room. Tests `HabitLayoutTests.S15771_`.
- **[S-15787]**: moved with the heatmap to the habit history ([S-19224]).
- **[S-1430]** The menu ends with "Data folder" (issue #154), a submenu of a note (where the lists
  are kept) and **Open in Explorer**, which opens the folder
  holding `habits.json` (`IHabitLists.FilePath`, through `SettingsHost.Launcher.OpenContainingFolder`, so it is
  classified like every other launch), for a backup or another program. Not there when the lists
  have no file (no pool, or a debug render's kept in memory): there is no folder to open ([S-6070]).
- **[S-1621]** Habits are **reordered by dragging a row** in the widget (original S-13), beside the
  keyboard's Alt+Shift+Up / Down ([S-3802]): the kit's check layout's drag ([S-786], `KitChecks`), as Tasks'.
  A press on the check or in the rename box never arms; the drop writes the new order through the pool
  (`HabitLists.ReorderHabits`: the same order writes nothing).
  In edit mode the card takes the press and the widget moves instead.

- **[S-20830]** **The headline** (`HabitHeadline`, the SDK's, the habit history's too): how many of the list's habits are done in
  the current period of how many ("3/5"), one item alone on the row base with the widget's glyph, its name and the period; its
  room is that of all of them done, so it never moves as habits are ticked. Test `HabitFormsTests.S20830_`.
- **[S-20831]** **The tracker's forms** (WR-156, WR-157; `HabitForms`): the head, the rows and Add a habit, where that stands under every
  habit or, from a new card's width, under the four of a new card; the head and every habit as a cell; the cells alone (60); the strip and the
  column ([S-20837]); the headline. Add a habit gives way before a habit does. Tests `HabitFormsTests.S20831_`.
- **[S-20837]** **The habits as cells** (`HabitForms.Cells`): a check that ticks the habit, its name, its run from 150 wide; whole ones,
  under each other, then beside each other. Where not all stand, the open ones do, each in its place in the list, and from 196 wide the count ("3/5") before them. A
  strip has the habits beside each other, the count before them where not all stand; a column the count over every habit's check, with names from 76 wide.
  Tests `HabitFormsTests.S20837_`.
- **[S-20936]** **Growing a card never takes a habit or its run away**: the head stands only where every habit does under it. Test
  `HabitFormsTests.S20936_`.
- **[S-20937]** **Habits on a line each have their last periods** as the list's rows have, where the width holds them. Needs a manual
  pass.
- **[S-20938]** **A habit's cell does what its row does** but be dragged: a click on its check ticks it, a click on the rest takes the
  keys to it (the list's cursor, ringed); Space and Enter tick, F2, Delete, the arrows and the Menu key as in the list; its menu
  is the row's, lent by the list ([S-20939]). Rename opens the list in the cells' place with the row's own box, at
  every size, and the cells come back with the name. Needs a manual pass (the view's input).

Needs a manual pass: the widget on a live desktop ([S-1425], [S-1428], [S-1429], [S-1430], [S-1621]:
a tick seen in a second widget of the same list, adding, renaming and deleting a habit in place, a
drag, the keys through the lease, the properties menu's lists and its data folder), never in a render or
a test, which write no habits.json.
- View links: none; a habit's dots are that habit's day, one of several on it, and take no part ([S-11965]). The days of
  the list's grid are the habit history's ([S-19225]).
