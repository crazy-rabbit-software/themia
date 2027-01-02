# The edit bar and its pages

Settings, the bar, the galleries. How the tags work: [SPEC.md](../../SPEC.md).

## Adding a widget

- **[S-421]** Picking a widget does **not** add it and does not open its settings. It starts the
  placement session ([S-1587]): a ghost of the widget at its default size follows the pointer across
  every display, the cards stop taking input so a click over one places the new widget rather than
  grabbing the old, and a line in place of the toolbar says what the click will do. Escape or a
  right-click cancels; leaving edit mode cancels. Paste starts the same session
  with one or many existing widgets.
- **[S-422]** A left click lands the payload on the display it is on, in that display's view, at the
  rects computed from the click itself — not from the last pointer move — centred as a block,
  snapped and clamped ([S-11], [S-1586]), on the grid ([S-06]). What landed is selected.
- **[S-423]** A ghost traces the **painted** cards, inside the gap, with the card's own corner
  radius — one outline per widget at its offset in the block ([S-1585]): it shows what the user will
  see once the widgets are there, not the cells they own.

## The edit bar and its pages (EDITBAR-PAGES)

The edit bar is Karpo's command bar (user request 2026-11-12: "the top edit bar should be designed in the same way that
karpo has it"; `karpo-app`, `docs/widgets.md` §575, §578, §584, §593, §594, §596, §608, §670–§679): a row of page
entries, each opening its own flyout hung from it by a beak, the selection's entry and its page, Add and Done. Owning
files: Core `Settings/SettingsPages.cs` (the pages), `Settings/SettingsRows.cs` (the row vocabulary, the cards),
`Settings/NumberEntry.cs`, `Shell/EditBarLayout.cs`, `Shell/SelectionPage.cs`, `Geometry/FlyoutPlacement.cs`; the
metrics `ShellMetrics.Bar`, `.Flyout`, `.Page`, `.Inline`; App `Shell/EditBar.cs`, `Shell/Pages/` (`PageFlyout`,
`PageView*`, `PageRows`, `SelectionRows`; `Inputs/`, an input a file, [S-20121]), `Shell/DesktopWindow.BarMenus.cs`
(opening, closing and placing the flyouts, one mechanism), `.Properties.cs` (the selection's entry and page),
`.Toolbar.cs`, `.SettingsMenu.cs`. Tests `SettingsMenuTests` (`S23*`), `EditBarLayoutTests`, `NumberEntryTests`,
`ShellTokensTests`.

- **[S-2300]** The bar's **pages**, in its order, each an entry (its glyph and its name) and the flyout
  it opens: **General** (the gear, Karpo's sections, [S-2315]), **Accounts** (your accounts, each a card,
  then the ways to add one, [S-2312]), **Display** (every display a card, then what every display shares,
  [S-2314]), **Views** (every view a card, then Add a view, [S-2313]) and **Appearance** (the live preview
  over the style and what is changed most, [S-24351]), their entries at the bar's
  start (`SettingsPages.Order`). The lines are
  the settings' own (`SettingsMenu.*`, `DisplayMenu.Root`, `ViewsMenu.Root`); a page only groups them
  (`SettingsPages.General` … `.Appearance`).
- **[S-2301]** One rule makes a page of lines (`SettingsPages.Sectioned`): a heading line starts a
  section under its words; a submenu that is not a page of its own is a section of its own (its words
  the heading, its lines the section's); every other line joins the section it follows. No section is
  empty; a section's key is the line's it came from, so a deep link finds it in every language.
- **[S-2302]** The **row vocabulary** (`SettingsRowKind`, decided once by `SettingsRows.KindOf` for the
  settings' lines and by `PageRows` for the selection's entries, so a row that does the same is drawn
  the same): a **toggle** (On / Off before Windows' switch, the whole row the switch); **steps** and a **range** (sliders, [S-20122], [S-20123]); a **moment** (a day, a time,
  [S-20124]); a **number** (a 240 × 32 box showing the value as its line writes it, − and + inside, Up and Down step it, a typed
  value read in the box's units and held to the range and grain, [S-2309]); a **text** box (240 × 32;
  Enter or leaving keeps it, Escape restores it; why a text cannot be kept under the name in the
  critical colour; a form's field hands on every letter; a password's never shows what it holds); an
  **action** (Karpo's, [S-2318]: one that says what it does a card with a button of its words at its end, one
  that only acts its button alone; a danger's in the critical colour, a chevron where it asks first);
  a **link** (what it is set to in Caption and a chevron, its tooltip "Opens …"); an **item** (the user's own thing: its icon buttons at
  its end, their keys F2 and Delete while it has the keyboard, dragged or Ctrl+Up / Down to reorder); a
  **note** (words; a reading with its value at the end); the **pickers** (choice, lookup, colour, font,
  icon, [S-2308]); an **expander**; an **ask** (a line of text or a question asked in place in its own card,
  [S-2351]); a **sub-page** (many lines, never one input).
- **[S-2303]** At most **two levels** (Karpo's §594): a card, and one level opened inside it (an
  expander, a picker). A submenu marked a page of its own (`SettingsSubmenu.Page`: an account, Add
  account) or one whose lines open further is a **sub-page**: it stands in the page's place behind a
  32-DIP back head (the back arrow and its title in BodyStrong; the whole head goes back). Inside an
  expander a picker is **folded** ([S-2348]): its head as any picker's, its body unfolding under its line on a
  click. A line of text asked on its own (a list's Add… or Rename…, a path typed, a fence's name) is **never** a page of
  its own: it is asked in place, in its own card ([S-2351]); an "are you sure?" is Windows' dialog ([S-3727]). *(Until 2026-11-20 they were pages of their own behind a back head, the question their head.)*
- **[S-2304]** **Cards** (`SettingsRows.Cards`), Windows' settings cards: each row a card of its own,
  with the notes under it (what holds against it, how a try went); options of a choice standing open,
  and the things of one list, share one card; a heading's card holds the rows under it to the next
  break. Cards are Windows' card fill and stroke, radius 4, 4 apart.
- **[S-2305]** A page as drawn (`PageView`): 16 in from the flyout's sides and top, 16 under the last
  card; a section's heading in BodyStrong 24 after the previous group and 8 over its cards (the first
  section's heading where the page has one: General's); a row 48 tall, 60 with a caption, its icon at
  16, its name at 48, its control ending 16 from the card's edge. The page is drawn again on every change
  of the state; what is open, the sub-page, the scroll and the keyboard's place (a box's caret too) are
  kept by the rows' keys.
- **[S-20120]** **What a row opens stands at that row's name; only a child section steps in** (owner, 2026-12-23, WR-169: "they
  sould be inline with the name, not indented, but if the section is indented they should be too of course."): a row's words
  stand at 48, and one step of 28 further in for each child section it is in (`ShellMetrics.Page.WordsAt`, the one place an
  indent comes from). What a row opens keeps the row's own level (`SettingsRows.Opened`), whatever it is: a card's rows, a
  choice's and a lookup's options (the dot where the name starts), a colour's swatches and mixer, a moment's days and hours, the
  font and the icon picker, a line of text or a question asked in place; never at the card's edge. A **child section** is what
  belongs to the row before it (`SettingsLine.Inset`, [S-20037]: an account's calendars, what a switch brings): it stands one step
  further in (`SettingsRows.Levels`; WR-129: "properly indented because they are in a child section"), and in it names and
  options share one edge again. The ground of what opened, the secondary fill, still runs across the card. *(Until 2026-12-23 every
  row opened one step further in than its opener.)* Tests `SettingsMenuTests.S20120_`.
- **[S-20640]** **The first mark of what a row opens starts where that row's name does** (owner, 2026-12-23, WR-169; WR-160: "the
  indents of the select boxes are wrong at some places. fix everywhere."): at every level, whether the row has an icon or
  none: a radio's circle, a ticked line's check (or its empty room), a box, a font's name, a row's words. The names of one
  choice's options stand in one column: where some of them have an icon and some have none, the ones without keep its room.
  So does the mark of a setting for
  all widgets ([S-20661]) starts where the setting's name does.
  A ground that shows under the pointer runs a button's room before the mark (`FootAt`, `FootPad`). Tests `SettingsInputTests.S20640_`, `SettingsMenuTests.S20640_`.
- **[S-20641]** **A handle moves nothing**: the grip of a thing put in order ([S-2317]) stands at its card's edge, before the
  icon; the icon stays at 16 and the name at 48, as on every card, so what the thing opens starts at its name.
- **[S-20642]** Debug's `--render editbar <dir> --only indents` opens every row that opens on every page (the app's, every widget
  kind's and style's, several widgets', the layout editor's), measures it as laid out, each tab as it opens too, and fails where [S-20640] does not hold or a name stands off its level.
- **[S-20121]** **An input is one component, a file each** (owner, 2026-12-22, WR-128: "creating reusable components and use
  them instead of implementing it new everywhere. do this for all the settings inputs. all of them."): `Shell/Pages/Inputs/`
  draws every row kind of the row model ([S-2302]), one component a file (`SwitchField`, `NumberField`, `TextField`, `ChoiceField`,
  `LookupField`, `ColourField`, `PickerField` for a font or an icon, `CommandField`, `LinkField`, `PartField`, `AskField`, the looks as
  pictures `StyleGallery`, the tab strip `PageTabButton`), over
  the one frame of a row (`RowFrame`: icon, name, caption, what stands at its end, the chevron, the level's indent; what a row opens stands at the row's own level, [S-20120]). `PageView`
  lays them out in cards and is what they ask of (`IInputPage`: what is typed and refused, drawing again, the focus); it
  builds no input itself.
- **[S-20122]** **An amount picked from an ordered row of them is a slider with the steps** (owner, 2026-12-22, WR-129: "these
  should be sliders with the steps, for example with the different values, because it is a value that you change"):
  `SettingsSteps` (`StepSlider`; `WidgetMenuLines.Steps`, asked for as a choice is): Windows' slider, a tick a stop, the
  chosen stop's words at the row's end ("Every 30 minutes", their column as wide as the widest stop's, so the track stands
  still). A value between two stops stands at the last it reaches. For numbers with a unit (minutes, hours, days, percent);
  named levels without one (Compact, Small, Two) stay a choice. **Written on the release** (`SlideTrack`): a drag says the
  stop under the thumb and stores nothing, the release stores once and only a change; an arrow, Page Up / Down, Home, End
  and a notch of the wheel (while it has the keyboard) store the stop they step to. A page is drawn again on a write, and
  a card whose rows read the same is kept ([S-2361]): nothing is drawn again under the pointer.
- **[S-20123]** **A number with a natural range is a slider** (WR-129): a `SettingsSlider` is the same track (`RangeSlider`), its
  value at the end in a box that takes it typed, read as a number box reads it ([S-2309]). A number without one (a port,
  shares owned, an entries' cap: `SettingsSlider.Free`, which `WidgetMenuLines.Number` states) stays the number box ([S-2370]).
- **[S-20124]** **A day, a time of day, or both, is picked or typed in one row** (owner, 2026-12-22: "in Countdown widget the time
  and date have to be entered manually without having the option of a date selector or time selector. this should not be."):
  `SettingsMoment` (`MomentField`; `WidgetMenuLines.Date`, `.Time`, `.Moment`). Its box says it in the user's formats and
  takes it typed (focused, it holds the form that reads back, 2026-12-24 18:30, [S-3738]; Enter or leaving keeps it, Escape
  restores it, what cannot be read is refused under the name). The button in the box, the rest of the row, Alt+Down and F4
  open the selector **in the row's card**, never a popup ([S-2317]): the calendar (`MonthPicker`, [S-23312]: the user's first weekday,
  today in the accent's text, the day that holds on the accent, one stop of Tab; the arrows, Page Up / Down, Home and End move,
  Enter picks) and the clock dial (`ClockPicker`, [S-23310]), the dial beside the days where the level has the room. Both without a day: the time waits for it; a day picked stands at
  the time that held, else midnight. Every word is `LocaleFormat`'s (no culture data). Rules `MomentEntry`, `CalendarRules.MonthCells`.
- **[S-23310]** **A time is picked on a clock dial, as Android's** (owner, 2026-12-25: "the time picker should be a clock like picker as in android or
  ios"), the same wherever a time is picked: the hour and the minutes in large tiles, AM and PM after them on a 12-hour clock, and beside or under
  them the dial (`ClockFace`; geometry `ClockDial`) that sets the tile chosen. The hours stand on one ring, on a 24-hour clock 1 to 12 outside and 13 to 00
  inside; an hour let go goes on to the minutes, a tile goes back. A press takes the number nearest it, a drag any minute; letting go stores, once.
  Any time is still typed in the row's box. Shut and opened again it starts at the hour. Left to right in every language. Tests `SettingsInputTests.S23310_`.
- **[S-24010]** **No list of times** (owner, 2026-12-26: "times or ranges like that should never be selectable by just having a full list of them", WR-233): a time of the day, a part of the
  day or a date is asked with the picker above, never as a choice, a slider's stops or a level of options, on a widget's page or the bar's. A few lengths of time (a graph's span, a cadence) and
  days said from today ("In 3 days") are not times of the day. Test `SettingOwnershipTests.S24010_` reads every line of every kind, in each of its styles, and of every page.
- **[S-24011]** **A dial can go by a step, and two times can be the ends of a span** (`SettingsMoment.Step`, `.Span`; `WidgetMenuLines.Span`): by the quarter of an hour it has four minutes, pressed,
  dragged and by keys. An end that takes the other along moves it from where it stood as the dial opened, not from where the last touch left it (`MomentSpan.Pick`): six, then PM, sets six in the
  evening and leaves the start alone. The hand goes to the time that was kept. Tests `SettingsInputTests.S24011_`, the calendar's `CalendarMenuTests.S24012_`.
- **[S-23311]** **The dial's keys**: the arrows one hour or minute on or back, Page Up and Page Down half a day or five minutes, each hand round by
  itself; Enter goes from the hour to the minutes. Tests `SettingsInputTests.S23311_`.
- **[S-23312]** **The date picker fills its card, and its title goes up** (owner, 2026-12-25: "the date picker should fill up more of the space, optionally show
  a month or year selector as well, not only the day one"): the seven days share the room the level has (beside a dial what that leaves). A click
  on "December 2026" shows the year's twelve months, on "2026" the decade's ten years with one before and one after; a year picked goes to its months, a month to
  its days, and only a day is stored. The arrows at its top turn a month, a year or ten. Every level is as tall as the days, so nothing moves under
  it. Rules `MomentCalendar`, tests `SettingsInputTests.S23312_`.
- **[S-23313]** **A selector's cell is said anew in its content alone** (`MomentField.Dress`): a drawn button's resources cannot be written again (WinUI
  throws), and a calendar turned says every cell anew.
- **[S-20125]** **A free length of time is one box with its unit** (`SettingsDuration`; `WidgetMenuLines.Duration`): the number box over
  whole minutes or seconds, reading "45", "45 min" and "1h 30m" (`DurationEntry`).
- **[S-20126]** **A path or an address** (`SettingsAsk.Browse`; `WidgetMenuLines.Path`) is the text box with its check and, where one can
  point at it, a Browse button in the box (`PathField`); what is picked is checked and kept as if typed.
- **[S-20374]** **A folder or a file is one row** (WR-128; `FolderBrowse.Folder`, `.File` over [S-20126]): the path in the box, typed or
  picked with Browse, checked by `FolderPath` either way and refused with the reason. The Folder's folder (empty: the user
  folder), the Gallery's folder and picture, a fence's Look in, a file search's folders. No Browse… and Type a path… in a card.
- **[S-20127]** **A greyed row is greyed whole**: its value's words, its switch's word and its swatch or picture at the end are dimmed
  with its name, icon and chevron; it says why ([S-2375]), and one greyed while open shuts.
- **[S-20130]** **The guard of [S-20121]** (WR-128: "if possible create a test that ensures that all of them use reusable
  components"): `SettingsInputGuardTests` fails on an input control built anywhere in the sources but in `Shell/Pages/Inputs/`, and on
  a button built in the pages' own code. A widget's face is no settings surface (the SDK's `Bases/` and `Kit/`, a module's
  `*View.cs` and `*View.*.cs`, samples and previews). Nothing still builds its own: the guard's list of exceptions is empty
  (the app-layout editor left it with [S-20485]) and stays so.
- **[S-20465]** **A slider whose widgets differ stands nowhere** ([S-11751]): its box or its words say Mixed and its track has neither
  thumb nor filled part (`SlideTrack`), until it is pressed, stepped or focused; any value, the first widget's own too, sets
  them all (`SettingsSlider.Held`). Tests `SharedRowLinesTests.S20122_`.
- **[S-20466]** **A number's step and what it is rounded to are two things** (`SettingsSlider.Grain`, finer than `Step`; `MenuSlider`):
  shares owned step by one and keep 8 decimals. A number whose typing has rules of its own brings its reader
  (`SettingsSlider.Read`, `WidgetMenuLines.Number`'s `read`); what that refuses is put back as any number box does ([S-2309]).
  Tests `WidgetMenuLinesTests.S20466_`, `StockMenuTests.S2776_S20466_`.
- **[S-20467]** **A head says what it holds open as shut**, an expander's as a choice's: the value stays at its end while its rows
  stand open under it.
- **[S-20468]** **The guard holds the lines too** ([S-20130]): a button built in the pages' own code, in a module's lines or in the
  SDK's shared ones fails it as an input does. A file whole inside `#if DEBUG` (the owner's tools in the gallery) is no
  shipped surface. Tests `SettingsInputGuardTests.S20468_`, `S20130_`.
- **[S-20469]** **The rows of one level all have an icon, or none has** (R22 of [S-2374]). Apart from it: a value that shows itself at
  the row's end (a name, an icon, [S-20335]), options, headings, notes and the user's own things.
- **[S-20500]** **A slider with steps shows a tick for every stop, the thumb always on one** ([S-20122]): Windows' tick bar leaves out every
  second tick once they come close, so the track draws its own (`SlideTrack.Ticked`), placed by the thumb
  (`ShellMetrics.Page.StopAt`). Nine stops are the most any widget has (the agenda's Date range, Timeframe, a stream's
  Refresh). Tests `SettingsInputTests.S20500_`, `WidgetMenuRulesTests.S20500_`.
- **[S-20501]** **A button that stands alone in an opened card starts its words where the names of the rows round it start**
  ([S-20121], `ShellMetrics.Page.FootAt`, `FootPad`), its glyph where it has one. Test `SettingsInputTests.S20501_`.
- **[S-20502]** **A path box shows the end of a path too long for it while it is not typed in** ([S-20126], `PathWords.End`): whole
  folders go from its start, "…" in their place, and a name too long by itself loses its start; the whole path is the box's
  tooltip and its text once it has the keyboard. Tests `SettingsInputTests.S20502_`.
- **[S-20503]** **Every colour row has one icon, a colour's** (the eyedropper), wherever the rows of its level have one: R22 holds it, and
  R13 lets two colours wear the same one. Inside a card it goes with its neighbours' ([S-2348]).
- **[S-20504]** Debug: the lists a page offers (drives, Bluetooth devices, batteries, sound outputs, graphics adapters, displays) are
  installed once over `AppServices.Lists`, this PC's; a render on the sample machine ([S-1931]) sets the sample PC's there.
- **[S-20485]** **The app-layout editor asks with the settings pages' inputs** (WR-128: "do this for all the settings inputs. all of
  them."): its window ([S-1411]) is one `PageView` whose rows are settings lines: Name; the picture of the panes; and for the
  pane chosen in it (`AppLayoutPane.Lines`, Core) Opens (App, Web address, File, Folder, an inline choice), then the thing itself:
  an app in the search of [S-2308] over the Start menu's, read as the first search asks; an address in a text box; a path in one
  with Browse ([S-20126]). While the pane opens something, "Move it if it is already open" (an app or a file) is a switch and Clear
  a button; an emptied box clears too. A cleared pane keeps its kind. The lines are keyed by pane and kind, so a text typed for one
  pane is never another's. (Tests `AppLayoutPaneTests`.)
- **[S-20486]** **One pane of the picture is the chosen one**: ringed in the accent, its rows under the picture; a click (or Enter)
  on another chooses that; one that went (removed, undone) leaves the first chosen.
- **[S-20487]** **What a pane cannot open is refused under its name** (`AppLayoutPane.Refusal`): what `LaunchTargets` refuses, in its
  words; a path where an address belongs and the other way round.
- **[S-20392]** **A graph's span is a slider with its steps** ([S-20122]), shortest first: a single metric's hours, the ping statistics' window (10 to 300 probes) and a stock's Timeframe (1 day to 10 years).
- **[S-20393]** *(Replaced 2026-12-25 by [S-23849].)*
- **[S-23400]** *(Replaced 2026-12-25 by [S-23849]: the sources stand in About, once, no more on each widget's page.)*
- **[S-23849]** **The data sources are listed once, in About** (owner, 2026-12-25, WR-231: "the sources in the individual widgets should not be shown
  there anymore, all the sources should be listed under an own section in about"): the About tab's last card, **Data sources**, closed until it is opened ([S-24375]); in it, each
  service with the icon of what it is used for, its name over that use ("Weather"), and a button with its address that opens its site through the one launcher.
  What its terms ask for stands under it: Open-Meteo's licence with a button to its text (CC BY 4.0), and the Copernicus service's own sentence with the year.
  No widget and no widget's settings name a source. They are Open-Meteo (weather, rain), the Copernicus service (CAMS; air, handed out by Open-Meteo), the European
  Central Bank (exchange rates), Yahoo Finance (stocks), CoinGecko (coins), Bing (the photo of the day) and ipify (the public address). What is the user's own
  (accounts, feeds, streams, a host pinged) is no source. The list is `DataSources.All`; a widget says its own in its descriptor
  (`WidgetDescriptor.Sources`, from its config; a metric's `MetricKind.Sources`). Tests `DataSourceTests.S23849_`: what a kind says is what it asks for, a module
  that reads the web without saying whose it is fails, and so does a source that is not on About's list; `SettingsMenuTests.S23849_`.
- **[S-20394]** **A coordinate is a number in its range** ([S-20123]; `SkyPlaceRows`): latitude 90 and longitude 180 either side
  of 0, to four decimals, on a slider or typed; a number past the end is the end, no number is not kept ([S-171]). They are
  asked only while there is a place: one of the two alone is none. Test `SunMenuTests.S3107_`.
- **[S-20129]** **Every action is an entry of its own** (owner, 2026-12-22: "support and privacy policy should be their own two
  entries"): two actions one after the other stand one under the other, never side by side in one row.
- **[S-20128]** **A page may have tabs** (`SettingsPage.Tabs`, made by `SettingsPages.Tabbed`): the one tab strip ([S-2345], `PageTabButton`),
  each tab its lines parted by the one rule ([S-2301]), so what was a folded section stands open on its tab under its words. A
  deep link opens the tab its row stands on. Tests of [S-20122]..[S-20128]: `SettingsInputTests`, `SettingsMenuTests.S20128_`,
  `WidgetMenuLinesTests.S2012x_`, `SharedRowLinesTests.S20122_`.
- **[S-20310]** **The General page is three tabs** (owner, 2026-12-22, WR-131: "the general settings should get tabs as well and
  expand the individual sections more then"; 2026-12-26, WR-235: "data should be moved into the general tab again", "move the versions over to
  about as well"): **General** ([S-2315]), **Licence** ([S-3570], [S-23620]) and **About** ([S-3580]). A tab of one
  subject shows its rows directly; the General tab heads its groups. The strip fits the flyout's 580.
- **[S-24374]** **The language is the General tab's first setting, and Data its last section** (owner, 2026-12-26, WR-235: "in general the language
  should be the first setting", "data should be moved into the general tab again"): the app's own rows, then under **Data** the settings file ([S-3575]) and Uninstall Themia ([S-3582]). Tests `SettingsMenuTests.S24374_`.
- **[S-24375]** **Data sources is folded in About** (owner, 2026-12-26, WR-235: "data sources should be behind an expand panel"): the
  About tab's last card, the page's own expander ([S-2302]), closed when the tab opens and remembered nowhere. What stands in
  it is not laid out until it opens, so the long list costs the tab nothing. Tests `SettingsMenuTests.S24374_`.
- **[S-20311]** **Every way in opens the tab its row stands on**: `SettingsPages.PathTo` finds every key of the page, a tab's own
  (its first section) and a section's too; one that lands on the section its tab names stands at the page's top.
- **[S-20312]** A question asked after a step of its own (an import's, [S-3577]) shows the tab its row stands on,
  whichever was shown while Windows' dialog was up.
- **[S-20313]** **No text on the General page only explains** (owner, 2026-12-22: "remove texts like these"): but for who can buy Pro, which the owner asked for ([S-24778]); a note there says how
  something stands or went. An action of a tab is a row of its siblings' shape, its words before a button at its end.
- **[S-2306]** Every setting has **exactly one page** (`SettingsMenuTests.S2306_`): every setting line of
  the section builders, Display ▾'s and View ▾'s lines stands once on one page, and the ownership guard
  ([S-3592]) walks the pages, each section a level of its own. Two kinds of stored setting are on no page of the bar: how often a source
  is asked, on the pages of the widgets it feeds ([S-20660]), and a regional format, on the pages of the widgets that write it ([S-24373]). A deep link names a row by its key
  (`SettingsPages.PathTo`: its section, the rows down to it).
- **[S-2307]** A sub-page's **back head**: Escape or the head goes back to the page it stands on.
- **[S-2308]** The **inline pickers** (Karpo's §670–§676): every choice of one, every colour, every font,
  every icon and every lookup is a card that opens, never a popup or a drop-down: its head shows the
  icon, the name, what holds (a colour's swatch and words, a choice's words) and a chevron (up while
  open); opened, the picker stands inside the card under a hairline on Windows' secondary card fill, from
  the row's name in ([S-20120]). One card is open at a time, scrolled to the top of the flyout as it opens. A **choice**: radio rows
  36 tall, more than six in up to three columns of at least 180. A **lookup** (the language, a place, a
  time zone): a search box over at most eight results and a status line ("3 found", "No results",
  "Searching…"), the card the same height whatever is typed; its own options filtered as typed
  (`SettingsMenu.Matches`), a search that asks as typing settles; Enter picks the first. A **colour**:
  Karpo's picker ([S-1574]: the swatches' column beside the mixer, the hex row under them). A **font**: the font picker and Add fonts. An **icon**: the icon picker.
- **[S-13606]** **One search, everywhere** (owner, 2026-11-19: "the stock symbol search looks different to how the other
  search sections look. make sure that everywhere these are the same."; "the widgets have to much variance in themselves.
  they should reuse more of the same components."): every box Themia searches as it is typed into is the one
  `SearchBox` (Themia.Sdk.WinUI): a lookup's (the language, a place, a symbol, a currency, a zone, a device, an app to
  limit), the add page's, the icon and font pickers', the Contacts and Folder widgets' and the layout editor's apps.
  It is Windows 11's search box (WinUI's `AutoSuggestBox`, as Karpo's search field, `karpo-app` `MenuTextField`,
  docs/widgets.md §641) in **two sizes, one component** (`SearchSize`; owner, 2026-11-19: "layout shifts for these kind
  of inputs should never happen. fix for all the widgets"): the **field**, where a search is always there (a page's
  lookups, the add page, the pickers, a widget's Search box setting): 32 tall, the clear button and the magnifier at
  its end, the placeholder greyed, no spelling marks; and the **line**, where a widget opens a search on demand (the
  folder's tool-line Search, the contacts' card-menu Search with the box off): it stands in exactly the box of the line
  it opens on (`SearchBox.StandIn`, [S-13950]), as tall as that line, the magnifier in the line's lead slot and the
  words in the line's type, no frame, fill, clear button or magnifier button (Escape empties it, then folds it away),
  the accent line at its foot inside the line while it has the keys. Its keys are the field's ([S-13607]). Every lookup's answers are the same rows (`WidgetMenuLines.Found`): a radio row 36 tall, its words alone (no
  glyph, no link colour), the one in force dotted (one at most); the lookup's line leads with what it finds' glyph
  (the stock symbol's with the Stocks glyph, never a magnifier).
- **[S-13607]** **One key rule** (`SearchKeys`, Karpo's §641): in the box Enter takes the best result, Down goes to
  the first; Escape empties the box (from a result too) and an empty box's Escape lets go (a page's picker closes, a
  widget's box folds away); Up on the first result, Backspace and a letter typed on a result go back to the box.
- **[S-13608]** **One status line** under a lookup's results (`LookupStatus`, Caption, secondary): "Searching…" while
  what is typed is asked, else the answer's own word (no match, offline, a symbol no service could look up: never a row
  among the answers, never counted), else nothing while nothing is typed and nothing is listed, else "No results" or
  "N found". The icon and font pickers say their "No … matches" in the same line's look.
- **[S-24101]** **A search that takes a while is seen to search** (owner, 2026-12-26: "add a search animation when searching for a location or other in other
  lists that might take a while to load."): while a lookup asks, a ring turns beside "Searching…" and three rows stand where the results will
  (`WaitingRows`): a result's circle and words as bare shapes, breathing one after the other. They come in after 180 ms, so an answer that is there at once
  shows none, go on over the next letters, and stand still with Windows' animation effects off. The results' room is the same with and without them. A list a
  page still reads (an account's calendars, its task lists) has the ring beside its sentence. A File query that has found nothing yet has the same rows
  ([S-24246]).
- **[S-13609]** A lookup asks once typing settles (`SettingsSearch.Settle`) and the latest question wins
  (`LookupAnswers`): an answer to anything typed before is dropped, so a slow answer never replaces a newer one.
- **[S-24510]** **An answer in hand is shown at once**: a search that asks nobody (a currency, a time zone, an account's people read already) has its answer before the question
  returns, and `LookupField` draws it, never the waiting rows of [S-24101] over it. Until 2026-12-26 it drew the answer and then the waiting over it, so such a search said
  "Searching…" for good. (Check `typing`.)
- **[S-24520]** **Quick picks while nothing is typed** (owner, 2026-12-26: "if nothing is typed it should show a few stocks already in a grid, like nvidia, apple,
  microsoft, etc, for quick picking"; `SettingsSearchAnswer.Tiles`, `QuickTiles`, `ChoiceTile`): where a search gives them, tiles of one size (52 tall, at least 140 wide, 8
  apart, three across the page) stand where the results will: a short word over its name, the one that holds with the accent rim and the check, as a style's tile ([S-24352]).
  At most twelve, whole ones, in the results' room, so the card stays as tall. What is chosen by default stays a line over them. Typing puts the results in their place, an emptied
  box brings them back; the status line says nothing. No service is asked and nothing is waited for. Down goes from the box to them, the arrows, Home and End over them (mirrored in a
  language read from the right), Up from the first row back; Enter takes the one with the keyboard, and in the empty box takes none. (Tests `QuickTilesTests.S24520_`, check `typing`.)
- **[S-24523]** **An answer in hand is asked for again at every drawing** of its lookup (`LookupAnswers.Forget`): what one line's pick changes in another's (a pair's two sides) is
  said there too. An answer waited for is kept as it came. (Test `S24523_`.)
- **[S-16409]** **Only the user's words are typed**, and a question cut short is asked again (owner, 2026-11-23: *"when
  searching for a place it can go into an infinite reload loop"*). A lookup's card drew its search box anew on every
  answer (until [S-23820]); WinUI raises a box's words set from code later, after the page's next drawing, so the box drawn anew and the one
  it replaced each said their own words: taken as typing they flipped what was typed between the two for ever, every flip
  drawing the box anew and asking again, no answer ever staying ("Searching…" reloading). What is typed changes only by
  the user's typing (`SearchBox.Typed`: the box's own user input, its Escape, a letter or Backspace typed on a result) in
  the box the page shows now (a box drawn over says nothing), and only to other words (`LookupTyping.Types`). Each lookup
  has its own question out (a lookup's newer question cancels only its own older one), and a question cut short (the page
  went, a newer one of its own) is forgotten (`LookupAnswers.Drop`), so it is asked again when the lookup is drawn rather
  than saying "Searching…" for good. Tests `SearchRulesTests.S16409_`.
- **[S-23820]** **What is typed is the user's** (owner, 2026-12-25: *"the search for the places is bugged … sometimes it misses
  a key or deleted entered text. seems like an update and synchronization issue"*). A page drew the card of a box anew, box
  and all, on every letter, answer, save and unrelated change of the state, with the words it knew: the search box says a
  letter only 150 ms after it, and any other box says nothing until it is left, so what was typed in between was gone
  ("Winterthur" typed over late answers became "Wt"). Now one rule for every text input (`TypedWords.Held`, on a real box
  `TypedBox`): **while a box has the keyboard and holds words not given yet (or an input method composes in it), nothing
  writes into it, replaces it or moves its caret.** Its card stands as it is (`KeptCards`, `CardMarks.StandsAs`: open where
  it was; a card the user folds is drawn) and is drawn with what changed meanwhile once the words are given (Enter, a pick, a
  step), taken back (Escape) or the box is left, never under a press (`PageView.Owed`, [S-2346]). A form's field, whose
  letters change the lines round it, stays in its row while the other rows of its card are drawn (`CardSplice`). A lookup's
  results and status line change in place (`LookupField`), whatever is typed or answered; its box is drawn anew only with its
  card and then with the words standing in it. A control that stands keeps its focus, caret and selection (they are put back
  only where it was drawn anew). A text that cannot be kept stays in its box, why under the name, until it can or Escape
  takes it back; a font's or an icon's search goes on in a picker drawn anew. Held by `--check typing` (every kind of box
  typed into while the state changes and answers come late and out of order), tests `SearchRulesTests.S23820_`,
  `KeptCardsTests.S23820_`.
- **[S-23821]** The same in a widget: Enter in an add row takes the item and empties the box that stands (a new box takes keys
  only once it is loaded, so the next item's first letters hung on how soon that was); a file being renamed keeps its box while its folder
  changes, which is drawn once the name is given; a note is never loaded over a word being composed ([S-1348]).
  `--check typing` too.
- **[S-16720]** **A pick dots its row at once** (owner, 2026-11-23: *"when i click a city like Gais in the dropdown select
  once it does select it in the background but it does not show the blue selected dot. fix this."*). A lookup's answer says
  which row is in force when it comes; the page is drawn again from the answer it holds after a pick (the lookup's card drawn
  anew as its line now names the place), so before, the row picked was drawn undotted though the place was stored. Now a pick
  moves the dot in the answer held (`SearchPicks.Picked` through `LookupAnswers.Change`): the row picked holds, no other; and
  the lookup's card is drawn again with it whatever else changed (a kept card, [S-2361], would keep its rows). A place found is the one held by the name the pick stored
  (cut where the config cuts it) or by its coordinates (`PlaceQuery.Holds`), so the same search asked again dots it too.
  Tests `SearchRulesTests.S16720_`.
- **[S-2309]** A number typed into a number box is read in the units the box shows (`NumberEntry`: the
  digits, one decimal mark of either kind, a minus; "42 %" is 0.42 of a fraction, "1.5 s" 1500 ms), then
  held to the range and the grain (`MenuSlider.Snap`); nothing that reads as a number restores the box.
- **[S-2310]** **Things** (Karpo's `OptionThing`, `karpo-app` `Karpo.Core/BarLooks.cs`, docs/widgets.md §585, §638):
  one of the user's own (a view, a display, an account) is a card that opens in place on its section (`SettingsSubmenu.Card`), never a
  section of its own: its head the icon, the name, a caption under it (`Caption`: where a view is shown, a
  display's resolution), what it holds at its end in Caption, open as shut ([S-20467]),
  its icon buttons (`Tools`: a view's Duplicate and Delete, an account's Remove; their keys work while the head
  has the keyboard) and, where it is put in order (`Order`), Windows' gripper at its head's start (Karpo's §551
  handle, moving nothing, [S-20641]): the whole card dragged by it, or
  Ctrl+Up / Down on its head. Opened, its rows' names under its own ([S-20120]); a picker inside is folded ([S-2348]).
  Nothing on a page acts on "the selected" view, display or account.
- **[S-2311]** The Appearance's **preview** (Karpo's §592, §613, §671; `AppearancePreview`): first on the page and
  bare (no card), the page's width and as tall as its picture at that width (it keeps its aspect), radius 4 with the
  card's hairline: a stretch of the display's own desktop (its blurred wallpaper, [S-2112], at the display's size,
  scaled down) with a **bento** of real cards on their samples ([S-11850]): `AppearanceBento` (Core, pure), 6 × 2
  bento cells, each 14 grid cells square ([S-06]: 140 DIPs on a 10-DIP grid), the tiles 2 grid cells apart, five
  cards packed with no hole and no overlap ([S-24353]). Each
  box holds its kind's least size; a kind whose size follows a count shows what its box holds ([S-2442]). The bento
  stands in the display's middle on its grid lines, placed as the desktop places cards so their frost is the
  desktop's. The card draws them in the design as it stands: each
  change of the state paints them again; only a design replaced whole builds them again. It sets nothing
  and reads nothing live: the samples, the sample PC's readings and the preview's one ticker. Built once and kept from
  one opening of the page to the next while edit mode lasts, its ticker paused while the page is shut, its ticker and
  sample world gone as edit mode ends ([S-2364]). Tests `AppearanceBentoTests.S2311_`,
  `AppearanceBentoKindsTests.S2311_`.
- **[S-2312]** **Accounts** (Karpo's Accounts page, `Karpo.Core/OptionAccountRows.cs` `Page`): under **Your accounts**
  every account a card (its provider's logo or glyph, [S-20650], or the warning while it needs signing in again; its name; its address
  and provider under it, its provider alone where its name is its address; at its end Sign in again where it needs that, never what it holds
  (owner, 2026-12-31: "the 12 events and 3 tasks should not be shown in the account overview"); **Remove** its icon button, the bin, asked first in place in its card,
  [S-2351]). Opened: what holds
  against it and the way back in (the sign-in or the form, in the card), its Nickname (owner, 2026-12-31: "nickname should be shown at
  the top in the expand panel"), a reading per kind, the grant page, how a sign-out went. "No account yet" where there is none. Under **Add an account** each way is
  named for its provider or server, its kinds under its name ("Mail, Calendar, Contacts, Tasks"): a provider a row with Add at its end, a
  server a card opening on its form's fields ([S-20337]). Nothing is a page of its own.
- **[S-20650]** **An account shows its service's own logo** (owner, 2026-12-23, WR-167: "for the microsoft account or also other account
  types add the microsoft logo"; read as: every account type its provider's own logo wherever it shows an icon): on its card under
  Your accounts and on the card that adds one. A provider states its logo (`IProviderModule.Logo`, a `MenuPicture`): **Microsoft**'s
  four squares, **Google**'s G. A type that is a protocol and no brand (IMAP, CalDAV, CardDAV) keeps its glyph; an account that needs
  signing in again keeps the warning in the logo's place. The shapes and their colours stand in one place (`BrandLogos`), the
  brands' own on light and dark, never theme tokens; drawn as vectors in the icon's slot (`MenuPictures`), so sharp at every scale
  and no row moves. Tests `SettingsMenuTests.S20650_`.
- **[S-2313]** **Views** (Karpo's Layouts, `LayoutsRows`): under **Your views** every view in the user's order a card:
  its mark in its colour, its name, under it where it is shown ("Shown on this display, LG HDR WQHD"; "Not shown on a
  display") and its widgets; at its head's end **Show on this display** ([S-20334]), **Duplicate view** ([S-900]) and **Delete view** (Delete; asked first
  with what goes with it, in Windows' dialog, [S-3727]; greyed on the last view, [S-12]) and the grip ([S-901]: dragged or Ctrl+Up / Down,
  `AppHost.ReorderView`). Opened: **Name** (a text box, `ViewOps.Rename`, [S-1707]), **Icon** (the icon picker, its
  default the initials, [S-903]), **Colour** ([S-3810]), **Desktop icon size** and **Desktop icon layout** ([S-24430]), **Align icons to grid** and, while it is on, **Space between icons** ([S-25100], [S-25101]), **Background image** ([S-24433]), nothing about screen sizes ([S-20890]). Then **Add a
  view**, one button that leads into add-view mode ([S-24390]). A view chip's View settings opens the page at that view's card ([S-3546]). Keys hold the ids
  (`view:<id>/name`).
- **[S-2314]** **Display** (Karpo's Displays, `DisplayThing`): under **Displays** every connected display in Windows'
  order, never moved, a card: its name, under it its resolution (and "Themia is off here"), **This display** at its end on the
  page's own ([S-20330]). Opened, everything of that display: **Show Themia here** ([S-845], [S-3545]), **View** (each
  view with its mark, [S-19]), **Widget scale** ([S-850]), **Show desktop icons** ([S-24803]) and its **View
  bar** ([S-3544]). Then under **All displays** what they share ([S-3545]). Every line names its display
  (`display:<id>/scale`); the host's writes take the display (`SetScale(displayId, …)`, `Show(displayId, …)`).
- **[S-2315]** The **General** tab ([S-20310]): first the app's own rows, the Language (a lookup, [S-24374]), Start with Windows, Pause
  during full-screen apps and, under Desktop, Open items with ([S-24971]), the key that shows the desktop over the windows ([S-25086]) and the double-click on the empty desktop ([S-24967]) ([S-3525]; no Quit Themia, [S-3532]; there is no Snap to grid, [S-06]); then **Data** ([S-24374]): the settings file ([S-3575]), the backups ([S-24989]). The regional
  formats are the widgets' ([S-24372]). Motion is the Appearance's ([S-2316]).
- **[S-23643]** **The desktop icons have no line on the General page** (owner, 2026-12-25: "desktop icon settings should be removed
  from the general settings as they are already accessible via right click"): their size ([S-5593]), their layout ([S-13970])
  and their grid ([S-25100]) are the view's ([S-24430]): the desktop's own menu, View › ([S-5557]), sets the view in sight (what clicks do is in no menu and has its section, [S-24967]), every value of each a line there, and the view's card any view. Tests `SettingsMenuTests.S23643_`.
- **[S-2317]** **Karpo's components, one to one** (`karpo-app` `Karpo.Dock/SettingsPanel.Layout.cs` `PanelMetrics`,
  `SettingsPanel.Paint.cs`, `SettingsPanel.Picker.cs`; docs/widgets.md §548, §551, §578, §592, §670), drawn with
  Themia's tokens (`ShellMetrics.Page`, `Fluent`, `ShellRole`), checked against Karpo's code 2026-11-15:

  | Karpo | Themia (`PageView`) | measure |
  |---|---|---|
  | section heading (`Heading`, Body Strong) | `SettingsHeading` / a section | 24 after the last group, 8 over its cards |
  | card (`CardBackground`, stroke) | `Card` | radius 4, 4 apart, a gutter (16) round the page |
  | one line / two lines | `Lay` | 48 / 60 (Body over Caption), icon at 16, name at 48, control 16 from the end |
  | toggle row | `SwitchField` | 40 × 20 switch, "On"/"Off" 12 before it in a room of 40 |
  | number, text, choice box (`ControlWide`) | `NumberBox`, `TextBox` | 240 × 32 |
  | picker head (`PickerHead`) | `HeadEnd` | value in Body, secondary, 12 before the chevron's room (36); picture 8 before |
  | expander (`Expander`) | `HeadEnd` | shut: value in **Caption** 12 before its buttons or the chevron's room; open: none |
  | thing's buttons (`Tools`) | `ToolButton` | 32 squares, 4 apart, ending at the chevron's room |
  | handle (§551 `Handle`) | `Grip` in `Lay`'s lead | 16 × 32, at the card's edge; icon and name as on every card ([S-20641]) |
  | chevron (`ChevronIn`) | `ChevronOf` | 12 glyph, its middle 20 in from the control's end |
  | link (`Link`) | `LinkRow` | value in Caption before the chevron |
  | note / reading with a picture (§579) | `NoteRow` | name in Body over its Caption line, value in Caption at the end |
  | row that acts (§521) | `CommandField` | what it does in Body, a standard button of its words (120..240, 12 in) at the end |
  | row that only acts (§578 `Foot`) | `FootButton` | no card, hyperlink look (accent text), from the cards' start, 8 apart |
  | button beside a row (§638 `Beside`) | `BesideRow` | a standard button at the line's end |
  | header card (§529 `LayHeader`) | `HeaderCard` | 80 tall: 48 tile 16 in, glyph 24, name 20/28 semibold over Caption 16 after it, 32 icon buttons 4 apart |
  | tab strip (§592, SelectorBar) | `PageTabButton.Strip` | 40 tall, words 12 in, 4 apart, 3 × 16 accent pill, 8 under the card before and over the cards after |
  | inline picker (§670) | `Body` | under a hairline on the secondary card fill, 12 in; options 36 tall |
  | (an inline picker's body) | `AskSection` ([S-2351]) | under a hairline on the secondary card fill, 12 in, its parts from the names' column (48) to 16 from the end: a 32 field and its accept (a standard accent button, 120..240) 8 after it, why in Caption under the field; or the question in Body, what goes with it in Caption, its action and Cancel 8 apart |

  Not Karpo's: a number's slider row ([S-3731]) is a 240 number box, as Karpo's steppers; Karpo's popups (§633), its
  value resets (§613) and a mixed row's own values (§529) have no Themia counterpart (every picker is inline, no
  value has a reset of its own; Mixed says Mixed, [S-2376]); a page's head is its first section's heading, as Karpo's.
- **[S-2318]** **Rows that act, as Karpo's** (`CommandField`; Karpo's §521, §578, §638): a row that says what it does
  (`Caption`) is a card, its icon and those words before a standard button whose words are the row's (its value in
  Caption 12 before the button); one with nothing to say is its button alone, no card: a hyperlink button's look (its
  glyph and words in the accent's text colour, the critical colour for a danger), on a page from the cards' start 8
  under the card before it, in an opened card its glyph where the rows' names start; how it went under it in Caption. A
  reading may carry a button in its line (`SettingsReading.Beside`: a site). A row that asks first is no action row: it
  is an ask, its card opening in place on its question ([S-2351]).
- **[S-2316]** **Appearance**: the preview ([S-2311]), then the **Style** ([S-24352]), **Make it yours** ([S-24351]) and **More**
  ([S-24355]). No tabs.
- **[S-24351]** **Make it yours: six settings, in plain words** (owner, 2026-12-26: "the appearance settings are a little hard to work
  with, there are many settings and it is not immediately clear for what each setting is", and the first of three proposals chosen):
  **Mode** (Follow Windows, Light, Dark: three buttons in the row, `ChoiceLook.Buttons`), **Accent colour** (dots in the row,
  [S-24846]), **Cards**
  (a slider whose ends say Clear and Solid, `CardSolidity`: at 0 there is no card, at 1 nothing is seen through it, the colour stays
  either way, [S-24350]), **Corners** (Square, Rounded, Round, each its picture: 0, 8 and glass's radius; a radius between them holds at
  the nearest), **Font** ([S-24841]) and **Text size** (50 to 200 %). Tests `SettingsMenuTests.S24351_`, `AppearanceStyleTests.S24350_`.
- **[S-24841]** **Font stands on the Appearance page itself** (owner, 2026-12-31: "font should be a setting in the appearance page, not in the more
  page only"), before Text size; More has it no longer: one setting, one place. Test `SettingsMenuTests.S24351_the_page_is_`.
- **[S-24846]** **Every colour is picked from dots in its row** (owner, 2026-12-31: "the card color selector should be the same component as the
  accent color selector under appearance"; "generally all the color pickers should be made like the accent color picker"): at the row's end its
  default (where it has one), Transparent (a fill's, slashed), the colour that holds where it is none of the dots, six of the table its picker
  offers (`ColorPresets.Dots`: an accent's, a surface's, or the first of a table of the setting's own) and a **+**. A dot sets its colour at once and is
  ringed while it holds; the + and the rest of the row open the whole picker in the card ([S-2317]). Widgets that differ: none is
  ringed and the row says Mixed under its name. One component for the app's, a widget's and a view's colours (`DotsField`); no setting has another.
  Test `SettingsMenuTests.S24846_`.
- **[S-24848]** **The dots are the colours in use** (owner, 2026-12-31: "the colors that are shown in the selectors should be the colors that other
  widgets already have set for that are set for other properties (after the ones that are set for that specific property)"): of the six, first the
  colours set for the same thing (`ColourUse`: an accent, a card, a border, items, their text, a view, an outline, a pen, a calendar), then those set
  for anything else, in every view and in the app's own look, each once and the most used of its half first; the table's fill what is left
  (`UsedColours.Of`, `ColorPresets.Dots`). What the selected widgets hold for it stands before them as [S-24846] says and is not counted, so a pick
  moves no dot; the app's own colour for it is Default's. A config with colours of its own names them (`IColoured`). Tests `UsedColoursTests`.
- **[S-24844]** **An icon is picked from its row as a colour is** (owner, 2026-12-31: "the icon picker should also have the same preview of a few
  icons as the color picker has with the colors"): at the row's end the default (a view's initials, else the picker's cross), the icon that holds
  where it is none of the others, the first six suggested ([S-1801], `FluentIcons.Quick`) and a **+**; the one that holds is ringed, so the folded row
  always shows it. The + and the rest of the row open the whole picker ([S-1803]). Test `SettingsMenuTests.S24844_`.
- **[S-24847]** **A pick leaves the open picker as it is** (owner, 2026-12-31: "when i select an icon in the icon picker the whole list refreshes. fix
  that"): the page is drawn again round an icon's or a font's open picker (`PageView.RoundPicker`, `CardSplice`), which stays the same list, scrolled
  where it was, and only marks what holds now (`ISearchPicker.Hold`). Before, each pick built the picker anew and scrolled it. `--check typing`.
- **[S-24352]** **A style is a tile that shows both its sides**: a small card with a title, a figure and a graph over the display's
  wallpaper, light before a leaning line and dark after it, drawn from the style's own values (`StylePicture`), its name under it, the
  one that holds rimmed and checked. Eight stand there, those that differ most first (`StyleTiles.Order`); **All 15** at the head's end
  opens the rest, Fewer closes them; the one that holds is always among the eight. The head says that every style has a light and a dark
  side, or that the style was changed. Tests `AppearanceStyleTests.S24352_`.
- **[S-24353]** **The preview stays in sight**: it is pinned over what scrolls, on the page and on More (`SettingsPreview.Pinned`,
  `PageFlyout`), so it is flat, two bento cells tall, and has every part a setting changes: a large number (Clock), a list's rows (Tasks),
  a month (Calendar), a graph (Download) and a bar with its empty part (a drive). Tests `AppearanceBentoTests.S24353_`,
  `SettingsMenuTests.S24353_`.
- **[S-24354]** **Glass from Clear to Clouded**: under Liquid glass the Cards slider is how clouded the glass is, one number moving its
  tint's four values together, the glass's own in the middle. At its clearest it keeps half the tint it takes over a busy picture. Test
  `AppearanceStyleTests.S24354_`.
- **[S-24355]** **More, a page of its own** (the row after Make it yours): **Text** (Title weight, Number weight, Text weight,
  Digits of one width), **Cards** (Card colour, Made of: Plain or Liquid glass, Blur behind widgets, Accent in the cards, Colours in the
  widgets, Border with its width, colour and strength), **Lists** (Item background, Item text colour, Lines between rows, Look of rows and
  tiles, Empty part of bars) and **Motion** ([S-3529]). **What else a style sets is the style's and no setting**: the frost's blur,
  saturation and brightness, the glass's glow, lens, rim, lift and dividers, the text levels, the vibrancy, the letter spacing, the
  items' strengths and the grain. A style keeps its own of each, so every style looks as it did; `--design` takes them all
  ([S-2142]). Test `SettingsMenuTests.S24355_`.
- **[S-20350]** **No line of Appearance does nothing** (owner, 2026-12-22, WR-136: *"the settings should neven not do something.
  the settings should change based on what other settings are selected"*): the rule of [S-20064] on the app's own page. What
  something reads now is worked out once a page from the rules the cards draw by (`AppearanceReach`); the app-wide fill always
  counts, and every widget with a fill of its own. **Not there**, the choice that decides standing above it: the
  border's width, colour and strength while Border is None; Border and those three under Liquid glass, whose rim stands in its
  place; Blur behind widgets while there is no card; Empty part of bars while Look of rows and tiles is Windows. **Greyed, saying
  why**, where a slider decides (nothing jumps under
  the pointer) or a setting of another group: Blur behind widgets while every background is opaque or at 0 % (under
  glass the switch stays, the lift stands on it); Accent in the cards and the glass's clouding while every card has a colour of the
  user's; the border's colour and strength at no width. Tests
  `SettingsMenuTests.S20350_`: over every combination of the deciding settings no line is offered of which no value
  changes what the look's own rules draw. Renders `page-<theme>-appearance-decides-*`.
- **[S-20353]** **Motion's lines that do something**: a moment whose style is None has no Length and no Play it now; while
  Windows' animation effects are off every line of Motion, Smooth graphs too, is greyed and says that is why ([S-1010],
  [S-2375]). Tests `SettingsMenuTests.S20353_`, `S3529_`.
- **[S-20354]** **The selection's own look rows are setting lines** (`SelectionPage.Ground`, `Align`, `Image` [S-24838]): what holds, or Mixed
  while the selected widgets differ, and the choice that holds picks nothing; Remove image is there only while a selected widget
  has one. Scale is a slider with its number ([S-20123]). Tests `SettingsMenuTests.S20354_`.
- **[S-24836]** **A choice of two or three short words is buttons in its row, as Mode is** (owner, 2026-12-31: "style card or transparent should be
  a selector like the Mode selector under appearance"; "same goes for graph type"; "same goes for title bar"): a widget's **Background** (Card,
  Transparent), a graph's **Graph type** and **Title bar** (Top, Bottom, Hidden) are ([S-24881]). Where the selected widgets differ, no
  button is down and the row says Mixed under its name.
- **[S-24881]** **Every choice of two or three fixed options is buttons in its row** (owner, 2026-12-31: "when a select box only has two or three
  options (hardcoded ones) it should be an inline selector and not an expand section. fix this everywhere. properly add text or icons to the select
  options where applicable"): `SettingsChoice.Look` decides it for every page and widget, no line says so itself. More options, and options that are
  found (drives, adapters, accounts, devices, meetings, views: `Found`), open on their list. An option with a picture of its own has it before its
  words. Where the options would cut the row's name they stand under it, and one over the other where they are wider than the card: never cut.
  Test `SettingsMenuTests.S2302_`.
- **[S-2320]** The **bar** (`EditBar`, laid out by `EditBarLayout.Lay`): one row 48 DIPs tall (8, a 32
  control, 8) centred on each display's work area, on its top edge and melted into it ([S-24882]; it never moves, [S-2329]), Windows' ground,
  radius 8 at its foot, on a shadow ([S-24940]). Left to right: the pages' entries 4 apart (each 12, its
  16 icon, 8, its words in Body, 12; no fill or rim until pointed at); 8, a 1-DIP hairline 20 tall, 8
  (drawn only while something is selected, its room always kept); the **selection's room**, 256 DIPs
  always kept ([S-2324]); a 16 gutter; the **problems' room** (a 40 icon button while there are
  problems; Themia keeps no standing list of them yet, so the room stays empty); 4; **Add widget**
  ([S-3501]; a command bar's button as the entries, no fill nor rim until pointed at, as Karpo's "+ Add", its §575;
  owner, 2026-11-19: "the individual settings components between karpo and themia should bascially be the same ...
  same with the topbar"); 4; **Add icon** (as Add widget, [S-23460]); 8; **Done** (the one accent button, at
  least 80, ending 8 from the bar's end). One width whatever is selected and however many problems there
  are. There is no grip (the bar is never dragged), no Undo or Redo (Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z still
  step the history, [S-885]), no search, no fold and no close button.
- **[S-24882]** **The bars melt into the edge of the screen** (owner, 2026-12-31: "the topbar and also the screenswitcher as well they should connect to the screen edge, similar to how widgets
  melt together they should melt together with the screen edge and have a radius as well with which they melt together"; `EdgeMelt`): the edit bar, the row of a view being added and the view bar stand on
  the edge of the work area with no gap; where the bar meets the edge its side runs out into it in a curve of its own radius, as two joined cards meet, its free corners round. A view
  bar in a corner fills it: both its edges melt. (`MeltedGround`, `OutlinePath`.) Tests `EdgeMeltTests.S24882_`.
- **[S-2329]** **The bar has one place** (owner, 2026-11-15: "the topbar should never move"): it stands on
  the work area's top on every display, whatever is selected, and its flyouts hang under it; it slides in and out with
  edit mode ([S-23583]) and is away while a widget is held ([S-23581]). A
  selected widget its page covers is behind the page ([S-23421]). *(2026-11-14 to -15 it went
  to the foot while it or its flyout covered a selected widget; removed whole.)*
- **[S-2330]** **No toggle at the bar's root** (owner, 2026-11-21: "keep widgets from overlapping should not be a
  selectable option anymore"). *(2026-11-15 to -21 the bar had one, **Keep widgets from overlapping**, `EditBarToggles`,
  [S-11959]; removed whole with its setting. Retired 2026-11-15: the Snap to grid toggle; the grid is always on, [S-06].)*
  **Widgets always go over the
  screen edge** (owner, 2026-11-20: "widgets can go over screen edge should not be a setting anymore, they should
  always be able to go over the screen"; 2026-11-21: "the widgets should be able to go over the screen"): every gesture
  (moving, a block's move or resize, resizing, the arrow keys) may hang a widget over **every** edge, the monitor's own
  and a taskbar's alike ([S-6608]). The rules that stay: [S-6608]'s visible minimum (the whole cells that hold 32 DIP
  of every widget on the allowed area, `GridGeometry.Keep`), so no widget is ever lost off the screen or behind a taskbar, and [S-855]'s placement rule: what is placed, pasted or handed to another display lands clear of every
  taskbar of the displays showing the view (`GridGeometry.Land`).
  *(2026-11-15 to -20 a second toggle, **Widgets can go over the screen edge**, `design.overEdge`, kept the whole
  widget on the work area while off; removed whole. A state file that still holds the key loads with it dropped,
  one repair line, [S-1050].)* Tests `EditBarLayoutTests.S2320_`, `SettingsMenuTests.S2330_`,
  `EdgeOverhangTests.S2330_`, `AppStateStoreTests.S2330_`.
- **[S-2321]** The entry whose flyout is open is lit: the subtle fill and the accent's 16 × 3 pill at
  its foot. Each entry's words are its tooltip and its name.
- **[S-2322]** On a display too narrow for the bar the pages' entries
  show their **icon alone** (40 wide, their words the tooltip); then the selection's room narrows, never under 40; then Add widget
  and Add icon show their icon alone the same way.
- **[S-2323]** The divider stands between the pages and the selection only while something is selected.
- **[S-2324]** The selection's entry in its room (`EditBarLayout.Fit`): its natural width, cut short with
  an ellipsis where it does not fit but never under 12 + 16 + 8 + 40 + 12, else its icon alone.
- **[S-2325]** A page's **flyout** (`PageFlyout`, placed by `FlyoutPlacement.Place`): 580 DIPs wide (a 16
  gutter either side of 548 of cards), as tall as its page up to 70 % of the work area (then it scrolls:
  the wheel, Page Up / Down, Home and End), centred on its entry 12 under the bar, pushed in to stay 12
  from the work area's sides and its foot; radius 8, Windows' own colours always (the ground
  `SolidBackgroundFillColorBase`, the cards `CardBackgroundFillColorDefault` with `CardStrokeColorDefault`),
  never the widgets' look. No title: the entry names the page. The two galleries are windows of their own size ([S-14911]).
- **[S-2326]** Its **beak**: 8 tall and 16 across at its top, its tip over the entry's middle, held to the
  top's straight (the corner's radius and half the beak in from either end), so a flyout pushed in at a
  screen edge still points at its entry; the beak and the panel one shape; the shadow is the panel's ([S-24940]).
- **[S-24940]** **The bar and all that hangs from it stand on a shadow, with no outline** (owner, 2027-01-01: "remove the settings outline for karpo and the themia
  settings respectively. just add the shadow around the topbar and the setting pages"; `PanelLift`, `PanelShadow`): the edit bar, the row of a view being added, every page's
  flyout and the galleries' windows ([S-16558]), all round, at a flyout's measures (`ShellMetrics.Shadow`: 8 down, 18 % light / 42 % dark at the edge, gone 32 out), as
  shapes one DIP apart so no step is seen; on a side on the screen's edge it ends there. Karpo's settings cast the same. WinUI's `ThemeShadow` fell under the foot
  alone. No press lands on it. Tests `PanelShadowTests.S24940_`.
- **[S-24941]** **In high contrast a line in its place**: with Windows' contrast theme on no shadow is drawn, and each of them has a line round it, 2 thick, in its text's colour
  (`PanelLift.ContrastLine`, `SystemContrast`), over the page, so a card scrolled half out of sight never covers it. `--render editbar <dir> --only general` draws it (`-contrast`).
- **[S-2327]** **One flyout at a time**, nothing open as edit mode starts. A page's entry opens its
  flyout, or closes it again; another entry swaps it. It closes on Escape (after going back out of a
  sub-page or an opened card first), on a press anywhere that is not the bar or the flyout (which then
  does what it does: a press on a widget selects it; the galleries as every page, [S-23751]),
  when a gallery opens ([S-14910], [S-23460]), when a placement starts,
  and as edit mode ends; Escape with no flyout open backs out of placing, the selection, then edit mode
  ([S-1583]). Keys: Tab and Shift+Tab walk the bar then the flyout; Left and Right walk the bar (mirrored
  right to left); Enter or Space opens an entry; Down from the bar goes into the open flyout; F6 reaches
  it ([S-1975]); while the keyboard is in a flyout no edit key reaches the selection but Undo, Redo and
  F6. What the General and Accounts pages follow of Windows and the accounts is followed while one is
  open ([S-3525], [S-3559]).
- **[S-2328]** Debug renders: `--render editbar <outDir> [--theme light|dark] [--lang xx] [--only
  bar|pages|select]` draws the real bar on a stand-in display (`editbar-<theme>.png`, nothing selected;
  `-widget`, one widget, its flyout open; `-many`, two of a kind; `-mixed`, three of several; `-errors`,
  the problems' button; `-open`, General's entry lit; `-narrow` and `-narrowest`, 900- and 640-wide
  displays; `-add*`, the add page, [S-11712]; `-placing`), every page's flyout hung from its entry over a busy
  stand-in wallpaper, opened at a row as a deep link opens it, its picker open (`page-<theme>-general`,
  `-general-end`, `-general-motion`, `-general-language`, `-general-language-find`, `-general-advice`,
  `-general-temperature`, `-general-formats-own`, `-general-pro-*`, `-general-backup*`,
  `-general-about`, `-general-uninstall-*`; `-appearance`, `-appearance-style`, `-theme`, `-accent`,
  `-background`, `-border`, `-font`, `-replace`; `-accounts`, `-accounts-account`, `-accounts-add`,
  `-accounts-imap*`, `-accounts-caldav`; `-views`, `-views-icon`, `-colour`, `-rename`, `-delete`,
  `-many`, `-many-end`; `-display`, `-display-type`, `-position`, `-bar-views`, `-new`, `-end`), and the
  selection's page beside real cards in edit mode (`select-<theme>-covered` and `-covered-two`, selected
  cards under their page, behind it, [S-23421]; `select-<theme>-one`, `-style`, `-header`,
  `-background`, `-appearance-end`, `-two`, `-many`, `-toggle`, `-weather`, `-weather-location`,
  `-setup-weather`, `-desktop-icon`, `-vocabulary`, `-vocabulary-colour`, `-vocabulary-feeds`,
  `-vocabulary-confirm`, `-vocabulary-confirm-end`, `-fence`, `-fence-rules`, `-fence-found`,
  `-content-folder`, `-gallery`, `-gallery-layout`, `-gallery-picture`, `-device-batteries`, `-agenda-layout`, `-desktop-icon-own-target`,
  `-content-meetings`, `-contact-person`, [S-2351]'s `-vocabulary-add`, `-vocabulary-add-refused`, `-vocabulary-add-typed`, `-vocabulary-rename`),
  over stand-in hosts that reach neither Windows nor the user's state; then the
  edit markers ([S-31b]). `--render editbar` writes no `settings-*`, `views-*`, `display-*` or `props-*`
  pictures any more.
- **[S-2331]** **Every choice shows what holds** (owner, 2026-11-19: "the selects dont all show as selected. fix that
  too"): a choice's radio rows are a radio group of their own, named by the choice's row (`PageView.Options`; a
  lookup's finds by its row too; a lone radio row its own). One name shared by every choice on a page made them one
  group, so of the Display card's View, Type, Labels, Position and Size, or General's Formats, one option stood
  checked. Seen in `page-*-general-formats`, `page-*-display-type`. The popups' pictures (`--render menu`,
  `--render viewbar`) are laid on the in-app acrylic's fallback (#2C2C2C dark, #FFFFFF light; `RenderPng.SaveOnGroundAsync`):
  acrylic does not render to a bitmap, and a dark menu's white words read white on white.
- **[S-2332]** **A line of text a widget holds is typed in place** (owner, 2026-11-19: "the title and caption for
  example should show inline not under the additional menu. fix for all widgets"): `WidgetMenuLines.Text` (what it
  holds, its hint, its refusal, what keeping does) are the page's text box at the line's end ([S-2302]: Enter or
  leaving keeps it, Escape restores it, why not under the name), never a page of its own: a Header's Title and Caption,
  a countdown's and an alarm's Name, Day and Time, a habit list's interval, a stock's shares owned, a video stream's
  address, the tasks' words filter, a ping host and a sun's or moon's coordinates (a number is its number box,
  [S-2370]). On the page of several the box sets every holder (`SharedRowLines`, empty with the hint Mixed while they
  differ). A line asked once to make or rename something (a list's Add…, an item's Rename…, a path typed beside a
  folder picker), a fence's name and rules' texts and a desktop icon's Name ask in place, in their own card ([S-2351]).
  Tests `WidgetMenuLinesTests.S2332_`, `HeaderTests.S9602_`, the modules' menu tests (through `Typed.Ask`).
- **[S-2348]** **Inside a card, pickers are folded** (owner, 2026-11-19: "in the settings the second level of select
  sections should not be extended, right now in the display settings for example all of those are always extended.
  they should be folded by default"; Karpo's picker head in its expander, §682 `PanelRow.Folded`): a choice, lookup,
  colour, font or icon (and a list's item) inside an opened card shows its head (its name, what holds in Body, the
  chevron) and unfolds its body under its line on a click (`PageView._unfolded`; several may stand unfolded, all
  folded again as the card closes, a tab changes or a sub-page opens); a way in to one (`Open`, a render's click)
  opens its card and unfolds it. A card's own lines carry no glyph of their setting (Karpo's §644), their names where
  their level's stand ([S-20120]); a mark of their own (a view's, `SettingsLine.Marked`, a colour, a picture, a file's icon) stays.
- **[S-22968]** **A server's card shows the services it is for** (owner, 2026-12-25: "there should be shown the most famous mail server
  logos on the right side so that people know where to setup what. same for caldav and carddav"): under Add an account, at the head's
  end, their marks at the icon's size, each named in a tip and to a screen reader: Mail server Gmail, iCloud, Yahoo Mail, GMX and
  Fastmail; Calendar and Contacts server iCloud, Nextcloud, Fastmail and Synology. Each is the icon the service publishes for itself,
  a file beside the app, so looking at the page tells no one. Only services that take a password there. Test
  `SettingsMenuTests.S22968_`.
- **[S-20330]** **The Displays page by levels** (owner, 2026-12-22, WR-138): a display's card is named by the display, its resolution
  alone under it (with "Themia is off here" while it is), **This display** at its end on the page's own; neither its scale nor
  its view is said there again, both stand in the card. Test `DisplayMenuTests.S20330_`.
- **[S-20331]** **Show Themia here comes first**, because it decides everything under it: off, the card holds nothing else (what
  was set is kept, and shown again once it is on). On the last display on it is greyed and says why. Test `DisplayMenuTests.S20331_`.
- **[S-20332]** **The view bar is a switch that heads its rows**: on, its Type, Labels (not for a type that draws none,
  [S-13401]), Position, Size and **Views on the bar** stand a step in under it; off, none of them is shown. Views on the bar
  says "All views" or "2 of 5 views" at its end and opens in the card on **All views**, then a switch per view with its mark.
  Tests `DisplayMenuTests.S20332_`.
- **[S-22969]** **What a card opened stands on a ground of its own** (owner, 2026-12-25: "the display settings are not nicely sectioned
  yet. some of the menus look weird because they expand but the section looks the same as the parent section you cant really tell that
  much"): on every page an opened card's rows stand on the secondary card fill, as a picker's options do ([S-2308]), and what is
  opened among them a step further off (the fill is see-through). A display's rows stand in three groups with a line between:
  Show Themia here; View and Widget scale; the View bar with its rows. Test `DisplayMenuTests.S22969_`.
- **[S-20333]** **With one view nothing asks which view**: a display's View, Views on the bar and New displays show (and the heading
  All displays over it) are shown from the second view on. Test `DisplayMenuTests.S20333_`.
- **[S-20334]** **Show on this display is a tool on a view's head**, the first of the three: greyed on the view this display shows, its
  name saying so. A command as the view bar's chip; which view a display shows is the Display page's setting ([S-2314]).
  Test `ViewsMenuTests.S20334_`.
- **[S-20335]** A view's **Icon** row has no icon in the icon column, which Name leaves empty (inside its card Colour too, [S-20503]): the chosen icon stands at its end.
- **[S-20337]** **A way to add an account opens only where something is typed** (owner, 2026-12-31: "adding microsoft account should also not be an
  expand section but just the add button besides it"): each is named for its provider or server, what it brings under its name. A provider
  signed in to in the browser is a row with **Add** at its end; a password server is a card that opens on its form's fields.
  Test `SettingsMenuTests.S3553_`.
- **[S-20338]** What **Set the server myself** brings (Server, Port, User name and the words about them) stands a step in under it.
  **Port** is a number box from 1 to 65535 ([S-20123]) at 993 until another is given. Tests `SettingsMenuTests.S3554_`, `S20338_`.
- **[S-20339]** Add icon's search is the one search box ([S-13606]).
- **[S-2370]** **A number without a natural range is a number box, a widget's too** (one with it a slider since 2026-12-22,
  [S-20123]; owner, 2026-11-19: "have you even compared the seetings in
  themia with those of karpo? the themia ones are miles behind. make sure that you put the features of the karpo settings
  into themia too"; Karpo's §521, §302, §502, `MenuConventionTests.ARowsDepthFollowsItsType`): `WidgetMenuLines.Number` is
  the page's number box (240 × 32, − and + inside, its value in its unit: "7 days", "30 min") whatever its range, never a
  choice of dots (a Rows of 1..10 was ten radio rows) nor a plain text box: Up, Down, − and + step it, **the wheel over
  it steps it**, a number typed is read in the box's unit ([S-2309]) and held to the range and the step. A box whose top
  is written with a grouping mark ("1,000") reads a typed number at its own size (`NumberEntry`: "42" was read as 42000).
  Tests `WidgetMenuLinesTests.S2370_`, `NumberEntryTests.S2370_`, the modules' menu tests.
- **[S-2376]** **A value several widgets disagree on says Mixed** (owner, 2026-11-19, as [S-2370]; Karpo's §528,
  `CommonSettingsTests.AValueTheyDoNotAgreeOnIsMixed`): the page of several's own rows (Alignment, Background image,
  Scale), a colour and a number box say "Mixed", as the shared lines did; until now a dash, the number box's a mis-encoded
  one.
- **[S-2377]** **A row's icon is never cut by its box** (owner, 2026-11-19: "in the settings pages the icons show
  clipped"): every icon a page draws (a row's icon column, a foot button's, a button beside a row's, an option's) stands
  in the one slot (`RowFrame.IconSlot`; `ShellMetrics.Page.IconSlot`, `IconGlyph`): a glyph drawn at 16 (Karpo's
  `PanelMetrics.Icon`) whatever size it was built at, a picture larger than the 16 slot scaled down into it, never cut.
  A widget's entries build their glyph for a menu (`ItemMenu.IconFor`: WinUI's FontIcon at its 20, which a menu's own
  icon slot scales), and the page stood it in a fixed 16 box: every widget's Content tab and the page of several showed
  their icons cut 4 off the end and 2 off the top and the foot (Place, Timezone, Rows, Volume, Sound, Date, ...); an
  option's glyph stood at 20 beside 16 ones. Checked on the pictures: any render with `--icon-census` writes beside each
  PNG the icons it drew with their boxes, and `scripts/icon-clip-check.py` measures their ink on the picture and names
  every icon whose box is smaller than its glyph with its ink at the box's edge; `--raster 100` draws the edit bar's and
  the icon picker's renders at 100 % on a display at another scale. Tests `PageIconSlotTests.S2377_`.
- **[S-2375]** **A greyed row says why** (owner, 2026-11-19, as [S-2370]; Karpo's §309 `OptionRow.Why`, "greyed, with
  why under it"): a settings line (`SettingsLine.Why`) and a widget's entry (`ItemMenuEntry.Why`) that stand greyed say
  why on the row's caption line under its name (`PageRows.Greyed`): Formats' Reset all "Every format follows Windows", a
  view's Show on this display "This display shows it now", a countdown's Time "Set its day first", a gallery's Open in
  Explorer "Choose a folder first". The rules hold it ([S-2374] R20); an account form's Test and Add are said by the
  form's own note over them.
- **[S-2372]** **What follows Windows says "Windows (…)"** (owner, 2026-12-22, WR-130: "default should be named Windows or
  similar"; until then "Default (…)", Karpo's §518): the name, then what Windows gives now in brackets, one wording
  everywhere: the Language's and each format's first option reads "Windows (English)", "Windows (24-hour)", the theme's
  "Windows (Dark)", an exchange pair's base "Windows (CHF)"; plain "Windows" where a swatch or
  the row itself shows it (the accent's, the font drawn in itself and found by its name alone, the item surfaces, Formats while all follow). While it holds, the line says the same words at its end. A value set says itself. The rules hold it
  ([S-2374] R18). Tests `SettingsMenuTests.S3536_`.
- **[S-2371]** **Every number says its unit** (owner, 2026-11-19, as [S-2370]; Karpo's §302, "make sure that all
  properties that have a unit also have it in the ui", `MenuConventionTests.EveryNumberSaysItsUnit`): a count says what
  it counts ("5 rows", "2 columns", "3 lines", "50 items", "7 days", "8 hours"; `KitMenuLines.Count` says its Rows,
  Columns and Lines in theirs, items else, or the words it is given; `KitMenuLines.Rows`, `Days`, `Hours`, `Items`),
  never bare digits. The rules hold every widget's number to it ([S-2374] R21).
- **[S-2374]** **Karpo's menu rules, held as tests** (owner, 2026-11-19: "have you even compared the seetings in themia
  with those of karpo? ... make sure that you put the features of the karpo settings into themia too"; `karpo-app`
  `MenuRulesTests`, `MenuConventionTests`): Core's `MenuRules` reads a page's rows as the user sees them (a neutral
  `RuleRow` made of a settings line or a widget's entry; a card's lines without the glyph [S-2348] leaves off) and names
  what breaks: **R3** no choice of two with Off (a switch); **R4** a choice and a number say what holds, a card holding
  settings says it at its end; **R7** one word per concept (Place, never Location; Refresh; Reset all; Duration)
  and a title no sentence; **R8** "and" never "&", "Add a …", sentence case; **R10** a heading over rows of its own;
  **R11** a reset is Reset all and last; **R12** nothing destructive mid-level; **R13** no icon twice on a level; **R14**
  a value at most 24 characters (inside "Windows (…)"), a title never cut; **R18** "Windows (…)" ([S-2372]); **R20** a
  greyed row says why ([S-2375]); **R21** a number says its unit ([S-2371]); **R22** the rows of a level all
  have an icon or none has ([S-20469]). `SettingsMenuTests.S2374_` holds every page
  of the edit bar, `WidgetMenuRulesTests.S2374_` every widget kind's page; what still breaks a rule is a shrink-only
  allowance (a line kept now fails too), the rules' own exceptions a list with why. Mended with them: "Back up and
  reset", a place's line "Place", About's privacy policy its own shield, the air quality's
  data credit a note.
- **[S-2340]** The **selection's page** (`SelectionRows`, after Karpo's widget page §529): a header card
  80 tall (a 48 tile with the kind's glyph, the widget's name in Title over a Caption line: its kind
  under a title of its own, what the kind is under the kind's name, how many of what for several; Cut,
  Copy, Copy style ([S-24994]) and Remove as icon buttons at its end, their words and keys the tooltip), then its sections ([S-2342]). It is where a widget's
  options are: there is no widget settings page ([S-6536]).
- **[S-23426]** **Cut and Copy say they are done** (owner, 2026-12-25: "when clicking copy / cut in the settings menu of a
  widget there should be a little success animation that says copied or cut or similar. right now there is no feedback"): the
  button's picture is a check in the success colour for 1.6 seconds, growing in, with "Copied" or "Cut" under it in Caption,
  then itself again (`DoneMark`). The button keeps its size and nothing on the card moves; one word at a time stands under
  the strip. Cut only marks the widgets for the next paste ([S-73]): they and their page stay, so its word is seen. With
  Windows' animation effects off the check and the word stand at once, without a move.
- **[S-23427]** The same for a settings row's button of words that copies (`SettingsCommand.Said`: Copy code of an account's
  sign-in): the check and "Copied" in place of its picture and its words, the button as wide as it was.
- **[S-23428]** A screen reader is told the word (the button's notification, `ActionCompleted`). Test `SettingsMenuTests.S3553_a_device_code_…`;
  `--check gallery` presses both; renders `select-<theme>-copied`, `-cut`.
- **[S-23425]** **A bar entry opens its page from the widget gallery at once** (owner, 2026-12-25: "when i am in add widget menu i
  cannot click directly to the Fence menu of a selected fence"): the selection's entry and every page's close the gallery and
  open their page in one click. By itself the selection's page never takes the gallery's place ([S-14916])
  (`SelectionPage.MayReplace`). Test `OpenFlyoutTests.S23425_`; `--check gallery` presses every
  entry with a fence, a clock and a header selected.
- **[S-20282]** One widget of an experimental kind ([S-20280]): the caption begins with "Experimental" ("Experimental · The files
  whose names match…"), where it cannot be cut away.
- **[S-2341]** The **selection's entry** on the bar of the display the selection is on
  (`SelectionPage.Words`, `.Glyph`): the kind's glyph and name for one widget (an entered member too); "2 ×
  Clock" for several of one kind (`QuickSetOffer.CommonKind`); "3 widgets" for several kinds; a whole group's
  name and glyph ([S-11754]).
- **[S-2342]** Its sections (`SelectionPage.Sections`): **What it shows** (the widget's own lines, [S-3719]; for one
  widget); **Style** (the looks to choose and what the look held draws,
  [S-2378], and Alignment, [S-23430]); **Header** (the one widget's title as a text box, the kind's name its
  hint, [S-3704]; where the header stands, an inline picker; not where a widget selected can never have
  a header, [S-3711]); **Appearance** (Background [S-25135], Card colour, Item background, Item text
  ([S-6566], [S-6571]), Icon tint and its strength ([S-25016]), Title font, Title colour and Show buttons on hover ([S-25028]), the background image ([S-6593]), Scale ([S-6531]), Fade when not used ([S-25020])). Several selected:
  the count in the header card and the shared sections only ([S-3702]), For all of them among them
  ([S-11754]); a mixed value of the card's own rows says Mixed ([S-2376]).
- **[S-2345]** **Three tabs** (owner, 2026-11-15: "the appearance in the widget settings should get an own tab"; 2026-12-11,
  WR-74: "style should get an own tab in the settings everywhere ... style should be the second tab";
  Karpo's tab strip, §592, WinUI's SelectorBar; `SelectionPage.Tabs`, `PageTabButton`):
  under the header card a strip of **Content** (the link to an entered member's group, What it shows, For all of
  them, Header), **Layout** ([S-2378]) and **Appearance** (the Appearance
  section, its heading the tab's words so not said twice), in that order, the
  chosen tab's sections under it; the strip 8 under the header card and 8 over the cards. A tab with nothing on it is
  not there (a widget with no lines of its own, or several widgets sharing nothing, have no Content; [S-25136] one with nothing to lay out no Layout). The tab chosen is kept while the page lives;
  a way in (`RequestSettings`, Set up) lands on the tab its section stands on. Renders `select-<theme>-one-appearance`,
  `-many-appearance`, `-group`, `-group-appearance`. Tests `EditBarLayoutTests.S2345_`.
- **[S-19920]** **The tabs read Content, Layout, Appearance** (owner, 2026-12-22: "content layout appearance is better. use
  this."; until then Settings, Style, Appearance): on every widget's page and the page of several, words of their own
  (`editBar.page.contentTab`, `editBar.page.layoutTab`; `SelectionPage.TabTitle`). The words alone changed: the code keeps
  `SelectionTab.Settings` and `.Style`, and Style stays the word of the looks' pictures and of the base's line ([S-18686]).
  The looks' section has its tab's words for a heading, so the page says them once. Tests `EditBarLayoutTests.S19920_`.
- **[S-2378]** **The Layout tab** (called Style until [S-19920]; owner, 2026-12-11, WR-74:
  "style should get an own tab in the settings everywhere and
  should show a preview of how the style would look for the specific widget. style should be the second tab"): it
  stands second, where there is something on it (`SelectionPage.Sections`, [S-25136]). A widget with looks to
  choose has them on it, and only those do (`QuickSetOffer.HasLooks`): a kind
  whose config is `IStyled` with two styles or more ([S-6007]). A kind with one look
  has what its look draws there, no pictures. For a kind with looks, every look as a picture of **this widget** in it
  ([S-2380]), its name under it, the look held
  marked; a click picks it, written exactly as the Style picker wrote it (`SelectionCommands.SetStyle`, the same refit). Under the pictures the lines that stood under the
  Style picker (`StyleLines`: what the look held draws), unchanged. The Style picker and its lines are on the Layout tab
  alone, never on Content as well ([S-3590]): Content holds the widget's own lines.
  Tests `EditBarLayoutTests.S2378_`. A list widget has a dropdown in place of the pictures ([S-19926]).
- **[S-2379]** **Style on the page of several** ([S-11754]): the Layout tab has the looks where every widget selected is of
  one kind with looks (`QuickSetOffer.StyleKind`), and a pick sets every one of them; several kinds have no
  looks there (a look means one thing for one kind only, [S-6007]). The pictures are the first
  selected widget's; none is marked while
  they differ (Mixed). Tests `EditBarLayoutTests.S2379_`.
- **[S-2380]** **The pictures of the looks** (`StyleGallery`): each look is a real card of the widget (`WidgetCard` on a
  `PreviewCardHost`, its kind's sample through `SampleCards`, [S-11850], the reads of the sample PC through `SampleWorld`)
  over its own config with only the style swapped, at that look's natural size on the display's grid
  (`SizeFit`), scaled down as one to fit its cell (never up, never stretched), centred, in the design as it stands. The
  cells are a wrapping grid of fixed cells (two across the 580 page; a gap at the end of a short row, never stretched),
  Windows' secondary card fill, the look's name under the picture; the held one an accent rim and its name strong. They
  are built when the Layout tab is drawn, never when the page opens, and go (cards detached, samples and ticker disposed)
  when another tab is drawn or the page closes; they never tick (their ticker held), take no keys or pointer of their
  own and write nothing (no store, clipboard or config of the user's: the cards are previews). Keys: Tab reaches the
  pictures, the arrows move between them, Enter or Space picks, as the page's other pickers. Renders
  `select-<theme>-styletab-clock`, `-styletab-stopwatch`, `-styletab-list`, `-styletab-several`,
  `-styletab-none` (no Layout tab).
- **[S-24106]** **The looks stand behind a dropdown** (owner, 2026-12-26: "the different layouts of the widgets should also be hidden behind a dropdown", asked
  where: "On settings page"). The Layout tab has one line for them, Style and the name of the look held (Mixed where several differ), as every other choice on
  the page; it opens the pictures ([S-2380]) in its card and shuts once one is picked. The pictures are built as it opens and go as it shuts, so a Layout tab only
  looked at builds no card. Tests `PageNavigationTests.S24106_`; renders `select-<theme>-styletab-shut`, `-style`.
- **[S-2346]** **Every press on a flyout is the flyout's, and lands** (owner, 2026-11-15: "sometimes i cannot open a
  section in the configuration when a widget is behind it ... the mouse click does not reach the component"). The
  page was drawn again whenever the state changed (a widget's view writing its config, a line that finished reading,
  [S-3746]), replacing every row; a row pressed before and released after lost its click. While a press is held on
  the open flyout (`PageFlyout.Pressed`, every press, handled ones too) the page is not drawn again; what asked is
  drawn once after it lets go (released, lost, cancelled, or seen with no button down; a release anywhere on the surface
  too): `FlyoutPress`. **Never inside the event that asked** (owner's log, 2026-11-15 18:01: drawing the page from the
  release took the pressed row out of its panel while XAML still handed it that pointer event, and the panel's `Clear`
  threw a NullReferenceException out of the event): every drawing the surface asks of the open flyout (a change, an
  undo, the press letting go) is posted once to the dispatcher (normal priority: never starved) and drawn after the event, asks while one
  is posted being that one, a press landing before its turn holding it again (`FlyoutRedraws` over `FlyoutPress`:
  `Redraw`/`Release` post, `Run` draws); what the drawing throws is logged, never let out of the callback. The page
  itself never changes the panel it drew inside an event: every drawing puts what changed in the standing panel
  (`PageView`, a content control), a change of the state reaching it posted (above) and a drawing its own events ask
  for (a card opened, a tab, a back head, an answer given, [S-2361]) posted after the event. Nothing over the flyouts takes a press: Debug's
  `--render editbar` hit-tests a grid every 5 DIPs over each page's flyout and prints how many points the page took
  (`FlyoutHitProbe`: every point of every select-* and page-* picture, the shine-through windows over real cards
  included, is the page's), and plays a press, a change under it and its release through `FlyoutRedraws` on each
  (`press check`: not drawn under the press nor inside the release, drawn once after it, no error logged). Tests
  `FlyoutPressTests.S2346_`.
- **[S-2347]** **What opens is scrolled into sight as little as it takes, as Karpo does** (owner, 2026-11-16:
  "when opening items in the settings menu it should be properly scrolled to the accurate location the same way that
  karpo does it. at the moment sometimes everything is shifted although the content of the expansion section would
  still fit on the screen without scrolling"; Karpo's §671, `EditDeck.Reveal`/`Revealing`). A card, a picker or a
  thing opened by a click and a deep link's row ([S-3534]) are revealed whole, the opened rows with their head, a gap
  (the flyout's gutter, 16) off the viewport's ends: **nothing moves where it is in sight already**; else the page
  scrolls only as far as it takes (its foot up to the viewport's foot, or its head down to the top), and where it is
  taller than the viewport its head stands at the top (`PageReveal.ScrollIntoView`, Core, pure). The scroll is worked
  out once the page has grown and the flyout been hung again at its new height (an opened card makes the flyout
  taller before it makes it scroll: the old head-to-the-top `BringIntoView` shifted the page before the flyout had
  grown), and glides there over 250 ms on 16-ms frames, a cubic ease-out (`PageReveal.Glide`, `PageFlyout`); at once
  while Windows' animation effects are off; the user's own wheel, press or Page keys take over from a glide. A tab
  switch moves nothing. The row revealed is the one the drawing that opened it laid out (2026-11-20: a card or picker
  opened by its head looked its row up before the new drawing was laid out, found the drawing before's, which went,
  and nothing scrolled; seen as `select-*-vocabulary-feeds` standing at the page's top). Tests `PageRevealTests.S2347_`;
  `--render editbar --only pages` draws pages opened at their rows (`page-*-general-temperature`, `-appearance-*`), `--only
  select` cards opened by a click (`select-*-vocabulary-feeds`, `-vocabulary-confirm`).
- **[S-2350]** **A page's flyout follows its page both ways** (owner, 2026-11-20: "the settings height does not change
  back when i close a section again"): the flyout is as tall as its page up to 70 % of the work area ([S-2325]) after
  every change of the page's rows, a card or picker opened **and closed again** (by its head, Escape's way back, a tab, a
  sub-page), never latched at the tallest it has been (the add page's own rule, [S-11707], is its alone). The page stands
  in the flyout's scroll at its rows' height (`VerticalAlignment.Top`), never stretched to the viewport: stretched, the
  page closed again kept the opened card's height, its size never changed, and nothing hung the flyout again. The
  flyout says when its page grew or shrank (`PageFlyout.PageResized`) and the surface hangs it again from that, the
  one trigger. The height changes at once both ways (neither way animates; the opened item's reveal glides, [S-2347]).
  Tests `EditBarLayoutTests.S2350_`; `--render editbar --only follow` opens the Desktop view's card on the Views page by
  its head, unfolds and folds its icon picker, closes the card by its head and by Escape, opens Work's sub-page (shorter
  than the list) and leaves it, and says each height (PASS where the flyout stands at its page's height after every
  step and every closed step is as tall as the page was before it opened; `page-*-follow-*.png`).
- **[S-2351]** **No page of its own for one input, anywhere in the settings** (owner, 2026-11-20: "fence name setting
  opens a new subpage where i can enter the name, this should be a section not an own page. this type of settings
  component should not exist anywhere in themia settings. implement and replace everywhere."): a line that asks for one
  line of text (a widget's `Ask`: a fence's name and rules' texts, a list's Add… and an item's Rename…, a desktop icon's
  Name, target and emoji, a folder's or a gallery's path typed, a feed's address, a quote's author, a note's, a habit
  list's or a task list's Rename…, the calendar's custom range) is a
  **section in its own card**: its row (`SettingsRowKind.Ask`) its words, what it holds at its end as a picker's head
  says it, and the expand chevron (down, up while open; never a sub-page's); a click opens it in place as the card's
  one inner level ([S-2303], under a hairline on the secondary card fill, [S-2317]'s `AskSection`), scrolled into sight
  as little as it takes ([S-2347]), the cards under it gliding down as a card opening does, nothing else moving. A line
  of text: the field holding what it holds, selected, the keyboard in it; its hint while empty; why the check refuses
  what is typed under it in Caption, critical ([S-3721]: nothing said while it is only empty); the accept in its own
  words at the field's end, greyed while refused. Opened from the keys (its
  head pressed with Enter or Space, a render's click standing for them) that keyboard focus is the keys' and draws
  its ring, and so does the head a section closed from the keys gives the keyboard back to: the posted drawing ([S-2361])
  makes the control anew, and a programmatic focus on it took the pointer's look (no ring), and every later drawing gives
  the control it makes the focus as the keys left it (`FocusTag.Keys`). Enter gives the text as the
  accept does and closes it; Escape, Cancel, its head again or a press anywhere else on the page closes it, giving
  nothing; one section is open at a time per page, and one on the page itself is the card open there ([S-2308]); a tab, a
  deep link or the page going close it too. **An "are you sure?" is
  no section since 2026-12-25: it is Windows' dialog** ([S-3727]). What is typed lives
  through a drawing of the page. The rules are Core's (`AskInPlace`: open, one at a time, a press outside, accept,
  refuse); what a line asks it carries (`ItemMenuEntry.Ask`): the SDK has no callback that asks anywhere else. A text the widget
  holds stays a box at its line's end ([S-2332]); a search stays its inline lookup ([S-3722]); a page of its own holds
  many lines, never one input. Rename on the desktop (F2) and a widget's own
  inline boxes ([S-13950]) are not settings and are untouched. Tests `AskInPlaceTests.S2351_`,
  `SettingsMenuTests.S2351_` (no line of any page opens a page of its own for one input), `AskInPlaceGuardTests.S2351_`
  (no widget's line, nothing in the SDK), `WidgetMenuLinesTests.S2351_`; renders `select-*-fence*`, `-vocabulary-add*`,
  `-vocabulary-rename`.
- **[S-2352]** **A searchable list of ticked lines** (owner, 2026-12-11, of the screen-time widgets' hidden apps: "hidden
  apps should just be a searchable list with a tick mark when the app is shown"): the row model's `SettingsTicks` (its words,
  glyph, the box's hint, its lines, each a `SettingsToggle`, and what it says at its end) is a lookup's card
  (`SettingsRowKind.Lookup`): the one search box over every line whose words hold what is typed (`SettingsTicks.Matching`, any
  case; nothing typed, all of them), in their order; each line a plain row 36 tall with its check in the icon slot while on and
  that slot empty while off ([S-12952], `MenuMarks.Slot`: no switch, no box of its own), then its words; a click (or Enter on
  the box, its first match) flips it and the list stays open where it was. Every match is shown and the list is as tall as
  all its lines whatever is typed, so typing moves nothing. No page of its own, no add or remove ([S-2351]). Tests
  `SettingsTicksTests.S2352_`.
- **[S-2360]** **What the edit mode's steps cost is measured** (owner, 2026-11-20: "when expanding or closing a section,
  when opening or closing a settings page or also when doing other stuff, it lags a little bit"): Debug's
  `--check ui-bench <out.txt> [--frames n] [--repeat n]` drives each step `--repeat` times (8) on a real host and surface parked
  off-screen (the drag bench's 21 widgets and two views more, a detached store), through the surface's own controls (the
  bar's entries and the pages' heads clicked through their automation peers): edit mode in and out, a change of the
  state, one and three widgets selected and cleared, the selection's page closed and opened by its entry and its tabs,
  every page of the bar opened and closed, a view's card on Views and a section of Appearance expanded and collapsed,
  game mode on General and a setting on Appearance switched, the add page opened, closed and its subjects switched,
  a card's menu opened; and what a whole state document of 77 KB costs written (as the store writes it) and read back.
  Per step, over the step and `--frames` rendered frames after it (24): the UI thread's milliseconds of the step with its
  layout (median, 95th percentile), its CPU time (`QueryThreadCycleTime`, the idle frames' own taken off), the frames longer than 20 ms
  (a 60 Hz frame past the idle frames' jitter) and the longest, the layout passes, the elements put in the tree, the
  page drawings, the bytes allocated on the UI thread and the collections. The counts are the evidence; the times are a
  Debug build's on a shared machine.
- **[S-2361]** **A page drawn again for a change of its own keeps what did not change** (owner, as [S-2360]): opening
  or closing a card, unfolding a picker in it, a tab, a sub-page and back, a lookup's typing or answer draw the same rows
  again (`PageView.Redraw`): posted after the event that asked (never inside it, [S-2346]), once however often asked, in
  the panel that stands, where every card whose marks are what it was drawn with (`KeptCards.Of`: the open card, the
  pickers unfolded, what is typed or refused, of its own rows at any depth, and whether it stands inside
  another) stays where it is, untouched and not laid out again; only the cards it changed are built and put in (the
  Appearance page's 55 rows: one card's, not every row's). What waited for the drawing (the reveal of what opened,
  [S-2347]; the keyboard's place) follows it: a card opened by a click is now revealed (until 2026-11-20 the reveal
  looked for the opened row before the new drawing was laid out, found none and scrolled nothing). New rows (any change of the state, a way in, [S-3534]) keep every card too
  (2026-11-21): a card stays where its rows read the same as when it was drawn (`PageBinding.Signature`: what each row
  draws, its icon's, head picture's and picker's keys, never its handlers) under the same marks, its controls doing what
  the newest rows of their keys do (`PageBinding.Bind`, bound late); a picker standing open and the Appearance's preview
  are drawn anew. Switching one setting on Appearance draws its card alone. A section asked in place ([S-2351]) is a mark of the card that holds it (`PageAsked`: what
  asked it, a question asked after a step of its own, what is typed in its field): opening it, closing it by its head,
  Escape, Cancel or a press elsewhere draws that card alone, the same way; what it gives or answers changes the state
  and draws the page whole. The reveal after any of them is the one path (`PageView.Reveal`: laid out, then the row
  scrolled as little as it takes), a deep link's too. Tests `KeptCardsTests.S2361_`, `KeptCardsTests.S2351_`.
- **[S-2362]** **Opening General or Accounts draws the page once**: the read of start with Windows each opening makes
  ([S-936]) draws the open pages again only where Windows said something else than the last read (`AdoptStartup`).
- **[S-2363]** **A change of the state lays the surface out with less**: every change lays every card out again
  (`DesktopWindow.Relayout`); a card's edit-mode look paints its selection once (it was painted twice), a grip's and a
  card's pointer shape is made only when it changes (eight grips a card were each given a new cursor three times a
  change: a third of the change's cost), and the edit bar measures each line of its words once for its size (it measured
  nine on every change and selection). Every card's own config is still applied again on every change (a widget's
  menu lines write its config in place, so a change cannot be told from none: the largest part left).
- **[S-2364]** **The Appearance page opens on the preview it showed last**: its preview ([S-2311]) is kept by the
  display from one opening of the page to the next while edit mode lasts (`AppearancePreview.Kept` on each page: shut,
  the page puts it away, its ticker paused, instead of disposing it); built again for another display size or language,
  and let go as edit mode ends and with the display. Its cards were built on every opening: about half of what opening
  the page cost.
- **[S-23421]** **The selected widget is simply behind its page** (owner, 2026-12-25: "the widget that is selected should not
  shimmer behind the settings dropdown anymore, it should just be behind it like normally"): the selection's flyout has one
  opaque ground as every other page's, whatever it covers.
- **[S-2343]** Selecting a widget adds its entry and **opens nothing** (owner, 2026-12-25: "the widget settings open
  automatically when i click the widget which should not be done anymore"). The page opens from the entry, by a click on
  the widget selected already ([S-23590]), Enter ([S-1974]), the card's Set up button (at the row its module names,
  [S-1862]), Widget settings in its menu, and after a drop from the gallery ([S-16408]). It is about the selection it was
  opened for: another selection, or none, closes it (`SelectionPage.Stands`). A move or a resize neither opens nor closes
  it: it steps aside with the bar and is back after, as it stood ([S-23581]). *(2026-11-14 to 2026-12-25 it opened on its own as the
  pointer let go of a widget.)* Tests `DesktopViewTests.S2343_`.
- **[S-23590]** **A second click opens a widget's settings, the next one closes them** (owner, 2026-12-25: "only when i
  click the widget a second time when i have it already open it should open its settings. when i click again it should
  close the settings again, it should basically toggle it"), and so on (`WidgetSelection.FlipsSettings`). A click is a press let go
  without a move ([S-23754]), on the widget selected alone; one on a widget of several selected narrows to it ([S-1593]) and opens nothing;
  one with Ctrl or Shift never does. Tests `EditChromeTests.S23590_`; `--check editmode`.
- **[S-23753]** **Every click flips them** (owner, 2026-12-25: "for the toggle of the settings for an individual widget i have to
  click twice for it to toggle. fix"), however soon after the last: the rule before, that a double-click counts once, swallowed
  the click that was to close what had just opened. A double-click on a widget not selected selects it and opens its settings; on the
  selected one it opens and closes them. Tests `EditChromeTests.S23590_S23753_`; `--check editmode`.
- **[S-23754]** **A click with an unsteady hand is a click**: in edit mode a press becomes a move or a resize at half a grid cell (5 DIPs,
  `CardGestures.MovesInEdit`), the first distance at which anything lands elsewhere. From 3 DIPs on ([S-1745]) it was a move that moved
  nothing, and the click was lost. A press on a grip or an edge of the selected widget let go where it went down is a click on the
  widget too. Tests `EditChromeTests.S23754_`; `--check editmode`.
- **[S-23592]** A press on a selected widget does not close its open settings as a press elsewhere does ([S-2327]): the click it
  becomes does, or would open them again at once. The marks' lift plate, on which a selected widget takes its presses
  ([S-1597]), counts as the widget.

Needs a live pass (2026-11-15, [S-2343], [S-2330]): the page opened and closed by clicks on the selected
widget. Needs a live pass: the bar and its flyouts on every display at mixed DPI and with a top taskbar (the bar
8 under the work area, a flyout pushed in at a screen edge with its beak over its entry, 70 % of a short
display); the pointer (hover fills, a press outside closing a flyout and selecting a widget, an item
dragged to a new place, a colour's spectrum dragged); the keyboard (Tab and the arrows along the bar,
Down into a flyout, Escape out of a sub-page then the flyout then edit mode, F6, Ctrl+Up / Down on an
item, F2 and Delete on a view); a screen reader on the entries, the cards and the pickers; the selection's
flyout opening once per selection and again on a click; a language switch with a flyout open.

## The edit bar and its add page (EDITBAR)

Add widget opens the widget gallery ([S-14910].., [S-16728]). What stands below is the model the gallery reads: the
tree of subjects, `AddPage`'s sections and its search.

The bar itself is EDITBAR-PAGES' ([S-2320]). Owning files: Core `Widgets/AddTree.cs` (the tree), `Widgets/AddPage.cs`
(the sections and search, and `AddSearch`), `ReadyMadeGroup.Starter`; App `Shell/DesktopWindow.Picker.cs`, the Add
entry of `EditBar.cs`. Tests `AddPageTests`, `AddMenuTests` (the tree), `ReadyMadeGroupsTests.S2473_`.

- **[S-3501]** **Add widget** opens the **widget gallery** ([S-16728]; before, the add page, [S-11700]): every widget kind
  in the catalogue (the module registry, `ModuleCatalog.Widgets` [S-6902], so a new widget is listed with no other change).
  Every way in opens it under that display's bar: the bar's Add widget, the surface menu's Add widget ([S-1744]), the
  desktop's background menu's ([S-5551]) and the keys ([S-1998]). A drag off it (or Enter) starts
  the placement session of [S-421] unchanged.
- **[S-3510]** The page's source is a **tree of subjects**, after Karpo's add list (`karpo-app`,
  docs/widgets.md §7b, §136): it answers the one question a person adding a widget has (what do I
  want?) by subject. Its folders are declared once in Core (`Widgets/AddTree.cs`: `AddFolderId`,
  a closed set, each with its words; a folder wears its first widget's glyph), and each widget places
  itself in one ([S-6907]). **Popular** and **Browse**; Browse is a folder per subject (an item of the
  page's rail, [S-13610]); inside a subject a **family** (one widget in several parts) is a folder of its own (a
  stack on the page, [S-13612]). Never deeper than that. The catalogue has no sections of its own.
- **[S-3511]** What is where. **Popular** (each again from its home): Clock, Weather, Forecast,
  Calendar, Mail, Tasks, Notes, Now playing, CPU, Folder, Shortcut (the desktop icon kind's tile, which
  makes an own icon, [S-5523]). **Browse**, in
  order: **Time** (clock, date, alarm, countdown, stopwatch | pomodoro, focus session);
  **Calendar & mail** (calendar, next meeting, week planner | mail, tasks,
  contacts | notifications); **Weather & sky** (weather summary, Weather facts › a widget a fact ([S-13900]), forecast, rain next
  hour, air quality | sun, moon); **News & markets** (stocks, exchange rates | feed); **Music & media** (now playing,
  audio visualizer, volume, mixer | gallery, video stream); **Notes & tools** (notes,
  scratchpad, clipboard | habits, habit history, quote); **Files & apps** (folder,
  shortcut, recent files, recycle bin, the view switcher); **System** (the CPU, memory, GPU, disk, network and ping readings, each
  beside its facts' family › | the top processes, the CPU's cores, the GPU's engines, the network adapters, screen time;
  [S-17430]); **Devices & power** (Battery › meter and details, Power buttons › the
  seven | brightness, Bluetooth | drive, drive list); **Quick settings** (the thirteen
  toggles). Every kind has exactly one home; only Popular shows kinds again. The calendar, the audio
  visualizer and the folder are one widget each, their former variants its styles ([S-3640], [S-3216],
  [S-4123]), found by the variants' old names too ([S-943]). A family left with one widget is that
  widget among its subject's own; a subject with none is not on the rail; a kind the tree does not know stands
  in **More**, the rail's last item, never missing, while `AddMenuTests` fail until it has a home.
- **[S-17430]** **The system's widgets stand in System itself** (owner, 2026-12-08: "By subject, shape as style"): the CPU,
  GPU, network and screen-time readings and the system's lists and grids (`topProcesses`, `networkAdapters`,
  `screenTimeApps`) are System's own widgets (their `AddPlacement` in `AddFolderId.System`: the readings in its first group, the
  lists in its second), no family of their own (the untitled Processor, Graphics and network folders are gone), so the
  gallery and search find each; how the System tab lays them is [S-23990] (its compositions of touching cards, 2026-12-12,
  WR-84, are gone since 2026-12-26). The one-fact kinds stay in their facts' families, on the tab since then too.
  Tests `AddMenuTests.S3513_`, `AddPageTests`.
- **[S-3513]** Search lists each widget once, at its home, and matches it on its name, keywords,
  kind, description and **the names of the folders it is in** (subject and family: [S-940]'s
  category field), so "calendar" finds the week view and "system" the meters (`AddSearch`).
- **[S-11701]** A rail item's content is **sections**, each a heading in BodyStrong (24 after the section before,
  8 over its tiles) over its tiles, a family's its stack under its head ([S-13612]); no section is empty and each
  has a key the same in every language (`subject/kind`, a family's `subject/family:Id`).
- **[S-11702]** A **tile** is one button on a page card (Windows' card fill and rim, radius 4; the subtle
  fills under the pointer and pressed): its icon, its name in Body and one
  Caption line ([S-13601]; its picture is the preview's, [S-13602]) (a ready-made group: "n widgets"; a widget: its description; a desktop item: "On the desktop"), each
  cut short with an ellipsis; the caption is its tooltip. It places a widget at its natural size, a
  ready-made group whole ([S-2471]), or a desktop item's widget ([S-5523]). Picking one closes the page and
  starts the placement session ([S-421], [S-1587]). Where placing it would pass the free plan's widgets
  ([S-1065]) the tile shows **Pro** at its picture's corner, the limit in its tooltip; picking it meets the
  gate as before (refused with the notice, nothing placed); the preview says the limit too ([S-13602]). The limit is unchanged.
- **[S-11703]** **Start**: **Ready-made**, the starter groups in their order (data: `ReadyMadeGroup.Starter`
  on My day, This PC, Weather station, My files, Screen time, Inbox and tasks), then
  **Popular** ([S-3511]).
- **[S-11705]** Every kind and every ready-made group the build offers has **exactly one home** on the
  page (a subject, or More; a family's in its stack alone); Start shows some again. `AddTree.SubjectOf` gives a family's subject.
- **[S-11707]** A **flyout under the bar**: exactly as wide as the bar, flush with its sides,
  12 under it, no beak; as tall as what it holds up to 70 % of the work area.
- **[S-11709]** *(Its tiles, the shortcut's and those of [S-21766] and [S-23223], and the On the desktop tiles are retired 2026-12-25:
  desktop icons are added from Add icon, [S-23460], [S-23463].)* The desktop icon kind (`desktopItem`) had its tile like any kind, **Shortcut**, at
  home in Files & apps and among Popular: it places an own icon that waits for its target ([S-9511]; its preset `shortcut`,
  beside a drive's and a device's in Devices, [S-21766]). The
  tile's name is the tile's alone (`WidgetDescriptor.AddLabel`, `TileName`: a kind of two sources whose
  tile makes one of them; null for every other kind, whose tile is called what the kind is); the kind is a
  **Desktop icon** everywhere else ([S-5611], its module's `SPEC.md`), and the search finds the tile under
  both names (`AddSearch.Doc`). Its
  view's unplaced desktop items are tiles of **On the desktop** in the same subject, none when nothing is
  unplaced. *(Retired 2026-11-14: "the desktop item kind is never a tile and
  has no home"; the kinds `shortcut` and `desktopItem` are one.)*

### The rail and family stacks ([S-13610]..[S-13617])

- **[S-13610]** The **rail** (`AddPage.Rail`): **Start** first, then a subject per Browse folder in Browse's order,
  then **More** while anything stands in it; its glyph a subject's first widget's (Start's a home, More's the apps'),
  and its **count**: how many widgets are at home in it (Start counts none, it only shows some again; groups are not
  counted). In each subject a family is one stack (owner, 2026-11-19: *"In each subject a family is one tile/stack
  showing its count"*).
- **[S-13611]** A subject's **content** (beside the rail, 16 off it, scrolling): its name in Title (20), 12 over
  **Ready-made** (the groups whose `Home` is the subject or a family of it, in `ReadyMadeGroups.All`' order),
  **Widgets** (the subject's own, in the tree's order, a family of one among them), then **each family of two or
  more** as one stack ([S-13612]), in the tree's order. Every kind stands exactly once ([S-11705]): a family's in its
  stack alone.
- **[S-13613]** **Hundreds of kinds** stay cheap: the rail and the homes are made as the page is (ids only); a
  subject's sections when it is first shown, then kept (`AddPage.Sections`).
- **[S-13614]** Pointing at a family's **head** or its "+N" tile, or the keys reaching them, **previews the family**
  in the preview pane ([S-13602]): its first widget's picture (`AddFamily.Picture`, drawn first as a previewed tile's),
  the family's name in BodyStrong, "N widgets" in Caption, and its widgets' names, one a line, in Body. Its tiles
  preview as every tile does.
- **[S-13615]** **Typing searches** every subject ([S-3513], [S-2473]), **flat**: in place of the subject,
  **Ready-made** over the groups that match and **Widgets** over the widgets, each best first, a family's widgets each
  a tile of its own (a family never hides a result; its name finds all of them, [S-3513]); the rail shows no item
  chosen. Spaces alone search nothing; nothing matching shows the family's status row ("No results for “…”",
  [S-6714]); clearing the box returns to the subject. Choosing a rail item clears the box.

### The pictures in every build ([S-11850]..[S-11854])

The pictures were the point of the add page (the owner's "easy to get started"), so the Store's build drew them too; the
add page is gone ([S-16728]) and the widget gallery's cards and the Appearance's preview are drawn on the same samples. What
they need at run time ships; the render tooling does not.

- **[S-11850]** **Samples ship, previews do not, by folder.** A view's sample is `IWidgetSample.ShowSampleAsync`
  (`Themia.Sdk.WinUI/Samples`): the sample day's data (`Themia.Sdk/Samples`, [S-2050]..[S-2056]) in place of
  its live sources, held by the view alone. It lives in the module's `Samples/` folder, compiled in every
  configuration; the render-only states (`IWidgetPreviewState`: errors, loading, empty, hovered, edge
  cases) stay in `Preview/`, removed outside Debug by the one rule in `src/Widgets/Directory.Build.targets`,
  and their `sample` state (or the first data state a scene names: `messages`, `tasks`, `set`, ...) calls the
  sample, so a render and a picture draw the same. No `#if` in either folder; `scripts/new-module.ps1`
  writes a `Samples/<Name>View.Sample.cs`. What stays Debug: the render flags and their PNG tooling
  (`Shell/Gallery`), the family check, the showcase command, the scenes, the stand-in taskbar and
  wallpapers, the providers' recordings (`Fixtures/`, tests and renders only) and every state but the
  sample. Shipped besides the samples: the sample PC's hub (`SampleMachine.Hub`), the preview card host
  (`PreviewCardHost`, the renders' `RenderCardHost` derives from it), the card's run past its Set up for a
  preview (`WidgetCard.RunForPreview`, a preview host only). Tests `AddPictureSamplesTests`.
- **[S-11851]** **The sample world is handed, never installed.** A picture's cards get a `SampleWorld`
  (the sample PC's hub, a gallery service of their own) through their host (`PreviewCardHost.Samples`,
  `IWidgetCardHost.Samples`, null for every desktop surface), and `CardWidgetHost` reads it in place of
  the app's (`System`, `Gallery`); nothing static is swapped, so no desktop card can observe it. A preview
  card copies nothing to the clipboard, runs no power action ([S-1251]) and reads no account: the
  recordings in Debug, a sync with no accounts and no network otherwise. A sample writes into no store,
  so nothing of it reaches search, the clipboard or another widget. Only `AppHost`
  (the app) and the Debug render tooling, which runs instead of the app (`RenderMachine.Install`, `--machine
  sample`), set the app's hub.

Needs a live pass: the page under the bar on every display at mixed DPI and with a top taskbar (as wide as
the bar, 70 % of a short display); the pointer (hover fills, a press outside closing it, a tile's click
starting the placement with the ghost of the widget or the whole group under the pointer, Escape and a
right-click cancelling); the keys of [S-13617]; the pictures drawing in the running app, Debug and the
packaged Store build, their cache across openings, after a design or language change and dropped a minute
after closing; a screen reader on the rail, the family heads and the tiles.

### The icons of Add icon's page ([S-13702]..[S-13714], [S-23751])

How the icons of Add icon's page ([S-23460]) are drawn, selected and dragged off it. Until 2026-12-30 it also listed the desktop's icons "not
on" the view; each has its one icon on a view now ([S-24950]).

The owner (2026-11-19): *"it should show the icons exactly how they would look like on the desktop."*
And (2026-11-20): *"make sure that the icons look the same as they do on the desktop, right now the corners are not shown"*; *"when dragging a
desktop item from the topbar of non placed items it should already look like the ones on the desktop"*.
And (2026-11-21): *"-the place on this view page should allow lasso select / -it should show the grid too"*.
Owning files: Core `Desktop/IconBlocks.cs`, `Desktop/IconOffers.cs`, `Model/PlacementPayload.cs` (`GhostOutline.Config`); App
`Shell/Pages/IconPageView.cs` (+ `.Icons.cs`: the icons' desktop), `Shell/IconPreviewHost.cs` (the icons' host), `Shell/IconMarks.cs` (their
corners), `Shell/DesktopWindow.IconGallery.cs`, `IconGhosts.cs` (a placement's icons, [S-13708]), `Shell/SnapGridOverlay.cs` (the grid,
[S-13712]), `AppHost.Desktop.cs` (`BeginPlacement(items, screen)`); `Gallery/DeskSelectCheck.cs` (`<out>.place-icon.png`). Tests
`IconBlocksTests`, `IconBoxTests`, `MultiSelectPlacementTests.S13708_`, `.S13710_`, `ItemSelectionTests.S13709_`.

- **[S-13702]** **Search**: the gallery's own search box, always open ([S-16557]), narrows the page's icons to those whose name,
  or whose group's heading, holds every typed word, any case (`IconOffers.Matching`); nothing matching says so.
- **[S-13703]** **Selection and placing**: the icons are selected as files are (`ItemSelection`, [S-6620]: click,
  Ctrl/Shift+click, the desktop's band from empty room, [S-13714], the arrows to the nearest icon that way ([S-24027]), Page Up/Down,
  Home/End, Ctrl+A, Ctrl+Space), painted in the desktop icon's selection look (`SelectionLook.DesktopIcon`, through the
  icon's own view, [S-13707]; active while the page has the keyboard or a selection). A click on an icon, or Enter, takes
  what is selected to be placed by the next click ([S-24140]). There is no button for it, nor for an icon (a desktop icon has none): until 2026-11-21 an action row over the
  icons had "Place on this view" / "Place n icons", the accent button, and "Put in <fence>" ([S-13704]); removed (owner:
  "place on fence and put in this view buttons should be removed from the desktop icons selector at the top").
  Dragged onto the desktop ([S-13705]) is the way to put icons where they go, a fence included.
- **[S-13705]** **Dragged onto the desktop**: a press on an icon moved past the dead zone ([S-2008]'s `Travelled`) starts
  the one placement session ([S-421]) with what the press acts on, laid as one block of rows four wide
  (`IconBlocks.Block`, `AppHost.BeginPlacement(items, screen)`); the page closes for it (posted after the
  pointer's event, [S-2346]), the icons follow the pointer as the desktop draws them ([S-13708]), and **letting go
  places them there** (taken by a click instead of a drag, the next click does, [S-24140]; Escape or a right press gives it up). The page opens again when
  the placement is over.
- **[S-13706]** **Live**: the page is read again whenever the state changes (an icon placed or removed), when a feed of this PC's things
  comes in, and when the desktop's icon size changes (the icons follow it, [S-13707]); the selection keeps what is still listed.
- **[S-13707]** **The icons as on the desktop** (owner, 2026-11-19, quoted above). The page's icons are **the desktop's own icon view** (the desktop item kind's `IDesktopIconView`, made by its
  module as the desktop makes it, `ModuleHost.CreateView`): the shell's icon with its overlay at the display's pixels
  ([S-5512], [S-5563]), the name under it (`WallpaperLabel`, drawn for the page's ground, [S-13709], wrapped on two
  lines and cut with an ellipsis, [S-6733]), the hover and the selection in the desktop icon's look, a cut item faded; each in **the box the
  desktop gives an icon on that display** (`AppHost.DeskIconBox`, whole grid cells round the icon cell at the icon size
  in force, [S-11875], [S-5593]; `IconBlocks.Dips`), never a cell of the page's own, so whatever the desktop's
  icon cell becomes the page's becomes too. They stand **box against box in rows across the page** as the desktop
  lays icons, in reading order, as many to a row as its width holds (`IconBlocks.Columns`, `Cells`, `Height`: a
  wider bar or a smaller icon size holds more), each with **the corner marks the desktop's icons show in edit mode**
  (owner, 2026-11-20: "right now the corners are not shown"; [S-11889]: an icon's four square-cornered brackets round its
  box, [S-31b], no edge bar as its size is fixed, [S-2444]; neutral, a selected one's in the accent, [S-31c]; every halo
  under every bar, so where boxes meet the marks are one line, a T or a cross, as on the desktop: `IconMarks`, the
  card's own geometry and brushes), on **the page's own ground** (owner, 2026-11-20: "make the background of the icons
  area the same as the rest of the configuration page"; before, a stretch of the display's blurred wallpaper in a card's
  rim), so what is seen is what is placed. The icons' host is a
  preview's (`IconPreviewHost`, `IsPreview`: they act on nothing themselves) whose desktop is the page's:
  its selection painted ([S-13703]); the page takes their press, drag and keys.
- **[S-13708]** **Dragged off the page, they look as on the desktop** (owner, 2026-11-20, quoted above): from the first
  frame a placement draws each desktop icon it carries as the desktop draws it, never the dashed frame with the kind's
  glyph and name the other widgets' ghosts are ([S-423]): the desktop's own icon view (made by its module as a card makes
  it, `ModuleHost.CreateView`, over a preview host on the desktop's listing, `IconPreviewHost`) attached to the icon's own
  config (`GhostOutline.Config`: a snapshot payload's outlines carry each widget's), in the box it lands in at the icon
  size and layout in force, with the corner marks an icon shows in edit mode (`IconMarks`), at `SelectionLook.Landing` as
  a moving icon's ghost where it lands ([S-13046]). The same for Add icon's icons ([S-23460]) and a copy or move of
  icons in edit mode. Made as the placement first shows them, moved with the pointer, let go when it ends
  (`IconGhosts.cs`). `--check desk-select` draws one placed beside the desktop's icons in edit mode
  (`<out>.place-icon.png`, PASS or FAIL).
- **[S-13709]** **On the page, the name and the highlight follow its ground** (2026-11-20, the page in the light theme:
  its white names hard to read, its selected icons with no fill to be seen): the icon's picture, cell, box and corner
  marks stay exactly the desktop's ([S-13707]); its name and its highlight follow what it stands on, one rule
  (`SelectionLook.DesktopIconInk`) the icon view itself applies to the ground its desktop names (`IDesktopItems.Ground`:
  null for the wallpaper, an `IconSurface` of its words' and its ground's brushes for a surface of Themia's). On the
  wallpaper (the desktop, and an icon being placed, [S-13708], which lands on it) Explorer's desktop look whatever the
  wallpaper: the light name over its shadow and the white wash. On a light surface (its words dark: the page in the light
  theme) the name in the page's own words' colour with no shadow, as Explorer draws icons in a light folder window, and
  the desktop icon's highlight in black (`DesktopIconOnLight`, [S-13019]: every strength the desktop's), icon only's name
  plate the page's ground; on a dark one (the page in the dark theme) as on the wallpaper. An icon a fence holds stands on the
  fence's card the same way (`IDesktopItems.GroundOf`: the card's words and ground): in a light fence its name dark and its
  highlight the black wash, as the fence's own cells already were ([S-13019]); in a dark fence and on the free desktop as
  on the wallpaper (owner's call 2026-11-20 on the audit, "Light fence: dark names and highlight").
- **[S-13710]** **The hint names what is placed**: while icons dragged off the page ([S-23460])
  are placed, the line that takes the bar's place ([S-3500]) names one by its own name ("Click to place Report.docx")
  and several by their count ("Click to place 2 icons"), never "a copy of": placing one copies
  no file (`PlacementPayload.ForIcons`, its `IconNames`; `PlacementHint.Verb`). Every other placement is worded as
  before.

- **[S-13712]** **The desktop's grid** (owner, 2026-11-21: "it should show the grid too"): the icons' area draws the edit-mode
  grid under the icons, in its look (`SnapGridOverlay`, one drawing for both: the fine lines and every fifth heavier, each on
  whole pixels), at the pitch of the desktop's grid (`GridGeometry.CellDip`, 10 DIP on every display, [S-19621]),
  counted from the area's corner, both edges drawn (`IconBlocks.GridLines`): an icon's box is
  whole cells of it ([S-11875]), so every icon stands on the cells it takes when placed. It spans the area's whole width and
  its rows. Tests `IconBlocksTests.S13712_`.
- **[S-13714]** **The desktop's band on the page** (owner, 2026-11-21: "the place on this view page should allow lasso
  select"): a left press on empty room of the icons' area (not on an icon) that travels past the desktop's dead zone
  (`SelectionBand.Threshold`, 5 DIPs) draws **the desktop's band** in its look (`SelectionChrome.PaintBand`), kept inside the
  area, and selects the icons whose box it touches at all, live (`SelectionBand.Hits`, `ItemSelection.Band`): with no key the
  band's icons alone, **Shift adds** them, **Ctrl toggles** each against what was selected (`SelectionBand.Mode`, [S-6625]);
  let go, what it selected stays. A click on empty room with no key held clears the selection ([S-6620]). `--render editbar`
  draws one halfway.
- **[S-23751]** **A click away closes the galleries** (owner, 2026-12-25: "the add icon and add widget popups dont close when i
  click away"), as it closes every page of the bar ([S-2327]; `OpenFlyout.PressedOutside`): on empty desktop, on a widget (the click
  then selects it, or opens its settings where it is selected already, [S-23590]), and on another display, which closes whatever
  hangs from this one's bar (`AppHost.PressedOn`). Not a press on the bar (its entry switches or closes), one inside the gallery or
  in a menu of its own, nor one that places something: a widget or icon dragged off closes or brings the gallery back as [S-16408]
  and [S-13705] say. Tests `OpenFlyoutTests.S23751_`; `--check editmode`.

Needs a live pass: the drag off the page onto the desktop (the icons under the real pointer from its first frame, the
release landing them, on another display too, a fence too, and the page opening again), the band drawn on the page with the real
pointer (Ctrl and Shift too), and a screen reader on the list.

### The widget gallery ([S-14910]..[S-14917], [S-16400]..[S-16410], [S-16550]..[S-16566], [S-16721]..[S-16731], [S-16740]..[S-16747], [S-17160]..[S-17165], [S-17220]..[S-17226], [S-23990]..[S-23993])

The owner (2026-11-21): *"the add widget menu should be reworked: -dont delete anything of the current settings view yet,
build a second independent page. -on the independent page it should bascially be a dashboard that you show with the
widgets already arranged / shown like it would be on a themia view, the widgets are grouped into the categories like
weather already there, when you want to place a widget you basically just drag it onto the desktop from that preview. in
the preview the grid should be aligned with the desktop grid already so that the dragging is smooth and does not
transition visibly somewhere. when you select an individual widget somewhere it should show the different styles and a
short title and description. you should also be able to select multiple and drag them onto your screen. when you dragged
them onto your screen the settings menu should obviously replenish the widgets."* And: *"the widgets should be arranged
in groups in this preview already. not just all scattered randomly. if one category does not fit onto one screen you can
just implement multiple screens."* The same day, of that first build: *"i want to improve the widget gallery. for now
lets just show complete widgets / groups, not the small atoms. scrolling should not scroll the tabs but a tabs contents
should be scrollable if they dont all fit on the screen. a tabs widget should not actually be grouped into the subgroups
but they should be shown as a bento. right now everything is fullscreen but it should also just be inside a settings
window. the tabs and the widget explanation should be more differnt from the page and not just merge into it"*; asked
which window: "Larger centred window"; asked how the bento fits widgets of different sizes: "Snap sizes to bento tiles".
Then (2026-11-23): *"-the widget gallery should not be placed in the middle but at the top like the other ones too
-the widget gallery should have a search box too that searches and shows the widgets in a bento when searched -make sure
that in the widget gallery that all the widgets are properly placed on a bento grid and there are no major spaces between
them. (except for the one block space between separate groups of widgets) -when placing a widget from the bento preview it
should open the combined widgets settings not the bento again"*; and the same day: *"in the widget gallery when you click
on a widget it should show the other styles of the widget around it and should also show the description of it somewhere.
not on the right side anymore, but like a widget. the placement of these other styled widgets should be automatic. when
you click on that given widget the other widgets around should disappear until you click away again. the different
categories should be moved to the top as tabs. there should not be a header like Time anymore over the grid. optionally
you can also just show the selected widget in different sizes as well, dont have to be different styles. or you can also
show similar widgets. it should be like a little browsing experience"*. The rail, the title line, the panel and the
lattice of 7 by 3 tiles are gone ([S-16401], [S-16403], [S-16404]).
Then, of that second build (2026-11-23): *"-the bento in the widget gallery still has gaps, lets do it like this: start with
a column layout, the columns dont have to be all the same width, then place all the widgets in them, optionally you can also
put widgets besides each other at the same height in the column. the widgets size should be defined by the columns not just
a fixed size that you try to place anywhere in the bento. remember that the widgets are actually able to change their size and
still look good to some extent. -when clicking on a widget in the gallery it should not move when the preview of the different
styles appears. -the search on the topright should always be expanded. -the angle on the top is missing. -the design of the
tabs should have a little less spacing on the top and bottom -there should be a hint on the topright somewhere that says drag
widget to add or similar -make sure that for smaller monitor sizes the widget gallery still works properly -the search box
lags, maybe only show the first X matches and place them on the bento. -the quick settings should show in two sizes, the small
size that we have right now and then even a smaller size, -when clicking on a widget it should now only show the styles, not
related widgets actually -when you click through further after you selected a widget it should not navigate anymore."*; and
the same day: *"the widget gallery should have the same background as the desktop has. (the image)"*, *"the power widgets
like restart shutdown etc, should be shown without the header bar and should be shown in two different sizes. the same sizes
that the quick settings are shown"* and *"the power actions should be moved to the quick settings page"*. The packing bento, the
neighbours and sizes round a piece in focus, the glide and the folded search are gone ([S-16403], [S-16405] retired,
[S-16550], [S-16554], [S-16557]).
Owning files: Core `Widgets/WidgetGallery.cs` (the column bento, the focus, the search, the keys), `Widgets/GallerySizes.cs`
(what a piece asks of the bento on a display), `Desktop/Wallpaper.cs` (a picture at a display's own pixels, [S-16563]),
`Model/PlacementPayload.cs` (`ForGallery`, `HeldAt`, `NewSize`), `Shell/EditBarLayout.cs` (`BarPartKind.Gallery`), the
metrics `ShellMetrics.WidgetGallery`; App `Shell/Pages/WidgetGalleryView.cs`, `Shell/DesktopWindow.WidgetGallery.cs`,
`Shell/SampleCards.cs`, the gallery's button in `EditBar.cs` (`GalleryBox`, where its beak points), `Shell/Backdrops.cs`
(`Backdrop.PlainAsync`, the desktop's wallpaper unblurred); render and check `Gallery/WidgetGalleryRender.cs`. Tests
`WidgetGalleryTests`, `WidgetGalleryPlacementTests`, `WallpaperTests.S16563_`, `EditBarLayoutTests.S2320_`, `SearchRulesTests.S16409_`.
Then, the third round (2026-11-23): *"the widget gallery should not show the different styles when clicking on a widget, the
other widgets should also not hide. when i click a widget it should bascially not do anything to it."*; *"in the widget gallery
give the widgets a header above them that is their title. it should be subtile and small."*; *"remove all widget compositions
for now and only show the individual widgets that are available."*; *"not on home should be a tab in the widget gallery now. it should be removed from the topbar root. the normal Add widget page should also be removed. the widget gallery will be the new add widget page"*; and for its Quick settings tab:
*"all the widgets in the quick settings should be shown squared. they should also have their proper state, so if airplane mode
is on or off for example it should properly show. the other styles should also be shown in the quick settings view as well. in
the quick settings you dont have to add a header to every widget, actually i dont want that at all. you should just add headers
to the columns or individual sections there. remove the quick settings premade group as well. order them as well so that the
actions dont interweave with the toggle buttons."* The focus ([S-16404], [S-16554]..[S-16556]) is retired; [S-16721]..[S-16729].

- **[S-14910]** **Add widget's page** ([S-16728]; before 2026-11-23 its own button beside the add page): the edit bar's Add
  widget opens the gallery. It is one of the bar's flyouts ([S-2327]): one at a time (it closes as another opens, and the
  others close as it opens), Add widget marked with the accent's pill while it is open, and Add widget, Escape (a pick first,
  [S-14914]), another entry, Done and leaving edit mode close it. Only in edit mode and not while placing.
- **[S-14911]** **A window, its cards on the display's grid.** The gallery is a window under the bar on the display it was
  opened on (`WidgetGallery.Frame`; where: [S-16400]): four fifths of the work area each way, never under 1200 by 640 where
  the work area holds that, 24 from the work area's sides and foot at the least; the desktop shows round it and takes its own
  presses there. Its ground is the edit bar's, its shadow ([S-24940]) a flyout's, and it hangs from its button by a flyout's beak
  ([S-16558]). 16 in from its sides (8 under its top, [S-16559]) stand the **head** (the tabs, the hint and the search box,
  [S-16401], [S-16560], [S-16557]) over the **well**: a ground of its own with a rim (the desktop's own wallpaper,
  [S-16563]; Windows' sheet where there is no picture) and the display's own grid drawn on it as edit mode draws it ([S-06c]). Every card stands in the well on that grid: its cells are the display's cells
  (`GridGeometry.GridDims`, the same pitch and origin), so a card's cell in the gallery is a cell of the desktop; the cards'
  view is the well's room on whole cells, 8 inside it and clear of its scroll bar (`GalleryFrame.View`). A press on the
  window is its own: nothing reaches the widgets under it, and no edit key acts on them while it is open but undo, redo and
  Escape.
- **[S-14912]** **Whole things, as a bento** (`WidgetGallery.Of`, `WidgetGallery.Lay`, pure, tested). A **category** is an
  add page subject (and More), its **pieces** the subject's ready-made groups and then its own widgets, in the add page's
  order: whole things only. A family's small parts (a fact, a button, a line of text: the atoms) are left out of what a search
  finds and of a tab laid automatically; a curated tab shows them too ([S-23980]) (Start and desktop items stay the add page's). Every piece is **real cards on sample data**
  ([S-11850], [S-11851]: a preview host with its own sample world, each view's sample): a widget one card, a ready-made group
  its widgets with their own settings laid as the panel it places ([S-2471]). How a category is laid is [S-16550]. A widget
  is drawn at its box, held to its sizing on this display (what is dragged out has the size shown); a ready-made group is
  made as **wide** as its box as one block (`BlockResize`, [S-2460]: every member in its own sizing, every edge on a cell)
  and keeps its height (taller, its rows would grow unevenly and its lines of text with them). Quick settings shows each
  toggle twice ([S-16562]), and the power buttons ([S-16565]).
- **[S-14913]** **A tab is scrolled, never the tabs.** Only a click on a tab ([S-16401]) changes the category, which shows
  from its top with nothing picked. A sheet taller than the well is **scrolled** in it
  (`WidgetGallery.Scroll`, `MaxScroll`): the **wheel** over the well by 8 rows a notch, **Page Up/Down** by a page (the
  view less a step), **Home** and **End** to its top and its foot, and the well's **scroll bar** (there while it scrolls)
  by its thumb. It moves by whole cells, so a card stands on the desktop's cells wherever it is scrolled to; a card that
  runs under the well's rim is cut by it. Every piece of the sheet is built when it is shown, over the next frames ([S-23864]):
  scrolling moves cards and builds none. Laid again only when the display's size, scale or work area changed.
- **[S-23864]** **Add widget and Add icon answer the press with the next frame** (owner, 2026-12-25: *"when i click add widget or add
  icon it takes a long time to load"*). The window, its tabs and the titles are drawn first; every frame after that builds as many cards
  as 10 ms hold, at least one, those in sight first, by the view switch's own loop (`FrameBuild`, [S-23502]); each is laid as it is built
  and fades in with its sample, never a stand-in for it. A tab and a search the same. The icon gallery draws every icon's box at once and
  their pictures the same way, from what the drives, devices and networks were last read to be: it waits for no list and follows them as
  they come. A drag off the gallery has the rest built first. `--check gallery <out.txt> --times` says the times, first opening and later,
  and every tab. Native AOT, 3840x2160, off-screen: Add widget to its first frame 191 ms, now 45; opened again 125, now 10; the UI
  thread held 172, now 40; everything in sight after 250 ms the first time. The heaviest single cards (Calendar, up to 87 ms) still hold it longer than a slice.
- **[S-23865]** **A gallery that was open opens again as it was built**: closed, its window is out of the layout and draws nothing; opened again
  it stands on its first tab, nothing picked or searched. A tab already seen is kept too, at most 60 cards of tabs not shown, the one
  shown longest ago going first; never Quick settings, whose toggles read this PC. All of it goes two minutes after closing, when edit mode
  ends, and when the look, the language, the formats or the display changed. Held by `--check gallery <out.txt> --times`.
- **[S-14914]** **Picking** is edit mode's (`WidgetSelection`, `SelectionRules`, [S-1580]..[S-1593]): a press picks the piece
  alone or keeps a pick that holds it, Ctrl or Shift+press toggles one, a band from empty room picks what it touches (added
  to the pick with Ctrl or Shift), Ctrl+A the sheet's every piece, a press on empty room or Escape lets go; a click (a press
  let go where it was) takes the pick to be placed ([S-24140]). A ready-made
  group is picked **whole**: by any one of its
  widgets, all of them, and let go the same way. Marked by corners alone: one card its four corners,
  several the frame's corners round them and none of their own ([S-14310]).
- **[S-14916]** **Dragging places.** A press on a picked card dragged past the dead zone starts the **one placement session**
  ([S-1587]) with the pick (`PlacementPayload.ForGallery`: new widgets, laid as they stood on the gallery's cells, kept
  apart as they stood, one Add step, "Click to place …"), **held** where the pointer held them (`HeldAt`): the block moves
  by the pointer's travel alone, so with the pointer still where it pressed the ghost is exactly their cells (no jump),
  and it goes cell by cell as any move ([S-06], [S-11892]). While it is aimed the gallery steps aside (its ground, grid,
  tabs, words and other cards gone, nothing of it taking the pointer) and the picked cards stand on the ghost's outlines,
  so the desktop shows under them. Letting go lands them there (as one block, selected as ready-made groups are, [S-2475])
  and their settings open ([S-16408]); Escape or a right-click gives it up ([S-1594]) and the gallery comes back as it was,
  every card on its cell. A click takes the pick the same way, with no button held ([S-24140]). The gallery is never used up. The free plan's limit is the session's ([S-1065]): refused, nothing
  starts and the gallery stays.
- **[S-14917]** Debug renders: `--render gallery <outDir> [--theme light|dark] [--category Id] [--width w --height h] [--raster 100]`
  draws the gallery through a real host and surface on a stand-in display (1920 × 1080 pixels unless sized, its taskbar 48 at
  the foot; at the display's scale, or 100 %), off-screen, in edit mode: every tab's bento from its top
  (or the one's, `gallery-<theme>-<w>x<h>-<nn>-<Category>.png`; one taller than the well again at its foot, `-end`), and the
  rest of [S-16410]. `--check gallery <out.txt>` (the same sizing options): [S-16410].
- **[S-16400]** **At the top, as the other flyouts.** The gallery hangs flush under the edit bar as the add page does
  ([S-11707]: the flyouts' gap under the bar's foot), in the middle across, its size [S-14911]'s; never in the middle of the
  work area.
- **[S-16401]** **The categories are tabs at the top.** The head's line holds a tab of the one tab component (`PageTabButton`,
  [S-2345]) for each category, in the add page's rail order (a line wider than the window scrolls across), the shown one
  marked; no rail down the side and no category heading ("Time") over the grid: the tab says it.
- **[S-16402]** **A search** at the head's end: the add page's search box (`SearchBox`, [S-13606]; "Search widgets"), always
  open ([S-16557]). Typing searches every widget and group as the add page's search does ([S-13615], `AddPage.Find`, best
  first) and shows the first of what it finds ([S-16557]), kept to the gallery's whole pieces (a family's small part left
  out), as one bento laid as a category is (`WidgetGallery.Find`); no tab is marked while it searches. A tab clicked empties
  it; Escape (nothing in focus, nothing picked) empties it; emptied, the tab chosen is back.
- **[S-16406]** **Changing what is shown fades** (the shell's one glide, `PageReveal.Glide` over `PageReveal.Ms`, eased out;
  at once while Windows' animations are off): a tab or a search changed, the cards that go fade out and the new ones fade in.
- **[S-16407]** **Keys.** The arrows move the pick from piece to piece (`WidgetGallery.Next`: the nearest whose middle lies
  that way), the sheet scrolled as little as it takes to show it (`WidgetGallery.Reveal`); **Enter** takes the pick as a
  click on it does ([S-24140]), held at its middle; Escape lets the
  pick go, then empties the search; with none of that it closes the gallery. In Add icon the keys are its page's. While the
  search box has the keys it keeps those it edits with (Left, Right, Home, End, Enter, Ctrl+A); Up, Down, Page Up, Page Down
  and Escape are the gallery's; a press on the cards takes the keys out of the box.
- **[S-16408]** **A drop opens the settings, not the gallery again** (`WidgetGallery.AfterPlacing`): when a placement the
  gallery began lands (on any display), the gallery closes and the placed widgets, selected, have their page opened on the
  display they landed on ([S-2343]: one widget's page, several's the page of several, [S-11754]). Given up, the gallery is
  back as it stood.
- **[S-16410]** The render and the check ([S-14917]): `--render gallery` draws, besides every tab, searches
  (`-search-weather`, `-search-clock`, `-search-e`), a widget clicked (`-click`, [S-24140]), several picked (`-select-several`) and a drag under way (`-drag`); the rest is [S-16564] and [S-16729]. `--check gallery` says the pieces
  and the columns per category, and checks: the window flush under the bar and inside the work area; every category's cards
  on whole cells inside the view and apart, at its top and scrolled to its foot; no family's small part; a scroll step by
  whole cells keeping the category; a search showing whole pieces and the category back when emptied; a group picked whole;
  Enter starting the placement; one widget and then three dragged and dropped (the ghost on their cells where the pointer held
  them, moved by whole cells with their offsets kept, landed where it was, selected, the gallery closed and their settings page
  open); a drag given up (the gallery back); a toggle in another style ([S-16726]) picked and dragged out landing in that style;
  the rest is [S-16564] and [S-16729]; PASS or FAIL (`<out>.png`, `<out>.dropped.png`).
- **[S-16550]** **A column bento** (`WidgetGallery.Lay`, pure, tested over every category and search of the build at 1920 by
  1080, 1366 by 768, 1280 by 720 and 1024 by 768). **Columns come first**: a few (from three fifths to half as many again as
  pieces of the middle width fill the view, never more than eight nor than the pieces), of whole cells and of different
  widths, filling the view's width as far as the pieces can be that wide, one cell apart. Several ways of cutting the width
  are tried (cut evenly; cut after the pieces' own widths, widest first; one column as wide as a width a piece keeps, or a row
  of such pieces, or the widest piece's least; the fewest widths that take every piece alone), each is filled
  ([S-16551]) and evened ([S-16552]), and the one that costs least is kept: the room under the shorter columns' feet (most),
  a piece no column takes whole (far the most: never in practice), the width left unfilled, how far the pieces are from their
  own sizes, and a little for pieces side by side; a way whose feet stand near each other (within 8 rows, or a piece that
  keeps its height where that is taller) is kept before one that costs less with its feet further apart, and while none of
  the three cheapest is such a way the next by cost are settled too (24 at the most): a list far taller than the readings
  found with it stands beside them stacked, never four in a row over empty room (the search for "cpu"). Deterministic.
- **[S-16551]** **A piece's size is its column's.** The shortest column (then the left-most) takes next the row that suits its
  width best, the larger pieces first: one piece **as wide as the column**, or, where one alone would be stretched or
  squeezed by more than a third (or cannot be that wide), several **side by side at one height** (up to 16: small ones that
  keep their size make a row of them), their widths shares of the column in proportion to their own, every cell taken. A
  piece is as tall as its sizing makes it at that width: its natural height scaled with its width, within its least and most
  (`GallerySizes`: never more than twice its natural each way nor under three quarters of it, its least where that is more);
  the pieces that keep their size are placed first (the hardest to fit), then the larger; to even the feet a row may stand from three fifths of that to
  its most (`GallerySizes`: twice its natural at the most; before [S-16743], half as tall again, which left a search's narrow
  last column 11 rows short of the others at 1280 by 720); a ready-made group keeps its height. A piece no column can take alone joins a row
  that takes it beside its pieces.
- **[S-16552]** **No hole in a column; the feet as even as they go.** The cards of a column stand one cell apart from its top
  down: no cell of a column between its top and its foot is left empty (`WidgetGallery.Holes`, zero for every category and
  search of the build). Then rows are moved between columns (laid again at the other's width) or lone pieces swapped while
  that brings the feet nearer their mean (what keeps its height is evened this way); a column whose foot stays far above
  the others' (what is left fits it only narrower: a search's wide group over narrower ones) goes on as **two columns side
  by side under its last card**, and rows settle into them while that brings the feet nearer; then the rows that stretch
  are made a cell taller or shorter at a time toward the foot most columns reach, so the columns' feet end as even as the
  pieces let them (`WidgetGallery.Ragged`, a column that goes on as two having its foot in theirs: 0 to 5 rows on every tab
  at 1920 by 1080, up to 14 on the small displays and 25 for Calendar & mail at 1024 by 768 (groups, whose heights are kept);
  a search of a few tall groups up to 49; tested: within 8 rows or the tallest piece that keeps its height).
- **[S-16553]** **Ready-made groups in columns.** A group takes its column's width where its block resize lands there
  (`GallerySizes.GroupWidths`, [S-2460]) and keeps its height; where none of the widths tried is one it may be, a column of
  its own width is among the ways tried ([S-16550]).
- **[S-16557]** **The search always open, its first finds** (owner: *"the search on the topright should always be expanded"*;
  *"the search box lags, maybe only show the first X matches"*): the box stands at the head's end at all times (a quarter of
  the line at the most on a narrow window), no magnifier to open it. A search shows the first `WidgetGallery.MostFound` (8)
  pieces it finds, best first, laid as a column bento; keys typed in a row are one search, run once the box has taken them
  (the dispatcher's low priority, after input). Measured by `--check gallery` on the stand-in 1280 by 720 display at 150 %,
  Debug ("weather" typed a letter at a time, twice, each search's own work on the UI thread: find, lay, build its cards; the
  second pass): before (every find, 79 pieces for "w", 33 for "we", 13 after) 1060, 298, 153, 164, 170, 177, 127 ms, the
  middle 170; after (8 pieces) 158, 194, 145, 95, 101, 95, 93 ms, the middle 101 (later runs on the same, busier PC: middles
  106 to 181, most 413), laying 1 to 27 ms of it, building the cards the rest; the worst keystroke ("w", 79 pieces, 1060 ms)
  is gone. Twelve pieces measured 113 to 252 (middle 202): eight it is.
- **[S-16558]** **The beak** (owner: *"the angle on the top is missing"*): the window and a flyout's beak (8 tall, 16 across)
  are one shape on one shadow (`PageFlyout.Outline`), the beak's tip over Add widget's middle
  ([S-16728], `EditBar.GalleryBox`; held to the straight of the top, `FlyoutPlacement.Tip`), in the flyouts' gap under the bar.
- **[S-16559]** **Tabs with less room round them** (owner: *"the design of the tabs should have a little less spacing on the top
  and bottom"*): the head is a tab tall (40), 8 under the window's top and 4 over the well (16 and 8 before).
- **[S-16560]** **A hint** (owner: *"there should be a hint on the topright somewhere that says drag widget to add or similar"*):
  "Click or drag a widget to add it" (`widgetGallery.hint`), Caption and secondary, before the search box at the
  head's end, in the room the tabs leave it ([S-16566]).
- **[S-16561]** **Small monitors** (owner: *"make sure that for smaller monitor sizes the widget gallery still works
  properly"*): on 1366 by 768, 1280 by 720 and 1024 by 768 work areas (DIPs; 100 % and 150 %) the window stays inside the
  work area under the bar, the tabs scroll across in their room, the hint and the search fit at the line's end, and the view
  holds fewer columns (two or three at 1024, four or five at 1920), nothing cut and no hole.
- **[S-16562]** **Quick settings in two sizes** (owner: *"the quick settings should show in two sizes, the small size that we
  have right now and then even a smaller size"*): in the Quick settings tab every toggle in its first style (Tile) stands at the
  size it has new and, right after it, at its least (`GalleryPiece.Least`: its sizing's least, kept), both real cards that drag
  out at their size, square ([S-16724]); the power buttons the same ([S-16565]). No other tab, and no search, doubles a widget.
- **[S-16565]** **The power buttons in Quick settings** (owner: *"the power widgets like restart shutdown etc, should be
  shown without the header bar and should be shown in two different sizes. the same sizes that the quick settings are
  shown"*; *"the power actions should be moved to the quick settings page"*): the Power buttons family's widgets (Lock, Sign
  out, Sleep, Hibernate, Restart, Shut down, Screen off; `WidgetGallery.InQuickSettings`) are whole pieces of the gallery's
  Quick settings tab, in a section of their own after the toggles ([S-16725], [S-16726]), each alone at the size it has new and
  right after it at its least; no ready-made group ([S-16723]) and no other tab shows them. A search finds them as the whole
  pieces they are.
- **[S-16566]** **The tabs first, the hint in what is left** (`WidgetGallery.Head`, tested; of the first build of [S-16560],
  whose hint cut "Devices & power" and Quick settings out of sight on a 1920 by 1080 display): the head's line is the search
  box at its end, then all the tabs; the hint stands only in the room left between them: the whole sentence where it fits,
  else "Click or drag to add" (`widgetGallery.hintShort`), else none, the whole sentence then the search box's tooltip. With no room
  even for the tabs alone (1024 by 768) the hint is gone and the tabs scroll across, the chosen one scrolled into sight. On a 1920 by 1080 display every tab is in
  sight; the hint never stands while a tab is out of sight, and never over a tab (`--check gallery`, every display). To keep
  the short hint, or with none all the tabs, in sight the search box may narrow, never under 200 (`WidgetGallery.Head`).
- **[S-16563]** **The desktop's own background** (owner: *"the widget gallery should have the same background as the desktop
  has. (the image)"*): the well shows the display's wallpaper as the desktop shows it, its fit and position and Windows'
  colour round it, at the display's own pixels and not blurred or dimmed (`Backdrop.PlainAsync`, read off the UI thread over
  the same source the cards' frost reads, `IWallpaperSource.PictureAsync(display, downscale: 1)`; again when Windows changes
  it), so the cards stand on the gallery as they will on the desktop (their frost over the real picture). The window's ground
  (the edit bar's) keeps the tabs, hint and search readable; with no picture the well is Windows' sheet.
- **[S-16564]** The render and the check for the second round: `--render gallery` and `--check gallery` take
  `--displays WxH,..` (more stand-in displays after the first: each draws its Time, System and Quick settings tabs and a search,
  and is checked for its window, head, bentos, quick settings and a search) and `--wallpaper
  <picture>` (the stand-in displays' wallpaper, [S-2119]). `--check gallery` says each category's columns (count, widths,
  how ragged) and a keystroke's search time (in all and laying), and checks: the beak over the gallery's button; the head a tab
  tall, 8 under the window's top and 4 over the well; the hint and the search box shown inside the window, the tabs clear of
  them; the well showing the wallpaper (with `--wallpaper`); no hole in any category's columns; the quick settings' toggles at
  their size and at their least; a search for "e" showing its first 8; an arrow moving the pick; the rest is [S-16729].
- **[S-16721]** **A small title over every widget** (owner: *"in the widget gallery give the widgets a header above them that
  is their title. it should be subtile and small"*): over each card of a column bento its name (the kind's label), Caption
  ([S-24849]), one line cut with an ellipsis, a step in from the card's corner and a step over its top. The title
  is part of the bento: each tile is its title's rows (`ShellMetrics.WidgetGallery.Title`, 22 DIPs, in whole rows of the
  display's grid, `GallerySizes.TitleRows`) over its card (`GallerySheet.CardOf`), as wide as the card; the columns count it
  (`WidgetGallery.Lay`'s `title`: a piece's height its card's at that width and its title's), so no card stands over another's
  title and no column has a hole. A search's finds have their titles too. Quick settings has none ([S-16725]). Tests
  `WidgetGalleryTests.S16721_`.
- **[S-24849]** **The gallery is in Themia's mode, whatever Windows' is** (owner, 2026-12-31: "the gallery is still in darkmode when light mode is
  enabled"): its window is the edit bar's own solid ground (`ShellRole.CardBase`). It was an acrylic, which is drawn in Windows' mode, so with Windows
  dark and Themia light it was dark under dark words; no shell role is an acrylic any more. The titles and headings in the well stand on the wallpaper,
  so they are drawn as the desktop's icon names are (`WallpaperLabel`), as Add icon's headings. Tests `ShellTokensTests.S6746_`, `--check gallery`.
- **[S-20281]** An experimental widget ([S-20280]) says so on its title's line: a small mark "Experimental" after the name (the
  gallery's pill: Caption, secondary, on the solid role, the family's radius), never cut; the name is, before it. Both themes by
  the roles. The words' finds and an uncurated tab have it too, as they have the titles.
- **[S-24140]** **A click takes a widget to place it** (owner, 2026-12-26: *"when someone clicks on a widget in the gallery it should start
  the place mode as well, then it should show the ghost preview and when clicking a second time it should place it"*): a press let go
  where it was starts what a drag starts ([S-14916]: the gallery steps aside, the card follows the pointer from exactly where it stood), with no button held:
  the line at the top says what a click places, the next click lands it, Escape or a right-click gives it up and the gallery is back as it stood.
  One of several picked takes them all, a group goes whole; with Ctrl or Shift a click only picks. On another display the ghost is drawn there and gone here.
  While the owner edits the layout ([S-16745]) a click picks to edit, as before.
  **The icons of Add icon do the same** ([S-23460]): the icon stays where the pointer took it (`IconGrip`), and the gallery is back once it is placed.
  The double-click that put an icon at the next free cell is gone: its second click places it. Tests
  `IconBlocksTests.S24140_`, `MultiSelectPlacementTests.S24140_`; `--check gallery`, `--render gallery` (`-click`).
- **[S-24141]** **Enter places what waits for a click**, where its ghost stands, on whichever display that is; so a widget or an icon goes from the
  gallery to the desktop by the keyboard (Enter, Enter). Enter still held from the first press does nothing. `--check gallery`.
- **[S-16722]** **A pick changes nothing in the gallery** (which a click with Ctrl or Shift, the arrows and the owner's editor make, [S-24140]; owner: *"the widget gallery should not show the different styles
  when clicking on a widget, the other widgets should also not hide. when i click a widget it should bascially not do
  anything to it"*): it picks the card ([S-14914]: its corners, for Enter or a drag), and that is all: nothing
  moves, fades or appears, no words' card and no other styles stand round it, the other cards stay. A click on empty
  room lets the pick go. Drag to place, the keys, the search and the tabs stay as they were.
- **[S-16723]** **No ready-made groups for now** (owner: *"remove all widget compositions for now and only show the individual
  widgets that are available"*): the gallery shows each widget alone, never a ready-made group or a group's piece, in every tab
  and search. One switch (`WidgetGallery.ShowsGroups`, off) brings them back; their data stays (`ReadyMadeGroups`: the store's
  scenes, `--render recipe` and the first-run seed still read it). The Quick settings group (Wi-Fi, Bluetooth, Do not disturb
  and Night light in a row) is hidden with the rest, its data kept for the store scene that draws it. Tests
  `WidgetGalleryPlacementTests.S14912_`, `.S16724_`.
- **[S-16724]** **Quick settings square, in their real state** (owner: *"all the widgets in the quick settings should be shown
  squared. they should also have their proper state, so if airplane mode is on or off for example it should properly
  show"*): every toggle and power button of the tab is square on the display's cells (`GalleryPiece.Square`,
  `GallerySizes.Squared`: as many DIPs down as across, to a cell, held to its sizing,
  in every style but the switch, a line as it is new, [S-24635]) at both sizes it is shown, and kept at that size (no column stretches it). A quick toggle there reads this PC's
  own state as a placed card does (the gallery's preview host `ReadsLive`: `IWidgetSurface.ReadsLive`, the toggle's source
  read, never switched; no sample over it): airplane mode, Wi-Fi, Bluetooth and the rest as they are now. The power buttons
  have no state. Tests `WidgetGalleryPlacementTests.S16724_`.
- **[S-16725]** **Sections under headings, no titles** (owner: *"in the quick settings you dont have to add a header to every
  widget, actually i dont want that at all. you should just add headers to the columns or individual sections there"*): the
  Quick settings tab is sections (`GalleryCategory.Sections`), each its heading (BodyStrong, [S-24849], `ShellMetrics.WidgetGallery.Heading`
  in whole rows) over its pieces in their order, left to right one cell apart and a new row where the width ends, each at the
  size it asks (`WidgetGallery.LaySections`); one cell between a section and the next heading; no title over a card. Tests
  `WidgetGalleryTests.S16725_`.
- **[S-16726]** **The toggles in every style, the actions apart** (owner: *"the other styles should also be shown in the quick
  settings view as well ... remove the quick settings premade group as well. order them as well so that the actions dont
  interweave with the toggle buttons"*): the sections are the toggles in each of their styles, headed by the style's name (Tile:
  each toggle at its two sizes; Round and Switch: each once), in the add page's order of the toggles (Windows' quick settings
  run by run), then **Power buttons**: lock, sign out, sleep, hibernate, restart, shut down, screen off
  (`WidgetGallery.PowerOrder`), each at its two sizes. A toggle shown in a style drags out in it. No toggle among the
  actions, no action among the toggles. Tests `WidgetGalleryPlacementTests.S16724_`.
- **[S-16728]** **The widget gallery is the add page** (owner, quoted above): the bar's Add widget opens and closes the gallery
  (its beak under Add widget, [S-16558]; Add widget marked while it is open); the gallery's own button and the add page are
  gone, the bar being the pages' entries, the selection, the problems, Add widget, Add icon ([S-23460]) and Done (`EditBarLayout`). Every way that
  opened the add page opens the gallery: the surface menu's and the desktop's Add widget, Ctrl+N and Ctrl+Alt+Shift+W
  ([S-1998]). The add page's code is
  removed (its view, flyout, rail, preview, pictures and their cache, keys and layout, `--render picker`, `--render editbar`'s
  `-add*`, `--check add-pictures`); the gallery reads its model (`AddPage`, `AddTree`, the search). Tests
  `EditBarLayoutTests.S16728_`.
- **[S-23460]** **Add icon** (owner, 2026-12-25: *"there should be a new add entry in the menu topbar, right now there are just the
  widgets, but newly we also have the deskopt icons that we can add, so create a separate top menu entry for those, same gallery
  style though."*; *"not on home should also go into the new add icons menu"*, gone 2026-12-30): the bar's entry beside Add widget opens the same
  window, its beak under Add icon, over the same wallpaper with the same search. One page, no tabs, its hint at the head's
  start: a new shortcut, then every thing of this PC a desktop icon can stand for ([S-21760], [S-23220]): its drives, its Bluetooth devices, its readings
  ([S-24065]), its saved Wi-Fi networks and its network adapters, each in a group under a heading (a group with none has no heading), each drawn by the
  desktop's own icon view with its live state, ready to be placed and pointing at its thing already. An icon is dragged onto the desktop
  (the gallery steps aside and is back after, as [S-13705]) or taken by a click or Enter and placed by the next click ([S-24140]), and several
  are selected as on the desktop ([S-13703]). A shortcut placed opens its page, as it asks what it opens; every other icon needs
  no page. The feeds are read while the gallery is open and no longer; the saved networks through the calls of [S-23221] alone,
  so Windows never asks for the location; no name goes into a log; renders and checks read made-up things (`SampleThings`).
  Core `Desktop/IconOffers.cs`, Sdk `Devices/DeskThings.Offers.cs`; App `Shell/DesktopWindow.IconGallery.cs`,
  `Shell/Pages/IconPageView.cs`, `Services/Devices/ThingFeeds.cs`. Tests `IconOffersTests`, `EditBarLayoutTests`,
  `OpenFlyoutTests`; `--check gallery`, `--render gallery` (`-icons`, `-icons-picked`, `-icons-search`).
- **[S-23461]** **What is placed is marked**: a thing the view has an icon of already has a check at its corner, "On this
  view" for a screen reader, by its kind and which it is, never its name (`DeskThings.Same`). It can be placed again. The mark
  follows the view. Test `IconOffersTests.S23461_`.
- **[S-23462]** **The groups** each stand under a heading, box against box as the desktop lays icons (`IconOffers.Lay`), their places [S-24150].
- **[S-24150]** **Each type is a column** (owner, 2026-12-26: *"the add icon view should be more divided into columns for the same type and not rows"*): a group's
  heading stands on top and its icons under one another, the groups side by side in their order. A group of many icons takes as many columns of its own as keep it
  no taller than the rest (six icons, more where the page is too narrow for that). What the width has to spare stands between the columns, the same everywhere, 24 to 48.
  Where the columns do not all fit across, short groups stand under one another, and the page grows taller than what is in sight only when that is not enough
  either. A group more than twice as tall as what is in sight is read across. It holds for any number of groups and for the box of every icon size and
  layout, on every width. A heading is drawn as the icons' names are, so it reads on the wallpaper. Tests `IconOffersTests.S24150_`; `--render gallery` (`-icons*`).
- **[S-24026]** *(Retired 2026-12-26 by [S-24150]: columns, not rows of groups.)* **Groups side by side** (owner, 2026-12-26, of Add icon: "the general layout is just not good"): the groups fill the page's width, each as wide as its
  icons (or its heading, where that is wider), and one that no longer fits beside the last starts the next row whole; a group of more
  icons than a row holds takes the width in rows of its own. It holds for any number of groups and for the box of every icon size and
  label layout. A heading is drawn as the icons' names are, so it reads on the wallpaper.
- **[S-24027]** **The arrows** go to the nearest icon that way: Up and Down to one above or under it, over a heading too
  (`IconSheet.Beside`), Left and Right to one level with it, in the next column or group (`IconSheet.Across`). Test `IconOffersTests.S24027_`.
- **[S-24028]** **Marks where they mean something**: the corner marks stand round the icon the pointer is on and the selected ones alone; what is on the view has
  its check ([S-23461]).
- **[S-23463]** **No icon in Add widget**: the kind of desktop icons is in no category, search or layout of the widget gallery
  (`WidgetDescriptor.IsDesktopIcon`, `ModuleCatalog.Picks`); fences are widgets and stay. Test `AddPageTests.S23463_`.
- **[S-23470]** **Cards or Transparent** (owner, 2026-12-25: *"you should be able to show the gallery in card mode as it is now or also in
  transparent mode where it shows the widgets with the transparent background and the different paddings."*): a switch of two halves in
  the widget gallery's head, before the search, each a small picture with its name as tooltip. Transparent shows every widget as it is on
  the desktop with a transparent background ([S-20050]): no card, that ground's own paddings and sizing ([S-20059]), a list's items
  on cards of their own ([S-20054]), on the well's wallpaper. The tab or search, and where it is scrolled to, stay. A widget added
  stands on the ground it was shown on, dragged or by Enter; where that is what Appearance's background
  gives anyway its fill stays Default and goes on following it (`WidgetGrounds.Shown`). The switch starts on what the
  app-wide look says and keeps its place while the app runs; it is not saved. The icon gallery has its icon layouts there instead
  ([S-24040]), one component (`PictureSwitch`). The search box makes the
  room (narrowed to 200 at the least, with no hint too, `WidgetGallery.Head`), so the tabs stay in sight. Tests
  `WidgetGroundTests.S23470_`, `WidgetGalleryPlacementTests.S23470_`; `--render gallery` (`-transparent`), `--check gallery`.
- **[S-24040]** **The icon layouts in Add icon** (owner, 2026-12-26: *"in the gallery on the topright for the add icon you should also be able
  to set the layout like on the desktop for the preview, e.g. text under icon, text besides, etc."*): where the widget gallery has
  Cards or Transparent ([S-23470]), before the search, the icon gallery has a switch of three small pictures: **Text below icons**,
  **Text beside icons**, **Icons only** ([S-13970]'s, in the View menu's words). The page shows every icon in it, at the view's icon
  size, in the box the view gives an icon of that layout (`IconBlocks.Box`); a group's rows, the arrows, the band, the search and the
  checks follow. What is selected stays selected. A check stands at its box's top end, with the name beside the icon at the icon's own corner, clear
  of a long name. Tests `IconBlocksTests.S24040_`; `--check gallery`, `--render gallery` (`-icons-beside`, `-icons-icononly`).
- **[S-24041]** **It is a preview**: a desktop icon has no layout of its own, the view has one for all of its icons ([S-24430]), so the switch
  changes the page alone, never that setting, and an icon added lands in the view's layout. Dragged off the page it is drawn that way
  from the first frame, in the box it lands in ([S-13708]). The switch starts on the view's layout and, as [S-23470]'s, keeps its
  place while the app runs, both displays' galleries together; it is not saved. `--check gallery` (`-icons-icononly-carried`).
- **[S-24042]** **The scroll place over a switch**: the row of the icon that stood at the well's top is at the top again, its group's
  heading with it, or as near it as the page's end lets it be; at the page's top it stays there. Switched again without scrolling, the same icon is kept, so going through the
  layouts and back ends where it began (`IconSheet.TopAt`, `RowOf`). Tests `IconOffersTests.S24042_`.
- **[S-24043]** **Icons only shows its name on the page too**, on the plate under the icon over its neighbours, while the icon is pointed at or has
  the keyboard's focus ([S-13974]): the page lifts each icon's overhang over all of them, as a card's is ([S-13975]).
- **[S-16731]** **The one Quick setting kind and its presets in the tab** (of the toggles' merge, [S-16700], [S-16685]): each
  toggle target is a piece of its own (`quickToggle/<target>`, `GalleryPiece.Preset`), in each style and at both sizes as
  [S-16726] says; a pick places `quickToggle/<target>`. Only a look whose natural box is about
  square (`GallerySizes.SquareLook`, 1.25) is made square: Tile and Round square, a Switch keeps its line (before, it was
  squared too, its line in the middle of a tall card). `--render gallery` draws Quick settings again from each section's
  heading (`-09-QuickSettings-section<n>`). Tests `WidgetGalleryPlacementTests.S16724_`.
- **[S-16729]** The render and the check of the third round: `--render gallery` draws a widget clicked (`-click`) in place of the focus pictures; `--check gallery` checks a title over every card (Quick settings its
  headings alone), no ready-made group, a click picking with every card on its cells and none faded (and a click on empty room
  changing nothing), Quick settings' least sizes, square tiles and sections (the power buttons apart, last),
  and a toggle in another style dragged out landing in it. `--render editbar` draws Add widget lit (`-gallery`).

The owner (2026-11-23): *"for the widget gallery i want to have an editor. the basic principle should be that there are columns
of which i can change the size and then i can have sections in the columns that i can also name / give a title too. in a column
the widgets are automatically aligned and i can change their height and width and then they are packed together as tightly as
possible in direction of reading. ask if anything is unclear. this should only be for me to be able to edit the widget
gallery."* Asked: where ("In the gallery": an Edit gallery mode in Debug builds only), saved to ("In the repo, shipped": a file a
tab, built in, every user sees it), small screens ("Columns shrink, then stack") and the automatic layout ("Your layout for tabs,
auto for search"). Owning files: Core `Widgets/CuratedLayout.cs` (the model), `CuratedBento.cs` (laying it), `CuratedLayouts.cs`
(the files), `CuratedEdits.cs` (the editor's steps), the files `src/Themia.Core/Widgets/GalleryLayouts/<tab>.json`; App
`Shell/Pages/WidgetGalleryView.Editor.cs` (Debug only). Tests `CuratedBentoTests`, `WidgetGalleryPlacementTests.S16743_`.

- **[S-16740]** **Every tab is the owner's layout** (`CuratedLayout`): a tab shows exactly its curated layout, its widgets and
  nothing else (a widget no layout places does not show); a search's finds stay the automatic column bento ([S-16550]); a tab
  with no layout file yet is laid automatically until it is curated. Every tab of the build ships one (`CuratedLayouts.Shipped`),
  first made from the automatic bento at 1920 by 1080 (`CuratedLayouts.From`) for the owner to edit.
- **[S-16741]** **Columns of blocks.** A layout is columns left to right, each a fixed width in whole blocks (cells of the
  display's grid, [S-17160]); no column stretches to fill the view (shares, until 2026-11-23, did).
- **[S-16742]** **Sections and widgets.** A column is sections top down, each with a title or none (a titled one has its
  heading over it, BodyStrong, `G.Heading` in rows; none, no heading), one cell apart; a section is widgets in reading order,
  each a pick (`clock`, `quickToggle/wifi`: a kind or its preset, [S-16685]), a style by its name, a config fragment over its
  default (all optional but the pick) and its card's size in whole cells (about 10 DIPs on every display). Its title over each
  card ([S-16721]) where the layout says `titles` (no shipped tab does: a card says its own name, or its section's heading does, [S-23983]).
- **[S-16743]** **Each at its place** (since 2026-11-24, [S-17220]; packed in reading order before): never wider than its column
  (made narrower), held to its sizing on the display (`GallerySizes.Curated`). A widget with no place goes where the packer put
  every widget: the highest free spot of its column that holds it, the left-most of those, one cell from every other
  (`CuratedBento.FirstFree`). Laid, a tab is tiles that know their slot (column, section, place) and its sections' areas.
- **[S-16744]** **Columns scroll, never shrink or stack**: on a narrower view the columns stay on their line at their widths
  and the well scrolls across ([S-17161]); the owner's "Columns shrink, then stack" of the first build was replaced 2026-11-23.
- **[S-16745]** **The editor** (Debug builds and the owner's own, [S-24000]; `WidgetGalleryView.Editor.cs` compiled under `GALLERY_EDITOR`
  alone: the Store's app has no trace of it): the head's pencil, "Edit gallery", turns it on for the tab shown (a search is emptied and
  greyed; a tab with no file begins as its automatic bento), "Done editing" off. On: each column its dashed
  outline and a band of tools (its width in blocks, Add section, Remove column, [S-17163]), its right edge a strip dragged to
  set its width in whole blocks; each section its heading line, titled or not: the title
  box (Enter or leaving it renames; empty, no heading), up, down, Add widget (a menu: Not placed yet, the widgets no tab places,
  then every tab's own pieces, each kind, preset and style) and Remove section; an empty section stands `EmptyRows` tall to drop
  into. A widget is picked as before; dragged it moves in the gallery (never placed on the desktop while editing) as on the
  desktop, inside its column ([S-17221]); the picked one has a corner grip, dragged to make its card whole cells wider and
  taller where it stands (no further right than its column, within its sizing, never onto another widget; the cards moved,
  never built again) and an x button; Add widget puts the new one at its section's first free spot;
  Delete removes the picked widgets. Ctrl+Z and Ctrl+Y step the session's edits (every tab's), the head's Undo and Redo too; the
  head says how many tabs are not saved; Save writes them. The session's layouts stand in for the build's files until the next
  build.
- **[S-24000]** **The owner's own build** (owner, 2026-12-26: "as a default here start themia in gallery edit mode"): `publish.ps1 -GalleryEditor` makes the
  Release build with the gallery's editor in it, writing into the checkout it was published from; started with `--autostart --edit-gallery`
  it goes into edit mode with the gallery open and being edited, on the main display. No other start does, nor one after a freeze ([S-23863]). The Store's package never has it.
- **[S-16746]** **The files** (`CuratedLayouts`): one a tab, `src/Themia.Core/Widgets/GalleryLayouts/<tab>.json` (the tab's id in
  camelCase), embedded in Core and read where a gallery opens; checked where read: a pick the build lacks, a preset or style its
  kind lacks dropped loudly (logged), a size outside 1..400 cells held to it, a column's width missing or outside 1..400 blocks
  made its widest widget's ([S-17162]); a file that is no layout logged and the tab laid automatically. Written as the editor
  saves (two spaces, LF, a line end last, nothing null written; `Write` round-trips `Read`), atomically (a temp file, then moved over), into the repo the
  Debug build was compiled from (its source path, `[CallerFilePath]`), for the owner to commit; with no source tree on the PC,
  nothing is written and the head says so. Section titles are the owner's words as written (not translated).
- **[S-16747]** **The lasso draws as the desktop's** (owner, 2026-11-23: *"the lasso does not show up properly currently in the
  widget gallery"*): it was a rectangle clipped by the well's box given in the surface's coordinates but applied in its own, so
  only the part of it past the well's offset from its own corner showed (mostly nothing). Now it is the SDK's one band look
  (`SelectionChrome.PaintBand`) over the cards, its box cut to the well's (never over the head or the rim, scrolled or not), and
  it picks the cards it touches there. `--check gallery` draws a lasso over two cards (`<out>.lasso.png`): both picked, its
  rectangle inside the well.

Fixed column widths (owner, 2026-11-23: *"the columns right now stretch to fil the space in the widget gallery, the columns
should not stretch, they should have a fixed block width. between columns there should be a two block space. i should be
able to set the width of a column in blocks exactly."*). Owning files as above; tests `CuratedBentoTests.S17160_`..`S17163_`
(and the `S16745_`/`S16746_` ones), `WidgetGalleryPlacementTests.S16743_`.

- **[S-17160]** **A column is its blocks wide.** Each column of a curated tab is exactly its stored width in whole blocks
  (`CuratedColumn.Width`, `"width": 26` in its file; a block is a cell of the display's grid, about 10 DIPs on every display),
  at every display and view: nothing stretches it to fill the well. The columns stand on one line from the view's left (the
  well's own inset, as before), `CuratedBento.ColumnGap` (two blocks) apart; the room left over at the right stays empty. A
  widget wider than its column is held to it (made narrower, [S-16743]).
- **[S-17161]** **Wider than the well, it scrolls both ways** (owner, 2026-11-23: *"when the columns cant fit onto one screen
  anymore scrolling in both directions should be possible. dont scale or stretch anything for it."*): the columns never
  stack, narrow or scale for the view; the sheet is as wide as its columns and their gaps (`GallerySheet.Cols`) and, wider
  than the view, the well scrolls across by whole cells as it scrolls down (`ScrollAcross`, `MostScrollAcross`): a horizontal
  scroll bar at the well's foot while it does, the wheel tilted or with Shift (or the plain wheel where the sheet only scrolls
  across) a step a notch, the arrows' pick brought into sight both ways as little as it takes (`WidgetGallery.RevealAcross`).
  A search's bento and a tab laid automatically are as wide as the view and never scroll across. `--check gallery` scrolls
  every tab wider than its view across to its end (whole cells, nothing narrowed).
- **[S-17162]** **The files hold widths.** A column is written `"width"` (whole blocks) before its `"sections"`;
  checked where read, a width missing or outside 1..400 is made its widest widget's stored width (`CuratedBento.NewColumn`,
  20, where it has none), logged. The shipped tabs were converted once from their shares: each column the whole cells it had at
  1920 by 1080 (a view of 147) less its part of the wider gaps, its widgets that filled it made as wide as it, so every tab
  still stands on one line at 1920 by 1080.
- **[S-17163]** **The editor sets a width exactly.** Each column's band of tools starts with its width: a minus, the number of
  blocks (a box: typed, Enter or leaving it sets it) and a plus (`CuratedEdits.Width`, 1..400); its right edge is a strip two
  blocks wide dragged to make it whole blocks wider or narrower, live, the width in blocks shown by the pointer as it goes; the
  columns right of it move, none narrows; one undo step a drag. Add column adds one `NewColumn` blocks wide.
- **[S-23980]** **A tab is sections, and a card is its widget as it is** (owner, 2026-12-25: *"the gallery should show every individual widget and also every
  layout of it. right now the widgets in the gallery are not layouted nicely in it. every widget has a header almost. this should not
  be. you should try to nicely pack and display the widgets"*; of three arrangements drawn in the current files he chose *"1,
  Sections"*; 2026-12-26: *"well you can obviously still show the headers of the widgets themselves. what was not that good before was just
  that there was an additional header over almost every widget as well which i did not like."*). All of a widget's layouts (styles, presets, a chart's
  looks) stand together, and what belongs together stands side by side.
- **[S-23983]** **No second title.** A card shows its widget as it is by default, its own title bar with it: no file hides, moves or renames one
  (no `head` in a card's `config`), and a widget taken from the gallery lands as it was shown ([S-14916]). Over the cards stands nothing more: the tab has no name
  over each (`"titles": false`), and a section has a title only where its cards do not say their own name (the clocks, the dates, the icons, the
  owner's groups in Quick settings), never one that repeats a word right under it. A section whose cards name themselves, in their title bar or
  beside their one reading (*CPU speed 3.41 GHz*), has none: its place says that it is one.
- **[S-23984]** **Packed.** One cell between two cards, no hole in a section, every column ending on one row, nothing wider than the view
  at 1920 by 1080 (down it scrolls); a card is as large as suits what it shows, a list its title bar and whole rows ([S-20450]). The
  one-reading kinds of a subject stand small and together under the widget they belong to. Quick settings is the owner's own
  arrangement, a row of columns by look with the small buttons under them: it alone is not held to even feet, full sections and a widget's layouts side by side. Tests
  `GallerySectionsTests.S23980_`, `S23983_`, `S23984_`.
- **[S-23985]** **Once each** (owner, 2026-12-26: *"dont show the same layout of the same widget duplicate"*). A layout of a widget stands in one
  card; another size, glyph or graph type is no other layout (the stock and the exchange rate stand once, with their candles). Quick settings'
  small buttons, an icon alone, are the owner's own. Two kinds whose cards read the same count as one: the UV index, Sunrise and Sunset stand
  with the air and the sun, not again with the weather. Test `S23985_`.
- **[S-23981]** **A curated card is what its config says**: held to the sizing of its own config (`GallerySizes.Curated`; a hidden title bar
  asks no room), and its sample stands from the first frame on. A one-reading card asked its feeds again with its first box
  (`MetricView.ApplySize`), which dropped the sample already shown; its reach is one from the start now ([S-21971]). The Icon widget's
  sample is the icon its config picked. Test `GallerySectionsTests.S23981_`; `--check gallery` reads every reading of the Weather tab.
- **[S-23982]** **No widget is forgotten**: every kind of the build stands in a tab, every preset of it, in every style it has; a new one fails the
  test until its tab's file has it. Left out, named in the test with why: the desktop icon (the icon gallery's, [S-23460]). Test
  `GallerySectionsTests.S23982_`.
- **[S-17164]** **The icons' room reaches the foot** (owner, 2026-11-23): the page's icons' area is at least as tall as the well leaves under its
  search box (`IconPageView.FillHeight`, set by the gallery to the well's height).
- **[S-17227]** **Add icon's well looks as Add widget's does** (owner, 2026-11-24): the page hosted there draws no grid of its own and its icons' area
  has no padding of its own, so its icons stand on the same cell lines (`IconPageView`, the one place it is shown).
- **[S-17650]** **No grid in the gallery** (owner, 2026-12-08: *"for the gallery preview you should not actually show the
  desktop grid inside the gallery preview"*): the well draws the wallpaper and the cards alone, on every tab, a search and
  Add icon's; the cards still stand on the display's cells. The layout editor (Debug, [S-16745]) shows the grid while it is
  on, to place by.
- **[S-17165]** **Quick settings, 2026-11-23**: the switch rows are one line now, 5 blocks tall (were 6); Brightness has its
  own section there under the switches (owner: *"brightness slider should be moved to the quick settings and should have a
  row design"*), a wide, one-row box (24 by 5 blocks, held to its kind's sizing), no longer on Devices.

Free placement and groups (owner, 2026-11-24: *"actually in the gallery edit mode i should be able to rearrange the
widgets like i am on the desktop, just in the column that it is placed though. volume slider should go into the quick
settings too. also allow me to create "groups" by connecting the widgets in the editor together without space"*).
Owning files as above, `CuratedBento.Places`, `FirstFree`, `Groups`, `Clashes`, `Landing`; `CuratedEdits.MoveWidget`;
tests `CuratedBentoTests.S17220_`..`S17223_`, `S16746_`, `WidgetGalleryPlacementTests.S16743_`.

- **[S-17220]** **Every widget has its place.** A curated widget is stored with its card's place, `"x"` and `"y"` in whole
  cells before its `"w"` and `"h"`: `x` from its column's left edge, `y` from its section's room (the row under the section's
  heading, and, where the tab has titles, a title's rows under that: a card at 0 has its title over it inside the section).
  The gallery draws every card exactly there, in the owner's editor and for every user: nothing packs them. A place past the
  column's right edge is held to it (the card moved left as far as it takes). A section is as tall as its widgets reach;
  sections stand down their column one cell apart as before.
- **[S-17221]** **Moved as on the desktop, in its column.** In the editor a widget pressed and dragged follows the pointer;
  where it would land, snapped to whole cells, is lit by the desktop's local grid (`LocalGridOverlay`, [S-11874]); held inside
  its column (any row, never another column) and never above its section's room; let go, it lands there, in whichever
  section of the column holds the row its card's top is on (`CuratedBento.Landing`: else the last section above it), one undo
  step (Ctrl+Z, Ctrl+Y). The sections stay the owner's titled blocks: the editor moves widgets, never section titles.
- **[S-17222]** **Never onto another.** A drop or a resize that would put a card on another card, or a title (over a card
  alone or over a group) on a card or another title, or a card above its section's room, is refused (`CuratedBento.Clashes`):
  the target is drawn in the critical role while it is, and let go there the widget goes back (a resize keeps the last clear
  size). Nothing is pushed: the desktop's own move pushes nothing either ([S-11959] retired). Where a file is read a place
  that is missing or on another widget is repaired loudly, the widget moved to its section's first free spot (logged); one
  past its column moved left into it.
- **[S-17223]** **Touching widgets are a group** (`CuratedBento.Groups`): cards whose cells meet side to side (an edge on an
  edge, across each other by a cell; a corner alone is no meeting) are one group with everything they touch; a cell between
  keeps them apart. A group is drawn joined, as touching cards on the desktop ([S-2240], `CardJoins`: one outline, square inner
  corners at the seams), stands under one small title across it, its first widget's (the top-most, then left-most card: the
  owner names a group by which widget he puts first), and acts as one piece in the gallery: a press or click on any of it
  picks all of it, and dragged out it is the one placement session with all its widgets (`PlacementPayload.ForGallery`),
  laid as one block at the cells they stood on, selected when it lands ([S-2471], [S-2475]). While editing, each widget of it is
  picked and moved alone (that is how a group is made and parted).
- **[S-17224]** **The files converted once.** The shipped tabs were given their places on 2026-11-24 by the Debug command
  `Themia.exe --render gallery-positions <tab.json> ..` (`CuratedLayouts.Positioned`): each widget the place the packer gave it
  on a 1920 by 1080 display and its size as drawn there, so every tab looks as before. Run again over a file whose widgets
  have places it writes it unchanged; over one saved without places it converts it the same way. No load-time reader of the
  old shape exists: a file without places is repaired loudly where read ([S-17222]).
- **[S-17226]** **Volume in Quick settings** (owner, 2026-11-24: *"volume slider should go into the quick settings too"*): the
  Volume widget has its own section there, "Volume", under Brightness's, a wide box (its natural 300 × 60), drawn
  as Brightness's item so the two read as a pair ([S-22840]); no longer on Media. The Mixer stays on Media.

System, Devices and Quick settings in sections (owner, 2026-12-25: *"the gallery should show every individual widget and also
every layout of it. right now the widgets in the gallery are not layouted nicely in it. every widget has a header almost. this
should not be. you should try to nicely pack and display the widgets"*; of three arrangements shown: *"1, Sections"*; 2026-12-26: *"you
can obviously still show the headers of the widgets themselves"*, no additional one over them, [S-23983]). Only the
layout files (`GalleryLayouts/system.json`, `devices.json`, `quickSettings.json`); tests `AddMenuTests.S17430_S23990_`.

- **[S-23990]** **System is a table of readings.** Every style of a widget is a card of its own, one cell apart and never touching
  (touching cards are one group, [S-17223]), each with its own title bar (its name and its value); no card or section has a title over
  it, since every card of the tab says its own name. The ten readings come first, the bar chart, the gauge and the progress bar at the
  same places in all of them, two readings beside each other, and all of them fit the view at 1920 by 1080; then the network adapters
  and top processes beside screen time and its apps. Two columns (72 and 73 blocks) with even feet, as wide as that view.
- **[S-23991]** **Devices & power** the same way, without a title over a card: the Bluetooth devices, the batteries and this PC's
  battery in the first column, the drives, USB sticks and network drives in the second, each list's eight styles over the one device's
  (or drive's) three; the three kinds of drives stand alike. A list's card holds its title bar and whole rows, high enough that it draws
  its list and not its one line.
- **[S-23994]** **No two styles look the same.** The row of icons and the grid of icons draw the same cells, so each stands in a card of
  its own shape: the row wide and one cell high, the grid narrow and tall, its icons under each other (one column for two
  drives, two for the devices).
- **[S-23992]** **The one-fact widgets are on view**, at the end of their tab by family (CPU, memory, GPU, network and ping facts on
  System; battery and drive facts on Devices): one-line cards 3 blocks tall, no title over them, their place alone groups them. A
  battery's health and a drive's used and free space show their three styles there, laid as the other readings are.
- **[S-23993]** **Quick settings stays as the owner arranged it**, his titles over the groups that need one; only Brightness and Volume
  have none, which their own title bars say.

Needs a live pass: the real drag with the mouse (the cards under the pointer from the press, the ghost on other displays and
the release landing there, mixed DPI, a top or side taskbar), the wheel and the keys, a screen reader on the tabs, the
search box and the words' card, the fades at 60 Hz, the real wallpaper in the well (a slideshow, Span, mixed DPI), the hint
and tabs on a real 1024 by 768 or 150 % screen, typing in the search on a slow PC, and the gallery's cost with many live
cards on a slow PC.

## The edit bar's settings menu (SETTINGS-MENU)

These sections are the edit bar's General, Accounts and Appearance pages (EDITBAR-PAGES, [S-2300]); "⚙ › X" below names
the section X of its page. Owning files: Core `Settings/SettingsMenu.cs` (the lines' vocabulary, the first level) and
one builder per section (`SettingsMenu.General.cs`, `.Appearance.cs`, `.Motion.cs`, `.Accounts.cs`, `.Language.cs`,
`.Online.cs`, `.Pro.cs`, `.Backup.cs`, `.About.cs`), `Settings/SettingsPages.cs` (the pages); App `Shell/Pages/` (the
pages drawn, [S-2302]), `Shell/DesktopWindow.BarMenus.cs` (opening, closing and placing every flyout, one mechanism),
`Shell/DesktopWindow.SettingsMenu.cs`, `Services/AppHost.SettingsMenu.cs`. Tests `SettingsMenuTests`.

- **[S-3524]** The settings' sections are Core lines (`SettingsMenu.General`, `.Language`,
  `.Motion`, `.Backup`, `.Pro`, `.About`, `.Accounts`, `.Appearance`, over an
  `ISettingsMenuHost`: `SettingsToggle`, `SettingsChoice` of `SettingsRadio`s, `SettingsSlider`,
  `SettingsColour`, `SettingsFill`, `SettingsFont`, `SettingsSubmenu`, `SettingsCommand`, `SettingsNote`,
  `SettingsHeading`, `SettingsLink`, `SettingsReading`, `SettingsField`), each keyed by a path that is the
  same in every language (`appearance/cards/radius`); the pages group them ([S-2300], [S-2301]) and draw
  each line as the row of its kind ([S-2302]). A section with no lines is not there. There is no first
  level any more: `SettingsMenu.Root` is gone.
- **[S-3525]** **General**: the **Language** ([S-3536]), first ([S-24374]); **Start with Windows** ([S-933]; its glyph a speedometer, as Task Manager
  marks its Startup apps, never a power button; ticked while Windows will start Themia,
  read from Windows each time the menu opens and the stored value until then; a click asks Windows and
  the tick shows what it reached), with under it, as notes, what holds against it ([S-935]: switched
  off in Windows, a policy, a change that did not take, the raw error under that advice only);
  **Pause during full-screen apps**. Nothing of the desktop icons ([S-23643]). Pause during full-screen apps is game mode ([S-920]; "Paused now" at its end
  while it holds the widgets).
- **[S-3526]** **Appearance ›**, the look every widget shares ([S-3830]): **Style** ([S-3527]), the five settings of Make it yours
  ([S-24351]) and **More ›** ([S-24355]). Which of them are there: [S-20350]. There is no Widget scale ([S-3590]): snapping
  is the edit bar's ([S-3516]) and a scale a display's ([S-850]) or a widget's ([S-6531]); the gap
  is with the cards it parts. A card's own look (its Appearance foot, [S-3739]) overrides these per
  widget; its Default is this. Each line writes
  the field its page row wrote, in one change (one undo step), and the appearance engine applies it
  live ([S-822]); a slider stores once, on the release ([S-3731]); the option that holds changes nothing.
- **[S-3527]** **Style ›** lists the presets, the tick on the one the design matches, and Custom
  (greyed, with the tick) while it matches none ([S-834]). A preset picked over a look of the user's
  own asks first, in place in the Style card ([S-6483], [S-2351]: "Replace your custom look?", what it replaces and
  what stays under it, Replace and Cancel); only Replace writes it.
- **[S-3528]** **More › Font ›**: its level holds the font picker (`FontPicker`, [S-1723]:
  its search box over the presets and every installed family, each drawn in its own font, the chosen
  one ticked, [S-6440]..[S-6442]), then **Add fonts** ([S-6443]). The Font line's value is the chosen
  font's name ([S-6441]). A pick stores it, and the picker is drawn again with that one ticked.
- **[S-3529]** **Motion ›** ([S-1014]): Startup animation ›, Unlock animation ›, View change
  animation ›: **Style**, a choice of the ten,
  **Length** (the animation's, a slider from 0.1 to 5 s in tenths, written in seconds) and **Play it now**;
  first the switch **Animations** over all of it ([S-24264], on by default; off, the lines under it are greyed and say so), then
  the switch **Smooth graphs** ([S-6334], off by default): the one line for live values, which otherwise
  never move ([S-6330]; the old Smooth value changes switch is gone).
  A new style or length is stored and played on the desktop at once. Which of its lines are there: [S-20353].
- **[S-3531]** The menu follows the state: every change (its own, an undo, an import, another
  display's) is written into its rows in place, so the open level, a slider and the focus stay
  where they are; what Windows reports (start with Windows, the desktop icons, game mode holding the
  widgets) updates it the same way. A language switch writes its words in the new language and keeps
  what is open open: the lines' keys do not change. A change of its own that lays no card out again (a
  format, how often a source is asked, a view's colour, the view a new display shows) is written into its rows too: the pages'
  hosts draw the open page again after it (until 2026-11-20 a General switch stood as it was after a click,
  seen by `--check ui-bench`: no drawing).
- **[S-3534]** The ways in, each landing on its row (page and row, the row scrolled into view and lit for
  a moment): the General entry; the surface menu's Settings, View settings and Display settings
  ([S-1744]: the General, Views and Display pages on that display); starting Themia again by hand
  ([S-66]: the General page at its top on the main display); a widget's way to its accounts ([S-3558]:
  the Accounts page, or Add account while there is none), a widget's Manage accounts link ([S-3749]) and a
  refusal's See plans ([S-3573]: Licence). Nothing opens a settings window:
  there is none ([S-3585]). `DesktopWindow.RequestSettings(key)` opens the page that holds the row
  `key` at it (`SettingsPages.PathTo`), as clicks would; `OpenPage(page, path)` opens any page.
- **[S-3536]** **Language ›** ([S-1109]), on the General tab ([S-2315]), its value the language Themia speaks in
  its own words; its options **Windows (…)** first, naming the language Windows gives Themia
  ("Windows (Deutsch)"), then the forty, each in its own words in every language; a pick is
  stored and the whole app speaks it at once ([S-1110]), the menu staying open at the same level in
  the new language ([S-3531]). The regional formats stand on the widgets' pages ([S-24372]).
- **[S-3537]** The languages are a long choice: their level has the engine's filter under its head
  ([S-3742]), its hint "Find a language" (`SettingsChoice.Filter`): each letter typed keeps the
  options whose words or keywords (`SettingsRadio.Keywords`: a language's English name and code) hold
  it, whatever the case (`SettingsMenu.Matches`), "No results" when none does; Enter picks the first
  kept, Down moves to it; nothing goes out to be asked, so nothing waits. Tests `SettingsMenuTests`
  (`S3536_`, `S3537_`).

Needs a live pass: ⚙ on every display at mixed DPI and with a top taskbar (the menu under the
button, its one rectangle inside the work area, the view bar at the top); Windows' text size above
100 % (the rectangle growing with it); the keyboard (focus in it on open, a level in and out by the
arrows, Escape back one level then to ⚙, the mouse's back button, F6, Undo inside it); the slide
going in and back and with Windows' animations off; a press on a widget closing it and selecting
the widget; Start with Windows against Task Manager's switch and in the packaged build (the startup
task); the icon size followed while the desktop's own menu sets it; game mode's "Paused now"
on a second display; the font picker's search and the installed fonts; the colour dialog and the
eyedropper from a colour level; every Appearance line applying live; a language switch with a
level open.

## The edit bar's View and Display menus (BAR-MENUS)

Since 2026-11-12 View ▾ and Display ▾ are the Views and Display pages (EDITBAR-PAGES, [S-2300]); since\n2026-11-15 every view and every display is a card of its page ([S-2313], [S-2314]), Karpo's Layouts page's things.

The Views and Display pages, after Karpo's Display ▾ and Layouts menu (`karpo-app`, `docs/widgets.md` §336, §348).
Owning files: Core `Settings/ViewsMenu.cs`, `Settings/DisplayMenu.cs` (the lines, over `IViewsMenuHost` /
`IDisplayMenuHost`), `Settings/SettingsPages.cs` (the Views and Display pages); App `Shell/DesktopWindow.BarMenus.cs`
(the one mechanism every flyout opens, closes and is placed by), `Shell/DesktopWindow.ViewsMenu.cs`,
`Shell/DesktopWindow.DisplayMenu.cs`, `Shell/Pages/`, `Shell/Pages/Inputs/IconPicker.cs`. Tests `ViewsMenuTests`,
`DisplayMenuTests`.

- **[S-3544]** A display's **view bar** ([S-906]), in that display's card: the switch **View bar**, and while it is on a step in
  under it ([S-20332]) **Type** (its style: Inline, Select, Dots, Previous and next, One button, [S-5400], [S-13400]), **Labels**
  (Icon and text, Icon only, Text only, [S-5405]), **Position** (the eight anchors), **Size** (Medium, Large, Extra large) and
  **Views on the bar** (`ViewBarRules.Offer`): **All views** (on while the bar offers every
  view; switched off it keeps only the view that display shows, `ViewBarRules.SetAllVisible`), then a switch per view
  with its icon in its colour ([S-908]: the last one stays on; every switch is read back from what was stored). Each
  writes that display's `ViewBarSettings` in one change; the option that holds changes nothing ([S-3718]).
- **[S-3545]** What every display shares, under **All displays**: **New displays show** ([S-847]): The last view
  shown, or a view (each with its mark), stored with no relayout; not shown while there is one view ([S-20333]). Whether Themia is on a display is that display's
  card's **Show Themia here** ([S-845]), every connected display listed, switched off or not, so a display switched
  off (no surface, no bar) is switched back on from another's page; the last display on is greyed with "Themia has to
  stay on at least one display". Switching the page's own display off puts its flyout away first and runs
  once the click has finished: the surface the click came from closes.
- **[S-3546]** The ways in: the Display and Views entries, the surface menu ([S-1744]), and a view
  chip's **View settings** ([S-1708]: that view shown here, then the Views page open on this display).

Needs a live pass: View ▾ and Display ▾ on every display at mixed DPI and with a top taskbar; a
click on a view showing it and opening its level; dragging a view's row ([S-3747]: the list holds the
pointer, the release drops it) and Ctrl+Up / Down in the menu; the icon picker's search typed into
on the desktop surface; Rename's field and Delete's question on their levels; New view past the free limit (the notice); a view chip's View settings; Show Themia on with a
second display, switching this one off from its own menu and back on from the other's; a display
plugged in while Display ▾ is open; a long list of views scrolling under the bar.

## One setting, one level (OWNERSHIP)

After Karpo's rule (`karpo-app`, `docs/widgets.md` §351, `OptionLinks.cs`; user request 2026-10-26:
"global settings are linked to and not repeated in the widget menus, so that it is clear when i am
editing a global setting vs local widget setting; settings should generally not be repeated").
Owning files: SDK `Modules/SettingLink.cs`, `WidgetMenuLines.Link`; Core `Settings/SettingsPages.cs`;
tests `WidgetMenuLinesTests` (`S3749_`), Core `SettingsMenuTests.Ownership.cs` and Modules
`SettingOwnershipTests` (`S3592_`).

- **[S-3590]** Every setting is at **one level** — a widget's (the selection's page, [S-2340]), a
  view's (View ▾), a display's (Display ▾) or Themia's as a whole (⚙) — and that level's menu alone
  sets it. A lower level that follows something a higher one owns **just follows it**: no copy and no
  link row to it (owner, 2026-11-16: "links to temperature unit and update interval should not be shown in the
  settings menu … actually all links"; the link rows of [S-3749] that named a followed setting are gone): no widget
  stores its own clock format, start of week, temperature unit or accounts, and none keeps an update interval of its own. **One exception**, and it is marked: a
  setting stored once for every widget it concerns, which no page of the bar holds, stands on each of those
  widgets' pages and says whom it is for: how often a source is asked ([S-20660]), screen time's hidden apps ([S-20661]) and the
  regional formats ([S-24372]; owner, 2026-12-26, WR-235: "move them into the individual widgets that use the setting and mark them as
  global, like the refresh settings"). It is still one stored value. Nor is one thing set twice at one level: the header's title is the
  Header row's Title alone ([S-3704]; the weather's Location name switch, [S-2849], and the sky's
  Place name line, [S-3101], set it a second time and are gone). A card's own look (the Appearance
  foot, [S-3739]) is a level of its own over the look every widget shares (⚙ › Appearance): its
  Default is that look, so it is an override, not a copy. A group's For all of them ([S-11751]) is no
  level either: its row is the widgets' own setting (the very line a member's page has, [S-11753]) set on
  several widgets at once, and each widget's page keeps it.
- **[S-3591]** Who sets what, after the audit of every bar menu and every widget's menu (2026-10-26): ⚙ (Themia as a
  whole): start with Windows, pausing in full screen, the look every widget shares, the accounts, the language, the licence, the settings file. Display ▾ (one
  display): the view it shows, its widget scale, its view bar; and what every display shares (new displays, where
  Themia is on). View ▾ (one view): its name, icon, colour, order. The edit bar: snap. A widget's page: how often its
  source is asked, for every widget of that source ([S-20660]); the regional formats it writes, for every widget ([S-24372]); and what is its own (its place, its zone, its feeds,
  its look's options, its card's own look). A widget just follows what a higher level sets, with no link to it
  ([S-3749]): a note's own font size composes with the text
  size ([S-1349]). Left as they are, each the one place it is set: the screen-time hidden apps (one store, set from any
  screen-time widget's menu, marked for all of them, [S-20661]); a clipboard widget's Entries kept (its own, the
  history keeping the most any widget asks); a quote's change cadence and a video stream's refresh (their own, no ⚙
  row).
- **[S-3592]** The guard (Karpo's `NoSettingIsSetAtTwoLevels`): Core runs every setting line of ⚙,
  Display ▾ and View ▾ and the bar's Snap one at a time on a state of its own and reads what each
  wrote off the state file's shape: no field is written from two levels (a view's name, on its Name
  row and its row of Manage views, is View ▾'s twice by design), every field of the look and the
  behaviour has its level (`refresh` and `region` alone are written by none of them: their level is the widgets' pages, [S-20660], [S-24373]), no two menus call a setting by the same words, and snap is the bar's
  alone. Modules builds every widget's menu: no line sets something under the words of a setting the
  bar's menus or the card's own rows set, and no widget's line links to one either: its only link rows lead to
  an account ([S-3749]) (a focus session's Length is its own),
  and no widget's config has a field of a type only a higher level holds (a temperature scale, a
  clock, a week start, a cadence, a theme, a language). No shared setting's contract ([S-11750]) reads
  such a type, each is held by a widget's config (`S3592_a_shared_setting_is_the_widgets_own…`). A line stored once for all
  is marked so, no other is ([S-20661]), and none of them is on a page of the bar as well.
- **[S-3593]** Edit mode's menus live only while edit mode does (user request 2026-10-26: "release
  the edit-mode menus when edit mode ends"). The bar's buttons and its add menu are built as edit
  mode starts (`EditBar.Fill`), a page's flyout as it opens (`OpenPage`, `OpenSelectionPage`) and
  dropped as it closes; when edit mode ends the open flyout goes, the widget's lines with it, and the
  bar's buttons and add menu with them (`EditBar.Release`);
  only the surface's layers and the bar's empty frame stay. Each is built again as it is next
  needed. Measured (`--check switch 1 <out.txt> --edit-menus`, Debug, the ordinary view): every bar
  menu opened 150.9 MB private, after Done 136.9 MB (14 MB given back; the native heaps 59 → 45 MB);
  a first open of Display ▾ 31 ms, View ▾ 14 ms, ⚙ 59 ms, and ⚙ again after Done 19 ms.

## The edit bar's Accounts (SETTINGS-ACCOUNTS)

The settings window's Accounts page moved into ⚙ (user request 2026-10-25, step 3 of the move of
[S-3520]), after Karpo's ⚙ › Accounts (`karpo-app`, `docs/widgets.md` §338). Owning files: Core
`Settings/SettingsMenu.Accounts.cs` (the lines), `Settings/AccountsMenu.cs` (`IAccountsMenuHost`,
`AccountsMenuState`, `AccountStatus`), `Settings/AccountForm.cs` (the forms as drafts),
`Accounts/AccountRules.ImapServerProblem`; App `Services/Accounts/AccountsMenuHost.cs` (the flows over
the account service), `Shell/Pages/Inputs/TextField.cs` (the fields, the masked one, notes written in
place), `Shell/DesktopWindow.SettingsMenu.cs` (`RequestAccounts`); an account's categories: SDK
`Accounts/AccountCategories.cs`, `Accounts/AccountInfo.cs`. Tests `SettingsMenuTests` (`S355x_`, `S3561_`, `S3563_`),
`AccountFormTests`, `AccountCategoriesTests` (`S3563_`..`S3565_`).

- **[S-3550]** **Accounts** (the page, laid out as Karpo's since 2026-11-15, [S-2312]): what the Accounts page said
  first (why the accounts file could not be used, in the critical colour), then under **Your accounts** every
  account's card ("No accounts yet" while there are none; its name, its provider's glyph, or the warning glyph and
  **Sign in again** at its end while it needs a sign-in, [S-3552]), then under **Add an account** its ways ([S-3553]). The line itself says Sign in again while any account needs
  it. Without an account service (a failed start) it says accounts are not available. The lines
  are Core's (`SettingsMenu.Accounts` over an `IAccountsMenuHost`), keyed by the accounts' ids
  (`accounts/account:<id>`), so a rename or a language switch keeps what is open open.
- **[S-3551]** An account's card ([S-3821]'s group, moved; [S-2312]): its address and provider under its name; opened, its
  **Nickname** first, then a
  **switch** per category its provider offers ([S-3563]), in the order mail, calendar, contacts, tasks
  (`SyncStats.Summarize`): its name and under it, while on, its count and how it synced ("1,240 messages · in 3 folders ·
  synced 5 min. ago · 2 changes waiting to sync", or "Nothing stored on this PC yet"); **Nickname**, its value the
  nickname, a line of text typed in its box in its row ([S-2302]) with the one there and the account's own
  name as the hint, an empty field clearing it (`AccountService.RenameAsync`); and **Remove**, its head's icon button with the bin
  (owner, 2026-12-31: "sign out should be shown as 'Remove' with a delete icon"),
  asked first as a destructive question in place in its card ([S-2351]: "Remove Alex Wilber?", what
  goes and that nothing changes at the provider, Remove and Cancel). What a rename or a sign-out
  could not do stands under its line in the critical colour. An account has no colours.
- **[S-24880]** **When an account synced** (owner, 2026-12-31: "there should be a last synced row in the expand panel and a sync now button. it should
  also show how often it syncs the account"): opened, after its Nickname, the row **Last synced** says the latest sync of what is switched on and the
  cadence of its fastest part ("5 min. ago · Every 5 minutes"; the widgets' Refresh line sets it, [S-3782]), **Sync now** at its end asks everything of
  it a widget shows. While a run is out it says "Syncing…" and the button is greyed. Only what a widget shows is synced ([S-2608]): with none
  the row says "Not synced: no widget shows it". What went wrong stands under it in the critical colour. Tests `SettingsMenuTests.S24880_`,
  `SyncEngineTests.S24880_`.
- **[S-3552]** An account that needs signing in again ([S-3822], moved) says why under its address
  (in the critical colour), then **Sign in again**: for a provider with a sign-in of its own the
  sign-in that added it (the browser), which replaces its sign-in in place, how it goes under
  the line; for a mail, calendar or contacts server **Sign in again ›**, that server's form ([S-3554]).
- **[S-3553]** **Add an account** ([S-2312]): every offered provider ([S-3562]) with a sign-in of its own in its
  place ([S-9910]), then the password servers' forms, each
  a row or a card ([S-20337]): **Microsoft**, **Mail server (IMAP)**, **Calendar server (CalDAV)**, **Contacts server (CardDAV)**. A provider's
  **Add** starts its sign-in ([S-1783]); while it waits **Cancel** stands in its place, and under the row what it is
  doing with a ring ("Opening the browser…", "Waiting for the browser. Finish signing in there."); once back,
  who it signed in ("Signed in to Microsoft as …") or why it did not, in the critical colour. A
  provider this build cannot sign in to ([S-536]) is greyed and says why. The browser opens only from a click; nothing is signed in from a widget.
- **[S-3562]** A provider may be **held back** (`IProviderModule.Offered` false; `ProviderCatalog.Offered`
  is the rest): Add account has no line of it and a widget's Set up does not count what it feeds as
  something an account could bring ([S-1862]); nothing else knows. Its accounts already in
  `accounts.json` are untouched: they load, sync, are listed under ⚙ › Accounts with their numbers,
  sign in again the way they were added ([S-3552]) and sign out, so no data is dropped and a widget
  reading one keeps showing it. **Google is held back** while Google has not verified the OAuth app
  for its restricted Gmail scope (docs/GOOGLE-VERIFICATION.md); its sign-in, sync and tests stay, and
  offering it again is deleting `GoogleProvider.Offered` (`src/Themia.Core/Accounts/HostProviders.cs`)
  and naming Google again where the texts stopped: the Contacts and Tasks descriptions, the Tasks
  menu's no-account note and the Tasks and Calendar picker keywords.
  Gmail itself can still be added as a mail server with an app password ([S-522]).
- **[S-3563]** **An account's categories** (WR-106, owner 2026-12-17: "for every account you should be able to switch
  off the sync of individual categories like mail calendar contacts or tasks for example."): an account's card has a
  switch per category its provider offers (`AccountCategories.Of`: mail, calendar, contacts, tasks, those its provider
  feeds; a kit service's own feature is no category), every one on for a new account. Switched off, the switch says
  "Not synced. What is stored stays on this PC" under it. A flip is saved at once (`AccountService.SetCategoryAsync`); a save that fails says why under the switch in the
  critical colour. Signing in to the same account again keeps its switches.
- **[S-3564]** The switches are stored on the account in `accounts.json` as `syncOff`, the categories switched off by
  their feature ids (`"syncOff": ["mail", "tasks"]`); absent when every one is on, which is also what an absent value
  means. An entry that is no category of the account's provider (blank, unknown, one it does not offer) or a repeat
  is dropped and logged with the file's other repairs ([S-504]); the account and its other switches stay. Read
  forgiving case and surrounding space, as the provider's name is ([S-501]).
- **[S-3565]** A category switched off for an account is not that account's any more: what an account feeds is its
  provider's features less what is switched off (`AccountCategories.Synced`, the one rule, through
  `AccountInfo.Features`), and everything asks that: the account service's `WithFeature` (so `AccountsWith`, the office
  source's accounts and the mail and task services' account lists), the widgets' account pickers, what a click opens
  ([S-2005]) and the set-up rule (`WidgetSetup.SignedIn`: a widget whose category every account has switched off shows
  Set up, which goes to settings › Accounts, [S-1862]). So no sync of it runs for that account, no request of it goes
  out, its queued changes wait unsent and no widget shows that account's data of it (a widget that chose only that
  account shows none). What is stored of it on this PC stays on the shelf, neither shown nor synced, so switching it on
  again shows it at once and syncs from where it was, with its queued changes, without a restart (the services follow
  `AccountsChanged`). A sign-out still drops everything of the account ([S-2607]).
- **[S-3567]** A widget that names only accounts it can no longer read, one of them signed in with the widget's category
  switched off ([S-3563]), says that, never that the account is signed out: "This is switched off for the accounts this
  widget reads: Themia does not sync it for them." (`kit.categoryOff`, one sentence for every kind), with the same way
  to settings › Accounts its accounts-gone screen offers. Signed out still says signed out. The host contract tells the
  two apart (`IWidgetHost.AccountsSwitchedOff`, over the one rule `AccountCategories.SwitchedOff`: signed-in accounts
  whose provider offers the category with it switched off) and the one rule picks the sentence (`KitScreens.SwitchedOff`:
  only an accounts-gone screen, only when an account the widget names is among them); Email through its kit read
  (`KitRead.SwitchedOff` into `KitScreens.Decide`), Calendar, Meeting, Contacts and Contact over their office
  feed's screen, and Tasks over its account-gone screen (also when that account was the only task account). Tests
  `AccountCategoriesTests.S3567_`, `KitAccountWidgetTests.S3567_`.
- **[S-3554]** The forms, a draft each (`AccountForm`, one per kind, the same wherever it is opened
  from, kept while menus come and go), each a level of one-row rows as Karpo's (§338): every field a
  row with its box at the line's end ([S-2302]), every letter written
  into the form as it is typed (the port's number once it is entered): the mail server's **Email address**, **Password** (masked,
  [S-3556]; under it "Some providers want an app password here" where Themia knows no provider for
  the address), **Set the server myself** and, while it is on, **Server**, **Port** (993 until another is given,
  [S-20338]), **User name** ("Usually your address") and the note "IMAP over TLS", then **Nickname**
  ("Optional"); over them, what Themia found for the address ([S-522]: "Gmail: …" and its advice).
  Switched on, the server's fields start from what Themia knows for the address. A calendar or
  contacts server's: **User name** ("Often your email address"), **Password**, **Set the server
  myself** and **Server** with the page's words under it, **Nickname**. There is no security choice:
  Themia speaks IMAP over TLS only (the classic app never spoke STARTTLS, see "Not ported"). A field
  writes the form and never the state; nothing is saved until Add has proven the account.
- **[S-3555]** **Test connection** and **Add**, under a divider: greyed while the form lacks
  something, what it lacks over them in the page's words ("Enter the email address and its
  password.", "Themia does not know the server for example.com. Set it yourself.", a host name, a port
  from 1 to 65535, the server's web address); the mail server's rule is the service's
  (`AccountRules.ImapServerProblem`, one check). A try greys every line of the form, "Checking…" with
  a ring under the line tried; once back, how it went stands under that line: "Connected to
  imap.example.com." (a test, nothing kept: `AccountService.TestImapAsync`, `TestDavAsync`), the
  server's refusal in the critical colour, or the page's "Connected anna@example.com." (an add, through
  the page's `AddImapAsync` / `AddDavAsync`, which prove before they save, [S-528], [S-517]); the menu
  stays open and the new account is listed above. An add that worked empties the form and wipes its
  password; an edit takes the last outcome away. The form's rows keep their place while it is typed
  in and tried, so the field being typed in keeps the keyboard.
- **[S-3556]** The masked field (`SettingsField.Masked`): its row's value is ●●●●●●●● while the form
  holds a password, nothing otherwise; its level's field is Windows' `PasswordBox`: a bullet for each
  letter, no copy or cut (paste works), no reveal button, the IME off while it has the keyboard, and
  to UI Automation an edit named for its row that IsPassword and exposes no value. What it holds is
  never in a row (`Value` null, `HasValue` only), a tooltip, a render's name or the log ([S-983]); a
  field drawn again starts from what the form holds (`Fill`), and Escape gives the form back what it
  held as the field's level opened. The form keeps the password as characters it wipes
  (`AccountForm.WipePassword`): as the form's level closes (`Wipe`, going back from it or the menu
  closing), as an add succeeds, and as the menu closes; .NET's strings cannot be wiped, so the typed
  words pass through one on their way to the form and to the service, as they did on the page.
- **[S-3557]** Closing ⚙ (the last one open on any display) gives up every sign-in and try still
  out, as leaving the page did, and empties every form, its password wiped, every status gone
  (`AccountsMenuHost.Closed`, `AccountsMenuState.Close`).
- **[S-3558]** A widget's ways to its accounts open **⚙ › Accounts on its display**, entering edit
  mode: its menu's Manage accounts and Add an account ([S-3745], [S-7063]), its card's "Open Accounts
  settings" and its header's sign-in problem (`IWidgetHost.ShowAccounts`), and the Set up button of a
  widget that lacks only an account ([S-1862]), which opens it at Add account while there is no
  account (`DesktopWindow.RequestAccounts`). The widget's menu shares no add-account rows of its own:
  one place adds and mends accounts, and the SDK is unchanged but for its words. Nothing opens a
  window for an account.
- **[S-3559]** While ⚙ is open it follows the accounts and their numbers (`AccountsChanged`,
  `SyncHost.StatsChanged`) and every flow's progress, written into its lines in place ([S-3531]).
- **[S-3560]** Debug renders (`--render editbar`, [S-2328]): `page-<theme>-accounts`,
  `-accounts-account`, `-account-again`, `-add`, `-signin`, `-imap`, `-imap-filled`, `-imap-testing`, `-imap-failed`, `-caldav`, over a stand-in host with three made-up
  accounts and their numbers; no sign-in, server or account file is reached, and the password drawn
  is made up for the picture.
- **[S-3561]** The vocabulary of [S-3524] grows what forms need, for every menu: `SettingsReading`
  (words and a value, nothing to do), `SettingsField` (a row with its box at the line's end, [S-2302], each letter
  handed on as it is typed; `Numeric`, `Masked`), a
  note's `Critical` (the critical colour) and `Busy` (a ring), a note without words taking no room,
  and a `SettingsAsk` that may be given empty and says its value. The engine writes notes, the
  reason under a field and whether a row is greyed in place (a danger row aside), so a level is not
  drawn again while it is typed in; one drawn again gives the keyboard back to the field that had it.

Needs a live pass: a real Microsoft and Google sign-in from Add account (the browser, its return,
the new account listed), Cancel while it waits; Test connection and Add against a real IMAP server
(an app password) and a CalDAV / CardDAV server; Sign in again for an account whose sign-in
expired; Remove; a rename; Narrator on the password field ("password", nothing read out of it), the
IME off in it, copy and cut doing nothing, the password wiped as the form's level is left; typing in
every field without the keyboard leaving it; a
widget's Manage accounts, "Open Accounts settings" and Set up opening ⚙ › Accounts on that display
from outside edit mode; two displays with ⚙ open.

## The edit bar's Licence, Data and About (SETTINGS-ABOUT)

The settings window's last pages, License and About, moved into ⚙ (user request 2026-10-25, step 4
of the move of [S-3520]), after Karpo's ⚙ › Karpo Pro, Back up and reset and About Karpo
(`karpo-app`, `docs/widgets.md` §339). Owning files: Core `Settings/SettingsMenu.Pro.cs`
(`ILicenceMenuHost`, the licence's lines), `Settings/SettingsMenu.Backup.cs` (`IBackupMenuHost`,
the settings file's lines, `ImportQuestion`), `Settings/SettingsMenu.About.cs` (`IAboutMenuHost`,
`MenuPicture`, About's lines and Uninstall Themia), `Settings/SettingsOutcomes.cs` (what stands
under a line); App `Services/Licensing/LicenceMenu.cs`, `Services/SettingsBackup.cs`,
`Services/Uninstaller.cs`, `Services/AppHost.SettingsMenu.cs`, `Shell/DesktopWindow.SettingsMenu.cs`
(`RequestSettings`, this display's window as the dialogs' owner), `Shell/Menu/MenuPictures.cs`,
`Shell/Gallery/EditBarRender.About.cs`. Tests `SettingsMenuTests` (`S357x_`, `S358x_`).

- **[S-3570]** **Licence** ([S-23620]), a tab of the General page ([S-20310]): what this
  copy is and why, for every basis the Store's build can have ([S-1064]: Checking, Themia Free (named in the user's language), Themia Pro,
  the offline grace with its date, the Store unreachable), as a reading with its glyph (the
  certificate on the free tier, Themia's mark otherwise) and a note with the why (`LicenseText`).
  Then what it holds, as gauges ([S-3571], [S-23621]); then,
  under a divider, the Store's lines ([S-3572]).
- **[S-23620]** **The tab is called "Licence"**, for everybody, Free or Pro (owner, 2026-12-25: "the Themia Pro tab (lets rename it into
  licence)"). The product keeps its name, Themia Pro: the status row, Upgrade's row, the Store's words. Tests `SettingsMenuTests.S23620_`.
- **[S-23621]** **With Pro the gauges stay, of no limit** (owner, 2026-12-25: "it should still show the gauges but with unlimited widgets, (the
  gauge contents should be animated as a rainbow or something)"): the two gauges of [S-3571] in the same place, each its count and
  "Unlimited" ("12 · Unlimited"), full, its fill a rainbow of seven soft hues of one lightness (`ShellColours.Rainbow`, the same in both
  themes) that passes along it once in 14 s without a seam (`SettingsGauge.Unlimited`, `UsageGauges`). It moves only while the tab stands
  open; with Windows' animation effects off, and in a render, it stands still. Tests `SettingsMenuTests.S23621_`.
- **[S-23622]** **The thank-you** (owner, 2026-12-25: "there should be a thank you note"): under "Themia Pro", over the gauges: "Thank you for
  supporting Themia. You help us keep making it better." In the offline grace it follows what the grace says. Tests `S23622_`.
- **[S-23623]** **Confetti as the tab opens with Pro** (owner, 2026-12-25: "confetti as animation when clicking into it"): one burst over the
  flyout's panel (`ConfettiOverlay`, small rectangles in the rainbow's hues moved by the compositor), as a copy with Pro comes into sight on
  the page: the tab chosen, a link that lands there, or Pro turned on while the tab shows Free. The tab left and chosen again throws it
  again, the page drawn again does not (`ConfettiCue`). It takes no press, stays inside the panel, and goes as it ends or with the
  flyout. None with Windows' animation effects off. A development build's Licence (Pro) tab ([S-20670]) throws it too.
  `--render editbar --only general` poses moments of it (`-pro-confetti-<ms>`) and drives a real one: "confetti check PASS" or "FAIL".
- **[S-23624]** **The burst is a rule** (`Confetti`, Core): 84 pieces for a seed, half from below each lower corner, all thrown within 160 ms and
  gone after 2.2 s; each slows in the air, then sinks as it turns over, never past the panel's sides or its top, and fades in the last
  third. Tests `ConfettiTests`.
- **[S-20670]** **A tab for each licence in a development build** (owner, 2026-12-25: "for the themia pro / not pro preview in
  development create two tabs (Licence (Free), Licence (Pro)) so that i can see how the page itself looks like"; before, WR-166, both
  under each other on one): a build without a package ([S-1064]'s developer build, so also the published one he runs) has, in
  Licence's place, **Licence (Free)**, the lines of a copy the Store calls free, on sale, and **Licence (Pro)**, those of one that
  owns it (`SettingsMenu.ProStates`, the same lines as [S-3571], [S-3572] build), nothing added to either. Neither is this copy's own
  licence, which stays unrestricted: Upgrade and Restore purchases look as in the Store's build but ask nothing, and a press says
  "The Microsoft Store isn't asked in a development build." under its line. The usage is this copy's real one, which may be over the
  free limits. The packaged build has the one tab, Licence, with its real state.
- **[S-3571]** Under the words of Themia Free, in their card, what is used of the allowance as gauges side by side (owner,
  2026-12-25: "two gauges (side by side) that show the number or views and number of widgets"): **Views** "2 of 3" and **Widgets**
  "12 of 20" (every view's), in the language's numbers over the system widgets' gauge, drawn in the page's own colours; one that is
  full is in the caution colour (`SettingsGauges`, `UsageGauges`). With Pro they are of no limit ([S-23621]). The third is **Icons**, of no limit in either ([S-24774]).
- **[S-3572]** Where Pro is not had, **Upgrade** with the Store's price once it has said it
  ("Upgrade · CHF 19.00"; asked the first time ⚙ opens, again later while it has not answered), a button at the end of a
  row that says "Themia Pro", **Restore purchases** beside it before it (owner, 2026-12-31: "on the free page the restore purchases button should be
  merged with the upgrade section and shown besides the upgrade button"); greyed, the row saying "not on sale yet", while the add-on's id is the placeholder
  ([S-1067]). With Pro the Store confirmed there is neither: nothing is to be restored (owner, 2026-12-31: "does the licence pro really need the restore
  purchases button anymore?"); in the offline grace Restore purchases stands alone on a row that says "Microsoft Store", to ask again. Upgrade opens the Store's purchase
  dialog owned by the window of the display whose ⚙ it is (`IInitializeWithWindow` on that
  surface's handle: the settings window that owned it is gone); while the Store is asked both buttons
  are greyed and "Waiting for the Microsoft Store…" (or "Checking your licence…") stands under the
  line with a ring; then how it ended (`LicenseText.Purchase`, in the critical colour where it
  failed, with what helps under it, [S-24776]; Restore: [S-24777]). The menu stays open at that level throughout.
- **[S-3573]** A refusal that opened the menu (the free-limit notice's **See plans**, [S-1065]):
  edit mode, ⚙ open at Licence on the display the notice was clicked on, and on top, while the
  free limits apply, "Free limit reached" with the warning glyph and the refusal under it. It is
  said until the last settings menu closes, then never again.
- **[S-3575]** The settings file, in the General tab's **Data** section ([S-24374]): one row, **Settings**, with three buttons at its end (owner, 2026-12-31: "the three settings
  actions import export and reset should be combined into one row entry, no expand section"): **Import** ([S-495]..[S-498]), **Export** ([S-494]) and **Reset**
  ([S-892]), each as wide as its word and saying in its tooltip what it does; no line for the file itself (owner, 2026-12-25: "open config file should be
  removed"). Under its name what a file holds and what not ("Views, widgets and preferences, not accounts or notes.", owner, 2026-12-25: "for exporting
  settings it should mention what gets exported"). How each one went stands under the row.
- **[S-24269]** **Themia sends us nothing**: no request of its goes to a Lometics address (`NothingSentTests.S24269_` reads the source for
  one). The settings do not say it (owner, 2026-12-29: "dont show in the app settings"). The one page of ours it opens
  by itself is the goodbye survey, in the browser, after an uninstall ([S-1554]), so the Uninstall row says that under its words.
- **[S-3576]** Export and Import open Windows' Save and Open dialogs (`Microsoft.Windows.Storage.Pickers`,
  a window id) owned by the window of the display whose ⚙ it is. While one is up the three
  buttons are greyed. ⚙ stays open at the General tab, and how it went stands under
  the line: "Saved as <file>", "Settings imported. The ones you had are kept as <backup>", what was
  refused (in the critical colour); a cancelled dialog says nothing. What stands under the lines of
  Licence and Data is one for the app (`SettingsOutcomes`, every display's ⚙ says the
  same) and goes when the last settings menu closes, but what is still out, which says so again
  when ⚙ opens.
- **[S-3577]** An import's file, once read ([S-495]), is asked about in Windows' own dialog over the page's window before anything changes
  (owner, 2026-12-25: "when importing settings there should also be a systme modal that confirms first by telling them that the
  current configuration will be overwritten"; Import, and Cancel, the default): "Import these settings?", first that it replaces the
  current settings, then **What changes** (a line each, "Nothing: the settings are the same" when it holds what is there now), cut at
  six lines with "and N more", and nothing after it (owner, 2026-12-25: "in settings import it should not show the good to know"; where the
  current settings are kept is said once it is done, [S-3576]) (`SettingsMenu.ImportQuestion` over `SettingsTransfer.Compare`, the one preview). Only Import takes it
  ([S-497]). The file's lines stay greyed while it is asked.
- **[S-3578]** **Reset**, the last button of the settings' row,
  asks in Windows' own dialog over the page's window (owner, 2026-12-25: "reset all settings should be confirmed via system modal and not by
  having its own section"; `TaskDialog`, `SettingsMenu.ResetQuestion`: "Reset all settings?", what goes and where it is kept, Reset, and Cancel, the
  default); only Reset resets ([S-892]).
- **[S-3580]** The **About** tab of the General page ([S-20310]), as Karpo's About Karpo
  (`Karpo.Core/KarpoMenu.About.cs`, docs/widgets.md §579, §630, §638; owner, 2026-11-15: "the about themia
  section does not look like the karpo one"): **Themia**'s card, its mark, its name over one Caption line
  "Version x.y.z · .NET x · Windows App SDK y"; **Lometics GmbH**'s card, its mark, its name over the studio's
  line ([S-493]), its site a button "lometics.com" in its line ([S-2318]); then **What's new** ([S-24768]), **Rate Themia** ([S-24709]), **Support** (its button the mail address)
  and **Privacy policy** (its button Open), two cards of their own (owner, 2026-12-22, WR-131: "support and privacy policy
  should be their own two entries", [S-1072]). Last, closed ([S-24375]): **Data sources** ([S-23849]). Every link opens through the one launcher. Uninstall is the General
  tab's ([S-3582]); there is no Quit ([S-3532]).
- **[S-3581]** A line may show a picture instead of a glyph in its icon column (`SettingsLine.Picture`,
  `MenuPicture`: Themia's mark `Assets/themia-logo.png`, decoded at the column's size; Lometics' mark
  `Assets/lometics.svg`, rasterised), named for a screen reader; a command may say a value at its end.
- **[S-3582]** **Uninstall Themia**, the General tab's last row ([S-24374]), a card of its own: its words and one button
  **Uninstall…** ([S-20680]), which only asks ([S-20681]).
- **[S-20680]** **One row, one button** (owner, 2026-12-23, WR-163: "uninstall should not be an expand section. just one entry with a
  button you can click"; he had uninstalled Themia by accident that day). No card that opens, no switch, nothing asked on the page.
- **[S-20681]** **One question, Windows' own dialog** (WR-163: "then one final system modal if you are sure and thats it"; "it
  should probably just ask or you should have two uninstall buttons"): `TaskDialogIndirect`, modal to the window of the display
  whose ⚙ it is, its texts and buttons `UninstallPlan.Dialog`. "Uninstall Themia?", under it what happens. Loose: **Uninstall and
  keep my data**, **Uninstall and delete my data**, Cancel; packaged (the data cannot stay, [S-1070]): **Uninstall**, Cancel, the text saying the
  widgets, settings and accounts go too; loose with no folder to delete: Uninstall, Cancel. **Cancel is the default button**: Enter, Escape,
  the dialog's close button and a dialog Windows would not show (logged) all change nothing. Only an answer has steps ([S-1071]): autostart, the
  purge, the survey and closing Themia all come after it, and nothing asks again. One dialog at a time for all displays. It is
  shown from a thread of its own, so widgets go on drawing. `app.manifest` asks for common controls 6, the version that has it.
- **[S-3583]** Debug renders (`--render editbar`, [S-2328]): `page-<theme>-general-pro-free`, `-pro-refused`, `-pro-pro`, `-pro-grace`,
  `-pro-offline` (the License page's `--license` states, gone with the page), `-pro-developer`,
  `-pro-onsale` (the price on Upgrade), `-pro-buying` (the Store waited for); `-backup`,
  `-backup-done` (outcomes under the lines), `-about`, `-uninstall` (its row: Windows' dialog is no
  part of a picture), over a stand-in host: no Store, file dialog, file or install is reached.
- **[S-3585]** There is **no settings window** (user request 2026-10-25, the last step of the move of [S-3520], after
  Karpo's `docs/widgets.md` §340–§341: every way to the settings opens the edit bar's menus, and the settings app is
  deleted). Every way into settings is the edit bar's menus ([S-3534]): ⚙, View ▾ and Display ▾, the surface menu's
  ways in ([S-1744]), a second start ([S-66]), a widget's accounts ([S-3558]), See plans ([S-3573]). The app-layout
  editor, Themia's one window, is built from the pages' rows ([S-20485]); a menu's debug render is `--render editbar`
  ([S-3535]).

Needs a live pass (step 5): Themia started again from Start, from a shortcut and as `Themia.exe` while
it runs, with edit mode off and on, with ⚙ or another bar menu open, during a placement, with the
primary display not the first one Windows lists (⚙ on the main display, the keyboard in it after the
hand-off); a second start at sign-in (the Run entry, and the packaged build's startup task) opening
nothing; the surface menu's View, Display and Settings opening the bar's menus on that display with the
keyboard in them after the context menu has closed; Ctrl+Alt+W still only toggling edit mode.

Needs a live pass: the packaged build from the Store (a sideload has no licence): Upgrade's Store
dialog over the desktop on each display (in front, owned by the surface), its price, a purchase,
Restore purchases; See plans from a refusal on a second display; Export and Import through Windows'
dialogs over the surface (in front, the menu still open after them), the import question, Open config
file, Reset all settings; About's links (the browser, the mail app); Uninstall Themia's dialog ([S-20681]: over the surface, in
front, Cancel the button Enter presses, Escape, light and dark, a right-to-left language) in a loose
build (Installed apps, the data purge after exit when that was chosen) and in the packaged build (the package
removed, `%LOCALAPPDATA%\Packages\<family>` gone); Narrator on the pictures.

## The selected widget's properties strip (QUICKSET)

Since 2026-11-12 the selection's options are its page (EDITBAR-PAGES, [S-2340]..[S-2343]); the menu
beside the selection, its engine and its placement are gone. What a line of a widget is and does
([S-3719]..[S-3733], [S-3744]..[S-3749]) stands, drawn as the rows of [S-2302]; "the menu" below is the
selection's page and "a level" a card opened inside it (a line of text or a question asked: in place in its own
card, [S-2351]).

How a widget's card looks — its header, its background, its title — is set where the widget is, in
edit mode, not in a window, and not on the edit bar: on a small panel that stands beside
the selection. After Karpo's properties panel (`karpo-app`, `docs/widgets.md` §145: a click in edit mode
only selects and a small panel of the selection's own properties stands by it) and its selected
widget's flyout (§65: closed while the selection is carried, opened again where it lands). Owning
files: `Shell/Pages/SelectionRows.cs` (the selection's page, [S-2340]), `Shell/DesktopWindow.Properties.cs`, `Services/AppHost.QuickSet.cs`;
rules in Core `Model/QuickSet.cs` and `Shell/SelectionPage.cs`
(tests `QuickSetTests`); a widget's own lines in the SDK's
`Modules/WidgetMenuLines.cs` and `Modules/MenuSlider.cs` (tests `WidgetMenuLinesTests` in the module host).

- **[S-3701]** The strip shows on a display only while the selection ([S-1580]) has widgets in the
  view that display shows (`QuickSet.For`); ids no longer in it are not counted. It follows every
  selection change and every state change (an undo, a change from another display).
- **[S-3702]** One widget: the top row (its kind's name and the icon buttons, [S-3717]), Style
  ([S-6007]) with the options only that look draws right under it, the Header row ([S-3735]) and the
  widget's own rows ([S-3719]), each a section behind a rule; the card's own look is the pinned
  Appearance foot ([S-3739]). Several: the top row saying how many ("3 widgets"), then Header (its
  positions only), Style (one kind only) and the Appearance foot, and **no title** and no widget
  rows: a title names one widget, so one typed for many would make them indistinguishable.
- **[S-3703]** With several, a value the widgets share is ticked and a mixed one ticks nothing (`QuickSet.Common`); a
  pick sets it on every selected widget of the view (`SetGround`, `SetBackground`) in one `Mutate`, so one undo step
  ([S-884]) however many it reached. A setting of the widgets' own configs that two or more share is set the same way,
  once for all of them (`QuickSet.SetShared`, [S-11751]); being content, not the arrangement, it takes no undo step
  ([S-886]).
- **[S-3710]** While the selection is dragged or a widget resized, the selection's page does not stand:
  an open one goes with the bar as the move starts and is back, as it stood, where the widgets land ([S-23581]).
- **[S-3719]** A widget's **own lines** come from its module (`IWidgetModule.MenuLines`, over a
  `WidgetMenuLines`): `StyleLines` on the Layout tab under the looks or the List type ([S-19920])
  (what only the current look draws with, [S-6070]; user request 2026-10-19: not inside the Style
  submenu, which holds the styles only), `Lines` on the Content tab; the card's look is never among
  them: it is the pinned Appearance foot ([S-3739]). They are the one menu vocabulary, `ItemMenuEntry`:
  `Toggle` (a switch, [S-3741]), `Choice` (a level of ticks, any value type), `Submenu`, `Search`
  ([S-3722]), `Command` (a change and its save), `Ask` ([S-3721], `ItemMenuEntry.Ask`, asked in place, [S-2351]), `Colour` and
  `Fill` ([S-3724]), `Number` ([S-3726]), `Slider` ([S-3731]), `Confirm` ([S-3727]), `Note`
  ([S-3728]), `List` ([S-3729]), `PickFolder` ([S-3730]), `AccountsLine` (a link, [S-3749]) or a plain
  command, every one a row one row high. The lines are built again on every selection and state change over the live config (a
  change edits it in place and saves), so they always say what the widget holds. They are **every**
  option a widget has (user request 2026-10-19): there is no widget settings page ([S-6536]). A
  module without lines (the default) is a widget with no options of its own: its menu is the
  card's lines. [S-1862] The one line Set up opens is marked `WidgetMenuLines.SetsUp`.
- **[S-3721]** A row may **ask for one line of text** (`WidgetMenuLines.Ask`, a `WidgetTextAsk` the line carries,
  `ItemMenuEntry.Ask`): its row says its words and what it holds at its end with the expand chevron, and its click
  opens it **in place in its own card** ([S-2351]): the field holding `Initial` (selected), its hint `Placeholder`,
  the reason under it while the widget's check refuses what is typed (nothing while it is empty, and an empty field
  is refused unless `AllowEmpty`), and the accept at the field's end (`Accept`'s words), greyed while refused; Enter
  gives it too, and both close it. Escape, a press elsewhere or its head again close it and give nothing.
- **[S-3722]** A row may be a **search** (`WidgetMenuLines.Search`, `SettingsSearch`): what is chosen at the end of its
  row; its card opens in place on the inline lookup ([S-2308], never a page of its own, [S-2351]): the search's field
  pinned under its head, every answer as a row under it (one row each, scrolled where there are more than the rectangle
  holds) and the search's fixed rows after a rule (clear the choice, edit what was chosen; user request 2026-10-19: a
  switch or a choice of what the widget shows stands on the first level after the search's line, never among them: the
  Clock's Offset). The empty text is asked as it opens; what is typed is asked once typing settles for `Settle` (at
  once for an answer in hand, the geocoder's pause, [S-2841], for a network one, "Searching…" while it is out), each
  answer replacing the one before and a newer question dropping an older one's answer; an answer may be a word in place
  of rows (no match, offline). Enter picks the first answer, Down moves to it, and the level stays open on a pick. The
  Clock's zone ([S-1478]) and the weather family's location (`WeatherPlaceRows.LocationLine`, [S-6174]) are searches.
- **[S-3723]** The card's own rows are the **Appearance** level, for every widget and for several
  selected, reached from the pinned foot ([S-3739]; Alignment is on the Layout tab, [S-23430]): the colours
  (Background [S-25135], Card colour, Item background, Item text) and the background image; then, behind another, Scale, a
  slider ([S-3731], [S-6531]); each where it applies ([S-3718]). Header is not in it (user request
  2026-10-19): it is a row of the menu's own ([S-3735]). Its colours are the menu's one colour
  vocabulary ([S-3724]): Background and Item background fills, Item text a colour, built by the
  host as `ItemMenuEntry` colour lines and drawn by the same path as a widget's own; a mixed
  selection says Mixed and holds no tick ([S-2376]).
- **[S-3724]** A **colour** setting (`WidgetMenuLines.Colour`: `#RRGGBB`, or empty to follow the
  default) and a **fill** setting (`WidgetMenuLines.Fill`: a `FillChoice`) are rows whose level is the
  one colour level (`MenuColour` holds the value and what a pick does; Karpo's colour level):
  the colour picker ([S-1574]..[S-1577]: Default and a fill's Transparent with the recent colours, two
  lines of presets from the options' table, `ColorPresets.Surfaces` unless given, each one's name as its
  tooltip; the mixer with a fill's opacity; the hex row with the eyedropper; the mixer, the hex box and
  the eyedropper only where custom colours are allowed). A swatch keeps a fill's opacity. The row shows
  the colour's swatch and its words at the end. A pick sets and saves; the value that holds changes nothing.
- **[S-3726]** A **number** (`WidgetMenuLines.Number`: a value, its range, its step and how it is
  written) shows its value at the end of its row, in its unit. It is the page's number box
  ([S-2370]; a number with a natural range is a `Slider`, [S-20123]; until 2026-11-19 up to twenty steps were a choice of ticks and more a box that refused what lay outside
  the range): a typed number read in the box's unit, held to the range and rounded to the nearest step. A number
  asked once on its own (the calendar's custom range in days) still says its range in its own words.
- **[S-3727]** **Every "are you sure?" is Windows' dialog** (owner, 2026-12-25: "when deleting a view a system modal should be the
  confirmation and not an inline section expand. [...] these kinds of confirmations should be done via system modals"; until then it was
  asked in place, [S-2351]). A **confirmed** row (`WidgetMenuLines.Confirm`, `SettingsCommand.Asking`, `SettingsTool.Confirm`) opens it over
  the page it stands on (`ConfirmDialog.OverAsync`, Windows' task dialog, `Interop.TaskDialog`): the question, under it what goes with it where the row
  says (`detail`: a habit list's habits and streaks, a note's text for every widget showing it, a task list's tasks), then the action in its own words and
  Cancel, the default, so an Enter straight after it keeps everything. Only the action runs it and saves; Cancel, Escape and a closed dialog change
  nothing, and one that cannot be shown is a no and logged. The row draws as any command's (a danger's words and icon in the critical colour), and
  has no action of its own, so nothing runs it unasked. A line of text is still asked in its card ([S-2351]). Tests `ConfirmDialogTests`.
- **[S-3728]** A **note** (`WidgetMenuLines.Note`) is words only, in the tertiary colour and the 12-DIP
  size, where a row's words start, wrapped in full within the menu's width (a data source's credit);
  never lit, never picked, skipped by the keys.
- **[S-3729]** An **editable list** (`WidgetMenuLines.List` over a `MenuList<T>`: feeds, symbols,
  hosts) is a level of its items, each a level of its own: Rename… (asked in place, [S-2351], starting
  from the name; saved only when it changed), the list's own rows for it and Remove; the items' rows
  are dragged up and down to reorder ([S-3732]; not for a list whose order means nothing), so there
  is no Move up or Move down (user request 2026-10-19); while there are none, its
  empty sentence as a note; then Add… (asked in place, checked as it is typed) or the caller's add
  rows, greyed at the list's limit; Remove is greyed at its fewest (`Min`: a table's last column).
  Every change is made in the list and saved.
- **[S-3730]** A **folder** (`WidgetMenuLines.PickFolder`) is a line with the folder's name at its
  end (a drive as itself) whose click opens Windows' folder picker (`FolderBrowse.PickAsync`, the one
  picker the settings' path boxes use too); a folder picked sets and saves, a cancel changes nothing.
- **[S-3731]** *(Drawn as [S-20123] since 2026-12-22.)* A **slider** (`WidgetMenuLines.Slider`, `MenuSlider`; user request 2026-10-19: the
  card's Scale and a fill's Opacity, and a widget's own number set by feel) is **one row** as every
  row (user request 2026-10-26: "the configuration items should only be 1 entry high"; Karpo has
  steppers there, but sliders were asked for): the icon column, its words, a compact 96-DIP track
  and its value right-aligned in the values' column; the track gives way to long words down to 64
  DIPs, and words longer still are trimmed, the whole their tooltip: the row never grows a second
  line (the two-row slider of 2026-10-25 is gone). A drag shows the value at the row's end as it goes
  (and, for the card's Scale and fills, on the selected widgets: `CardPreview`, painted only) and
  **stores once on the release**, one change and one undo step; a key (Left, Right, Home, End, Page
  Up/Down) steps it and stores the step; Up and Down move between the rows as on any row. A value is
  kept inside the range on the step's grain (`MenuSlider.Snap`); the value that holds stores
  nothing. A mixed selection's slider says Mixed ([S-2376]). Leaving its level mid-drag stores nothing.
- **[S-3732]** An **ordered list**'s item rows ([S-3729], `SettingsOrder`) are **dragged up and down** inside their
  level (user request 2026-10-19): a mouse press that travels 4 DIPs ([S-913]) starts it, the others give way as it
  passes them ([S-22970]), and the release moves the item there and saves once. It is drawn in the panel's own window
  with the pointer captured, never an OLE drag. Ctrl+Up / Down on a focused item line moves it a place ([S-3748]), the
  focus staying on it. Each such line carries a grip before its name, whose tooltip says both ways ("Drag to reorder, or press Ctrl+Up or
  Ctrl+Down", [S-24900]). A release on the line it started on is not a
  click.
- **[S-22970]** **A list reorders while it is dragged** (owner, 2026-12-25: "reordering the views should also be instant, right now it only
  swaps place when releasing. the background of the item should also not be transparent when reordering."): on every page (views, a widget's
  lists) the held card or row follows the pointer over the others, solid (its fill laid over the flyout's own sheet, `EditMarkers.Over`), and each one it passes steps aside once it is half covered, so what is seen is the
  order the release writes; the held one never leaves the list. The rule is Core's (`ReorderDrag`, cards of any heights), the drawing
  `PartField.Draggable`. Tests `ReorderDragTests.S22970_`.
- **[S-24900]** **Every row of an ordered list can be dragged, and looks it** (owner, 2027-01-01: "i cannot change the order of the metrics. i want to be able to
  change them by dragging and droping in the settings"): a row with an order has Windows' gripper before its name, as a view's card has, and is pressed anywhere but on its
  box. What moves is the row's border, the thing that stands in the list (`PageView.RowOf`): the row inside it found no neighbours and was never taken, in no list of any
  page. A row among them with no order of its own (a detail under its column, [S-20115]) gives way too. `--render editbar <dir> --only indents` takes each of every ordered
  list on every page and holds it a place on: FAILED where it does not go. The pointer's own press is a live check.
- **[S-3749]** A **link row** (Karpo's, §351) leads only where the user must go to do something the widget
  cannot (owner, 2026-11-16: "remove … actually all links from the settings menus. (only show links like setup
  account etc)"): a widget's **Manage accounts** and **Add an account** (`WidgetMenuLines.AccountsLine`, to
  ⚙ › Accounts, [S-3745]; `ItemMenuEntry.LinkTo`, the SDK's `SettingLink` over its closed set `OwnedSetting`:
  Accounts alone), drawn with the owner's icon and words, Windows' "open in new window" mark (E8A7) at its end
  and no chevron, its tooltip "Opens Accounts"; a pick closes the menu and opens ⚙ › Accounts on the widget's
  display (`WidgetMenuLines.OpenSetting`, `DesktopWindow.RequestSetting`); greyed where there is no edit bar (a
  render, a test). The other ways somewhere stay what they are: a widget's Set up ([S-1862]), Windows' own
  settings pages (location, [S-2851]). **No link row to
  a setting a widget follows**: what a page of the bar sets, the widget follows and says nothing of; what no page of the bar sets
  (a regional format, an update interval) is a line of the widget's page itself, marked for all ([S-24372], [S-20660]); `WidgetMenuLines.Link` and the settings pages'
  `SettingsLink` are gone. Guard: Modules `SettingOwnershipTests.S3592_no_widget_sets_what_a_higher_level_owns_nor_links_to_it`
  (every widget's lines: a link row leads to the accounts or fails).
- **[S-3745]** An account widget's lines open **⚙ › Accounts** on the widget's display ([S-3558];
  `WidgetMenuLines.AccountsLine`: Manage accounts, Add an account, the only link rows, [S-3749]) through the host's `OpenSetting`;
  the line changes and saves nothing, and is greyed where the host has no edit bar (a test). No account is ever signed
  in from a widget's menu.
- **[S-3746]** A line may show what is **read asynchronously** (an account's calendars, its task
  lists: `MenuLoads`): the lines are built from what is held, a read is started (one per key at a
  time, through the source's own cache), and while nothing has come the line says it is looking;
  when an answer comes that differs from what was held, every menu built meanwhile is out of date
  (`WidgetMenuLines.Outdated`) and the host builds it again. An answer that says the same changes
  nothing, so building again never loops; a read that throws is logged and said once.
- **[S-3738]** A **time of day or a date typed** on the menu ([S-3721]) is read by one rule
  (`TypedTime`): a time in either clock ("7:30", "07:30", "19.30", a bare hour, an optional am/pm with
  the hour then 1–12), a date with the year first ("2026-12-24", "2026/12/24") or the day first with
  dots ("24.12.2026", "24.12.26"). A slash with the day or the month first means two days in two
  countries and is refused, as is a day the month lacks; a refused text changes nothing.
- **[S-6566]** **Background** and **Item background** each set the selected widgets' own fill
  ([S-6562]) with the one fill control ([S-6567]): **Default** (the app-wide fill, its swatch the
  app-wide colour), **Transparent** (the item background alone: whether a widget has a card is [S-20051]'s
  choice, the row over it, and the line for its card's fill is **Card colour**, [S-20053]), or a colour with its opacity
  (`QuickSet.SetBackground`, `SetItemBackground`; every widget gets a copy). The offer reads the fill the widgets share
  (`QuickSet.CommonFill`: same kind, and for a colour the same colour and opacity), or none when they
  differ — the control then reads a dash until a pick. Each pick is one `Mutate`, one undo step; an
  opacity dragged is stored once, when the slider is let go.
- **[S-6571]** Where no selected widget has items ([S-6570]), the **Item background** and **Item
  text** lines are not on the menu at all (user request 2026-10-19: hidden, not greyed). Decided for a
  multi-selection: the lines are there when **any** selected widget has items, read the fill (and
  text colour) of those widgets only, and a pick reaches only them (`SetItemBackground` and
  `SetItemTextColor` skip a kind without items).
- **[S-6572]** A widget without items keeps whatever item background and text colour it holds (a
  pick never writes one), and they draw nothing: there is nothing for them to reach.
- **[S-6573]** Per style and state too (user request 2026-10-19, [S-6070]): a widget of a kind with
  items that paints none in its current look says so on its config (`IDrawsItems.DrawsItems`, read by
  `ItemKinds.Draws`), and counts as without items for [S-6571]: the lines are not there, a pick does
  not reach it. The clock in every style but Flip (its cards are the only items); the meters' graph
  style, the network meter in both its styles and the battery meter in its graph and battery
  styles (the shared meter view paints items only in its bars, rows, tiles, gauge, ring, core graphs
  and signal bars); Pomodoro in Bar (a progress bar of its own) and Digits; a power button's Round style (its circle is an item only for
  the moment a press failed, [S-1915], which is no reason to offer it). Size is not a state. A config without the contract draws what its kind's trait says;
  only a kind with items may carry it (conformance).
- **[S-24287]** **A line that would change nothing is not there** (owner, 2026-12-26: "you should make sure that all the settings that we
  have implemented at the moment work properly"): a widget whose face is one item that only lights under the pointer says so with
  `ILightsAlone` (`IDrawsItems.DrawsItems` false) and has neither Item background nor Item text: Brightness, the drive widgets, a Bluetooth
  device, a contact, a meeting, Volume, Now playing, Weather forecast, Header, Text, Icon, the calendar's week, strip and year; Screen time apps in every style but List. A fence has no Scale, as a
  desktop icon has none (`WidgetScale.Applies`: both are drawn at 1). Tests `ItemKindsHostTests.S24287_`, `ContentAlignmentTests.S24287_`.
- **[S-6544]** **Item text** follows (after Item background, before Scale): the colour control with
  **Default** (the app-wide item text colour, its swatch that colour) and the colours
  (`QuickSet.SetItemTextColor`); Default empties the widgets' own text colour, a colour sets it. It
  never touches their item background. The offer reads the shared own colour, empty, or mixed (null,
  shown as Default; `QuickSet.CommonItemText`). One pick, one undo step.
- **[S-24919]** **Colours**, a section of its own under Appearance's rows, for a widget that has any ([S-24915]): one row a colour, named as the part is
  (Download, Nearly full), with the one colour control and its **Default**, whose swatch is the theme's colour now. While any is set a last row, **Reset colours**, takes
  all of them back. Several widgets offer the colours they all have by the same name; one they differ in says so and a pick sets it on all. Shown on
  the cards at once; one pick, one undo step (`QuickSet.SetColour`, `ResetColours`). Free, as every look of a widget is. Tests `WidgetColoursTests.S24919_`.
- **[S-6530]** Each widget has a **scale of its own** (`WidgetInstance.Scale`, a factor, 1 = 100 %),
  50–200 % on a 5 % grain (`WidgetScale.Normalise`: clamped and rounded; not a number is 100 %).
  A new widget is at 100 %; a copy keeps its scale. It magnifies the whole card's content —
  header, text, icons, padding, the [S-850] way — never the card's cell, which stays where it is
  and the same size.
- **[S-6531]** The properties menu's **Scale** line, last in Appearance after the colours: an inline
  slider ([S-3731], user request 2026-10-19) from 50 to 200 % on the stored 5 % grain
  (`WidgetScale.Min`, `Max`, `Step`), its percentage at the end (a dash when the selected widgets
  differ, `QuickSet.Common` over the stored values). A drag shows the scale on the selected cards as
  it goes and the release sets every selected widget (`QuickSet.SetScale`) in one `Mutate`, one
  undo step; a key steps it by 5 %.
- **[S-24824]** The scale under the thumb is drawn on the selected cards at every step of a drag ([S-6531]; lost on 2026-12-22, public issue 221):
  `SlideTrack` says each value it passes (`tried`) and null once it is let go or taken down, `CardPreview.Scale` brings it to the cards,
  `WidgetScale.For` draws it. Nothing is stored before the release. A display's Widget scale is written on the release alone ([S-20122]).
  Tests `WidgetScaleTests.S24824_`, `--check settings`.
- **[S-6532]** The scale a card's content is drawn at (`WidgetScale.Effective`) is the display's scale ([S-850]) × the
  widget's own, a display factor that is not a positive number read as 1. It is the one input to the card's content
  transform: the content is laid out at cell ÷ effective scale, so the size ladder ([S-660]) classifies and discloses
  on the scaled box — a widget at 150 % shows what a smaller card would ([S-663]). **A desktop icon is drawn at 1**
  whatever the display's scale or its own (`WidgetScale.For`, every surface and render): its size is the desktop's one
  icon size ([S-5593]) in whole grid cells ([S-11875]) and Auto arrange packs it at that box (2026-11-15, the owner:
  "the desktop icons clip on the side of the screen when auto arranged": a scaled icon was painted wider than its cell
  and the last column ran past the work area). Test `DesktopGridTests.S11875_`.
- **[S-6533]** Load validation repairs a stored scale outside 50–200 % or off the 5 % grain to the
  nearest one it may hold, and says so; a file without one reads as 100 %.
- **[S-6535]** Debug: `--render widget <Kind> <out.png> --scale <f>` draws the cards at that widget
  scale, through the same content transform.
- **[S-6536]** The properties panel is the **one place** for a widget's options (user request
  2026-10-16, and for the widget's own options 2026-10-19): its title, style, header, background,
  item background, item text, scale and alignment, and every option of its own ([S-3719]). There is
  **no widget settings page** and no settings window ([S-3585]), and nothing opens a page for a widget: no
  card menu Settings ([S-1743], [S-1758]), no More settings ([S-6009]), no Enter ([S-1974]), no click
  following the window ([S-1745]); Set up goes to the menu ([S-1862]). The app-wide Widget scale
  (Appearance, Displays) is not the widget's own and stays. Settings export and import carry all of
  them as before: they are the instance's.
- **[S-6580]** Each widget has an **alignment** of its own (`WidgetInstance.Align`, `ContentAlign`
  Left / Center / Right, a closed set saved by name): where its content block sits across its card.
  Left and Right are the reading direction's start and end, as Windows aligns text. None stored (the
  default) means the kind's own place ([S-6582]), so a widget never given one does not move; a copy
  keeps it. It moves the block the size ladder ([S-660]) built, never what the ladder shows.
- **[S-6581]** Only a widget whose content is **one block** aligns (`ContentAlignment.Applies`: its
  config implements `IContentAligned`, per style; `ContentAlignmentTests` checks it against the views that implement `IWidgetAligned`):
  every style of the Clock, Quote, Header and Text, the Weather summary, and the Date but for the styles that fill
  the card. Not lists, grids, calendars, mail, folders, charts,
  meters (a reading over its graph), mixers, timers with their controls, button and toggle tiles:
  they fill the card or are the card.
- **[S-6582]** Without a choice each widget sits where it always drew: centred — the Clock,
  the Date's pages and figures; from the start —
  everything else, the Weather summary but for a narrow card of it ([S-25150]).
- **[S-6583]** The card hands its view the alignment it draws (`ContentAlignment.Shown`: the own
  choice, else the kind's default for its style, and the default for a value outside the set or a
  style that does not align) before the view attaches and before every config it hears. In the
  view: the clock's and the date's block; the quote's mark, lines and author; the words of a header and of own text; the
  weather summary's icon, words and values ([S-25151]..[S-25153]).
- **[S-6584]** The selection page's **Alignment** row, on the Layout tab ([S-23430]): a choice of Left, Centre
  and Right (Segoe AlignLeft, AlignCenter, AlignRight), the current one ticked, none for a
  mixed selection. A pick sets every selected widget that aligns in its style (`QuickSet.SetAlign`;
  the others keep theirs) in one `Mutate`, one undo step. Where none does (a kind with nothing to
  align, or one that aligns only in another style), the line is not there ([S-3718]).
- **[S-23430]** **Alignment stands on the Layout tab** (owner, 2026-12-25: "generally alignment settings should be moved to
  layout tab and not be in appearance tab"), for every widget that has one and for several selected, never on Appearance:
  where the content stands is layout, how it is coloured is appearance. The tab's order is `SelectionPage.LayoutLines`:
  the looks, Alignment, then what the look held draws; Alignment is under the looks because the look
  decides whether there is one ([S-20064]). Test over every kind in every style: `ContentAlignmentTests.S23430_`.
- **[S-6585]** Load validation drops an alignment outside the set, or one on a kind that never
  aligns, and says so; one on a style that does not align is kept for the style that does.
- **[S-6586]** Debug: `--render widget <Kind> <out.png> --align left|center|right` draws the cards with
  that alignment.

## About and the settings file

The settings file's export, import and their rules, run from ⚙ › General ([S-3575]); About
itself is ⚙ › General › About ([S-3580]). Owning files: `Themia.Core/Storage/SettingsTransfer.cs`,
`Themia.Core/Storage/LayoutBackups.cs`, `Services/SettingsBackup.cs`.

- **[S-494]** Export writes the state document — the same JSON as `state.json` — to a file picked
  with `Microsoft.Windows.Storage.Pickers` (window id, works unpackaged; the window of the display
  whose ⚙ it is, [S-3576]), atomically (temp + move).
- **[S-495]** Import reads the picked file through `StateDocument.Parse`, the startup trust boundary,
  so an import can never accept what a restart would refuse. Empty, non-JSON, newer-schema and
  view-less documents (any other app's JSON would otherwise read as "one blank view") are refused
  with a reason and change nothing.
- **[S-496]** Before anything changes, the question says what will ([S-3577]): views matched by id, then by name;
  renamed, added and removed views; per view the widgets added, removed and changed; every design
  value before → after. Repairs go to the log; displays named in the file that are not connected and Start with
  Windows staying put are no changes and are not said.
- **[S-497]** On confirm, what the user has now is written beside the state file as
  `state.before-import-<yyyyMMdd-HHmmss>.json` — the in-memory state, since a debounced save may not
  have landed — and if that backup cannot be written nothing is imported.
- **[S-498]** The import replaces the state **in place** in one mutation (`AppState.CopyFrom`: every stored property,
  `StateCopyGuardTests.S498_` fail on one left out), then gives connected
  displays without an assignment a view as at startup. What a double-click on the desktop opens stays this PC's ([S-24970]). Start with Windows keeps this PC's value: it
  is a fact about the registry here, not a preference. The desktop layer's memory (`desktop`: the known set, the
  stand-ins, the sort, [S-5522]) is replaced with the views it belongs to, and the desktop as it is now is read against
  it in the same mutation: a reset's empty known set lays every icon on the fresh views, as a new state does. *(Until
  2026-11-20 it was kept: the known set named every item while the views held none of them, so after a reset no icon
  arrived again.)*

**Backups by themselves** (owner, 2027-01-02, of Fences' list: "5", automatic backups).

- **[S-24985]** A **backup** is the settings document as an export writes it ([S-494]), so no sign-in and no secret is in one, in a file beside the
  state file named for its reason and its moment (`state.daily-…`, `state.asked-…`, `state.before-import-…`, `-reset-`, `-upgrade-`, `-restore-`
  `<yyyyMMdd-HHmmss>.json`). One class saves, lists and removes them (`LayoutBackups`, the store's `AppStateStore.Backups`), whatever asks:
  the day ([S-24986]), the user ([S-24989]), an import ([S-497]), a reset ([S-892]), an older layout turned into this version's ([S-24051]), a
  restore ([S-24988]). Code that is about to rewrite the whole layout calls `Keep(state, reason, …)` first and leaves the layout alone where that
  says why it could not. Written whole or not at all, never over another. The list is the files' names alone, those of the versions before
  too: a file cut short is listed and refused when it is restored, and nothing else in the folder is ever listed or removed.
- **[S-24986]** **Once a day**, before the first save over the state file, the file is kept as it stands: the layout from before anything was changed that
  day. None on a day nothing was saved, and none where the newest backup holds the same. One that cannot be written is logged and holds no
  save up; the next day, or the next start, tries again.
- **[S-24987]** Each backup thins out the old ones (`BackupThinning`): of the daily ones the last seven stay, then one a week for eight weeks; of the others
  the last ten, and always the last of each reason. Together they take 50 MB at most, the oldest go first; the one just saved stays.
- **[S-24988]** **Restore** reads the backup through the import's gate ([S-495]), asks in Windows' dialog ("Restore this backup?": its moment, that what is
  there now is saved first, what changes, [S-496]), then saves what is there now and replaces it as an import does ([S-498]). So a restore is
  taken back by restoring the backup it made. Where that one cannot be saved nothing is restored.
- **[S-24989]** **Backups**, a row under the settings' in Data ([S-3575]), how many there are at its end. Opened: **Back up now**, then every backup, the newest
  first: its day and time, why it was saved, and Restore. How a save or a restore went stands over the list, in sight however long that is; its buttons are greyed while a dialog of the
  settings file is up, as Import's are ([S-3576]). The list is folded, as Data sources is ([S-24375]). What stands beside Back up now says when one comes by itself,
  which nothing else on the page would ([S-20313]).

**A settings file of Themia 1** (owner, 2026-12-29: "write a themia 1 file importer to migrate over as much data / layouts / views as
possible"). `Themia.Core/Storage/ThemiaOneImport.cs`, `ThemiaOneWidgets.cs`, `ThemiaOneData.cs`; pinned by
`Fixtures/themia-1-settings.json`, which Themia 1's own export code wrote.

- **[S-24711]** **Import settings** takes the file Themia 1 exports (`themia-settings.json`, its versions 1 to 3) as well as this app's own; it is
  told by its `version`, `screens` and `layouts`. It becomes a document of the current schema and then passes the same gate ([S-495]), which has
  nothing to repair in it. A malformed entry costs that entry; a file with no readable view is refused. Themia 1's demo views are left out.
  Only an import reads one: the app never looks for Themia 1 by itself.
- **[S-24712]** Its boxes are fractions of the desktop without the taskbar. The screen is not in the file, so it is found from the 10-DIP lines
  the boxes stand on ([S-24053]'s list of screens, each with a taskbar of 48, 40 or none); a box snapped there stands on the same cells. Layouts
  from before fractions (columns and rows, 12 x 8 where the file does not say) are read too.
- **[S-24713]** Each widget becomes the kind that shows the same thing, with the settings that carry over, its title and whether its title bar
  showed. One that showed several things is one widget each in its place (graphics cards, countdowns, power buttons, stock symbols, sun and moon,
  chosen drives); Apps is the Apps widget ([S-24894]); what a stack or tabs held shares their place; what lay in a group stands where it stood under a Header with the group's title; a
  Shortcuts box is icons in rows under its title. What its place has no room for is laid where the view has. No counterpart: GitHub, Claude
  usage, Web element, Calculator, Color swatch, Mood tracker, Web search (and OneDrive on a PC without its folder).
- **[S-24894]** Themia 1's Apps comes over as **Apps** (Folder's module, [S-24891]): as a list or a grid, with the apps hidden there. Its hidden categories have no counterpart: every app is listed. Test `ThemiaOneImportTests.S24894_`.
- **[S-24714]** What is not settings goes to its own store before the views are replaced: task lists, habits and notes a widget held, and a
  scratchpad's drawing, which Themia 1 kept as a picture: a PNG in `pictures\` beside the state file, shown by a Gallery. Where Themia 1's data
  folder (`%APPDATA%\com.themia.desktop`) is still on the PC its notes and screen time are read from there, never written; its accounts are not
  looked at. What is here already stays, so a second import adds nothing twice; screen time only fills days this app has none of. A
  note whose text is nowhere is not named by its widget, which starts a new one.
- **[S-24715]** The look comes over where the user changed it (font, colours, corners, border, animations, no blur); what stood at Themia 1's
  default takes this app's. The theme and the language always come. The clock's hours, the first weekday and the temperature scale are one choice for the app now: the first widget's.
- **[S-24716]** Displays known by their device path keep their view, the views their bar offered and, from Themia 1's interface scale, their size. `\\.\DISPLAY1` names are dropped.
- **[S-24717]** The question ([S-3577]) says, before what changes, that accounts need a new sign-in, which widgets have no counterpart, and
  whether the text of the notes or the habits is missing (Themia 1 never exported its shared habit lists).

Not ported, on purpose: Karpo's "isn't running / Start" card — the settings here are the running
app's own menus, so they are never open while the app is not.

## Shell skeleton and shared settings

Prep for the parallel shell and widget packages (S-700..S-719). Mostly file layout; the behaviour
rules are these.

- **[S-702]** Behaviour switches live in `AppState.Preferences` (`AppPreferences`), apart from the
  look (`DesignState`): language (`AppLanguage`, default follow Windows), hide in full-screen apps
  (off), desktop icons (on), the regional formats and the update cadences every widget shares
  ([S-3770], [S-3780]). There is no local-network switch ([S-3840]).
  Nothing reads them yet; each is wired by its package. Import brings them over and lists changes.
- **[S-703]** A view may carry an icon (`ViewState.Icon`, one glyph, null = initials). Anything but
  a single glyph is repaired to null at load.
- **[S-705]** Per-display settings on `AppState`, keyed like `MonitorViews`: `DisabledMonitors`
  (blank and repeated ids dropped), `MonitorScales` (clamped to 0.5..2), and
  `DefaultViewForNewDisplays` (null = the active view; a deleted view is repaired to null).
- Not added: the updater's auto-check switch and an Updates page, since the updater is out of scope.
- **[S-1850]** One app icon everywhere: `Assets/themia.ico` (Themia's mark, 16..256 px: Lometics' square in Themia's amber with its
  five widgets, every raster of it drawn from `scripts/themia-logo.svg` by `scripts/package-logos.py`) is
  the exe's resource icon (`ApplicationIcon`) and is set on every window through `AppIcon.Apply` —
  settings, layout editor, each display surface, the Debug render windows. A missing file is logged, not fatal.

## Widget picker: search (WP5)

Search is `Core/Widgets/WidgetSearch.cs` over each descriptor's `Keywords` and `Providers` (their ids) ([S-6902]; ported from `widgetSearch.ts`,
`searchKeywords.ts`, WidgetPicker.SPEC S-01..S-11; tests `WidgetSearchTests`, the original's cases);
the page it searches is the edit bar's add page ([S-3501], [S-13615]), `Core/Widgets/AddPage.cs`.

- **[S-940]** A query matches six weighted fields: label 1.0, curated keywords 0.9, the kind's name
  split on camel case 0.8, the add menu's folders it is in 0.55 ([S-3513]), account providers 0.55, description 0.45 (S-01).
- **[S-941]** Both sides are lower-cased, accents folded (`Grüße` ≡ `grusse`, ß → ss) and split on
  anything that is not a letter or digit; unsegmented scripts stay one token (S-02). Accents fold
  through a Latin table, not `string.Normalize`: the app runs with invariant globalization, where
  decomposition is a no-op and the accent would never come off.
- **[S-942]** A multi-word query is an AND: every word must land in some field (S-03).
- **[S-943]** Every kind has curated English synonyms, plus providers for account widgets (S-04);
  a test keeps the list complete as kinds are added.
- **[S-944]** Typo budget 0 / 1 / 2 edits for ≤3 / 4–6 / ≥7 characters, Damerau-Levenshtein, a
  mistyped prefix matches, short tokens must keep their first letter (S-07, S-08).
- **[S-945]** Descriptions match literally only, never fuzzily (S-11).
- **[S-946]** Results are best first, ties by label; a score of 0 drops the widget (S-05, S-10).
- **[S-947]** Exact > word > prefix > word prefix > substring > typo, plus a bonus when the whole
  query is a prefix of the label (S-09).

Not ported: picker row previews and the group-by choice (`pickerGroups.ts`) — the subjects are the grouping ([S-3510]);
the pro lock (licensing is out of scope).

## Views and the view bar (WP8)

Duplicate, reorder and icons for views, the original's desktop view bar, Ctrl+1..9 and the
toolbar's snap switch. Rules in Core `ViewOps` and `ViewBarRules` (tests `ViewsTests`); the bar is
`Shell/ViewBar.cs`, wired by `DesktopWindow.ViewBar.cs`. Every switch goes through
`AppHost.ShowView` → `AppState.ShowViewOn` ([S-19]).

- **[S-900]** Duplicate a view (View ▾'s Duplicate this view and a view's Duplicate view, [S-3541], [S-3542]; a view bar chip's menu in edit
  mode): the copy goes right after the source, named "<name> (Copy)", with its icon and a deep copy
  of every widget under fresh ids, and its arrangement copied whole: its grid, each widget's box
  and the drawing order ([S-19612]). Data a widget only refers to (a note, an
  account) stays shared, as in the original. The copy is shown on the display asked from; it counts
  against the licence as one view plus its widgets.
- **[S-901]** Reorder views by dragging a chip on the view bar (edit mode), by dragging a view's line
  in View ▾ ([S-3541]), or Alt+Shift+Up / Down on a view's line there ([S-3802]). No menu has Move up / Move down. By id, never by bar index, so a bar showing a filtered subset moves the right view.
  The order is the bar's, View ▾'s and Ctrl+n's.
- **[S-902]** Deleting a view (never the last) repairs everything naming it in the same change:
  display assignments (the display then gets an existing view again, [S-1705]), the active view, the view for
  new displays (back to null) and every bar whitelist (one left empty means all views again).
- **[S-903]** A view's icon is picked in View ▾ › the view › Icon › from the shared glyph grid
  (`IconPicker`, [S-3542]), whose default cell shows the view's initials — what a view without an
  icon shows. The icon is drawn by the view bar and the edit bar's View and Display menus (a view
  without one shows the shared view glyph there), in the view's colour ([S-3810]).
- **[S-904]** **Ctrl+1..Ctrl+9** (and the keypad digits) show the n-th view of all views, in edit mode and outside it, on the display
  that has the keyboard ([S-25035]; until 2027-01-02 in edit mode alone, on the display under the pointer). A number no view has does nothing.
- **[S-25035]** **Another view by key** (owner, 2027-01-02): **Alt+Left** and **Alt+Right** show the view before and after, **Ctrl+1..9** one by
  number ([S-904]): one map, Core `ViewKeys`, read by `EditKeys` in edit mode and by `DesktopWindow.RouteViewKey` outside it, while the
  desktop has the keyboard: its empty part, an icon, or a widget that was clicked. They act on the display that has it, and it keeps it: the
  next key goes on from there, though the icon or widget that held it went with its view. A key a widget or text box uses is its own
  (Ctrl+Left in a text box, [S-804]; no widget key is one of these, tested); nothing switches under a widget that is full screen or behind
  the open gallery. A key held down is one view. Ctrl+Alt is AltGr, never one.
  **No hotkey for the whole system**, not even one to switch on: the combinations free everywhere are ones nobody presses for this, each
  shared with some program, and the desktop itself is one Win+D away.
- **[S-25036]** **Alt + wheel** over the empty desktop or a free desktop icon: a notch a view, up the one before ([S-13404]: `ViewSwitchRules.Wheel`,
  a part of a notch kept). Ctrl + wheel stays the icons' size ([S-5593]), and over a fence the wheel is the fence's ([S-13043]). Wheel, swipes,
  Alt+arrows and the edge ([S-25039]) step as the view bar's own wheel does: through the views on that display's bar ([S-908]), **round at the
  ends**; with the bar hidden through all (`ViewBarRules.StepOn`). In edit mode as outside it, on the display under the pointer. The switch is
  the bar's: its transition from the pointer ([S-23500]; by key from no place), none with animations off.
- **[S-25037]** **A sideways swipe with two fingers on a touchpad** over the empty desktop or a free icon, or a wheel that tilts: to the right the
  next view, **one swipe, one view** (Core `ViewSwipe`). It counts once it went a notch (120) and more than twice as far sideways as up or
  down; what the touchpad sends after it, the fingers' run-out included, is the same swipe until a pause of 250 ms, the other direction, or a
  new push after it had died down to a quarter. A tilt held over is one view too.
- **[S-25038]** **Two fingers on a touch screen**, moved sideways together over the empty desktop: to the left the next view, as a page is turned
  (Core `TouchSwipe`: both 48 DIPs, more than twice as far as up or down; once until both are lifted; a third finger makes it none). **One finger
  draws the selection rectangle** there as the mouse does ([S-5544]), so it does not switch; a second finger takes that rectangle away.
- **[S-25039]** **Held at a side edge while dragging**: an icon or a widget held within 12 DIPs of the left or right edge of the work area for
  650 ms shows the view before or after on that display, and held on, the next every 1200 ms (Core `ViewEdge`). **An edge another display stands
  beside at the pointer's height is the way there**, never a view's, whether Themia is on that display or not. One picked up at an edge has to leave it first. After
  a drag went to another display its edges count as well, and the keys and the wheel switch during a drag too.
- **[S-25040]** **What is held goes on over the view that came**: its card is not drawn, its ghost stands where it would land, as on another
  display ([S-78]), with the same refusals ([S-25130]). Let go it is **on that view, in one undo step**, the display stays there
  (`AppHost.Land`, [S-1591]); an icon let go over a fence is in it, from now on also when it comes from another display.
  Round to the view it began on it is an ordinary move again. **Escape**, or a place that refuses it, and every display shows
  the view it showed before the drag, nothing changed. Nothing is stored while it is held. What is left out: a file dragged in from Explorer, an
  icon that became Windows' own drag (over a window), and a folder's icon as the target on the view that came.
  Checked by `--check switch 1 <out.txt> --hold`.
- **[S-25041]** **The keys are shown** where a view is chosen: in the tooltips of the bar's chips, its arrows and the one-view button, as "Work (Ctrl+2)" and
  "Next view: Music (Alt+→)", and in the key column of the list a one-view bar and the View switcher's right-click menu open. A chip whose name is
  on it has the tooltip for its key. The number is the view's place among all views, so one missing on this bar leaves a gap; from the
  tenth on there is none. (`ViewSwitchRules.NumberKey`, `StepKey`; Core `ViewSwitchingTests`.)
- **[S-906]** Each display has its own view bar settings (`AppState.ViewBars`, keyed like
  `MonitorViews`): anchor (default bottom left), size M/L/XL, type ([S-5400]), labels ([S-5405]),
  hidden, and a whitelist of views. A display without an entry uses the defaults and nothing is stored until it
  is changed. At load, blank keys and null entries are dropped, unknown anchors/sizes/types/labels reset, and
  each whitelist keeps only existing views, once each. Import carries them over.
- **[S-907]** Outside edit mode the bar is drawn unless hidden, and only when it offers more than one
  view or the user picked the views on purpose (a deliberate single-view whitelist still shows). In
  edit mode it is always drawn, with a drag handle; a hidden one is drawn faded with a dashed edge.
- **[S-908]** The whitelist filters in the user's view order; empty, or naming no view that exists,
  offers all (`ViewListRules`). On the display page the last view cannot be switched off, and
  switching every view on goes back to "all", so later views appear by themselves.
- **[S-909]** The bar sits at its anchor on the edges of the display's work area, melted into them ([S-24882]),
  never over the taskbar. In edit mode a bar that would overlap the edit toolbar moves below it; one beside it stays. A bar larger than the area is pinned to its top-left.
- **[S-910]** The left and right middle anchors stack the chips vertically; the other six lay them
  in a row.
- **[S-911]** Sizes M, L and XL are on the family's tokens (shell sweep, 2026-10-30; they were the
  original's Caption/Body/Body Large, 14/16/20 icons, 28/34/40): the words Caption, Body and Title at
  400, the marks the family's 16 icon (Windows Settings' 20 icon box at XL), a chip at least 28, 32 and 40 tall (its square
  when it shows the mark alone, `ShellMetrics.ViewBar`), padded 8, 12 and 16 either side and 4 over
  and under, the bar's own padding 4, 4 and 8; the mark 8 from the name; a select bar's chevron the
  menus' 12. A dragged chip is faded as a dragged item is (`SelectionLook.Faded`). A chip shows the view's icon or initials (the first letters of the
  first two words, or the first two letters of one word, upper-cased, counted in text elements; "?"
  for a blank name) and its name (bold for the
  view new displays start on), or one of them ([S-5405]); the shown view is a raised control, the rest subtle until hovered.
  The bar's fill and stroke are the widget card's (colour, opacity, border colour).
- **[S-912]** The bar is an element on the surface, inside its work area ([S-851]), not a window, so
  it is never above other apps; everything around it is the desktop ([S-5501]).
- **[S-913]** In edit mode the bar is dragged by its handle; while dragging it snaps live to the
  anchor under the pointer (thirds of the work area; the middle band of the side thirds are the
  vertical anchors; the dead centre goes to top or bottom middle by half), and the drop saves that
  display's anchor. A 4-DIP threshold separates a click from a drag.
- **[S-914]** In edit mode a chip dragged along the bar slides into the slot whose centre is nearest
  the pointer (also past the ends); release commits the move ([S-901]); a lost capture undoes it.
- **[S-915]** In edit mode a chip's right-click menu offers Duplicate view and View settings (the chip's view shown here, then View ▾, [S-3546]); outside
  edit mode it has none. A click always shows the chip's view on this display.
- **[S-916]** A display's view bar is set in its Display ▾ › View bar › ([S-3544]) and nowhere else
  (a chip's right-click menu offers no look, [S-915]): Show the view bar, Type ([S-5400]), Labels
  ([S-5405]), Position (8 anchors), Size, and Views on the bar. A view is
  shown on a display through `ShowViewOn` (Display ▾, [S-3543]).
- **[S-917]** The bar never runs off its display (user bug: with many views it ran past the edge).
  Its room along its axis (`ViewBarRules.Room`) is the work area's width (a row) or height (a
  column) less a 16-DIP margin at both ends; a column in edit mode also gives up the toolbar's
  strip, so pushed below it ([S-909]) it still ends a margin above the bottom. When the chips do not
  fit (`ViewSwitchRules.Fit`, on their measured lengths, the bar's padding and the grip), the bar draws
  the chips from the start of the user's order, as many as fit beside a final overflow chip, and
  the shown view's chip always (it takes the place of the last one that would have fit); order is
  kept. Refitted on every refresh: a resize, a DPI or work-area change, another anchor (also live
  while dragging), the toolbar showing, views added or renamed. There is no free position to clamp:
  a dragged bar drops on an anchor ([S-913]) and is placed inside the area by [S-909].
- **[S-918]** The overflow chip is the Windows command bar's: "…" in one icon-only square, tooltip and
  name "n more views". A click (or Enter / Space; in edit mode the arrows, Home and End reach it last)
  opens a menu of the views left off the bar in bar order, each with its icon in its colour (the
  default view's name semi-bold); a pick shows that view here, which brings its chip onto the bar.
  The menu opens into the display (below a top bar, above a bottom one, beside a column,
  `ViewBarRules.MenuSide`) and is no taller than the work area on that side (`MenuHeight`), so a
  long list scrolls inside it; the edit bar's View menu scrolls inside the work area below the bar too ([S-3540]).
  The overflow chip is part of the bar's box ([S-912]); it is never
  dragged, and chips are reordered among the chips drawn ([S-914]). Chosen over a scrolling strip
  with chevrons: a strip hides the shown view as easily as any other and needs a scroll position
  per display; the overflow keeps every drawn chip one click away and is how Windows overflows a
  command bar.
- **[S-919]** Debug render: `Themia.exe --render viewbar <outDir> [--views n] [--only <prefix>] [--theme light|dark]`.
  With `--views n` (1..60) it draws n views, the shown one two thirds along, at all eight anchors
  with each of the three labels ([S-5405], the sizes in turn) and two edit-mode shots, and the
  overflow menu of the bottom-left icon-and-text and text-only shots; it prints each bar's box and
  flags one outside the work area.
- **[S-5400]** Each display's bar has a type (`ViewBarSettings.Type`, `ViewBarType`): **Inline** (the
  default, the bar above: every view the bar offers as a chip, side by side or stacked) or **Select**
  (only the shown view, [S-5401]; a click opens the list of the bar's views to pick another,
  [S-5402]), or one of the styles of [S-13400] (Dots, Previous and next, One button). Set by Display ▾ › View bar › Type ([S-3544]), after Show the view bar. At load an
  unknown type resets to Inline and is logged as a repair.
- **[S-5401]** A select bar is one raised button: the shown view, labelled as the bar is ([S-5405]),
  the name cut to the room the bar has, and a chevron; a display showing a view the bar does not
  offer reads "Views". Its tooltip says to click to choose a view. It is a row at every anchor, so
  its room is the work area's width (`ViewBarRules.IsVertical` / `Room` with the type). Anchors,
  sizes, the edit-mode grip and drag ([S-913]), placement inside the work area ([S-909]), the hidden
  preview ([S-907]) are the inline bar's. In edit mode the button takes
  the keyboard like a chip (F6, Enter / Space opens it).
- **[S-5402]** A click opens the bar's one menu (`ViewBar.ViewMenu`, the overflow chip's menu of
  [S-918]): `ViewSwitchRules.MenuViews` lists every view on the bar for a select bar (the views the
  bar offers, [S-908], in the user's view order), the views left off for the overflow chip. Every
  row has the view's name, with its icon in its colour, or with text only its colour dot
  ([S-5406]); in bar order, the shown one ticked and focused; a pick shows that view on this
  display ([S-19]). It opens into the display and scrolls within the work area there (`MenuSide`,
  `MenuHeight`). It is a standard flyout, opened and closed (a click outside, Escape, a pick) as the
  overflow menu is, with or without edit mode; arrows and Enter are the menu's own.
- **[S-5403]** Type-ahead in the menu: a letter moves to the next view after the focused one whose
  name starts with it, wrapping, so the same letter steps through them (`ViewSwitchRules.TypeAhead`;
  case-insensitive, no timer).
- **[S-5404]** `--render viewbar` draws the three labels inline (rows at M, L and XL; columns, icon-only and
  text-only; edit mode) and ends both sets with select shots (bottom left M, top right L icon only,
  bottom centre XL text only, left middle XL, right middle M text only, top centre M in edit mode),
  each closed and with its menu open (`…-select-…-menu.png`); `--theme` and `--lang` apply.
  `--render editbar --only bar` draws Display ▾ › View bar and its Type and Labels levels.
- **[S-5405]** Each display's bar has labels (`ViewBarSettings.Labels`, `ViewBarLabels`): **Icon and
  text** (the default: the view's icon or initials and its name), **Icon only** (the mark alone in
  one square, [S-911]) or **Text only** (the name alone, padded like a named chip). They apply to
  both types: the chips, the select button and the menu's rows, except that a menu row always has
  the name (a list of marks cannot be read). Set by Display ▾ › View bar › Labels ([S-3544]); at
  load an unknown value resets to Icon and text and is logged. Outside edit mode a chip has the
  view's name as its tooltip only where it does not say it (icon only); the view new displays start
  on keeps its note "(shown on new displays)" with every label, and edit mode keeps its tip of what
  a click, a drag and a right-click do (`ViewSwitchRules.ChipTip`). Chip widths are measured as drawn,
  so fitting and overflow ([S-917], [S-918]) hold for every label.
- **[S-5406]** Text only keeps a view's colour ([S-3810]) as a dot before its name (half the step's
  icon size), not as the name's colour: the name stays in the theme's text, so it reads on any
  card fill and in both themes, as the icon did beside it. A view without a colour has no dot; on a
  column (left and right middle anchors) every chip keeps the dot's room once one view on the bar
  has a colour, so the names start on one line (`ViewSwitchRules.Dot`). The menu's rows put the dot
  where the icon was (`ViewMark.Dot`). The flow follows the language, so in a right-to-left
  language the dot sits right of the name.
- **[S-13400]** **The view bar's styles** (owner, 2026-11-19: "the screen switcher should be overworked. add multiple
  variants from which the user can choose. also add a variant where you just have next or previous buttons or just
  one button that changes through the view"). The type ([S-5400]) is the bar's style, one setting, per display, in
  Display ▾ › the display's card › View bar › **Type** ([S-3544]): **Inline** (the default, reworked, [S-13405]),
  **Select** ([S-5401]), **Dots** ([S-13401]), **Previous and next** ([S-13402]), **One button** ([S-13403]). Stored by
  number (`ViewBarType`, the new ones after Select); an unknown one resets to Inline at load ([S-5400]). Every style
  keeps the bar's fill and stroke ([S-911]), its anchors ([S-909]), sizes, the hidden preview ([S-907]), the edit-mode
  grip and drag ([S-913]) and the views the bar offers ([S-908]). The styles with a chip per view (Inline, Dots:
  `ViewSwitchRules.HasChips`) stack at the side anchors ([S-910]), fit and overflow ([S-917], [S-918]) and drag to reorder
  in edit mode ([S-914]); the others show the shown view alone and are a row at every anchor (`IsVertical`, `Room`).
  The live preview is the bar itself: the Display page is open in edit mode, where the bar is always drawn ([S-907]),
  so a pick redraws it on its display at once. Tests `ViewBarStyleTests`, `DisplayMenuTests.S13400_`.
- **[S-13401]** **Dots**: a dot per view on the bar, Windows' pager look: round, the step's size (6, 8, 10 at M, L,
  XL, `ShellMetrics.ViewBar.Dot*`), in the view's colour ([S-3810]) or the tertiary text; the shown view a pill three
  dots long in its colour or the accent. Each dot's slot is the step's square across and the dot plus half a square
  along, so it is easy to hit, and lights subtly under the pointer; its name (with the default view's note) is its
  tooltip, its automation name the view's. A click shows its view; in edit mode a dot is a chip (dragged to reorder,
  right-clicked for the chip menu, [S-915], the keyboard of [S-1979]); outside edit mode a right-click lists every view
  on the bar by name ([S-5402]'s menu) to jump straight to one. The Labels setting does not apply (`UsesLabels`):
  its row is not shown while the type is Dots. Test `DisplayMenuTests.S13401_`.
- **[S-13402]** **Previous and next**: the shown view between two arrow buttons. The arrows are subtle squares of the
  step (chevrons, mirrored in a right-to-left language) whose tooltips name the view they go to ("Next view: Home
  office"); the label between them is the raised control, labelled as the bar is ([S-5405]), its name cut to the room
  left, and a click on it opens the menu of every view on the bar ([S-5402]) to jump straight to one. A right-click on
  any of the three opens that menu too. In edit mode each takes the keyboard: Enter / Space clicks it, Left / Up steps
  back, Right / Down on, and the focus stays on it after the switch.
- **[S-13403]** **One button**: the shown view, raised, labelled as the bar is, then where it stands among the bar's
  views ("2/4", the tertiary caption, `ViewSwitchRules.Position`) and a chevron pointing on. A click shows the next view
  on the bar, after the last the first; Shift+click the previous. Its tooltip names the view a click goes to and says a
  right-click chooses one: a right-click opens the menu of every view on the bar. In edit mode it takes the keyboard as
  the arrows do ([S-13402]).
- **[S-13404]** **Stepping** (`ViewSwitchRules.Step`): Previous, Next, the one button and the wheel step through the views
  on the bar ([S-908]) in the user's order, round from the last to the first and back, so a view the bar leaves out is
  never stepped onto; a display showing a view the bar does not offer steps onto its first (on) or last (back); with
  one view shown there is nowhere to go. **The wheel** over the bar, every style, in and out of edit mode, steps a view
  a notch (towards the user Next, away Previous; a tilt right Next): `ViewSwitchRules.Wheel` adds a touchpad's small
  deltas up to a notch (120) first and starts again from nothing when the turn reverses; handled, so nothing under the
  bar scrolls; not during a press on a chip or the grip. Each step is a switch through `ShowViewOn` ([S-19]).
- **[S-13405]** **Inline, reworked**: the shown view's chip, still the raised control ([S-911]), carries the accent pill
  Windows' selectors mark the picked item with, the edit bar's open entry's ([S-2321], `ShellMetrics.Bar.Pill*`, 16 × 3):
  at its foot on a row, at its start on a column. Every chip on a row keeps the pill's room under its words, so the
  names stay on one line.
- **[S-13406]** `--render viewbar` ends both sets with the styles' shots (`viewbar-dots-…`, `-arrows-…`, `-cycle-…`: a row
  and a side anchor each, M to XL, the labels where they apply, edit mode), each arrows shot also with its label's menu
  open (`…-menu.png`); `--only <prefix>` draws the shots whose name starts with it (`--only cycle`).
  `--render editbar --only display` draws the Display page's shots alone, `page-<theme>-display-type.png` with the Type
  (the styles) open.
- **[S-24620]** **A widget can stand on every view as one** (`IOnEveryView`; the View switcher's Show on every view). Views hold
  widgets of their own, so each view has one of it, and they share an id
  (`EveryViewId`). After every change and every undo step `EveryView.Follow` makes them one again by what differs from before the
  change, so no command knows of it: moved, sized, coloured or set on one view, all follow; deleted or cut on one, or switched
  off there, it goes from the others; a view made later gets it, last in the drawing order; a copy pasted beside it is another.
  A view arranged on another grid has it at the same cells across and down and the same part of the free room, so at an edge it
  stays at the edge. It may lie over what stands there, as any widget may. All of it is the change's own undo step
  (`WidgetShape.EveryView`), and it counts as one widget for the licence. Views belong to no display, so it is on every
  display's. Undoing that it is on one view only brings it back on the others as it is set now, not as it was when it left them
  (`EveryView.CameBack`). The showcase views leave it off. Tests `EveryViewTests`, `--check switch 1 <out.txt> --widget`.
- **[S-24621]** A card asks its display for the views (`IWidgetHost.Views`): all of them in order, the shown one marked, a change
  told once; show one (from the last press, as the bar), duplicate one, open one's settings. A preview has none.

Not ported: the original's chip "drag-over" highlight (the chip itself moves instead); the free-tier view-limit
tooltip on the bar (licensing refuses through `AllowCreate`). Debug render:
`Themia.exe --render viewbar <outDir>` draws the real bar, placed by the real rule, at nine
anchor/size/mode combinations on a stand-in display with a taskbar strip ([S-919] for many views).

## The Displays and Views pages (R4-NAV, R5-PAGES)

How a display is given a view, and the view rules the pages wrote. The pages themselves are gone:
every display's and every view's settings are the edit bar's Display and View menus (BAR-MENUS,
[S-3540]..[S-3548]). Rules in Core `DisplayPlan.AssignViews`, `ViewOps.Rename`, `ViewOps.SetColor`
(tests `DisplayPlanTests`, `ViewPerDisplayTests`, `ViewsTests`, `AppPagesTests`, `ViewsMenuTests`).

- **[S-1700]** Retired by [S-3800]: a view's group listed its widgets and held Add a widget,
  Duplicate and Delete rows.
- **[S-1705]** A display is never given a new view. The display pass (and import, delete and undo,
  which re-run it) gives every display without a valid assignment an **existing** view: the one
  chosen for new displays ([S-847]), else the active view. It is stored, so switching another display
  later does not drag this one along. A display that has a view keeps it. Views are only ever made by
  the user (Add view, New view, Duplicate). Was: each new display got an empty "Display n" view of its own.
- **[S-1707]** Renaming a view (View ▾ › the view › Rename…, [S-3542]) goes through
  `ViewOps.Rename`: the name is trimmed; blank, unchanged or an unknown view changes nothing. The
  view's line follows in place.

- **[S-3801]** No menu reorders by arrows where dragging exists: View ▾ ([S-3541]) and the view bar
  chip's menu ([S-915]) have no Move up / Move down.
- **[S-3802]** Keyboard reordering, the Windows way (the Start menu's pins): Alt+Shift+Up / Down on a
  focused view's line in View ▾ moves it one place (`ReorderKeys.Delta`: exactly Alt and Shift; with
  Ctrl, or an arrow alone, nothing). At either end nothing happens. The move runs after the key,
  through `AppHost.ReorderView` (one undo step), and the moved line has the focus again after the
  list is drawn again. The same drag and shortcut order every list of the menus (the engine's ordered
  lists, [S-3732]: an item takes another's place, `DeskListOrder.MoveTo`; the line's tooltip says
  how). No list or widget menu has arrow buttons or Move up / Move
  down / Move to start: in the Tasks and Habits widgets the keyboard lease carries the
  shortcut as `WidgetKey.MoveUp` / `MoveDown` (`WidgetKeys`), moving the focused task or habit.
- **[S-3810]** A view may have a colour (`ViewState.Color`, `#RRGGBB`, null = the theme's text colour),
  set in View ▾ › the view › Colour › (the one colour submenu, [S-3542]; `ViewOps.SetColor`:
  normalised, anything else refused, empty clears). Its icon or initials are drawn in it on the view
  bar chips (shown or not), View ▾, and Display ▾'s New displays show and Views on the bar (where a
  view without an icon shows the view glyph). Duplicate and undo carry it.
- **[S-3811]** On load a colour is normalised (`#abc` → `#AABBCC`); one that is not a colour is
  dropped (the theme's), with a repair line.
What needs a manual pass is BAR-MENUS' ([S-3548]).

## Notices, resilience and undo (WP4)

- **[S-880]** One notice API (`Services/Notices`: `Show`, `Info`, `Warning`, `Error`) for every
  transient message; callable from any thread, always logged at the matching level. The host draws
  each notice on the display under the pointer (else the first surface). Before the host starts and
  in a debug render a notice is only logged. The licence refusal ([S-1065]) and the audio "default not
  changed" ([S-1616]) are notices now (the flyout and the jump to Settings are gone).
- **[S-880a]** Host (`DesktopWindow.Notices`): a layer on the surface, mounted only while a notice
  shows and removed when the last goes; bottom-right of the work area, 16 DIP in from its edges,
  fades in where it lands (`EntranceThemeTransition` without offset;
  the others reposition). The surface stays
  non-activating; the notices paint and take clicks outside edit mode too, as everything inside the
  work area does ([S-851]).
- **[S-881]** A notice (`Core/Shell/Notice`) has a kind (Info, Success, Warning, Error), a title, an
  optional message, an optional single action, a key and a sticky flag. Drawn by `Shell/NoticeCard`
  as Windows 11 draws a notification, on the family's tokens: the severity glyph (16, centred on the
  title's line) in its role, the accent for Info and Success (no success green, [S-6706]), Caution
  and Critical for a warning and an error; the title BodyStrong, the message Body secondary right
  under it (4 lines max), the action as a button (on the title's line when there is no message, so
  "Deleted 3 widgets · Undo" stays one row; under the message otherwise), a close button of the
  header's 24 with its 16 glyph; 364 DIP wide (never wider than the work area), padded 16, 12, 12, 12 (the family's
  inset over and under, [S-881a]), the raised sheet's opaque fill and the flyout's stroke (`ShellRole`). Its buttons
  never take focus.
- **[S-881a]** **A title alone is one line, centred** (owner, 2026-11-21: "the toast on the bottom right has a weird
  shape if there is not desctiption in it, the spacing on the bottom is too big"): a notice with no message
  (`Notice.OneLine`) has its glyph, title, button (on that line) and close button all centred on one line, the same 12
  over and under it, and no empty row under it (until then its parts hung from the top, the button 4 over the title, and
  16 stood under it: 12 over the title, 24 under it with a button). With a message each part stands from the top as
  before, 12 over the title and 12 under the last line or the button. A notice has no progress shape. `--render notices
  <outDir> [--theme light|dark]` draws every shape (a title alone, with its button, over a message, with a message and a
  button) beside the stack. Tests `NoticesBootTests.S881a_`.
- **[S-882]** `NoticeStack`: at most 3 at once, newest at the bottom; a fourth pushes out the oldest
  non-sticky one; a notice with the key of one showing replaces it and becomes the newest ("undo"
  notices replace each other, "license" refusals too).
- **[S-883]** Lifetime: Info/Success 4 s, Warning 6 s, Error 8 s, +3 s with an action; sticky means
  until closed or acted on. The timer stops while the pointer is over the notice and restarts in
  full when it leaves. Acting on a notice or closing it takes it down.
- **[S-884]** Undo history (`Core/Model/UndoLog<T>`, `LayoutHistory`): bounded at 100 steps, newest
  first; recording forgets the redo side; undo moves the current state to the redo side. `Mutate`,
  the single write path, commits every change to it with an `UndoAction`; the end of a drag (`Move`,
  a whole multi-selection as one step) and of a resize (`Resize`) land through `Land` ([S-15662]).
  A commit records a step only when the arrangement changed, so design, widget settings and view
  switches record nothing. Steps: Change (settings-page header/surface/title, view name/icon), Add,
  Delete, Move (drag, cut-paste, Move, hand-off to another display), Resize, Paste (copies,
  Duplicate), Arrange (front/back), AddView, DeleteView, DuplicateView, ReorderView.
- **[S-885]** Ctrl+Z undoes, Ctrl+Y and Ctrl+Shift+Z redo, in edit mode and on the locked desktop while the
  desktop has the keys (its icons', [S-5545]; one history, [S-5597]). Ctrl+Z during a
  placement cancels the placement. Each step shows a keyed "Undid …"/"Redid …" notice offering the
  opposite; with nothing to do, "Nothing to undo"/"Nothing to redo". Deleting widgets or a view
  shows "Deleted …" with Undo (Delete still asks nothing first). A notice's Undo/Redo acts only while
  the history's `Version` is the one it was offered at; otherwise it says the desktop changed and
  points to Ctrl+Z.
- **[S-886]** A step restores the arrangement (`LayoutShape`): views (id, name, icon, colour, which desktop icons they
  show, order) and every widget's z-order and whole instance but its config (`WidgetShape`: a copy keeping its id, so its
  kind, geometry and its own look: background, background image, item background, item text colour, scale and
  alignment; a fence's items, [S-13010]; where its title bar stands, [S-24996]). One copy does it, `WidgetInstance.CopyArrangementFrom` (the snapshot, its
  restore and `Clone`), and one comparison, `SameArrangement`; `StateCopyGuardTests.S886_` walk the stored properties
  and fail on one either leaves out. Not content: a widget that
  survives keeps its current config (text typed after a move is not taken back) and its instance
  (its card stays). A widget brought back gets the config it had (held by reference, never copied).
  A view brought back returns to the displays that showed it; every reference to a view that goes is
  repaired as a delete repairs it ([S-902]); a display left without a view is given an existing one
  ([S-1705]; not a step).
- **[S-887]** Drift (a layout change made without a commit) is folded into the next step, or recorded
  as its own Change before an undo; never lost under a restore. The view the system assigns to a new
  display ([S-1705]) is adopted without becoming a step. Import and reset clear the history.
- **[S-888]** Not undone: widget content and settings-page config, the app-wide appearance, preferences, display
  switches and scales, view-bar settings, which view a display shows, and a view bar's visible-view
  list after a view delete is undone (the view returns hidden from bars that listed it).
- **[S-889]** A change that throws is **taken back whole**. `Mutate`'s sequence (the change, the fences shown by a
  rule, then the settle: the desktop's icon look, the refits, the work areas, the fences laid; the commit to the undo
  history; the save asked for) is Core's `StateWriter.Write`. It takes the state's bytes and its views and widgets
  before the change; when the change or the settle throws, the state is made what it was (every view and widget the
  same instance with its values back, a config the same object unless the change wrote into it, everything else of
  the state as it was: `ViewState.CopyFrom`, `WidgetInstance.CopyArrangementFrom`, `AppState.CopyFrom`, guarded by
  `StateCopyGuardTests`), nothing is committed and no save is asked for, the error is logged, the notice "That didn't
  work" says everything was put back, the desktop's icon look in force follows the state again and the surfaces draw
  it. An import or a reset taken back so says under its line why nothing changed ([S-3576]). Test `StateWriterTests.S889_`. *(Until
  2026-11-20 the change was logged as "may be partially applied" and carried on: a bug in any command persisted a
  torn layout and made it an undo step.)*
- **[S-15660]** **A change tells what it changed, and the surfaces draw that** (audit 2026-11-21: every change re-applied
  every card's config and design on every display). The writer marks the state after every write (`StateMarks`: each
  widget's rect, own look, config object and config document, a fence's items; each view's name, icon, colour, desktop
  icons and widgets' order; which view each display shows; the design's and the preferences' documents) and tells the
  difference from the marks before (`StateChange`: the widgets whose config, look or presence changed, the ones that moved,
  whether the design or the preferences moved, whether it is drawn whole). A config written in place since the last write
  (a widget's page writing into it, then asking for the write) is that widget's change. What the writes changed waits in
  the writer until the surfaces draw (`StateWriter.TakeChange`: a change made with no relayout is drawn with the next). A
  kept card applies its config again only when its widget changed or the preferences moved, and is painted again
  (`WidgetCard.ApplyDesignChange`: text size, then the design) when the design moved; every card is still laid where it
  stands. An undo step, a change taken back, another view shown on a display and every other redraw are drawn whole
  (`StateChange.All`). Tests `StateChangeTests.S15660_`.
- **[S-15664]** A change that touched no arrangement (`StateChange.Arranged`: no widget moved, added, removed or given
  another look or config object, no fence's items, no view's name, icon, colour, order or widgets' order) and did nothing
  outside the state takes no snapshot for the undo history: design, preferences and widget content record nothing, as
  before ([S-884]), without copying the layout to find that out. Test `StateChangeTests.S15664_`.
- **[S-15662]** **One landing path** (audit 2026-11-21: a gesture wrote the live state's rects itself, then committed
  through one of three paths, one of them past the fences, the refits and the settle). A card shows a gesture in its
  live rect alone; the gesture's end hands the host what lands (`AppHost.Land(surface, [Landing(id, rect, config)],
  undo)`), which writes it inside one `Mutate`: a drag of the whole selection, a resize, a block resized by the
  selection's frame and a run of held arrows ([S-1972]: one step, the run's rects kept by the surface till the arrow
  comes up) are one step each, the icons among them landing in a fence or out of one ([S-13041]), and the surfaces lay
  again what moved ([S-15660]). A widget's page writes into its config and lands it the same way. There is no other
  commit of geometry.
- **[S-15668]** A surface's metrics (its display in DIPs at its scale, the area every display showing its view holds) are
  made once and kept: made again when its scale, its display or its view is another, and forgotten by every change of the
  state, an undo step, a change taken back and a display pass. A drag step reads them many times.
- **[S-15666]** **A view's fences are looked up once per change** (audit 2026-11-21: which icon each key has and which fence
  holds each icon were rebuilt on almost every question, a move's every pointer step among them). `FenceIndex` holds a
  view's fences in order, each item's icon by key, the fence that holds each key and the icons the fences hold with their
  place; the host keeps one per view until the next change of the state or undo step (`AppHost.FencesOf`; inside a change
  it is looked up afresh), and a move's drop cell, the fences' hidden icons, the paint order and what stands for a fence
  read it. Each fence rule that changes a view looks its fences up once per call. The collect of the fences that show by a
  rule ([S-13022]) runs only when the desktop's listing or what it reads of the fences (their order, sources, rules and
  items: `DesktopFences.CollectStamp`) is another than when it last ran: run once it leaves nothing for a second run, and an
  item taken out by hand changes the items, so it still comes back while it matches. Tests `FenceIndexTests.S15666_`.
- **[S-15667]** **The room taken on the grid is looked up by cell** (`Occupancy`): every rect is filed under the grid cells it
  reaches, so a free spot (`DesktopGrid.FirstFree`, `NearestFree`, an arrival, auto arrange, the settle's and a rescale's
  lay) asks only the rects under the cells its box covers, never every widget for each of the grid's spots; the answer is
  the one overlap rule's, the first rect added in the way. Tests `FenceIndexTests.S15667_`.
- **[S-890]** Crash-loop guard (`Core/Storage/BootGuard`, `boot_attempts` beside the state file):
  bumped atomically before the surfaces are built, deleted once every surface has loaded and laid out
  its cards. The 3rd start in a row that never got that far is safe: every card shows "Paused:
  Themia started in safe mode." with Start, and a sticky notice offers "Start widgets" (all of them;
  the start then counts as good) or a reset in ⚙ › General ([S-3578]). Fails open: an unreadable counter
  is a normal start; a corrupt one starts over (logged).
- **[S-20080]** A start is good once none of the surfaces **up now** still waits to lay out (`StartWatch.Surfaces`, asked
  afresh when one lays out, is held by game mode, and after every display pass). The surfaces of the start used to be
  counted down once: one closed before it was drawn (a display re-reported at sign-in) never answered, the good start stayed
  on record as failed, and the third of those paused every widget. Tests `NoticesBootTests.S20080_`.
- **[S-20081]** Safe mode ends when no paused card is left on any display, by "Start widgets" or by the cards' own Start:
  the count is cleared and the notice goes. It used to end by the notice's button alone, so with the widgets started one by
  one the next view switched to, and every later start, came up paused again. Test `NoticesBootTests.S20081_`.
- **[S-891]** Widget error boundary (`WidgetCard.Fault`): a view that throws while created, bound,
  attached, given new settings, or on a tick is detached and replaced by an error card. The ticker
  routes the faults of subscriptions made inside a card's `CatchFaults` scope (Attach, ApplyConfig)
  to that card; a fault on the first tick during Attach counts as an attach failure, a later one
  swaps on the next UI-queue pass. The card keeps its header (the view's trailing part goes) and
  shows the message in place of its face ([S-18670]; at the top inset
  without a header above): the caution warning, "This widget stopped working." and Retry, and under
  it Details, a standard button opening a flyout with the exception type and
  message (scrolling past 240 DIPs) and **Copy**, which puts the widget's kind and the whole
  exception with its stack on the clipboard, through the log's redactor ([S-983]). The flyout is a
  windowed popup, never cut off at the card's edge (user
  report, from when the surface's region traced the cards). Logged with the widget id and kind. Retry builds the view again in place. On a small
  card the sentence shortens to "Stopped working.", then "Stopped", as every message's ([S-22522], [S-22523]). Safe mode's paused card
  ([S-890]) is the same row with the pause glyph, "Paused: …" and Start.
- **[S-892]** ⚙ › General › Reset all settings… (asked first, [S-3578]): the current state is written to
  `state.before-reset-<stamp>.json` beside the state file (if that fails nothing changes and an error
  notice says why), then views, widgets, appearance and preferences become a fresh profile's (Start
  with Windows is kept, as on import); the undo history is cleared; what was kept, and where, under the line ([S-3576]). Accounts,
  notes, tasks and habits are separate files and are kept.
- **[S-893]** First-run desktop (`AppState.CreateDefault`, also what a reset and a corrupt-state
  recovery show), the maker's own two views (user requirement), so switching views is discoverable:
  named Home and Work (translated, `shell.view.homeName`/`workName`); Home is active. Made on the 2560×1440 grid
  (256 × 144 cells, [S-20890], 139 rows of it visible, [S-20903]) and scaled to each display as any view ([S-20891]). In cells: Home, clock first:
  Clock (digital, no seconds, no date, aligned right) top right (224, 1, 31×13), Weather now left of it (204, 1, 19×13), both
  transparent; CPU, Memory, GPU and Network as graphs on cards down the right edge (x 224, y 94/105/116/127, 31×11: they
  touch, so they join to one card). Along the top centre, six 6×6 quick-setting tiles from x 110: Do not disturb, Color
  filters, Night light, Airplane mode, Bluetooth, Wi-Fi. Top left the fence of the desktop's icons ([S-24808]) (1, 1, 60×64),
  under it the introduction ([S-24807]) (1, 66, 60×58). Work: Clock (digital, transparent, aligned right) top right (232, 1,
  23×12); Calendar (month, as a wall calendar) (1, 1, 80×71), Tasks (list) (81, 1, 51×71) and Notes (132, 1,
  51×71), each with its header on top and the default background; no desktop icon stands there until one is moved there ([S-24950]). Nothing in it is anyone's data:
  the weather is the device's place's ([S-24809]), Calendar and Tasks show Set up until an
  account exists ([S-1860]), the notes are made on first show ([S-1346]), every id is new on each
  call. Every widget is inside the screen, none overlaps another, and load validation changes
  nothing. The two views and 18 widgets fit the free tier ([S-1065]), with room to add a widget.
  The seed is data (`FirstRunDesktop`): widget ids, grid rects, bare or not, and each widget's
  differences from its default config as a JSON fragment in the state's own shape, built through the
  descriptors and the state's JSON and then copied (so an own desktop icon's id is new, as a paste's is).
  It names no config type; a seeded id this build does not have is left out and logged.
- **[S-24810]** **A cell off the edges** (owner, 2026-12-30: "the system graphs should be shown as cards with one cell distance from the
  screen edges", "the clock should be transparent with one cell distances as well, it should be right aligned"): every widget
  of the first-run views keeps one cell of wallpaper to the screen's sides, its top and the taskbar. Test `NoticesBootTests.S24810_`.
- Not ported: the original's pending-operation framework (an operation that resolves later; nothing
  here records one yet, and file operations will add their own step when they need it), and
  per-window boot counters (one process here, so one counter).

## Icon picker and showcase views (R4-ICONS)

The icon a view is given, chosen from the whole Segoe Fluent Icons set, and a Debug tool
that puts every widget on the real desktop at its min, natural and max. Owning files: Core
`Icons/FluentIcons.cs` (+ the generated `FluentIconData.g.cs`, from `scripts/fluent-icons.py`),
`Icons/IconSearch.cs`, `Model/ShowcaseViews.cs`, `Geometry/SizeFit.cs` (`CheckedAt`); App
`Shell/Pages/Inputs/IconPicker.cs`, `Shell/Gallery/IconPickerRender.cs`, `Shell/Gallery/ShowcaseCommand.cs`. Tests
`IconSearchTests`, `ShowcaseViewsTests`.

- **[S-1800]** The picker offers every glyph of the WinUI Gallery's icon list (about 1,500: name, code
  point, tags; MIT, `THIRD-PARTY-NOTICES.md`), compiled into a C# table: no file and no JSON is read
  at run time. A choice is stored as the glyph itself, as before ([S-703]); a tooltip names a glyph
  by its Gallery name with the words spaced ("Global Nav Button").
- **[S-1801]** Thirty-two suggested icons (home, work, games, music, …: the former curated set) come
  first when nothing is typed, carry a name in every language, are found by that name and by the
  English one ("Zuhause", "home"), and win a tie in the ranking.
- **[S-1802]** Search (`IconSearch`): case- and accent-insensitive; every word of the query must
  match the name, a tag, a suggested icon's names, or the four-digit code point ("e80f"). Best
  first: code or whole name, name prefix, a whole word of the name, a word prefix of the name, a whole
  tag, a word of a tag, a tag prefix, then a substring of the name, then of a tag; ties go to a
  suggested icon, the shorter name, the lower code point. An empty query lists every icon. A query of
  punctuation only ("$") is matched whole against the tags.
- **[S-1803]** The picker (a view's Icon in its card on the Views page, a widget's Icon on its page) is built when it
  opens, inline in its card, Karpo's ([S-13605]): the search box across the top, over a virtualised grid of 40-DIP
  squares (as many across as the card is wide), 400 high whatever a search leaves, scrolling inside; its first square
  the default (Karpo's cross). Typing filters at once; Enter in the box takes the best match (the default with nothing
  typed), Down moves into the grid; arrows, Home/End and Page keys move in the grid and Enter or Space picks. The
  current icon (or the default) is selected and scrolled to. No match says so in the grid's place, which keeps its
  size. Debug render: `Themia.exe --render iconpicker <out.png> [--search text] [--theme light|dark] [--initials]`.
- **[S-24823]** The open picker holds one height of its grid ready around the one seen (`IconPicker.ReadyScreens`), not Windows' four: those made
  some 450 squares more on the UI thread right after the card opened, about twenty late frames, just as the icons were first scrolled (public
  issue 221). `--check icon-picker`.
- **[S-13605]** The owner (2026-11-19): *"make the icon picker like it is in karpo"*. Karpo's (`karpo-app`, docs/widgets.md
  §249, §306, §682): **one grid, no headings** (alike glyphs together, `FluentIcons`' order, no categories: Karpo
  dropped its six headings in §306), **dense** (40-DIP squares of the 20 glyph, no names under them; a name is the
  square's tooltip and its name to a screen reader), the **search over it** across the picker's width, **one height**
  (400, Karpo's `PickerHeightDip`) so the card and the page under it never move while typing, and the **cross first**:
  the default (a view's initials, a widget's own glyph), "Initials (WK)" or the default's name in its tooltip, ringed
  while no icon is chosen, so an icon is cleared one way everywhere; a search leaves only the glyphs that match, without
  it. The row's head rings what holds ([S-24844]).
- **[S-1810]** Showcase views: one view per widget kind in the registry's order (by id, [S-6902]), named after the widget
  and with its glyph as the view icon, holding three default instances of it, at its min, natural and
  max ([S-2448], each with the config that size means, [S-11601]). Each cell is the size times the
  display's content scale ([S-850]) plus the widget gap, so the content lays out at exactly the size.
  The cells are packed tallest first, lowest-then-leftmost, inside the work area less 16 DIP, without
  overlap, on whole DIPs.
- **[S-1811]** Ids are derived, not random: `showcase-<kind>` for a view, `showcase-<kind>-<size>`
  (`min`, `natural`, `max`) for a widget, so a rerun produces the same ids.
- **[S-1812]** When the three do not fit one work area (a note's max on a 640 × 480 display, for one),
  the rest go on further views of the same kind ("Notes (1)", "Notes (2)", ids `showcase-notes`,
  `showcase-notes-2`). A size larger than the whole work area is shrunk to it.
- **[S-1813]** A rerun replaces the showcase rather than adding a second: the fresh views go to the
  end, an old one whose id comes back is replaced (a display showing it keeps it), one that does not is
  deleted with its references repaired ([S-902]). Widgets the user added to a showcase view go with it.
- **[S-1814]** Only through a Debug-build flag, never the app's UI:
  `Themia.exe --render showcase-views [<statePath>]` (default: the app's own state file) lays the views out
  for the primary display, writes the file atomically through the store and exits. Exit 0 written,
  2 no display, 3 refused because a copy of Themia is running and the target is the app's own state
  file (that copy owns it and would overwrite the change), 4 the file is not a state document (left
  untouched), 5 the write did not land. A missing file starts from the default layout. The free tier's
  limits ([S-1065]) are not involved: they gate creating in the running app, a loose build is
  unrestricted ([S-1064]), and nothing over a limit is ever hidden or deleted.
- **[S-1815]** A kind with styles ([S-6000]) gets one showcase view per style, in its menu order,
  named "<widget> · <style>" (ids `showcase-<kind>-<style>`, `showcase-<kind>-<style>-<size>`), every
  widget of it in that style, so each look can be gone through at its min, natural and max. A kind without styles
  keeps its one view.

Needs a manual pass: the picker's keyboard path inside the real flyout (Down from the box, Enter,
Escape), and the showcase views on a real desktop (each size at
the display's scale, the second page on a small or scaled display, the refusal while the app runs).

## The Set up button (R5-SETUP)

Owning files: `Themia.Core/Widgets/WidgetSetup.cs`, `Themia.App/Shell/WidgetCard.Setup.cs`,
`Themia.App/Widgets/SetupPrompt.cs`, `DesktopWindow.RequestSetup`, `PageView.OpenSetup`; tests
`WidgetSetupTests` (module host). The section also records the removal of the debug widget
gallery ([S-1863]).

- **[S-1860]** A widget that can show nothing useful until it is configured needs setting up, decided
  for every kind by one pure rule, `WidgetSetup.Needed(config, signed-in features)`, which asks the
  widget's own config (`ISetupRule`, [S-6906]): Countdown with no
  target ([S-6036]); Quote with no quote left; Feed with no feed
  address; Stocks with no symbol; Contact with no one picked ([S-20521]); Weather (now and forecast), Air quality and Rain with no place; Video stream with no
  address; an own desktop icon that opens nothing yet (no target and no layout, [S-9511]; a desktop item never waits); Pictures with no folder (folder source) or no
  file (file source). "Nothing right now" (no unread
  mail, no events today, an empty folder) is not setup, and neither is set-up-but-wrong (a symbol
  that is not one, a folder that is gone): those keep the widget's own sentence. Widgets that start
  with seeded content (quotes, the Sun's and the Moon's place, the folder
  widget's profile folder) never ask until it is emptied. Habits and a local task list are started
  from the widget itself and do not ask.
- **[S-1861]** An account widget needs setting up while no signed-in account offers its feature: Mail,
  Calendar, Contacts, Tasks (account source only). The features are the union of the signed-in providers' (`WidgetSetup.Offered`); an
  account that needs signing in again still counts (the widget says so itself, with the Accounts link).
- **[S-1862]** Such a widget's Set up is the message base in the set-up tone ([S-18670]): its sentence, Set up as the
  accent action, laid in the whole card (the stack, the centred row or the line by the card's size, WR-52), the view
  hidden under it (owner, 2026-12-10, WR-44: "it should show a separate base design of the error message or of the
  setup prompt"). A kind waiting for setup is never under the message's least ([S-18674]).
- **[S-22211]** A view reaches the same place through `IWidgetSurface.RequestSetup()`, for a message whose way out is a setting of the
  widget's own ("The folder Projects was not found": Choose a folder). The card hands it to its host as its Set up button does; a
  preview does nothing. Tests `SurfaceSetupTests`.

- **[S-1863]** There is no widget gallery: no `--gallery` window, no `--render gallery` render, no
  toolbar entry, and no `#if DEBUG` sample data inside widget views or services. A widget's layout at
  its min, natural and max is checked on the showcase views ([S-1810]) on the live
  desktop, or off-screen with `--render widget` (one card at each, default config, [S-1917]); the other debug render flags (`--render editbar`, `--render picker`, `--render viewbar`,
  `--render notices`, `--render menu`, `--render iconpicker`, `--render motion`, `--render layout-editor`) stay and
  draw widgets with their default config. The tags that described the gallery's fixtures are retired.

Needs a manual pass: the button on the live desktop outside edit mode (an option widget: edit mode
on, the widget selected, its menu open at the line beside it, a search's box taking typing; an
account widget: ⚙ › Accounts on that display, at Add account with no account), and the button going
away when an account is added.
