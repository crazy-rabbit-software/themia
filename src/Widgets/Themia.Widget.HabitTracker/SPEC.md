# Habit tracker

The module `habitTracker` ([S-6911]): one of the habit lists kept on this PC. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections and what the lists share, with their root tags:
the device-wide lists and `habits.json` ([S-1420], the host's `HabitPool` behind `IWidgetHost.Habits`
and, for the properties menu, `SettingsHost.Habits`), ticking ([S-1421]), the reset periods and their
keys ([S-1422]), the streak and best run ([S-1423], [S-1424]) and the log read once ([S-21930]); the
rules are the SDK's `HabitLists`, `HabitRules`, `HabitPeriods` and `HabitRecord`, the file's store Core's
`HabitListStore`. The add footer is the SDK's `AddFooterRow` ([S-3850]), shared with the task list.

Owning files: everything in this folder: `HabitTrackerModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `HabitTrackerConfig.cs` (the list shown, its style and
period), `HabitForms.cs` (pure: a row's end, the list's and the checks' plans, the order and what a drag writes),
`HabitSpec.cs` (a habit as a kit item, its actions, the words), `HabitTrackerView.cs` (the title bar and the list through its
host on the kit's check list, [S-7037], as Tasks: the editors, the drag and the keys are the kit's), `HabitLook.cs` (a row,
its week and its run), `HabitChecks.cs` (the large checks), `HabitTrackerMenu.cs` (its properties-menu lines: the
lists and the period through the habit widgets' one `HabitMenuLines` (Sdk.WinUI, shared with the habit history), the data
folder through `SettingsHost.Launcher`), `Samples/` (the SDK's `SampleHabits` in the SDK's `MemoryHabitLists`), `Preview/`
(Debug renders: `--state sample|habits|few|empty`, over lists held in memory),
`Localization/Locales/` (its own `HabitTrackerStr`; the lists', the periods' and the empty states' words are the host's
`Localization/Locales/habits` area, both habit widgets'). The last weeks as a grid are the habit history's, a widget of
its own (`src/Widgets/Themia.Widget.HabitHistory`, WR-85). Tests:
`Tests/` (run by `tests/Themia.Modules.Tests`); its config under the root's rules are the
module host's `HabitHostTests` and `SettingRulesTests`.

- **[S-1425]** Habits are added, renamed, moved and deleted **in the widget** (original S-13/14/16/22/23):
  an "Add a habit" row at the foot (always shown for an empty list; Enter keeps it open for the
  next habit); rename by double-clicking the name, F2 or the row menu (Enter/leaving commits, Escape
  cancels, blank or unchanged commits nothing, the id and log never change); the row menu (shared
  `ItemMenu`) has Done/Not done, Rename, Delete (danger,
  no dialog). A habit is moved by dragging ([S-1621]) or with Alt+Shift+Up / Down on the focused row
  ([S-3802]); no menu has Move up / Move down.
  The properties menu holds no habit editor (original S-23).
- **[S-20439]** **The title bar** (owner, 2026-12-22, WR-149; root [S-18800], [S-20290]): "Habits" until the user renames it, no search and no buttons, at its right end the answer
  "3/5" ([S-22680]), held at its widest. Hidden, or on a card too small for it, the habits have the whole card.
- **[S-1427]** With no habit to draw the state row says why ([S-6714]): "Habits are not available" (no pool) and "No habits yet"
  (over the add row; on a small card "No habits") plainly, a deleted list or lists that could not be read as a problem. A focused row wears the Row block's ring ([S-1288]).
- **[S-1428]** Keyboard (original S-17): a click in the widget takes the shell's keyboard lease
  ([S-809]) and a clicked row takes the focus; the keys are the kit's one key map ([S-7020], as Tasks'):
  Up/Down/Left/Right, Home/End, Page Up/Down move, Space ticks, Enter and F2 rename, Delete deletes, the Menu
  key opens the row's menu, Alt+Shift+Up / Down move the habit, Escape gives the keyboard back. In an editor
  Tab commits and opens the next row's editor ([S-788]). Not verified live: needs a manual pass on the desktop.
- **[S-1982]** Space ticks the focused habit (the kit's Toggle); Page Up / Page Down jump ten rows.
- **[S-1429]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Its style ([S-22680]) is on the Layout tab. Then Appearance ([S-3723]),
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
- **[S-6408]**, **[S-6409]**, **[S-6410]** *(Retired 2026-12-12, WR-85: the first styles. What was the Heatmap is the habit history, a widget of its own.)*
- **[S-20015]** **No Rows and no density** (WR-124, WR-180): every habit is in the list, a row is 30 high, the card's size decides how many are seen, the last cut by its foot, the rest a scroll
  away. A new card stands five and the add row.
- **[S-22680]** **Four styles** (`HabitTrackerStyle`; owner, 2026-12-25, WR-210): List (a new card's: check and name), Week (and the last seven periods), Run (and the days in a
  row), Big checks. In each the title bar says how many are done of all in the current period, "3/5", and the body says it nowhere. A stored `hiddenParts` or `density` is dropped loudly. Tests
  `HabitFormsTests.S22680_`, `HabitTrackerMenuTests.S22680_`.
- **[S-22681]** **The list** (`HabitListPlan`, `HabitLook`): a habit a row, its name secondary once done. From 240 wide the row's end is the style's: the week's squares, the current one
  whole, done ones quiet, missed ones the track; or the run, a figure held at the widest. Narrower the row is its name. "Add a habit" stands at the foot from 100 wide where every habit has its row with
  it, in a longer list where five and a half do; elsewhere the card's menu adds one. Tests `HabitFormsTests.S22681_`.
- **[S-22682]** **Big checks** (`HabitCheckPlan`, `HabitChecks`): a round check a habit, as large as the card lets them all be, never smaller than a row's; a click ticks. The name stands under it where it has
  the room, whole or its first word, else on hover. A last line with fewer begins under the first check, never centred. A card too small for the list, in every style, has them too. Where not every habit has a check the open ones come first. Tests `HabitFormsTests.S22682_`.
- **[S-22684]** **Named checks keep their distance** (owner, 2026-12-26: *"the habits shown in the grid should have proper spacing like other widgets in
  grid"*): `HabitCheckPlan.Down` between a name and the check under it, `Across` between two names; the checks are smaller for it. (Test `S22684_`.)
- **[S-21952]** **The order**: the user's where every habit stands, else the open ones first; a drag there moves the one habit alone, to right after the one it was dropped under. Tests `HabitFormsTests.S21952_`.
- **[S-21954]** **A row's tooltip says its run** in the period's words, "1 day, Best 2 days"; one as long as the best there was says "the best run so far". Tests `HabitFormsTests.S21954_`.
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

- **[S-20938]** **A large check does what its habit's row does** but be dragged: a click ticks it; Space and Enter tick, F2, Delete, the arrows and the Menu key as in the list; its menu
  is the row's, lent by the list ([S-20939]). Rename and Add a habit open the list with the row's own box, at every size, and the checks come back after. Needs a manual pass (the view's input).

*(Retired 2026-12-25, WR-210: [S-11531], [S-21950], [S-21951], [S-21953].)*

Needs a manual pass: the widget on a live desktop ([S-1425], [S-1428], [S-1429], [S-1430], [S-1621]:
a tick seen in a second widget of the same list, adding, renaming and deleting a habit in place, a
drag, the keys through the lease, the properties menu's lists and its data folder), never in a render or
a test, which write no habits.json.
- View links: the squares at the rows' ends are their days (`HoveredDate`, published and followed, a daily cadence only); the rows, the checks
  and the runs are of no day and stay as they are ([S-24530], [S-24531]).
