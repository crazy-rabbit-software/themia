# Tasks

The module `tasks` ([S-6911]): every task account's default list merged ([S-18855], by default), the lists chosen of
several accounts and this PC ([S-20040]..[S-20043]), one task list of an account (Microsoft To Do, Google Tasks, a CalDAV server's lists read-only: root [S-618]..[S-621]), Today
across an account's lists, or a list kept on this PC. Its tags are this file's alone; the root
`SPEC.md` holds what it shares with the host and the week planner, with their root tags: the task
service and its offline store ([S-590], [S-591], [S-596], [S-597]), due dates and the list rules
([S-593]..[S-601], [S-610], [S-611]), the lists on this PC ([S-603], [S-604]), the ladder and the keys
([S-780]..[S-789], [S-1981]: the kit's check look, `KitChecks`, [S-7037], [S-7038]).

Owning files: everything in this folder: `TasksModule.cs` (descriptor, view factory, JSON context),
`TasksConfig.cs`, `TaskSpec.cs` (a task as a kit item, its actions, the check spec),
`TaskFreshness.cs`, `TasksView*.cs` (over `IWidgetHost.Tasks`: the screens, the writes the kit's list
hands back, the list picker), `TasksMenu.cs` (its properties-menu lines), `Preview/` (Debug renders: `--state sample|few|empty|done|stale|failed|nolocal|caldav|every`,
the lists on this PC in memory), `Localization/Locales/` (its own `TasksStr`, 30 languages). Tests:
the config's are the module host's (`TasksConfigTests`, [S-611]); the rules' are Core's
(`TaskRulesTests`, `TaskMergeTests`, `TaskSyncTests`, `LocalTaskListsTests`, `TaskLayoutTests` over the kit's check
look); the spec's are `Tests/TaskSpecTests.cs` and `Tests/TaskFreshnessTests.cs`; the menu's
`Tests/TasksMenuTests.cs`.

- **[S-592]** The list picker offers the account's default list, Today, then its lists. The lists are
  stored per account ([S-2650]) and read again with every sync (single-flight; a failure with nothing
  stored is said).
- **[S-602]** Density (root [S-17330], [S-17333]; what were its List and Compact styles and its Lines per
  row): Compact by default, Dense beside it ([S-22080], [S-22083]). An important task's title is BodyStrong. Its sizing
  ([S-2438]) is the kit's ([S-2440]): a new one 300 x 270, seven tasks and the add row under the head ([S-20044]);
  each row keeps its one size and a resize stores none ([S-14500], [S-14502], [S-14810]); more tasks scroll inside the rows.
- **[S-22080]** **What a task says** (`TaskSpec.Lines`, on the list item of root [S-21592]). Compact, 30: the ring, the title, its list's name
  behind it (whole or absent; from 240), when it is due at the end. Dense, 40: the title and the due word, the list's name and the date under
  them. The ring is 16, leads in every size and stays in a narrow list, so a task can always be ticked. Tests `TaskSpecTests.S22080_`.
- **[S-22081]** **When it is due, in words** (`TaskSpec.Due`): "1 day late" in the critical colour, "Today", "Tomorrow", a weekday, from a week on
  the date; nothing without a date. The one word for a task past its day is "late", here, in the phrase and in the filter. The date stands beside
  the word only where the word leaves it open: for a late one with its weekday, for a weekday. A finished task that was due says its date.
  Tests `TaskSpecTests.S22081_`.
- **[S-22082]** **The title bar's phrase** (root [S-21603]): "1 late · 1 today", of the whole list whatever a search finds; a count of none is left
  out; with neither, or with Show due date off, "4 open", what the small forms say too ([S-22085]). Tests `TaskSpecTests.S22082_`.
- **[S-22083]** **Compact or Dense** (root [S-21607]): a third line would say nothing, so a stored Regular draws Dense and stays stored. A list on
  this PC alone has no second fact at all: it is Compact and its page has no line for it. Tests `TasksMenuTests.S22083_`, `TaskSpecTests.S22083_`.
- **[S-22084]** **Show completed is on in a new widget**: a task ticked off by mistake is still there. A stored choice stays. Test
  `TasksConfigTests.S22084_`.
- **[S-22085]** **Its small forms** (root [S-22110], `TaskSpec.Face`) say "1 late" in the critical colour, else "2 today", else "4 open" ("0 open" with nothing
  left); the first task of those it counts, whatever the list's order and a search, when it is due and, in Dense, its list; the other open ones
  after it. Test `TaskSpecTests.S22085_`.
- **[S-22086]** **The finished tasks' heading keeps its count** (`TaskSpec.DoneHeading`): "Completed · 2", in a column too narrow for it
  "Done · 2", then that word cut; the count stands whole in every width. Test `TaskSpecTests.S22086_`.
- **[S-22087]** **Rolled up** (root [S-20166]) the bar says the open card's phrase ([S-22082]) in its words and colours, shorter where the title
  leaves less: "1 late · 1 today", "1 late", then every task due as one number, "2"; a bar too narrow for a title's letters its glyph and one number, the due ones where there is
  one, else the open ones; an empty list nothing. Test `TaskSpecTests.S22087_`.
- **[S-22088]** **No list to show** (none picked on this PC, an account without any) is "No list" where its sentence has no room, never "Nothing"; "Start a list"
  has its glyph where its words have none
  (`TaskFreshness.NoList`, root [S-22523]). A message of one sentence has no full stop. Tests `TaskFreshnessTests.S22088_`.
- **[S-6400]** Retired (2026-12-08): Tasks has no styles; its List and Compact are the list's Density ([S-602]).
- **[S-605]** Retired (no hearth-era config is read; the one list of 1.0.1 is, root [S-24055]). Nulls a hand edit leaves in
  a Tasks config's strings, an unknown source, layout or due filter, a text filter over 100
  characters, and a broken row order are repaired on load.
- **[S-785]** Retired (G2, 2026-10-29): the "!" before an important task's title. Its BodyStrong
  title and the tooltip say it everywhere; the critical colour is a state's (an overdue due), never
  a mark of importance.
- **[S-615]** Tasks' one stale rule ([S-7042]): the status is the kit's (`KitStatus` over the
  content's top end, [S-12481]: the problem glyph and the ring);
  a list on this PC that
  could not be saved and a change the provider refused are its notes; an account list whose last
  refresh failed with tasks on screen is one line in the kit's words, stamped with when they are
  from ("Work: No network · updated 10:42", `TaskFreshness`); the card menu's Refresh line says the
  age. A state the user must know went wrong (an account gone or to sign in again, a failed fetch)
  is the kit's state inside the first row, its glyph in caution and its way out at its end (Accounts, Try again, Start a
  list; root [S-16959]).
- **[S-616]** A task's menu and keys are the kit's ([S-7011], [S-7020]; `TaskSpec`): the menu is
  Mark as done (Mark as not done, with the undo glyph), then Rename, then Delete, Rename and Delete in
  its icon row with F2 and Delete shown; a task opens for editing, so a double-click and Enter rename
  it (Enter ticked it before); Space ticks; Left and Right step like Up and Down; Alt+Shift+Up / Down
  move it; Up with nothing focused lands on the first task. A task the provider has not confirmed
  yet shows Rename disabled.
- **[S-617]** Every state that is not a list is the kit's state panel ([S-7060], `KitStatePanel`), over
  the list's own slot above the add row: the glyph over the sentence, the Accounts link where only
  the user can mend it, and Tasks' own way out ([S-7039]: "Retry", its glyph where the word has no room, for lists or a list that could
  not be read, "Start a list" for a list on this PC that is gone). Without a network it has the network's picture (root [S-22529]),
  and a card without a title bar says its name with it, "Errands: No network" (root [S-22530]). Tests `TaskFreshnessTests.S617_`. The panel keeps its link at every
  size and sheds the glyph, then lines, first ([S-642]); Tasks' own host dropped the link under 140px.

- **[S-7516]** Its options are on the properties menu ([S-3719], user request 2026-10-19; the
  settings page is gone): first the **Accounts** block
  every account widget has (root [S-20030]), with each account's Lists ([S-20040]) and This PC ([S-20041]) in it, and
  **Add to** under it ([S-18857]); another choice starts a fresh order. On the Layout tab
  ([S-20044]) the Density and its part `dueDate`, Show due date, in the Details card (not for this PC's lists alone,
  [S-6074], [S-19003]). After a divider, which tasks the list keeps: Show completed, **Filter** (Due
  and Important only for an account's tasks, Title contains…, asked for as text, at most 100
  characters, an empty box clears it, [S-611]) and New tasks at the top. **Important only** is
  offered only where tasks can be important (Microsoft To Do's star, a CalDAV task's PRIORITY 1 to 4
  ([S-619]), `TasksConfig.HasImportance`, [S-6070]): Google Tasks has no importance, so there it could only empty the list, and the filter
  leaves it out there as it does on this PC, so a value kept from another account cannot hide every
  task (user request 2026-10-19).
- **[S-18854]** **The task widget opens no web page** (owner, 2026-12-17, WR-112, in place of [S-2044]). Nothing done in
  the task widget opens a web page: the view is no `IWidgetOpens` (a click on the
  card, on its empty room or its head's title does nothing), and no file of the module names
  the launcher. A click on a row focuses it (its ring, the keys); a click on its check ticks it; a double-click or Enter on
  a row renames the task in place (its primary action, `KitMenu.Primary`: a task has no Open); a row's menu is Mark as done
  / Mark as not done, Rename, Delete; the card's menu Refresh and Rename list… (and Choose a list where no title bar shows the picker, [S-24563]). Signing in (settings › Accounts, the
  state's Accounts link) is not the widget's. Guard `TasksOpenTests.S18854_`.

- **[S-7517]** A CalDAV account's list is read-only ([S-621]): under the account the menu's note
  says why ("Tasks from <account> are read-only here. Tick them off, change and add them in the app
  they sync with."), the rows' only action is the disabled tick saying "Read-only here", and there is
  no add row and no Rename list…

Needs a live pass: a CalDAV account (Nextcloud Tasks, a DAVx⁵ / jtx Board server, iCloud Reminders
over CalDAV: its lists, due dates, recurring tasks), a signed-in Microsoft and Google account (the list picker, Today, ticking,
renaming, deleting and adding a task landing on the server, offline edits catching up), a list on
this PC, dragging a row, the keys, and the showcase views on the live desktop.
- View links: a task is itself and belongs to the day it is due (`HoveredTask`, `HoveredDate`, `TasksView.Links.cs`): a day pointed at in another widget keeps the
  tasks due on it and lets the others step back; pointing at a task marks its day there ([S-24530], [S-24541]).
- **[S-18850]** **The task list's head** (owner, 2026-12-17, WR-108: "implement the same for the email and task as well"):
  the head base on the card's top edge (root [S-18800], `HeadView`), the rows and the add row right under it, its band counted
  in the least, natural and most (`TasksModule.Sizing`, root [S-18801]). Its title is the list shown: Today, a list on this
  PC, an account's list (its name, `TasksConfig.ListName` while the lists load), else "Tasks", the kind's word. Renaming the
  title renames that list (root [S-18802]: a double-click on it, or the card menu's Rename list…, where the list may be
  renamed, [S-614]: never Today or To Do's own lists; an account's at the provider through its queue, [S-2610]); the box
  under the picker is gone. The kit's status stands in it before the search icon. The icon turns it into the search (root
  [S-18803]): the tasks whose title holds every word, in their order (`HeadSearch.Filter`), Enter or Down puts the cursor on
  the first, none found says "Nothing matches." in the state row; a drag while searching writes no order (the rows shown
  are not the list's order). Renders `--state search`, `searching`, `searchClosed`, `title`. Tests `TasksHeadTests.S18850_`.
- **[S-18855]** **Every account by default** (WR-107; owner, 2026-12-17, on the proposal: "Yes, as proposed"; root
  [S-3566]): a Tasks widget that names no account (`TasksConfig.AccountIds` empty, what every new one is) reads every
  account that holds tasks (`ITaskSource.Accounts`: an account whose Tasks category is switched off is not among them,
  root [S-3565]), one signed in later too: a feed per account of its default list (or of the lists chosen of it, [S-20040]), each acquired on bind and released on a rebind, an `AccountsChanged` and detach. Their
  rows are one list (`TaskMerge.Merge`): sorted by due day, earliest first, a task without a due date after every dated
  one, ties in the accounts' order (the order they were added) and then the provider's; a row's key is its account's id
  and its task's (`TaskMerge.Key`, unique across accounts, stable), and every write (tick, rename, delete) goes to the
  account the row came from with that account's task. "Show completed", the filters ([S-611]) and the done section
  ([S-784]) work on the merged rows as on one list; an account's Today keeps only the ones finished today. There is no hand
  order: a drag or Alt+Shift+Up/Down writes nothing and the rows stay sorted, and New tasks at the top is not offered
  (its order is `TaskOrder`, one list's, [S-598], [S-610]). The sync interest
  names no account either, and the task service keeps every task account's list fresh for it (`TaskMerge.Read`). Tests
  `TaskMergeTests.S18855_`, `TasksConfigTests.S18855_`; render `--state every`.
- **[S-18856]** Over every account each row says its list's name small, the subtitle Today's rows have ([S-789]; after
  the title in Compact, there in Caption on the title's baseline, root [S-20530]; under it in Regular, [S-602]). A name that rows of two or more accounts carry (in any case: two
  lists called "Tasks") says the row's account's name instead, so the rows still tell their source; a list that is not
  known or has a blank name says nothing. Tests `TaskMergeTests.S18856_`, `TaskSpecTests.S18856_`.
- **[S-24822]** Where one list is all that is read (one account with its default list, what a new widget shows with one account), no row
  says its name: the same word on each told nothing and took the title's room (public issue 221). Two lists read say theirs, also while one
  is empty; a rename is the title bar's ([S-20043]). Test `TaskMergeTests.S24822_`.
- **[S-18857]** **Add to**: over every account a typed task goes to the account the widget's page names
  (`TasksConfig.AddToAccountId`), into its default list (from Today: its default list, due today, [S-596]); while none
  is named, or the named one is gone, read-only ([S-621]) or must be signed in again, the first account that takes tasks
  (`TaskMerge.AddTarget`, `TakesTasks`); with none that takes tasks there is no add row. Read-only is per row: a row of
  a read-only account offers only the disabled tick ([S-7517]) while the other accounts' rows offer every write. Tests
  `TaskMergeTests.S18857_`, `TasksConfigTests.S18857_`. Of an account with several lists chosen the default takes it where
  it is shown, else the first; This PC, where it is shown, is one of the choices ([S-20042]).
- **[S-18858]** Over every account the state is per account: each is one kit outcome (`TaskFreshness.Outcome`: to sign
  in again, its lists that could not be read, no list, loading, failed with nothing held, or its feed's refresh with
  when its rows are from). With rows of some account held the list shows, and a failed account is a line of the kit's
  status glyph ("Work: No network", [S-615]); with none held the kit's one decision says the screen
  (`TaskFreshness.Screen` over `KitScreens.Decide`): no account is the card's Set up, every account to sign in again
  says so with the Accounts link, one still loading is loading, every account failed is the problem screen (one line
  per account behind it) with Try again, which asks each account again. The head's title is the kind's word ("Tasks"),
  or Today's under Today; it renames nothing (a rename is one list's, [S-18850]); its search finds in the merged rows.
  The card menu's Refresh asks every account. Tests `TaskFreshnessTests.S18858_`.
- **[S-18859]** The page over several lists: **Add to** lists what takes tasks (the accounts shown but the read-only, and
  This PC where it is shown), the one a typed task goes to dotted, and shows only while at least two do; the read-only note
  ([S-7517]) stands under each read-only account; Important only is offered when any account read has importance
  ([S-7516]); New tasks at the top is not offered ([S-18855]). Tests `TasksMenuTests.S18859_`.
- **[S-20040]** **An account's lists** (`TasksConfig.Lists`, by account id): under its switch in the Accounts block a **Lists**
  line opens on **Today** ("Due today and overdue, from every list") and a switch per list ([S-592]). None stored is the
  default list, which is on then and cannot be the last one off; Today stands alone (it holds every list's tasks), and a
  list picked under it takes its place (`TaskSources.Flip`). Tests `TasksMenuTests.S20040_`, `TasksConfigTests.S20040_`.
- **[S-20041]** **This PC**, the block's last source: under it **Lists**, a switch per list kept here with its task count
  (none stored in `LocalListIds` is every list, made later too), **Add a list**; and **Edit lists**, Rename list… and
  Delete this list… (asked first, [S-3727]) under each list's name. Turned on with no list there, it makes one. A widget
  whose only named list was deleted says so, never another's tasks. Tests `TasksMenuTests.S20041_`.
- **[S-20042]** `TaskSource` is Account, Local (this PC alone) or Both. Beside accounts the lists on this PC are merged as an
  account's are, their rows after the dated ones (they have no due date), each saying its list's name; a tick, a rename and
  a delete go to the list the row came from (`TaskSources.LocalFeed`). The due and importance filters apply to a merge with
  accounts, never to this PC's lists alone. Render `--state everyPc`.
- **[S-20043]** **One list has its own order**: exactly one account and at most one list of it, or one list on this PC, is
  shown as itself (the hand order [S-598], New tasks at the top, its name in the head, renamed there); everything else is merged (`TasksConfig.Merges`), All accounts always, one signed in or five.
- **[S-24563]** **The title bar picks the list** (owner, 2026-12-26: "for the task list you should also be able to select the
  tasklist on the topright somewhere like the notes allows it"; the one part of root [S-24560]): the chevron before the search
  icon opens All accounts (with two or more), then under each account's name its Today and its lists, under This PC the lists
  kept here, and New list, made on this PC. A pick writes what the page's switches write (`Source`, `AccountIds`, `Lists`,
  `LocalListIds`), so both always say the same: a list is shown alone, All accounts is each one's default list (this PC's lists
  stay beside them where they were). The page may switch several on: the menu then checks each one shown, All accounts alone
  while that is what it is. An account to sign in again, whose lists cannot be read or are still read says so in their place. A
  chosen list that is gone checks nothing and the widget says so as before. The names over the groups stand only where the lists
  could be another's. Rules `TaskPicks`; renders `--state picker`, `pickerMany`. Tests `TaskPicksTests.S24563_`.
- **[S-20399]** **New tasks at the top is asked only where it does something** (owner, 2026-12-22, WR-136: "settings that do
  nothing"): not over several lists ([S-18855]: sorted by due date), and not over one list of a read-only account that stands
  as its account gives it. Dragged, that list has an order of the widget's own ([S-598]) which the setting places new tasks in,
  so the line is back. A greyed line of the Accounts block says why: the last list shown "At least one has to stay", this PC's
  lists what is wrong with their file. Test `TasksMenuTests.S20399_`.
- **[S-20044]** **One layout with every list, and no Rows** (owner, 2026-12-22, WR-122, WR-124: "the amount visible is always
  just dictated by the size of the container/widget."): an `IListLayout` of one kind, its rows, so its Layout tab has no
  "List type" (root [S-19926]) but **Density** and its Details card (`ListLayoutLines`, `PartLines`), and the Accounts block is
  the first card of its Content tab. It stores no rows (`IKitRows`, root [S-19929]): a new card stands six tasks, and its
  size decides how many are seen; the add row stays on its foot and the rest scroll in. A stored `rows` is an unknown key,
  dropped on load; the card keeps its size. Tests `TasksMenuTests.S602_S20044_`, `WidgetSizingTests.S20044_`.
- **[S-20796]** A card too small for a list says its small forms ([S-22085]). The add row leaves a card with no room for a row over it or for its words (root [S-20794]).
