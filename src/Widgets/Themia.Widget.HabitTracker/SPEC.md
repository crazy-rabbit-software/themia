# Habit tracker

The module `habitTracker` ([S-6911]): one of the habit lists kept on this PC. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections and what the lists share, with their root tags:
the device-wide lists and `habits.json` ([S-1420], the host's `HabitPool` behind `IWidgetHost.Habits`
and, for the properties menu, `SettingsHost.Habits`), ticking ([S-1421]), the reset periods and their
keys ([S-1422]), the streak and best run ([S-1423], [S-1424]) and the log read once ([S-21930]..[S-21932]); the
rules are the SDK's `HabitLists`, `HabitRules`, `HabitPeriods` and `HabitRecord`, the file's store Core's
`HabitListStore`. The add footer is the SDK's `AddFooterRow` ([S-3850]), shared with the task list.

Owning files: everything in this folder: `HabitTrackerModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `HabitTrackerConfig.cs` (the list shown, its parts and
period), `HabitForms.cs` (pure: the forms by the box, the columns, the list's plan and sizes, the order and what a drag writes),
`HabitSpec.cs` (a habit as a kit item, its actions, the words), `HabitTrackerView.cs` (the title bar and the list through its
host on the kit's check list, [S-7037], as Tasks: the editors, the drag and the keys are the kit's), `HabitLook.cs` (a row
and the columns' titles), `HabitCard.cs` (the forms of a small card), `HabitTrackerMenu.cs` (its properties-menu lines: its parts, the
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
- **[S-20439]** **The title bar** (owner, 2026-12-22, WR-149: "all the lists like bluetooth devices, device batteries, drives, etc. should
  get the header"; root [S-18800], [S-20290]): "Habits" until the user renames it, no search and no buttons, and at its right the figure
  "3/5 today" ([S-21950]), whole beside the whole title, with less room "3/5"; rolled up the bar's overview says the same (`HabitSpec.Rolled`), which stands before the title's letters. It stands over the list ([S-21950]). While the user hides it the figure
  has the first line over the list, with the subject ("Habits 3/5 today", [S-21933]). At the foot it stands under the add row. Tests `HabitFormsTests.S20439_`.
- **[S-1427]** With no habit to draw the state row says why ([S-6714]): "Habits are not available" (no pool) and "No habits yet"
  (over the add row; on a small card "No habits") plainly, a deleted list or lists that could not be read as a problem. A focused row wears the Row block's ring ([S-1288]).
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
- **[S-20015]** **No Rows** (owner, 2026-12-22, WR-124: "the amount visible is always just dictated by the size of the
  container/widget."): a list of one kind (`IListLayout`) that stores no rows (`IKitRows`, root [S-19929]). Every habit is in
  the list, the card's size decides how many are seen, the last cut by its foot, the rest a scroll away. A new card stands five: 300x230. Test `HabitFormsTests.S21952_`.
- **[S-11531]** **Its parts**, on the Layout tab (WR-85), in the Details card: **Show streaks** (the run and the best run, the part `streak`) and
  **History** (the dots, the month and the year, the part `history`), each shown by default and hidden alone; both hidden, a row is its check and its
  name. How many dots stand is the card's ([S-21951], [S-14410]). The settings Run in words and Lines are gone (2026-12-23): the run is always in
  words ([S-21954]), the second line is the density's ([S-21953]). Tests `HabitFormsTests.S21951_`, `HabitTrackerMenuTests.S11531_`.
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

- **[S-20938]** **A habit's row in a small card does what its row in the list does** but be dragged: a click on its check ticks it, a click on the rest takes the
  keys to it (the list's cursor, ringed); Space and Enter tick, F2, Delete, the arrows and the Menu key as in the list; its menu
  is the row's, lent by the list ([S-20939]). Rename opens the list in the small card's place with the row's own box, at
  every size, and the card comes back with the name; its add row ([S-21952]) does the same with a new habit's box. Needs a manual pass (the view's input).
- **[S-21950]** **"3/5 today" is the one answer at every size** (`HabitForms`, `HabitCard`): done of all, the current period in its word. Without a title bar it stands by the habit
  widgets' one ladder ([S-21933]), as large as "5/5" stands whole and the kind's glyph where that is under the least type ([S-21930]). From 30 to 60 high, where the whole line and all the open habits' names
  stand whole, "Left: Stretch, Walk 8000 steps" at its right, else no name at all. From 60 high the habits with their checks under the figure: to 180 wide under each other, 32 high, a name on up to two lines;
  wider beside each other, up to five whole, on as many lines as the card has, in columns where those hold as many; and the title bar over the list from 180 wide and where the list shows as many of them whole, up to five:
  90 high for two habits, 180 for five, whatever the width, so neither a higher nor a wider card names fewer. Where all of them stand they are in the user's order.
  Where not every habit stands the open ones do first, each part in its order in the list. By the box alone, lengths that hold text
  growing with the text size. Walked over every box from what is drawn: nothing leaves the card, a box that holds another never says less, on a transparent card too. Tests `HabitWalkTests`, `HabitFormsTests.S21950_`.
- **[S-21951]** **A row's columns** (`HabitColumns`, `HabitLook`): the check, the name (secondary once done, not struck through), and at the right, on the same lines
  in every row: the last periods as dots, the run, the best run, the last thirty periods ("28/30"), the year's share. By the width: the run from 240, seven dots from 300, ten and the
  best run from 380, fourteen from 440, 21 and the thirty periods from 570, 30 and the year from 760. A dot is 6, one every 12, the current one ringed; done the accent, open
  the track, a missed one never a colour of its own, a period before the first tick no dot. The run is never cut and keeps the width of 888, whatever the runs are today. **A column comes only where the list's longest name stands
  whole beside it** (at least 96): a wider card never cuts a name a narrower one had whole. So there may be fewer dots, at least four, and the best run, the thirty periods and the year come one after the other, each once the dots of the narrower rows stand
  beside it, so none costs a dot. A list no older than thirty periods says no year, one in its first period no "1/1". Tests `HabitFormsTests.S21951_`, `HabitWalkTests.S21951_`.
- **[S-21952]** **The list** (`HabitListPlan`, `HabitOrder`): from 170 high the columns have titles, the days' letters with today's strong (another period: "Last 10
  weeks"), over the dots there are, Run, Best, "30 days", Year; "Add a habit" stands at the card's foot, from 100 wide on, wherever its 30 are free under the rows. Neither takes a habit's place: they stand where every habit does with them, the add row in a longer list where
  five and a half do, and the titles only where the add row does too, so a wider card never loses it. **No figure stands without its word or a title**: where the titles have no line the row says the run in its word ("7 days") beside the dots, and the best run,
  the thirty periods and the year come with the titles. Where every habit stands whole they are in the user's order, else the open ones first; a drag there moves the one habit alone, to right after the one it was dropped under. The room under
  a short list stays empty. Tests `HabitFormsTests.S21952_`, `HabitWalkTests.S21952_`.
- **[S-21953]** **The rows' height** is every list's one Density, of which a habit has two (root [S-21607]): Compact, 30, the name (a new card's); Dense, 40, under it the one fact
  that has no column in this card, "Best 16 days", then "28 of 30 days", else nothing: a row says a fact once. Tests `HabitFormsTests.S21953_`, `S21954_a_rows_second_line_`.
- **[S-21954]** **The run in its period's words**: "7 days", "1 day", "3 weeks", the figure Body and the word Caption. A run as long as the best there was says so: the best stands
  out beside it, the tooltip says "the best run so far" and a higher row "The best so far", short enough for a name's room. Tests `HabitFormsTests.S21954_`.

Needs a manual pass: the widget on a live desktop ([S-1425], [S-1428], [S-1429], [S-1430], [S-1621]:
a tick seen in a second widget of the same list, adding, renaming and deleting a habit in place, a
drag, the keys through the lease, the properties menu's lists and its data folder), never in a render or
a test, which write no habits.json.
- View links: none; a habit's dots are that habit's day, one of several on it, and take no part ([S-11965]). The days of
  the list's grid are the habit history's ([S-19225]).
