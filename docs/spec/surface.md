# Working with widgets

Selection, placement, keys, menus, links between widgets. How the tags work: [SPEC.md](../../SPEC.md).

## Keyboard lease (WP11)

The desktop surface is `WS_EX_NOACTIVATE`; a widget that is typed into or navigated with keys gets
the keyboard through one lease. Rules in Core `KeyboardLease<T>` / `WidgetKeys` (tests
`KeyboardLeaseTests`), carried out by `AppHost.Keyboard.cs` and `DesktopWindow.Input.cs`.

- **[S-800]** One lease, app-wide, one holder. Outside edit mode a press anywhere in a card (handled
  presses too) asks for it: a view implementing `IWidgetKeys`
  takes it, any other press ends the current holder's lease, on any display. The holder's surface
  drops `WS_EX_NOACTIVATE` and becomes the foreground window; the z-order controller keeps it on the
  desktop. If Windows refuses the foreground the lease is dropped at once (logged), so the surface is
  never left activatable for nothing. Preview cards never take it.
- **[S-801]** Text boxes ride the same lease: `IWidgetSurface.RequestTextInput(true)` on focus grants
  it to the box's widget, `false` on blur ends it — except for a widget with keys, which keeps the
  arrows after its editor closes. Focus moving between two widgets' boxes hands over in either event
  order; a late blur from a previous holder changes nothing.
- **[S-802]** The lease ends on Escape (which also hands the keyboard back to the window that was
  foreground when the lease began, if the surface is still foreground), on a press on any other card,
  on the surface losing activation (Alt+Tab, another window; the session alone goes on, [S-24251]), on a press outside every surface
  ([S-815]), when the holder's card leaves its surface, on entering edit mode and when the surface
  closes. Only Escape gives the keyboard back: after a click elsewhere the click already put it where
  the user wants, and a launched app must not be raced. Every end moves XAML focus out of the old
  holder's card so no caret is left blinking; its view hears `WidgetKey.Escape` through the session
  ([S-813]), or directly when the session does not know the holder (a box focused without a press).
- **[S-803]** Keys: arrows, Page Up/Down, Home/End, Tab / Shift+Tab, Enter, Space, Delete, F2
  (Rename), F5 (Refresh), the Menu key / Shift+F10 (Menu), Escape. Ctrl and Alt chords are never widget keys
  (but the clipboard's, [S-1327], [S-6417], and the selection's Ctrl+arrows and Ctrl+Space, [S-6623]);
  Shift+Space and Shift+F2 are not either. Shift+Delete is its own key (`PermanentDelete`), never
  Delete: only the desktop's items answer it, with the shell's own prompt ([S-5545]). A view returns
  whether it used the key; an unused key carries on (Tab still moves focus).
- **[S-804]** While a text box on the surface has focus, every key but Escape is the box's. Escape
  reaches the lease only when the box did not handle it (a search box that clears on Escape keeps it).
- **[S-805]** The keyboard is never taken without the user asking: only a press in a card or a text
  box getting focus can grant the lease.
- **[S-806]** Calendar (`HandleKey`, [S-1269]): Escape hides the cursor day.
- **[S-807]** Contacts ([S-1277]): the surface-wide press hook is gone; a click outside ends the
  lease and its Escape clears the selection, which now also covers a click in another app.
- **[S-808]** Tasks ([S-787]) and **[S-809]** Habits ([S-1428]): keys arrive through `HandleKey`
  (the per-row `KeyDown` / `PreviewKeyDown` handlers are gone); `UpdateKeyboard` asks only for an
  open editor. The lease ending while an editor is open forgets the row; the box's blur commits it.
- [S-811]: moved with the Gallery widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Gallery/`).
- **[S-812]** Tasks and Habits with the lease but no row focused: a movement key lands on an end
  (Up/Down/Home/Tab the first, End/Shift+Tab the last); Enter, Delete and F2 do nothing.
- **[S-813]** One interaction session, app-wide (Core `WidgetSession<T>`, tests `WidgetSessionTests`;
  `AppHost.Session.cs`, `DesktopWindow.Session.cs`): from a press on any surface until the user is done.
  It names the widget being worked in — every widget, keys or not — and is the one rule for when a
  selection or cursor goes: its view hears `WidgetKey.Escape` (`IWidgetKeys`) whenever the session
  leaves it, right after a `WidgetKey.Deactivate` when the user only went elsewhere ([S-24250]). A refused foreground ([S-800]) no longer drops the selection the click just made.
- **[S-814]** A press inside the active widget on its **background** (not an item, not a control, not a press a handler
  took) clears its selection; with Ctrl or Shift held (extending), or while the user is typing in it, nothing changes.
  Items are marked once (`WidgetItems.Mark`; Tasks, Habits, Contacts and Clipboard rows, Calendar days and events mark
  theirs). A press on another widget, or on the chrome (view bar), leaves the active widget: its selection clears, on
  any display.
- **[S-815]** The session ends — selection cleared, lease ended without giving the keyboard back — on
  a press outside every Themia window (the desktop, the taskbar, another app, empty surface that
  clicks through), on another app taking the foreground (unless it was Start or Search handing it
  back after our own click closed them, [S-938]), on Escape, edit mode and the widget going away.
  The outside press is heard by `OutsideClickWatcher`: a low-level mouse hook plus the foreground
  WinEvent, installed only while a session is open, on a thread of its own that only pumps messages
  (a busy UI thread never stalls the system's mouse), its callbacks catch and log, both removed on
  that thread. A hook because nothing else sees a press on the window that already has the
  foreground — on a desktop-widget app, usually the desktop.
- **[S-816]** The same signal closes menus: a press outside closes every open light-dismiss popup
  (item menus, the card menu, view-bar menus, the add menu, confirmations, flyouts) on every surface;
  a press on one surface closes the others' (its own light dismiss handles its own). Popups that are
  not light-dismiss (the scratchpad's full-screen page) stay. Live-check only: a Debug render cannot
  show light dismiss.

Not live-verified: focus taking, Alt+Tab, deactivation timing, IME.

Key routing was fixed after this section was written: the holder now gets its keys in the tunnelling
pass, before a `ScrollViewer` can take them ([S-860]).

## Widget keys (WIDGET-KEYS)

Every widget view's keys in one place. The maps are Core (`ListKeys`, `ItemCursor`, `KitKeys`, `CalendarFit.Key`,
`AudioRules`, `ControlKeys`, `TypeAhead`; tests `WidgetKeyMapTests` and the per-widget suites); the views implement
`IWidgetKeys` and only carry the answer out. Keys arrive through the lease ([S-800]..[S-812], [S-860]).

- **[S-1980]** Type-ahead (`TypeAhead`): characters typed within a second of each other build one
  prefix; the cursor goes to the first name starting with it, searching from the cursor itself and
  wrapping, ignoring case. One letter repeated ("ss") steps through the names starting with it. A
  control character never types; a space only inside a prefix (a lone Space is the widget's key). No
  match leaves the cursor, and the character is still used. Escape (every lease end) forgets it.
- **[S-1996]** Widgets deliberately without keys: Clock, Sun, Moon, Weather now and forecast, Stocks
  (nothing to navigate or act on), the seven power
  buttons (a single deliberate press; a key that shuts the PC down after a stray click is not
  calm), and the meters (their own lane, [S-1564]). A click on them never takes the keyboard. The scratchpad has one key, Ctrl+Z, after a click
  on a card that is drawn on ([S-24594]).
- **[S-1997]** Characters reach the holder through `IWidgetKeys.HandleText(char)` (default: unused),
  from the surface's `CharacterReceived` outside edit mode, on the holder's surface only, never while
  a text box has focus and never for a Ctrl or Alt chord (AltGr, which is both, types). A letter that
  is a widget key (M) reaches `HandleKey` first, then `HandleText`.

| Widget | Keys |
|---|---|
| Mail | Up/Down, PgUp/PgDn, Home/End move; Enter opens; Delete (where allowed); Menu; Esc ([S-1288]) |
| Calendars (month, week, day, year, agenda) | Left/Right and PgUp/PgDn page by the layout's unit (month, week, day, year, agenda page); Up/Down move the selected day a week (month, week); Escape lets it go; Home today; Enter first event ([S-1269], [S-2710], [S-3624]) |
| Contacts | Up/Down, PgUp/PgDn, Home/End; Enter writes or calls; type-ahead ([S-1277], [S-1983]) |
| Tasks | Up/Down, PgUp/PgDn, Home/End; Enter/Space tick; Delete; F2; Esc ([S-787], [S-1981]) |
| Habits | as Tasks, plus Tab/Shift+Tab wrap ([S-1428], [S-1982]) |
| Folder | the selection keys ([S-6623]: arrows grid aware, Shift extends, Ctrl+arrows focus, Space/Ctrl+Space toggle, Home/End, PgUp/PgDn, Ctrl+A); Enter; Delete; F2; Menu; Ctrl+C/X/V; Backspace; type-ahead ([S-1327], [S-1993]) |
| Desktop icon (both sources) | the desktop's keys over its one selection ([S-5541]..[S-5545], [S-5580]..[S-5585]): arrows by place, Shift extends, Ctrl+arrows focus, Space/Ctrl+Space toggle, Home/End, Ctrl+A; Enter opens; Delete, Shift+Delete; F2; Menu; Ctrl+C/X/V; Alt+Enter; F5; type-ahead; Esc ends the lease and keeps the selection |
| RSS | the kit's list map: Up/Down/Left/Right, PgUp/PgDn, Home/End; Enter opens; Menu; Esc ([S-1306], [S-7020]) |
| Clipboard | Up/Down, PgUp/PgDn, Home/End; Enter copies; Delete; Menu ([S-1444]) |
| Pictures (slideshow) | Left/Right; Home/End; Space pauses; Enter opens ([S-811], [S-1992]) |
| Mixer | Up/Down/Home/End rows; Left/Right, +/- step; PgUp/PgDn step 10; M/Space mute; Menu ([S-1225]) |
| Volume | arrows, +/- step; PgUp/PgDn step 10; Home/End 0/100; M/Space mute ([S-1226], [S-2733]) |
| Music | Space/Enter play-pause; Left/Right track; Shift+Left/Right seek 5 s ([S-1468]) |
| Pomodoro | Space/Enter start-pause; Right skip; Home reset ([S-1987]) |
| Screen time chart, donut, apps | Up/Down, PgUp/PgDn, Home/End move the linked cursor; Enter/Space select; Menu hides; Left/Right a day ([S-3307], [S-3334], [S-3344], [S-3354]) |
| Quote | Right/Space/Enter next; Left previous ([S-1990]) |
| Video stream | Space pause ([S-1991]) |

## Item selection (ITEM-SELECTION)

Selecting items in a widget looks and behaves as selecting icons on the Windows 11 desktop (user
request 2026-10-19). One rule set and one look for every widget whose items are selected: the
Folder ([S-1327]); Recent files with it, on the Folder's view ([S-20250]); the desktop's icons, of both
sources, are one selection of the host's over these rules ([S-5540]), drawn in a palette of their own
(`SelectionLook.DesktopIcon`, [S-5602]). *(Retired 2026-11-14: a shortcut's own selection of one,
[S-9505].)*
Owning files: SDK `Themia.Sdk/Widgets/ItemSelection.cs` (the rules), `SelectionBand.cs` (the
rubber band), `SelectionLook.cs` (the look's rule); SDK WinUI `Widgets/SelectionChrome.cs`
(`SelectionChrome`, `SelectionLabel`, `SelectionInput`). Tests `ItemSelectionTests` (`S662x_`).
Outside edit mode only: there the cards are inert ([S-1751]) and edit mode clears a selection.

- **[S-6620]** Clicks (`ItemSelection.Click`): a click selects the item alone and focuses it; Ctrl
  toggles it; Shift selects the range from the anchor (Ctrl+Shift adds that range). A click on the
  widget's empty space clears the selection (Ctrl or Shift held keeps it, [S-814]). The selection is
  kept by id against the order drawn (`SetOrder`): a redraw, a re-read or a search keeps what is
  still shown and drops the rest, focus and anchor included. Whether a click also opens is the
  widget's `ClickMode` (single: a plain click; double: a double-click), unchanged.
- **[S-6621]** A plain press on an item already selected changes nothing until the release
  (`Press`/`Release`), so dragging it drags the whole selection (the folder's files out); a click without a drag then selects it alone. A press elsewhere or with a
  modifier acts at once. The waiting press is the item's, by id: a redraw between the press and the release (`SetOrder`;
  the desktop lays its icons out again on every repaint) keeps it while the item is still drawn ([S-12954]).
- **[S-6622]** A right press (`Context`) on an item outside the selection selects it alone; on one
  inside, the selection stays and the item menu acts on all of it.
- **[S-6623]** Keys, with the widget's keyboard lease ([S-800]), one map (`ItemSelection.Key`):
  arrows move the focus and select it alone (a grid: Up/Down a row, Left/Right an item; a one-column
  list ignores Left/Right; Down past the last full row lands on the last item; Up from the top row
  stays); Shift+arrows, Shift+Home/End/Page keys extend from the anchor (Shift is read as the key
  arrives, `SelectionInput.ShiftHeld`); **Ctrl+arrows** move the focus only and **Space / Ctrl+Space**
  toggle the focused item (`WidgetKey.FocusUp/Down/Left/Right`, `ToggleSelection`: the lease's only
  Ctrl chords besides the clipboard's, [S-803]); Home/End, Page Up/Down; Ctrl+A selects all. The
  first key with nothing focused lands on the first item (End on the last). Enter opens, Delete,
  F2, the Menu key and Escape stay the widget's own. Type-ahead ([S-1980]) selects the match alone.
- **[S-6624]** The rubber band (`SelectionBand`) is **the desktop's alone** ([S-5544]; user decision
  2026-11-13: the surface is the whole desktop, so no widget draws a band inside its own box, and the
  folder's went, [S-6412]): a press on empty desktop that moves past the 5 DIP dead zone draws a band;
  every item whose box it overlaps at all is selected, live as it grows and shrinks (`Hits` over the
  drawn boxes). The band is one rectangle across the displays, inside their work areas ([S-5544]). Look: the highlight colour at 28 % under a solid 1-DIP border
  of it (`SelectionLook.Band`, `SelectionChrome.PaintBand`), above the items.
- **[S-6625]** How the band combines (`SelectionBand.Mode`, `BeginBand`/`Band`/`EndBand`): no
  modifier replaces the selection; Shift adds to the selection the band started with; Ctrl toggles
  each covered item against it (Ctrl wins with both), as the desktop's Ctrl+drag. Live: an item the
  band leaves again goes back to how it was. The focus goes to the last item covered.
- **[S-6626]** The desktop's own icons alone stay selected while another app is active, drawn inactive as Windows' desktop draws them
  (`DesktopSelection.Deactivate`); a widget's selection ends then ([S-24250]).
- **[S-24250]** **What is selected in a widget ends when the user goes from it** (owner, 2026-12-26: "when i select an item and then
  click away from it into the desktop it does not deselect the item properly. fix this for all widgets"): a press on empty desktop, on
  another widget, on the chrome or in another app ends it, for every kind by one rule (`SessionInput.Leaving`, sent by
  `AppHost.LeaveWidget`): `WidgetKey.Deactivate` first, so a file's name typed so far is kept as Explorer keeps it, then
  `WidgetKey.Escape`, which clears the selection and the cursor. No view can choose otherwise (until then the lists of files and the
  fences kept theirs, drawn grey, and the files a fence's search found stayed selected for good). A rename that ends after the user
  went does not select its file again. Escape, a press on the widget's own empty space ([S-814]) and edit mode clear it as before.
  A right-click in the widget keeps it. Tests `WidgetSessionTests.S24250_`; `--check deselect` drives every kind that takes the keys through
  each way out on a real host and surface.
- **[S-24251]** A window of Themia's own over the desktop (a widget's shell menu, its Properties, a question it asks) ends the
  keyboard lease and not the session: what it is about stays selected. Another app is told apart by the outside watch ([S-815]).
- **[S-24252]** A left press on any widget that is no desktop icon ends the desktop's selection of icons too, as one on empty desktop
  does ([S-5550]); Ctrl, Shift and the right button keep it.
- **[S-23755]** **An item is lit under the pointer only while the pointer is there** (owner, 2026-12-25: "when dragging in an item into
  a fence it still shows as selected even when i click away from the fence. only when i hover over it is clears the selection"): the
  selection was cleared, what stayed was the hover's light. While a card holds the pointer for its move XAML tells nothing inside it
  that the pointer came or went, so an icon that lands where the pointer is not (its cell in a fence) never heard it leave. While
  lit, an item now also asks every move, press and release of the surface whether the pointer is still over it
  (`SelectionChrome.Hover`, `SelectionLook.StillOver`), and a move on it lights it again. Tests `ItemSelectionTests.S23755_`;
  `--check desk-select` (into a fence, inside it, out, on the free desktop, several at once).
- **[S-6627]** The look (`SelectionLook.Ink`, `SelectionChrome`): each item's mark is one chrome border
  (`SelectionChrome.Wrap`: the hairline, the family's radius 4) over the whole of it, icon and name, laid behind its
  content (a row's mark under its Row block, over the row's full width; a cell's 4 around its lead and name, [S-6713]),
  so marking it moves nothing; it sits inside the item and over its item fill ([S-6513], painted once at rest), so the
  user's item background ([S-6562]) stays the item's rest and the selection is laid over it, behind the
  text; the text keeps its colour ([S-6540]). Colour: Windows' highlight (`UISettings` Highlight,
  `COLOR_HIGHLIGHT`; the contrast theme's in high contrast; #0078D7 if it cannot be read), a colour from data made a
  brush through the data entry (`HexBrush.Colour`, [S-6705]), the same
  in light and dark, recoloured when Windows' colours change. Opacities, fill / border: hover
  12 % / 35 %; selected 32 % / 65 %; selected under the pointer 40 % / 75 %; selected without the
  keyboard a neutral grey (#808080) 28 % / 42 % (34 % / 50 % under the pointer); the focus alone a
  65 % border; a drop target as selected under the pointer. Nothing at rest. The numbers are a
  `SelectionPalette`: `SelectionLook.Rows` is the file widgets' (these), `SelectionLook.DesktopIcon` the
  desktop icon's own, behind the whole cell ([S-5602]); it starts equal to Rows and is tuned apart from them.
- **[S-6628]** The focus shows (a border only, [S-6627]) only after keyboard use and while the
  widget has the keyboard (`ItemSelection.Cues`): a key that moves or toggles shows it; a press, a
  right press, a band, Escape and leaving hide it.
- **[S-6629]** A selected tile's full name (`SelectionLabel`): when the focused item is selected, its
  name is cut short and the widget has the keyboard (`SelectionLook.ShowsFullName`), the whole name
  is shown in an overlay over the tiles below (the band's layer, so no tile moves), on the default
  card's colour with the selection's mark, wrapped to the tile's width; it takes no presses. Not
  while renaming. Tiles only (the folder's Grid and Icons); rows keep
  trimming.
- **[S-6630]** Debug: `--render widget Folder … --state selected|inactive|fullname`
  draws two items selected, one under the pointer and the focus moved by Ctrl+arrows (`selected`), the
  same after the widget lost the keyboard (`inactive`) and a long name shown in full
  (`fullname`); the folder's `fullname` picks its longest name.
- **[S-6631]** **One icon slot** (`IconSlot`, Themia.Sdk.WinUI): every file item's icon (a desktop icon, a fence's found
  file, a folder's row and cell, a recent file, a drive's face) is one square of one side, the kind's placeholder (its
  glyph, an emoji, or none) under the picture: a picture the host has cached is laid in at once (no flash of the glyph on
  a redraw), else asked and laid in when it comes unless a newer ask or a cancel came meanwhile (the newest wins); the
  placeholder shows while there is no picture and stays when there is none; the picture's pixels are a drag's ghost
  ([S-5564]). A failing load is logged and the placeholder kept.
- **[S-6632]** **One desktop-icon cell** (`FileIconCell`): what is drawn as a desktop icon (the desktop item, a fence's
  own cells) is one composition in its item's box: the selection chrome behind it in its palette ([S-6627]), the icon
  slot ([S-6631]) at the desktop's icon size and its name laid by the icon layout (`DesktopCellLayout`, [S-13970]; a
  fence's own, [S-19950]), its
  hover through `SelectionChrome.Hover`. A desktop parity check (`--render desktop`, `--render drag`) draws the same pictures.

## View links (VIEW-LINKS)

Widgets share what the user points at and what they picked: a day pointed at in a calendar is marked in the forecast, the
screen time, the habits and the tasks, on every display (owner, 2026-12-26: "it should not highlight it in the same way as if
i hover over but it should highlight the event / day in question or darken the others. also cross widget / space"). Two looks
that are never the same: under the pointer the item's own hover; in the others no fill, the parts meant stay as they are and
the rest step back. Owning files: SDK `Themia.Sdk/Links/` (`ViewLinks.cs`: `LinkTopicId`, `LinkTopics`; `LinkBoard.cs`:
`LinkBoard`, `LinkMember`; `LinkTie`, `LinkUse`, `LinkEmphasis`, `LinkKeys`, `LinkInstants`, `LinkCardState`,
`LinkPartsState`); WinUI SDK `Widgets/WidgetLinks.cs` (`WidgetLinks`), `LinkLights.cs` (`LinkLights`, `LinkLook`),
`LinkCard.cs`, `CardLinks.cs`, `LinkShade.cs`, `Meters/MeterFeed.cs`; App `AppServices.Links`, `IWidgetSurface.Links`,
`IWidgetCardHost.Links`. Tests `LinkRuleTests` (what means what, and when), `ViewLinksTests` (`S33xx_`),
`ViewLinksLookTests` (`S119xx_`), `ViewLinksCardTests` (a whole card), `ViewLinksOneItemTests` (the parts of a widget),
`ViewLinksConformanceTests` (Modules); `--check links` on two stand-in displays ([S-24557]).

The board:

- **[S-3300]** There is one **board** (`LinkBoard`, `AppServices.Links`) for every widget shown, whatever view and display it
  is on ([S-24550]). A widget reads it from `IWidgetSurface.Links` in Attach, joins it (`board.Join()` gives a `LinkMember`)
  and disposes the member in Detach. A debug render's host has one board for all its cards.
- **[S-24550]** One board for all displays (owner, 2026-12-26: "also cross widget / space"): a hover and a pick are the user's, who has
  one pointer, so a day pointed at on one display is marked on the other, a view of its own or not. *(Until then a board per
  view id, so two displays with two views shared nothing.)*
- **[S-3301]** Topics are typed and closed: `LinkTopics.X` is a `LinkTopic<T>` with a `LinkTopicId`
  member and a lifetime; the value is a record (`AppLink`, `DateLink`, `RangeLink`), so setting the
  same value again is no change. A topic is added in `LinkTopics` with its enum member, nowhere else.
- **[S-3302]** Two lifetimes. **Hover** is ephemeral: set on pointer enter (or a keyboard cursor
  move, [S-3307]), cleared on leave. **Sticky** (selection) stays until a member changes or clears it:
  `Toggle` selects a value, or clears it when it is already the selection (a second click on it);
  Escape and a click on the widget's empty space clear it. Nothing is persisted: a restart starts with
  nothing selected (it is a pointer gesture, not a setting).
- **[S-3303]** A member never hears its own change; it applies its own state first, then publishes.
  `member.Watch(topic, handler)` hears every other member's change with the topic's value as it is
  then (null when cleared). One handler per topic per member.
- **[S-24535]** A hover is its owner's at once and the others' once the pointer rested (`LinkBoard.Rest`, 80 ms after its last
  change; one held timer in the host, `Settle`): crossing a month's days tells nobody anything, and between two days that are rested
  on the first stays until the second takes its place. A pick is told at once.
- **[S-24536]** A menu opening lets go of every hover, at once (`ItemMenu.Opened`, `LinkBoard.LetGo`): what is under it is not pointed
  at any more. What is picked stays.
- **[S-3304]** A hover belongs to the member that set it: only that member's clear takes it away (a
  late "pointer left" in one widget never clears what another lit since), and a member that leaves
  (Detach) takes its hovers with it, telling the rest. A selection can be cleared by any member and
  survives its setter leaving. A disposed member is inert: every call is a no-op.
- **[S-3305]** A view switch detaches the old view's widgets, so its hovers clear; what is picked stays on the board, in memory,
  and the widgets of the view shown next follow it: a picked day goes with the user from view to view until it is let go.
- **[S-3306]** UI thread only, no lock: every member is a widget view. Handlers run in member order
  over a copy, so a handler may join, leave or publish another topic; a handler that throws is logged
  and the others still hear the change.
- **[S-3307]** A widget holding the keyboard lease ([S-800]) that moves a cursor over linked items
  publishes the cursor as the hover, and Enter / Space as the selection, exactly as the pointer does.

What is meant, and the one look, everywhere ([S-6706]: the family's item layer and accent; no hue of its own):

- **[S-24530]** Every part a widget draws says what it **is** and what it **belongs to**, by topic (`LinkTie`): a calendar's cell is
  its day; an event is itself and belongs to its days and its organiser (`CalendarShare.Ties`), a mail to its sender, a task to the day it is due, a
  notification and one audio session to their app. The pointer on a part publishes all of them, what it belongs to as *near*.
- **[S-24695]** **A card with no day in it takes no part in one** (owner, 2026-12-28: "when i hover over teh calendar it highlights weather summary. why?",
  and to stopping it: "Yes, stop it"): the weather now, the rain, the sun, the moon and a weather reading of now were marked whole while today was pointed at, and
  nothing on them said why. A weather reading set to a day ahead still belongs to that day.
- **[S-24531]** A part is **meant** when another widget points at a value of it and one of the two **is** it (`LinkTie.Meant`). So a
  day means everything of that day, and an event itself and its day, never the other events of the day ([S-11965]). A widget that holds a
  part meant keeps it as it is and every other part of it steps back, a part that is nothing on the links too (`LinkPartsState`).
- **[S-11900]** A widget that holds no part meant changes nothing: no dimming, no mark.
- **[S-11901]** Under the widget's own pointer a row, a cell or a column has the item layer's hover fill and nothing else of the
  widget changes. The part that is the thing picked has the selected fill and the accent pill at its start
  (`FamilyShape.LinkPillWidth` × `LinkPillHeight`, 3 × 16, round, centred in the side inset), in every widget (`LinkLook.Row`).
  What another widget points at never fills anything.
- **[S-24532]** One look for every form, rows and marks alike: what is not meant goes to `FamilyShape.LinkPointed` (0.8) of its
  own opacity (owner, 2026-12-28: "the lighting up should not be that prevalent. it is more to see lightly ... it should not really visually highlight anything"):
  a hint for the eye that looks for it. Until then it was 0.4. Headings of a list and the hours of a day stay as they are. The same in light, dark, Liquid
  glass and high contrast: it is a strength, no colour.
- **[S-24533]** A card that is one thing (the date, a countdown, a drive, the next meeting, a desktop icon) has no other part to step back, so what another
  widget points at changes nothing on it; the pointer on it says what it is for the others (`LinkCard`). *(From 2026-12-26 to 2026-12-28 it stood in a ring of the accent.)*
- **[S-24696]** **What is shared is content first** (owner, 2026-12-28: "when i select a day in the calendar that the day view also shows the content of that
  day"): a picked day turns every calendar and the screen time to that day ([S-3621], [S-11928]), a picked app the screen time to that app. A widget that
  would only mark a pick (the forecast, the mixer, the processes, the notifications, a desktop icon) takes no part in it.
- **[S-24534]** The stepping back takes `FamilyShape.LinkFade` (120 ms) where Windows' animations are on, else it is at once. An
  element's opacity is what its view draws it at times the links' (`LinkShade`), so a list's fade at the card's foot keeps its own.
- **[S-11902]** A graph's marks (`LinkLights` with `graph`: the habits' squares, the screen time's columns) step back beside the
  one under the widget's own pointer as well, and to `FamilyShape.LinkPicked` (0.7) while something is picked.
  Pointed and picked together: the picked look, the pointed part at full strength too (`LinkEmphasis.Strength`, `Others`).
- **[S-11962]** A whole card that is one thing shows the item layer's hover under its own pointer (`LinkCard`; owner, 2026-11-19: "when
  hovering over a widget it also does not show the hover effect"), where the card is an item; where a click on it does nothing, or it lights
  for what a click opens, it does not (`fills`). A part of a card that publishes for it (a folder's tool line or path) keeps
  its own hover and leaves the card as it is (`LinkCardState.Enter(wholeCard)`).
- **[S-11963]** A whole card is lit by the card, never by the view: the item layer's fill over the card's whole box,
  edge to edge, in its corners, over its material and under the view (`LinkLook.Card` → `IWidgetSurface.LightCard`).
  The view's own box stops at the inset the card gives its top ([S-5700]) and at any margin it keeps at its foot, so
  its background lit as the card left a dark band over the top and under the foot (owner, 2026-11-19: "the hover
  areas of the disk widgets are fucked up and wrong"). Not in edit mode ([S-1751]).
- **[S-11964]** What is pointed at elsewhere is what the board holds when a part is lit, read then, never a value
  remembered from the last change heard (`LinkCardState`, `LinkPartsState`): a member never hears
  its own change ([S-3303]), so a widget that took a hover over from another (the same value set again owns it
  silently, [S-3304]; touching cards, the next entered before the last left) and then let it go stayed lit with
  nothing pointed at.
- **[S-11965]** **One item, one light** (owner, 2026-11-19: "when hovering over an email it highlights multiple emails.
  it should only highglight exactly the same item, not all from the sender for example as it does right now"). In the widget the
  pointer is on, only the part under it is lit, never another that carries the same value; the keyboard cursor lights nothing more
  than its own mark ([S-3307]). In the others an item means itself, and what it belongs to only where that **is** a part (a mail its
  sender's contact, an event its day in a month): never a second item that belongs to the same ([S-24531]). *(Until 2026-12-26 an item took no part
  at all in what it belongs to, so a day pointed at lit no event, no task and no habit.)*

Declared in data:

- **[S-15781]** **A linked part lights in a render as under the pointer** (WR-13): every part `LinkLights` wires for the
  pointer registers its look for the renders' `--hover`/`--pressed` (`PointerPreview`): the part alone lit, as the pointer
  on it lights it (a month's day cell, a year's day, a week's head); before, those renders showed no light at all.
- **[S-11905]** A kind declares in its descriptor what it publishes and what it follows
  (`WidgetDescriptor.Links`, a `LinkUse`: topic ids, each once, in order), as Karpo's list records
  declare their channels. There is no per-widget opt-out: following is not a choice (Karpo §241). A topic
  some kind follows is published by some kind.
- **[S-11906]** A kind's code names exactly the topics its descriptor declares: every `LinkTopics.X` in its
  module folder (its tests aside) is one of them, and each declared topic is named there. Shared parts
  take the topics as arguments (`ScreenTimeLinks`, `LinkLights`, a meter part's instant topic), so the
  kind names them.
- **[S-11907]** The table below is made from the descriptors (`ViewLinksConformanceTests` fails while it
  differs and prints the one they make).
- **[S-11908]** A kind in edit mode publishes nothing: while the app is in edit mode the board is
  quiet (`LinkBoard.Quiet`, set by `AppHost.SetEditMode`), takes no value and drops its hovers; a
  selection stays.
- **[S-11909]** A store scene can set links, so a picture shows the effect: `"links": { "hoveredDate":
  "today+1", "selectedDate": "2026-11-13", "hoveredApp": "code", "selectedApp": "msedge",
  "hoveredInstant": "-00:00:30" | { "at": "-00:00:30", "subject": "cpu" }, "hoveredPerson": "a@b.c",
  "hoveredFile": "C:\\…", "hoveredDrive": "C:", "hoveredDevice": "A4:C1:38:0B:22:9F", "hoveredMessage": { "account":
  "sample:work", "id": "…" } }` (`SceneLinks`),
  parsed and checked like the rest of the scene file (each value keyed as its widgets key it; an empty
  block or a wrong value refused where it is written; inherited through `like`). The renderer sets them
  on the scene's one board through a member of its own after the cards drew their states, before the
  picture is taken.

A moment in time (`HoveredInstant`, `InstantLink(at, subject)`, a hover):

- **[S-11910]** Every history chart publishes the moment under the pointer, with what it is of (one path, `ChartMoments`, [S-6756]):
  the Stocks widget (the bar under the pointer of a stock, the day of a rate at its noon, [S-17707]; until
  2026-12-08 the `stockHistory` and `exchangeHistory` charts). The system histories are their metrics' graphs
  now ([S-14713]), one item that lights and opens as a whole ([S-14705]), no moment of their own.
- **[S-11911]** Every history chart draws a hairline (`FamilyShape.Hairline`, the secondary text role) at a moment
  pointed at on any chart of the view, where its span holds it: one crosshair down a column of charts (`ChartMoments`;
  the item base's graphs draw none, [S-17707]; `LinkInstants.At`/`X`: the span runs from the oldest slot at the chart's
  start to the newest at its end, now). A moment outside a chart's span draws nothing on it.
- **[S-11912]** The reading atom of the same subject shows its value at that moment in place of the live
  one for as long as the hover lasts, then returns to live: the subject is the series both read
  (`LinkInstants.Subject`: `cpu`, `gpu//0`, `diskactivity//c:\`, `ping/example.com`; the same adapter, drive scope
  or host, the keys `SharedSettings` shares across a group), `stock/<symbol>`, `rate/<base>/<quote>`. The
  value is the reading's own series' (`MeterPart.ValueAt`: a share as a percent, a rate per second, a
  latency or "--" for a probe not answered; the stock's bar's close; the rate on that day); live readings
  that arrive meanwhile do not replace it. A moment outside what the reading holds leaves it live.
- **[S-11913]** The value of a series at a moment is its nearest sample, none outside the span:
  `LinkInstants.Index` (evenly spaced samples, newest now, half a step of grace), `Nearest` (samples with
  their own times), `PairRate.At` (a day's rate, its day noon to noon).
- **[S-11914]** The moment is the reading's caption (`LinkInstants.Caption`): a system reading "32 s ago"
  (within the minute), "4 min ago" (within the hour), else the time, beside the value in the delta's place
  so the reading keeps its one line; a stock the day and the time and a rate the day, on its line under.

A day (`HoveredDate`, `DateLink`, a hover), and the selected day's (`SelectedDate`, [S-3620]) other followers:

- **[S-11920]** The day under the pointer is shared by every widget with days in it (`S24530_every_widget_with_days_…`: a widget that names a day
  takes part or says in the test why not): the calendars, the forecast, the weather's and the air's facts, the screen time, the habits,
  the tasks by their due day, the next meeting, the date, a countdown; a card of now takes no part ([S-24695]). A hover never moves, pages or scrolls anything, and a day a widget does not draw changes nothing in it.
- **[S-11923]** The calendars point at the day in every style: the month's cell (and a chip over it, an event of that day), a week's column with
  its head, its hours and its events, the narrow week's days, the year's squares, today's disc, the agenda's rows by their events. In another widget
  the day stays whole with everything in it and the other days step back ([S-24531]); while an event is pointed at, its copies stay and, where a
  style has only days, its day.
- **[S-11924]** `weatherForecast` points at and marks a day's row, column, cell or, on its curve, the day's words and sky; `screenTime` a day's column
  with its label; `habitHistory` its squares, dots and blocks, `habitTracker` the squares at its rows' ends, under a daily cadence
  (`HabitPeriods.Day`, [S-11926]).
- **[S-11926]** A habit's period is a day only when it is daily: an hour, a week, a month or a custom
  interval is none, so a weekly habit's squares take no part.
- **[S-11927]** Retired 2026-12-28 ([S-24696]): `weatherForecast` marked the selected day in the picked look.
- **[S-11928]** The screen-time widgets with a day (`screenTime` as Total, `screenTimeApps`, their
  period Day) show the selected day as far as their day arrows reach (`ScreenTimeRules.PinFor`): a day after
  today is today, a day before the history's oldest (89 days back) that oldest day; a selection let go is
  today again. Graph below's days are windows that end today (a week, a month) and do not follow it.

The event under the pointer (`HoveredEvent`, [S-3623]) beyond the calendars and the next meeting:

- **[S-11937]** A store scene can point at an event: `"hoveredEvent": { "account": "sample:work", "calendar":
  "home", "id": "one-on-one-0" }` (the calendar optional: the account's default one), keyed as the calendars
  key it, refused where it is written when it is not an object of those words ([S-11909]).

The app under the pointer (`HoveredApp`) and the app picked (`SelectedApp`) beyond the screen-time widgets:

- **[S-11930]** `topProcesses` and `mixer` (grouped: a row per program), `notifications`, `screenTimeApps` and `desktopItem` (an own icon on
  an app, [S-11934]) take part: the pointer (or the keyboard cursor, [S-3307]) on a row or an item that is an app publishes it; a notification, and
  one audio session of a program, belong to theirs ([S-24530]). The lists follow the app pointed at, in place, never rebuilt; the app
  picked is the screen-time widgets' alone ([S-24696]). A click keeps its own meaning (focus, open, launch): only the screen-time widgets pick an app
  ([S-3310]). One process of a program (ungrouped) is no app and takes no part.
- **[S-11932]** Every kind keys an app as screen time records it (`LinkKeys.App`, the executable's lower-case
  stem): a process by its executable's path when it is known, else by its image name (`ProcessTable.AppKey`,
  each grouped item's `ProcessItem.App`, [S-9702]; the items light through `LinkLights` over `LinkTopics.HoveredApp`, `TopProcessesView.Links.cs`); a grouped mixer row by its executable (`MixerRules.AppKey`: its path, or the row's key,
  which is that path); the system sounds and a session whose process could not be read are none.
- **[S-11933]** A sender is its app (the app's icon a notification leads with, an own icon's app) where its AppUserModelID says which
  (`NotificationRules.AppKey`): an id that is the executable's path (a desktop app's, a known folder and the
  path under it), an id that names its executable (`Microsoft.Office.OUTLOOK.EXE.15` → `outlook`), a Squirrel
  installer's (`com.squirrel.slack.slack` → `slack`), and the senders whose id does not say it, by their id or
  package name (`NotificationRules.KnownSenders`: File Explorer's `Microsoft.Windows.Explorer` → `explorer`,
  `Microsoft.WindowsTerminal_8wekyb3d8bbwe!App` → `windowsterminal`, the new Outlook → `olk`, Teams, Edge,
  Spotify, …). Windows' own toasts (`Windows.SystemToast.*`) and any other id are none: a sender is never
  guessed. An own desktop icon is its app when its target is an executable ([S-11934]).

The person under the pointer (`HoveredPerson`, `PersonLink`, a hover; keyed by `LinkKeys.Person`, [S-11941]):

- **[S-11940]** A contact is a person (`contacts`' rows and cells, and the selection its keys move, [S-3307]; a `contact` card). A mail belongs
  to its sender and an event to its organiser ([S-24530]): a contact pointed at keeps their mails and meetings whole, a mail pointed at keeps its
  sender's contact, and never the sender's other mails ([S-11965]).
- **[S-11942]** A kit list's rows take part through its binding (`KitBinding.Decorate`, `Redrawing`: handed to
  every list it makes, a style's new list too), as a kit view's own list does; Mail's row is its message
  ([S-11966]).
- **[S-11943]** An event's person is its organiser (`CalendarShare.Person`): by their address where the provider
  gave one (Graph's `organizer.emailAddress.address`, Google's `organizer.email`, an iCalendar `ORGANIZER`'s
  `mailto:`; `CalendarEvent.OrganizerAddress`, kept on the offline shelf), so the organiser the next meeting's line
  points at is the same person as their contact; else by the name the event shows, folded. The sample day's organisers carry
  the sample cast's addresses.

The message under the pointer (`HoveredMessage`, `MessageLink`, a hover; keyed by `LinkKeys.Message`, [S-11966]):

- **[S-11966]** A mail message is one thing across the view: `email`'s row is its message, by its account and the
  provider's id (`MailMessage.AccountId`, `RawId`; the same raw id in two mailboxes is two messages), never its
  sender. The pointer on a row publishes the message (and its sender as near); while a message is
  pointed at in another mail widget (an inbox and an unread list showing it both), the row that is it
  stays and the others step back, through the kit list's `Decorate` ([S-11942]). Two mails from one
  sender are two things: neither means the other. A store scene can point at one ([S-11909]).

The file under the pointer (`HoveredFile`, `FileLink`, a hover; keyed by `LinkKeys.File`, [S-11946]):

- **[S-11945]** A file or a folder is one thing across the view: a `folder`'s row or cell (each entry), a
  `recentFiles` row and a `desktopItem` (a desktop item, or an own icon whose target is a file or a folder, [S-11949]) publish
  it while the pointer (or the keyboard cursor, [S-3307]) is on it, and while a file is pointed at in another widget
  the item that is it stays and the others of its list step back; the desktop icons, widgets of their own,
  stay as they are ([S-24533]). Painted in place: nothing is rebuilt, scrolled or paged, and a file a widget does not show changes
  nothing in it.
- **[S-11946]** A file is its full path as Windows writes it (backslashes, no trailing separator but a drive
  root's), case-folded (`LinkKeys.File`): the same file written two ways is one key. A short (8.3) spelling of a
  folder is another string and is not resolved.
- **[S-11947]** A path is a file only where it is a full one (`LinkKeys.LocalFileLink`: `C:\…`, a share's
  `\\server\share\…`); a shell item (`::{…}`, `shell:…`), a web address or a bare name takes no part.
- **[S-11948]** `folder` keys each entry by its full path, in every style (list, details, grid, icons), and its
  keyboard cursor publishes the focused entry; `recentFiles` keys a row by its file's path, and its cursor publishes
  it too. The focused or selected entry keeps its own mark while it is lit. `desktopItem`: the item's path is its
  file, folder or link (This PC, the Recycle Bin and every shell item none); the whole item lights. An own icon
  of the kind: one whose target is a file or a folder, by its stored target ([S-11949]).

The drive under the pointer (`HoveredDrive`, `DriveLink`, a hover; keyed by `LinkKeys.Drive`, [S-11951]):

- **[S-11950]** A drive is one thing across the view: the `drive` card, a drive fact's card (`driveUsed`, ...,
  [S-11953]), a `disk` reading and a `folder` at its root ([S-11954]) are that drive as a whole card, a
  `drive` showing a USB stick or a network drive too; an item of a drive list (`drives`, whatever it lists) is its drive. The pointer on the card (or the row, or the list's keyboard cursor, [S-3307])
  publishes the drive, and while a drive is pointed at in another widget a list
  keeps its row and lets the others step back ([S-24531]); a card stays as it is ([S-24533]). The card under the pointer shows that hover too ([S-11962]).
  Painted in place, never rebuilt.
- **[S-11951]** A drive is the letter and colon of a path on it, upper-case (`LinkKeys.Drive`: `c:\Users` → `C:`);
  a path on no lettered drive (a share) is none.
- **[S-11952]** A disk atom's drive is its scope's (`DiskScopes.DriveLink`): its drive, the system drive when none is
  chosen; every drive together is no one drive and takes no part.
- **[S-11953]** `disk` is a shared meter (`MeterFeed`): the kind's source names the topic (`MeterSource`) and says its
  config's drive. (The drive activity metric, `driveActivity`, retired 2026-12-11, WR-58.)
- **[S-11954]** `folder`: a folder at a drive's root (`C:\`) is that drive (`LinkKeys.DriveRootLink`): pointing at its
  header (the card's row its own buttons stand in) or its path crumb publishes it. A folder under the root is on the drive, not the drive, and takes no part (until
  2026-11-19 every folder on a drive lit with it, [S-11965]). Its entries publish their files ([S-11945]), never the
  drive. A folder on a share is on no drive.

A Bluetooth device under the pointer (`HoveredDevice`, `DeviceLink`, a hover; keyed by `LinkKeys.Device`, [S-11956]):

- **[S-11955]** A paired device is one thing across the view: a `bluetooth` row and a `deviceBatteries` row that are
  the same device publish it while the pointer is on them, and while it is pointed at in the other widget its row stays
  and the others step back ([S-24531], [S-11958]).
- **[S-11956]** A device is its address's twelve hex digits, upper-case, whatever separators it was written with
  (`LinkKeys.Device`); a number (Windows' `BluetoothAddress`) is the same key.
- **[S-11957]** Both lists know a Bluetooth device by the id Windows gives its association endpoint
  (`Bluetooth#Bluetooth<radio>-<device>`, `BluetoothLE#BluetoothLE<radio>-<device>`): its device is the address after the
  last dash (`LinkKeys.DeviceOfEndpoint`). Any other id (a device container's reading, a game controller's, a node's)
  names no address and takes no part: a device is never matched by its name.
- **[S-11958]** `bluetooth` keys each row by its device's endpoint id; `deviceBatteries` keys a row by the id its
  folded reading kept (the Bluetooth property's or the GATT reading's, an endpoint's), through its kit list's
  `Decorate` ([S-11942]); a device seen only through its container or as a game controller takes no part there.

A task (`HoveredTask`, `TaskLink`, a hover):

- **[S-24541]** A task is itself across the lists that hold it (its account or list on this PC, and its id there) and belongs to the day it is due.

The check:

- **[S-24557]** `--check links` puts a pointer on parts of real cards on two stand-in displays, where XAML's hit test finds them (`LinkProbe`), and judges
  who answers, that the rest and every element's place stay, and that everything is back when the pointer leaves, a menu opens, edit mode begins or
  the view is switched; and it says what one change costs.

Topics:

<!-- view-links:table (made from the descriptors; ViewLinksConformanceTests) -->
| Topic | Lifetime | Published by | Followed by |
|---|---|---|---|
| `HoveredApp` | Hover | `desktopItem`, `mixer`, `notifications`, `screenTimeApps`, `topProcesses` | `mixer`, `notifications`, `screenTime`, `screenTimeApps`, `topProcesses` |
| `SelectedApp` | Sticky | `screenTimeApps` | `screenTime`, `screenTimeApps` |
| `SelectedDate` | Sticky | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear` | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `screenTime`, `screenTimeApps` |
| `VisibleRange` | Sticky | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear` | none |
| `HoveredEvent` | Hover | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `meeting` | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `meeting` |
| `HoveredInstant` | Hover | `stock` | `cpu`, `disk`, `diskRead`, `diskWrite`, `gpu`, `memory`, `network`, `networkDownload`, `networkUpload`, `ping`, `stock` |
| `HoveredDate` | Hover | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `countdown`, `date`, `habitHistory`, `habitTracker`, `meeting`, `screenTime`, `stock`, `tasks`, `weatherCloudCover`, `weatherFeelsLike`, `weatherForecast`, `weatherGusts`, `weatherHighLow`, `weatherHumidity`, `weatherPrecipitation`, `weatherPressure`, `weatherSunrise`, `weatherSunset`, `weatherTemperature`, `weatherUv`, `weatherWind` | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `habitHistory`, `habitTracker`, `meeting`, `screenTime`, `tasks`, `weatherForecast` |
| `HoveredPerson` | Hover | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `contact`, `contacts`, `email`, `meeting` | `calendar`, `calendarAgenda`, `calendarDay`, `calendarStrip`, `calendarWeek`, `calendarYear`, `contacts`, `email`, `meeting` |
| `HoveredFile` | Hover | `desktopItem`, `fileQuery`, `folder`, `recentFiles` | `fileQuery`, `folder`, `recentFiles` |
| `HoveredDrive` | Hover | `disk`, `diskRead`, `diskWrite`, `drive`, `driveCapacity`, `driveFileSystem`, `driveFree`, `driveType`, `driveUsed`, `drives`, `folder` | `drives` |
| `HoveredDevice` | Hover | `bluetooth`, `bluetoothDevice`, `deviceBatteries` | `bluetooth`, `deviceBatteries` |
| `HoveredMessage` | Hover | `email` | `email` |
| `HoveredTask` | Hover | `tasks` | `tasks` |
<!-- /view-links:table -->

- **[S-3310]** The screen-time widgets ([S-3320]) share `HoveredApp` and `SelectedApp` by app key
  (`ScreenTimeRules.OtherKey` for the "Other" remainder). What a widget emphasises is the hover when
  there is one, else the selection (`ScreenTimeRules.Focus`).
- **[S-3311]** `SelectedDate` and `VisibleRange` are defined for the date widgets; what they publish
  and how they show it is their section's: the calendars' is [S-3620]..[S-3625].

## Keyboard in the shell (SHELL-KEYS)

Keys everywhere outside a widget's own view: edit mode on the desktop surface, the view bar and the
edit bar's menus. Rules in Core `EditKeys`, `KeyboardNudge`, `SelectionRules.Cycle` and the widgets'
`TypeAhead` ([S-1980], one implementation for every list; tests `ShellKeyboardTests`); carried out by
`DesktopWindow.Keys.cs` and `ViewBar.cs`. Widget views' keys are the lease's ([S-800]..[S-812]).
The surface keeps `WS_EX_NOACTIVATE` outside edit mode ([S-20]) until the desktop is clicked: Themia never takes a
key from the app the user is typing in, but the global hotkeys below.

| Where | Key | Does |
|---|---|---|
| Anywhere | Ctrl+Alt+W | Toggle edit mode ([S-65], global hotkey) |
| Anywhere | Ctrl+Alt+Shift+W | Edit mode with the add menu open ([S-1998], global hotkey) |
| Anywhere | Win+Shift+W | The desktop over the windows, and back; the user's to change ([S-25086], global hotkey) |
| Edit mode | Ctrl+N | Open the add menu ([S-1998]) |
| Edit mode | Arrows | Move the selection one grid cell ([S-1970]) |
| Edit mode | Ctrl+Arrows | Move ten cells ([S-1972]) |
| Edit mode | Shift+Arrows (+Ctrl / +Alt) | Resize by the right / bottom edge, same steps ([S-1971]) |
| Edit mode | Tab / Shift+Tab | Select the next / previous widget ([S-1973]) |
| Edit mode | Enter | Into the selection's properties menu ([S-1974]) |
| Edit mode | Menu key / Shift+F10 | The selection's menu, or the surface's ([S-1974]) |
| Edit mode | F6 / Shift+F6 | Widgets → toolbar → view bar → notices ([S-1975]) |
| Edit mode | Delete | Delete the selection, undoable ([S-1592], [S-885]) |
| The desktop's keys | Delete / Shift+Delete | The selected files to the shell's delete; the selected own icons removed, undoable; never a widget card ([S-5545], [S-14320]) |
| Edit mode | Ctrl+C / X / V / D | Copy, cut, paste, duplicate ([S-70]) |
| Edit mode | Ctrl+Shift+C / V | Copy style: the selected widget's, then a click gives it ([S-24994]); paste it on the selection |
| Edit mode | Ctrl+A | Select all on the display under the pointer ([S-1582]) |
| Edit mode, the desktop's keys | Ctrl+Z / Ctrl+Y, Ctrl+Shift+Z | Undo / redo ([S-885]; a desktop delete's items back from the Recycle Bin, [S-5597]) |
| Edit mode, the desktop's or a widget's keys | Ctrl+1..9 | Show the n-th view ([S-904]) |
| Edit mode, the desktop's or a widget's keys | Alt+Left / Alt+Right | Show the view before / after ([S-25035]) |
| Edit mode | Escape | Placing, then copying a style ([S-24997]), then the selection, then edit mode ([S-1583]) |
| View bar (edit mode) | Arrows, Home / End; Enter / Space | Move between chips; show the view ([S-1979]) |
| Settings | F6 / Shift+F6 | Title bar → navigation → page ([S-1977]) |
| Settings | Alt+Left / Alt+Right, mouse back / forward | Page history (existing) |
| Settings | Ctrl+W | Close the window ([S-1977]) |
| Settings navigation | Up / Down, Enter / Space | Move, open (NavigationView's own) |
| Settings navigation | Home / End, letters | First / last entry, type-ahead ([S-1978]) |
| Add menu | Arrows, Home / End, Enter, Space, Escape | Walk the tree, open a subject or family (Right, Enter), close it (Left, Escape), place, empty the search then close ([S-3514], [S-3515]) |
| Menus, flyouts, dialogs | Arrows, Enter, Escape | WinUI's own: Escape closes the innermost |

- **[S-1998]** The add page straight from the keyboard (issue #120). **Ctrl+Alt+Shift+W** anywhere
  (a second global hotkey: Ctrl+Alt+W with Shift for "and add") and **Ctrl+N** in edit mode take one
  path, `AppHost.OpenAddMenu`: edit mode on, a placement in progress dropped, and the widget gallery
  ([S-3501], [S-16728]; before, the add page) opened under the bar of the display under the pointer (as a paste lands there, [S-74]).
  The surface takes the foreground (the hotkey press is what lets it)
  so typing reaches the page's search ([S-13617]). Both hotkeys are rows of one table, Core
  `ShellHotkeys`, registered `MOD_NOREPEAT` and unregistered on shutdown by the command window's one
  loop; one another program owns is logged and skipped, as [S-65]. The surface menu's Add widget
  shows Ctrl+N. (Tests `S1998_`.)
- **[S-1970]** In edit mode an arrow moves **every selected widget on this display** one snap cell
  ([S-06b]) as one block, by the drag's rules ([S-1584]): the block's corner snapped when the grid
  is on, the block free to hang over an edge until a widget would keep less than the visible
  minimum ([S-6608]), never pulled apart at an edge. An off-grid widget lands
  on the next line in the arrow's direction, never back where it was. With a free icon of a view with its icon grid on among them a press is one
  cell of that grid instead ([S-25109]). Nothing selected, or a ghost
  being placed: the arrows do nothing.
- **[S-1971]** **Shift** + arrow resizes instead, always by the **right or bottom edge** (Right / Down grow,
  Left / Up shrink), so the top-left corner stays put: one widget selected, that widget; several, the block of them
  as the selection's frame resizes it ([S-2464]).
  Only the moved edge snaps ([S-31a]); the [S-08] floor and the visible minimum ([S-6608]) stop it,
  and it may grow past the work-area edge. Shift was
  chosen over a bigger step because one modifier per meaning (Ctrl = far, Alt = fine) combines.
- **[S-1972]** **Ctrl** makes the step ten cells. **Alt+arrow is no nudge**: nothing moves off the grid
  ([S-06]; until 2026-11-15 it moved one DIP); sideways it shows another view ([S-25035]). Ctrl+Alt is never a shortcut (AltGr). One press-and-hold is
  **one undo step**: the geometry is committed when the arrow comes up, before any other edit key,
  and when the surface loses activation.
- **[S-1973]** **Tab / Shift+Tab** selects the next / previous widget of the display in reading
  order (top edge, then left, then view order), wrapping, skipping cards that draw nothing; from no
  selection Tab lands on the first and Shift+Tab on the last. The card takes the keyboard focus, so
  the selection outline is the focus indicator. With focus on the toolbar, the view bar or a notice,
  Tab, the arrows, Enter and the Menu key are those controls' own.
- **[S-1974]** **Enter** moves the keyboard into the selection's properties menu ([S-3707]), on its
  first control, as F6 reaches it, where the widget's options are (decided 2026-10-19: there is no
  widget page to open); nothing while the menu is away, and Escape there hands the keyboard back.
  The **Menu key** or
  **Shift+F10** opens the selection's card menu at its card ([S-1743], through the surface's menu anchor, [S-14321]), or
  the surface menu ([S-1744]) at the work area's centre when nothing is selected.
- **[S-1975]** **F6 / Shift+F6** moves the keyboard round the surface's panes: the widgets (the
  selected card, else the surface), the toolbar's first button, the view bar (when it shows) and the
  notices (while one has a button). This is how the toolbar is reached without the mouse.
- **[S-1976]** One key map: `EditKeys.Decide` turns a key and its modifiers into a command and the
  surface only carries it out; the old per-key switch is gone. Ctrl+Shift letters (but C and V, the style's, [S-24994]), Shift+Delete,
  plain letters and F10 alone are not edit keys. Ctrl+D is not one either: widgets have no
  Duplicate, Copy then Paste does that (one way to do it). While a text box has the focus (the picker's
  search) no key is an edit key: Delete or Ctrl+V there edits the text, not the desktop.
- **[S-1978]** Navigation type-ahead (main's `createTypeAhead` / `findByPrefix`): letters typed on
  a focused entry within a second of each other build a prefix, case-insensitive, and the focus
  moves to the first entry starting with it, searching from the focused one (a longer prefix keeps
  the entry while it still matches); one letter, or the same letter again, steps to the next entry
  with that initial, wrapping. Read from the typed character, so every layout works. Home / End go
  to the first / last entry. Focus moves, nothing opens: Enter opens, as NavigationView does.
- **[S-1979]** Focus and names: view-bar chips are focusable in edit mode with the system focus
  ring, the arrows rove between them, Enter or Space shows the view and the focus stays on its chip
  through the rebuild. Every icon-only button has an `AutomationProperties.Name` (an icon
  button takes its tooltip's). No `AccessKey`s on the surface: Alt is the
  snap override there and would open key tips mid-drag.

Not built: placing a new widget from the keyboard (the placement ghost follows the pointer,
[S-1587]); moving between the view bar's chips outside edit mode ([S-25035] switches from anywhere). Not live-verified:
focus after F6, focus rings, the foreground handling of edit mode, Narrator (see the report).

## Multi-select and the placement session (MULTISELECT-PLACEMENT)

Owning files: `Themia.Core/Model/WidgetSelection.cs` (`WidgetSelection`, `SelectionRules`),
`Themia.Core/Model/PlacementPayload.cs` (`PlacementPayload`, `PastePlan`, `GhostOutline`),
`Themia.Core/Geometry/BlockGeometry.cs`, `WidgetClipboard.cs`, `WidgetTransfer.ApplyPlacement`;
`AppHost.{Placement,Clipboard}.cs`, `DesktopWindow.{Selection,Picker,Input}.cs`, `WidgetCard.cs`.
Tests: `MultiSelectPlacementTests`, `WidgetClipboardTests`, `WidgetTransferTests`.

- **[S-1580]** Edit mode has a **selection** of one or many widgets, always from one view. A click
  on a card selects its unit alone (the card, or its whole group, [S-2451]); **Ctrl+click** adds the
  unit or takes it out without starting a drag; picking
  on a display that shows another view starts a new selection there. The last widget picked is the
  primary one, which single-widget commands (the picker's "Add to") mean.
- **[S-1581]** A left-button drag on empty surface draws a **rubber band** on that display; every
  widget whose cell it touches is selected, live, as the band changes. With Ctrl or
  Shift held at the press it adds to the selection on that display; without, it starts from nothing
  (a click on empty surface clears the selection). A card that draws nothing is not picked. It is the desktop's one band
  ([S-5544], [S-6624]): the same 5-DIP dead zone, the same look (`SelectionChrome.PaintBand`), and once past the dead zone
  it follows the pointer until it is let go, however small it is drawn back (`BandGesture`; it froze when drawn back
  inside 3 × 3 DIPs). The fence's right-button rectangle ([S-13007]) is that band too: one `_band` per surface
  (audit 2026-11-20, ordered by the owner: "actually do all of them one after the other. be thorough";
  `ItemSelectionTests.S1581_`).
- **[S-1582]** **Ctrl+A** selects every widget on the display under the pointer.
- **[S-1583]** Every selected card shows it: one alone by its accent markers ([S-31c]), several by the selection's
  frame round them, with no markers of their own ([S-14310]). A widget that is
  deleted or leaves the view leaves the selection with the change. Escape clears the selection
  before a second Escape leaves edit mode.
- **[S-1584]** Dragging a selected card moves **every selected widget on that display** (a selected
  group whole, [S-2452]; an entered member alone) by one
  translation: the block's bounding box is moved, its top-left snapped to the grid ([S-06], [S-24500]), and the move stops where the first of its
  widgets would keep less than the visible minimum on the work area ([S-6608]) — never resized — and
  each rect is then kept in reach ([S-09]). Offsets between the widgets never change. That is where the block
  **lands**, and while it is dragged it is drawn there, on the grid ([S-11891]). A card's own grip resizes that card
  alone and narrows the selection to it ([S-2451]); the selection's frame resizes them all as one block ([S-2460]); a
  member of a selection of several has no grip of its own ([S-14310]).
- **[S-11879]** **Several icons move as one block** (owner, 2026-11-15; for icons alone since 2026-12-25, [S-12950]): outside
  edit mode a press on a selected desktop icon moves **every selected icon of that display's view** as one block
  (`DesktopPicks.Moving` over the desktop's one selection, [S-11877]); an unselected one moves alone and the selection
  stays. The block moves as [S-1584] says: one translation, its corner snapped to the grid, kept in reach, by whole cells
  ([S-11873], [S-11892]), handed to another display's view where it is let go there ([S-1591]), one undo step. Widgets are
  moved, picked and moved together in edit mode. *(Until 2026-12-25 widget cards were picked by Ctrl or Shift and moved with
  the icons here too.)* Tests `DesktopGridTests.S12954_`.
- **[S-11877]** **One selection, one lasso** on the locked desktop, of **desktop icons alone** ([S-12950]): the desktop's
  band ([S-5544]) on empty desktop selects the icons it touches, by the one overlap rule (`DesktopBand.Hits`); Ctrl
  toggles, Shift adds ([S-6625]); Escape or a press on empty desktop clears it (`ClearDeskSelection`). The host's desktop
  selection is the one model (`DesktopSelection`, [S-5540]); a widget card has no key in it (`DesktopPicks.KeyOf`), so no
  gesture reaches one. An icon draws its own selection look ([S-6627]) alone, no corners ([S-11889]); Delete, Cut, Copy,
  Enter and F2 are the icons' file commands ([S-5545]). Edit mode keeps its own selection (`WidgetSelection`, [S-2451]),
  started empty. *(Until 2026-12-25 it held widget cards too, each with four accent corners.)* Tests
  `DesktopGridTests.S12954_`; `--render drag` draws it (`drag-lasso-*`).
- **[S-1585]** A ghost of several widgets shows **every widget's outline** at its offset in the
  block. An outline too small for the icon and name shows the frame alone.
- **[S-1586]** A payload lands with its bounding box centred on the pointer (a paste),
  or with the held widget centred on it (a drag handed to another display), then snapped and
  clamped as a block on the display under the pointer. The ghost and the landing come from the same
  calculation, so the widgets land exactly where the ghost was.
- **[S-1587]** One **placement session** for everything that produces or moves widgets: Add widget
  (a new widget of one kind), Paste (Ctrl+V and menu; a cut lands on
  this display or any other). No menu has Move: a widget moves by dragging it or with the arrow
  keys ([S-1970]). No command drops a widget at a computed spot
  any more. Click lands; Escape, a right-click or leaving edit mode cancels and changes nothing. The
  licence gate ([S-1065]) runs before the ghost appears (what the session would create: a copy of N
  widgets counts N, a move 0) and again on landing.
- **[S-1594]** Escape cancels a placement wherever the keyboard is: on another display, in another app, with
  the focus on nothing after the menu that started it closed. A surface hears keys only as the foreground
  window with the focus inside it, and a placement mostly starts when it is neither (user report 2026-10-17:
  Escape did nothing while placing). While a session is open a low-level keyboard hook on a thread of its
  own (`PlacementKeyWatcher`, the outside-click watcher's pattern, [S-815]) hears Escape and cancels on the UI
  thread; the cancelling press, its repeats and its release are kept from every other window, so one press
  does not also back out of edit mode ([S-1583]), and the hook stays on until that Escape is up. Escape with
  Ctrl, Alt or the Windows key is the system's and passes on. Cancelling changes nothing: a cut stays on
  the clipboard, its originals where they were, nothing is created ([S-1590]). Core `PlacementKeyFilter`;
  tests `S1594_`.
- **[S-1588]** A payload taken from the selection holds the selected widgets of that view, in view
  order, as a snapshot with original ids, and the groups it holds two or more members of ([S-2455]).
- **[S-1589]** A **copy** (paste of a copy) lands fresh widgets with fresh ids every time, so
  pasting one copy twice gives two sets. There is no separate Duplicate for widgets: Copy then Paste
  is that command.
- **[S-1590]** A **move** (paste of a cut) lands the **same** widgets: the originals are taken
  out of whatever view they are in now and the live instances — with any config change since the
  snapshot — take the planned rects. An original deleted meanwhile is put back from the snapshot.
  A move inside one view draws the widgets over the rest.
  Until the click lands the
  originals stay where they are, faded; cancel leaves them and the cut as they were.
- **[S-1591]** Dragging a selection onto a display that shows another view hands **all** of it over
  in one landing ([S-76], [S-77]) and selects it there.
- **[S-1592]** Delete, Copy, Cut, Bring to front and Send to back act on the whole
  selection; the card menu says how many ("Delete 3 widgets"). A right-click on a selected card keeps
  the selection; on any other card it selects that card first ([S-2451]).
  Layering keeps the order the selected widgets had among themselves.
- **[S-24182]** The press of that right-click leaves the selection alone (owner, 2026-12-26: "when i have a fence already selected
  and then right click it it deselects it and does not open the context menu, should stay selected and open context menu"): only a
  right press on empty desktop lets it go. A right-click on the edge of the frame round several selected widgets opens their menu
  too. For every kind, one or several selected. `--check editmode`.
- **[S-1593]** A press on a card of a multi-selection keeps the selection so the drag that may follow
  carries all of it; released without moving (3 DIPs), it narrows the selection to that card.

Not done: a debug render of the multi-widget ghost (the outlines are pinned by
`S1585_*` instead). Not live-verified: everything pointer- and multi-monitor-driven here — the
rubber band, Ctrl+click, block drag clamping at the taskbar, hand-off of a selection across
displays, the ghost following the pointer across displays, Ctrl+A/Escape order.

## Ready-made groups, no groups (GROUPS)

Owning files: `Themia.Core/Model/ReadyMadeGroups.cs` (the recipes), `PlacementPayload.cs`, `WidgetSelection.cs` (a
press, a click, Ctrl+click, Escape, Tab, `SelectionRules.PressTarget`), `Widgets/CardJoins.cs` (sets),
`Scenes/ReadyMadeScene.cs`; `AppHost.Gestures.cs`, `WidgetCard.cs` and `WidgetCard.Markers.cs` (the press, the lifted
grips), `EditMarkerLayer.cs`. Tests: `NoGroupsTests`, `NoGroupsShellTests`, `SelectedHandlesTests`,
`ReadyMadeGroupsTests`, `ReadyMadePlacementTests`.

Small widgets put side by side draw as one panel because they touch ([S-2240]); there is nothing else that
makes a composition one thing. Several widgets selected together are arranged and set together.

- **[S-2450]** **There are no groups** (owner, 2026-11-17: "actually remove the group feature. ... you should keep the
  ability to select multiple widgets of course and also the ability to move them together or configure them together").
  A view holds widgets only: no `Groups`, no widget `group`, no group in a payload, an undo shape, a scene or an
  export. A state file that still names them loads with those keys dropped, one repair line each ([S-1050]: load
  validation takes out every key the preferences, a view or a widget does not have, `StateDocument.DropUnknownKeys`).
  No Ctrl+G or Ctrl+Shift+G, no Group, Ungroup or Remove from group on the card menu or the selection's page, no group
  page or name, no entering a group. Tests `NoGroupsTests.S2450_`, `NoGroupsTests.S1050_`, `NoGroupsShellTests.S2450_`.
- **[S-2451]** **Selection is widgets** ([S-1580]..[S-1583]): a press selects the widget alone, a press on a widget
  of the selection keeps it so the drag carries all of it, and its click (released without moving) narrows to it
  ([S-1593]); **Ctrl+click** (or Shift) puts one widget in or out; the **rubber band** takes the widgets it touches
  and nothing they only touch; **Ctrl+A** takes everything; **Tab** cycles the widgets in reading order, one at a
  time ([S-1973]); **Escape** clears the selection. A press on a card's own resize handle selects that widget alone
  (the selection's frame's resizes the block, [S-2460]). Tests
  `NoGroupsTests.S1593_`, `.S1580_`, `.S1581_`, `.S1973_`.
- **[S-2452]** **Several selected act as one**: they move as one block, by one translation, snapped by whole
  cells ([S-1584], [S-11873], [S-11892]), over any card that stays ([S-11959] retired); they are resized together by
  the selection's frame and Shift+arrows ([S-2460]..[S-2464]); they copy,
  cut, paste, delete and are layered together ([S-1592]); the arrow keys nudge them whole ([S-1970]). Their page is **For all of them** (each shared setting once, [S-11751]) and the Appearance tab, set on
  every one ([S-11754], [S-11755]). Tests `NoGroupsTests.S1584_`, `BlockMoveTests.S11873_`.
- **[S-2453]** **Every selected widget is marked**: in edit mode each card draws its eight markers (a
  selected one in the accent, every other neutral, [S-31c]) and its handles; several selected draw none of their own,
  the selection's frame round them all marks them ([S-2460], [S-14310]).
  *(The group's corners-only marks, [S-2459], are gone with the groups.)*
- **[S-14310]** **Several selected are marked by their frame alone** (owner, 2026-11-20: "when mutliple widgets are
  selected the individual widgets corners in the group should not be highlighted / show up ."). **Edit mode**, two or
  more selected on a display: the members draw no marks of their own (no brackets, no edge bars, no halos) and their
  own grips take no press; the selection's frame alone marks and resizes the block ([S-2460]). Their lifted move area
  stays ([S-1597]), so the block moves from any member. Every card not selected keeps its neutral marks. **The widget
  gallery**, two or more picked: none draws its corners; the frame goes round them as **four accent corners alone**
  (no hairline, no edge bars, no grips, `SelectionFrame.Show(…, cornersOnly)`, the one frame, [S-14914]). On the locked
  desktop no widget is selected, so there is no frame ([S-12950]; until 2026-12-25 it had one), and an icon keeps its
  highlight alone ([S-11889]). One selected is unchanged in every mode: its own marks. "Several" is counted by one
  rule, the frame's (`SelectionRules.Framed`: of the cards drawn on the display, the selected ones, in edit mode
  every one and in the gallery the cards; two or more, else none; none while a widget is placed), and a card's
  marks follow it (`SelectionRules.MarksShown(…, framed)`); the surface marks again every card that joins or leaves the
  frame (`DesktopWindow.SyncFrame`, after every selection change, move step and layout), so a card alone selected loses
  its marks as a second is added and gets them back as one goes. Tests `GroupMarksTests.S14310_`; renders
  `--render editbar --only marks` (`marks-*-multi`, `-block*`) and `--only select` (`select-*-two`, `-many`, `-touching`),
  `--check desk-select` checks it through a real host and surface (edit mode: two, one taken out, one added, narrowed).
  Not live-verified: a real pointer on a member's edge or corner inside the frame (its move area
  takes the press), the corners on a move driven by real input.
- **[S-2455]** **Copies and moves** carry widgets only: a copy of several lands as loose widgets with fresh ids,
  a move keeps their ids; a duplicated view ([S-900]) copies its widgets. Tests `NoGroupsTests.S1588_`,
  `NoGroupsTests.S900_`.
- **[S-2457]** **Joined while dragged.** The cards a drag carries (any selection dragged together) stay joined
  among themselves while they move, a set of their own free of the cards standing still ([S-2244];
  `CardJoins.Outlines` takes a set per card: two cards join only within one set), with no line between them
  ([S-11870]). Tests `NoGroupsShellTests.S2457_`.
- **[S-2460]** **Several selected resize as one block** (owner, 2026-11-20: "add the possibility to resize multiple
  widgets with each other. they should still snap to the grid of course. this means in some cases you need to work
  with common denominators and stuff" / "when multiple ones are selected and you basically grab the edge of the
  selection this should be done"). In edit mode two or more selected widgets of a display show **the selection's
  frame** (`SelectionFrame` on the surface's `EditMarkerLayer`): an accent hairline one device pixel outside the box
  round all of them, and that box's eight markers and grips in a single card's look ([S-31b]: brackets at the corners,
  bars at the edges' centres, each over its halo, on the same plates as the cards' marks, so where it meets a
  neighbour's marks they are one line). The members show no marks and no grips of their own ([S-14310]): the frame is
  the block's one mark and its grips its one resize; they stand over every card's lifted grips ([S-1597]). An axis
  no member may resize (every member fixed on it, desktop icons) has no grip there (`BlockResize.Free`). The frame goes
  with the block while it moves, follows a resize, and is not drawn while a widget is placed. In the widget gallery
  the same frame is the picks' four corners alone ([S-14310]). Dragging a grip
  **scales the whole block about the opposite edge or corner**: every member's rect, positions and sizes alike, then
  settled (`BlockResize.Resize`, Core):
  each axis the handle moves is laid on its own; the members' distinct edges, measured in whole cells from the
  anchored edge, are scaled by the block's new length over its old, each to its nearest line (whole cells from the
  anchored edge: grid lines wherever that edge is on one, as a single resize keeps its anchored edge, [S-31a]); a member
  takes the size its own sizing gives the room between its two edges (`AxisLimits.Range`: its Min, Max and steps), and
  an edge a member ends on stands where that member's size puts it, so members that touch stay touching. The anchored
  edges never move. While dragged the cards are drawn where they land, each showing the config its size means
  ([S-2442]) and joined among themselves ([S-2457]); the page waits until the pointer lets go ([S-2343]). Let go, every
  member lands, a list's rows with its size, all in **one undo step**. Tests `BlockResizeTests.S2460_`; renders
  `--render editbar --only select` (`select-*-two`, `-many`, `-touching`: the frame) and `--only marks` (`marks-*-multi`,
  `marks-*-block`, `-block-corner`, `-block-left`, `-block-keys`: one block before and after).
- **[S-2461]** **The common step.** The block's length moves by the fewest whole cells at which every edge of every
  member (and of every gap between them) scales to a whole cell exactly: the block's length over the greatest common
  divisor of the edges' distances from the anchored edge (`BlockResize.CommonStep`), when that is at most 8 cells
  (`MostCommonStep`). Two equal widgets side by side grow a cell each, together (a step of 2); 20 and 30 cells grow 2
  and 3 cells a step of 5. Where the exact step is coarser (17 and 23 cells: 40) or an edge is off the whole cells (a hand edit), the block goes cell by cell and each edge lands on its nearest line, the block's own
  length exactly the cells dragged. The pointer takes the step nearest it (half a step and more goes on). Tests
  `BlockResizeTests.S2461_`.
- **[S-2462]** **Each member's sizing stops the block.** The block stops at the last length at which every member stays
  inside its own sizing: one member at its Min or Max stops all of them ([S-2445]). A stepped member (a list's rows)
  lands on its step and its neighbours stay joined to it; a member fixed on an axis (a desktop icon) keeps its size and
  moves with its nearer edge. The block may go over the screen's edge ([S-2330]) and stops before a member keeps less
  than the visible minimum on the work area ([S-6608]). A stop lands on the last common step before it where one was
  passed, else (a limit nearer than one step) on that last length itself. Tests `BlockResizeTests.S2462_`.
- **[S-2463]** **Order and gaps are kept.** Edges keep their order, and two edges that were apart stay at least a cell
  apart, however far the block shrinks: members that neither touched nor overlapped never come to, touching ones stay
  touching, overlapping ones stay overlapping, and side by side keeps its side (a random sweep of blocks, handles and
  drags pins it). Tests `BlockResizeTests.S2463_`.
- **[S-2464]** **The keys.** Shift+arrow on a selection of several resizes the block as the frame does, by its right or
  bottom edge (Right and Down grow, Left and Up shrink; the top-left corner stays), one common step a press (at least
  one cell; Ctrl ten cells, on the common step); a press that would change nothing (a list between two of its rows)
  goes on to the next length that changes one. One press-and-hold is one undo step ([S-1972]). Tests
  `BlockResizeTests.S2464_`.
- **[S-1597]** **A selected widget keeps all its handles over the cards above it** (owner, 2026-11-17: "when a
  widget is selected even if it clips behind another one i should be able to grab all its edges and corners to
  resize it or move it"). In edit mode a selected card's eight grips and its move area stand on a plate of the
  surface's marker layer over every card (`WidgetCard.MarkerLift` on `EditMarkerLayer.Lifts`, above the cards'
  ink), so a press on a selected card's edge, corner or body goes to it first even where another card is drawn
  over it; the cards' drawing order stays (`SelectionRules.PressTarget`: the topmost selected card whose box, grown
  by its grips' reach, holds the point, else the topmost card there). A widget that is not selected keeps its grips
  on its own card. A member of a selection of several lifts its move area alone: its grips are the frame's
  ([S-14310], [S-2460]). To reach the card on top where a selected one lies under it, select it elsewhere, or press
  Escape first. Tests `SelectedHandlesTests.S1597_`; render `--render editbar --only select`
  (`select-*-under-another`).
- **[S-11860]** **A ready-made group in a scene**: an entry of a scene's `widgets` may be
  `{ "readyMade": "<id>", "at": [x, y] }` in place of a widget. It stands for every widget of that
  recipe ([S-2470]) at its box from the point, with the recipe's config, header and label, loose widgets as
  placing leaves them ([S-2475]), so a picture of a group is what the add page places and never a copy of its
  boxes. Its widgets are named `<id>-<kind>` (a second of a kind `<id>-<kind>-<n>`), the id the entry's own `id`,
  else the recipe's; `"selected": true` selects all of them (in edit mode); `states` gives a kind its preview
  state. An id that is no recipe (those there are, listed),
  a point that leaves a widget outside the display, a state for a kind the recipe has not, or a widget's
  property on such an entry is refused at its path. Tests `SceneParserTests.S11860_`.
- **[S-11861]** **A scene shows samples.** A scene's widget given no `state` shows its shipped sample
  ([S-11850]) where its view has one (else its `sample` render state, else what it draws by itself), a
  widget waiting for setup running for the preview first: a scene is a picture for other people, so it
  never shows this PC's clock, player, accounts or files because a state was left out. A `state` still
  names any render state.
- **[S-11862]** **A scene's layout beside its picture.** `--render scene` writes `<picture>.layout.json`
  next to the PNG: the display's DIPs and every widget's id, kind, group and the box it is painted in,
  in DIPs (fitted into its sizing, [S-2446]; a ready-made group's widgets where the recipe puts them,
  [S-11860]). The store's pages take a widget's place from it, never from the scene file's numbers.
- **[S-11863]** **The store's wallpapers are fetched, not kept.** A store scene's wallpaper file is
  `wallpapers/<name>.png`, one of the pictures `store/wallpapers.json` lists with its source page, author
  and licence (illustrations by other people, free to use); `node store/wallpapers.mjs` fetches each and
  fits it to 3840 x 2160 under `store/wallpapers/`, which is git-ignored, and `store/capture.ps1` draws
  every scene at 3840 pixels wide whatever the scenes' display is. The checked-in scenes are held to the
  list, not to the files (`SceneWidgetsTests.S1078_S2210_`).

**The group's page.** Owner's decision 2026-11-12: the atoms each hold their own setting of what they are
about (their place, account, drive, host, pair, symbol, period, Size), so a group acts as a container: one
page where a setting the members share is set once. Owning files: SDK `Model/SharedSettings.cs` (the
registry), `Model/Configs/SharedContracts.cs` (the contracts added), `Themia.Sdk.WinUI/Widgets/ItemMenu.cs`
(`ItemMenuEntry.Shares`), `Modules/WidgetMenuLines.cs` (`Shared`), `Shell/SharedRowLines.cs`; Core `Shell/SelectionPage.cs` (the
model), `Model/QuickSet.cs` (`SetShared`); App `Shell/Pages/SelectionRows.cs`,
`DesktopWindow.Properties.cs`, `Services/AppHost.QuickSet.cs`. Tests: `SharedSettingsTests`, `SharedRowLinesTests`
(Modules), `EditBarLayoutTests.S11755_` (Core), `SettingOwnershipTests.S3592_a_shared_setting…`.

- **[S-11750]** **Shared settings** (`SharedSettings.All`): a setting several kinds hold is one entry
  over one config contract (`SharedSetting<T>`: its key, whether a config holds it, whether two hold the
  same, a copy from one onto another; `OneForAll`: one stored value the widgets only use, never Mixed, nothing to
  copy, [S-20661]), never matched by a line's words. A setting is shared among the
  widgets selected when two or more hold it (`Among`), and applies to exactly those; they read as one
  value or Mixed (`Read`); one value is set on every holder (`Spread`).
- **[S-11751]** **For all of them**: every setting two or more of the selected widgets share, once, in the
  registry's order (what they are about first, then how they show it). Its lines are the very lines one
  holder's module builds for it (the first holder whose page offers them), over a scratch copy of that
  holder's config; every write they make (a pick, a switch, a typed value, a place or a symbol a lookup
  found, looked up once) is then set on every holder in one mutation (`QuickSet.SetShared`), nothing where
  they agree already. While the holders disagree, the lines that read differently on another holder say
  so: a choice holds no option and its value reads "Mixed", a switch's words read "Mixed" (Windows' switch
  has no third state), a box's value reads "Mixed"; any pick, the value the first holds included, makes
  them agree. A shared write is content, not the arrangement: one mutation, no undo step ([S-886]).
- **[S-11752]** **What is shared, and who holds it** (pinned by `SharedSettingsTests`): the place
  (`IPlaced`, which names its coordinates and its place name, the weather's `LocationName` and the sky's
  `Place` under one shape: Weather summary, the weather facts (each of the eleven, [S-13900]), Forecast, Rain next hour, Air quality, Air facts,
  Sun, Sun times, Moon, Moon times and the seven weather graphs ([S-12707]); the same place is the same coordinates or both on the device's);
  the calendars' accounts with their calendars and colours (`CalendarConfig`: Calendar, Next meeting, Up
  next, Week planner); the mail and the contacts accounts (`IChoosesAccounts`, by the feature they offer:
  Email; Contacts); the disk activity's drive (`IDiskScope`: Disk, Disk history); the drive's
  (`IDriveChoice`: Drive, Drive facts); a day ahead (`IDayChoice`: the weather facts that take one, [S-15560]); the ping host (`IPingHost`: Ping, Ping facts, Ping history); the
  GPU adapter (`IGpuAdapter`, now settable in the SDK: GPU, GPU engines, GPU facts, GPU history); the network adapter
  (`IHoldsAdapter`: Network, Network history and the network facts but the public address, [S-14960]); the
  output device (`IAudioOutput`: Volume, Mixer); the currency pair (`IExchangePair`); the stock
  symbol and its timeframe (`StockQuoteConfig`, two settings); the screen-time period
  (`IScreenTimePeriod`: Screen time apps); the history span (`ISpansHistory`: the
  eight history atoms and the cores); a list's
  density (`IListDensity`, [S-17330]); no list has Rows to share ([S-20070]); when the music atoms hide (`IHidesWhenIdle`: the track, the cover, the progress). How often a source is asked
  (`IInterests.Cadence`, one entry a cadence, [S-20660]) and the regional formats (`IShowsFormats`, one entry a format, [S-24372]) are
  one value for all. Not shared: a list's own source (a feed, a folder, a task list).
- **[S-11753]** Each shared setting's standard line marks the setting it sets (`ItemMenuEntry.Shares`,
  `WidgetMenuLines.Shared`): the place rows, the calendar and mail and contacts Accounts blocks ([S-20030]), the disk and
  drive choices, the network adapter, the ping host, the GPU adapter, the output device, the pair, the symbol and timeframe,
  the screen-time period, the span, Lines and Hide when idle. Every kind that holds
  a setting marks its line wherever its look offers it (a look that offers none, a calendar's month, has
  no row to share), and a mark names only a setting its config holds.
- **[S-17691]** **A setting held only while offered** (`IOffersShared`): a config that carries a shared setting's contract
  for some of what it shows alone (a graphed reading: its chart type while it draws a graph) holds the setting only while it
  offers it, so the page of several sets it on the members it means something to and shows its line only then.
- **[S-11754]** **Several selected**: the bar's entry is "2 × Clock" for several of one kind, "n widgets" for
  several kinds, with the kind's glyph or the apps glyph ([S-2341]). Their page (`SelectionPage.Of`,
  `SelectionKind.Several`): the header card with Cut, Copy and Remove, "n widgets" or "n × Kind" and the kinds under
  it; then on the Content tab For all of them ([S-11751]) and on the Appearance tab ([S-2345]) the shared
  appearance rows of [S-2342], set on every one. No title or header placement: a title names one widget.
- **[S-11755]** **No widget alone** (owner, 2026-11-15: "the group should not show the individual widget in the
  settings, just the appearance settings and the combination of the settings that are shared"): the page of
  several lists no widget and opens no widget's page; one widget's own settings are its page when it is
  selected alone. Tests `SharedSettingsTests.S11755_`, `EditBarLayoutTests.S11755_`.
- **[S-11756]** *(Folded into [S-11754] 2026-11-17: several widgets are the one case.)*

Needs a live pass: a shared line's write reaching every selected widget at once (a place found, a toggle, a typed
host, a drive, a span) and the cards following; Mixed turning into one value on a pick; the Content, Layout and
Appearance tabs by the pointer and the keys; a lookup (a place, a symbol) asked once on the page of several.

**Ready-made groups.** A ready-made group is a recipe that places several widgets, touching, so a first
desktop is a few clicks (owner, 2026-11-17: "the premade groups to place should also be kept, but after the
placement they will just be a collection of regular widgets like any others").

- **[S-2470]** **Data** (`ReadyMadeGroups.All`): an id, a name and a one-line description (through `Str`,
  the `groups` locale area), a glyph, its subject in the add menu (`AddFolderId`), and its widgets: a
  widget id, a box in DIPs from the group's corner, a config fragment merged over the kind's default
  (as the first-run seed's, [S-893]), an optional header placement and title. Adding one is an entry and
  its two strings (docs/WIDGET-KIT.md 18). A place, an account or a folder is left to the widget's own
  Set up, never filled with someone else's.
- **[S-2471]** **Placing** is the one placement session ([S-1587]): a ghost of every widget at its
  offset, one click lands them all, touching, laid as one block (`ReadyMadeGroups.Laid`, [S-11809]), as loose
  widgets (fresh ids every time) that are selected together; one undo step ("add"). Once placed they are widgets
  like any others: they join because they touch ([S-2240]), and nothing holds them together. The licence counts it as adding its widgets one by one
  ([S-1065]): the gate before the ghost and on landing see all of them, and it lands whole or not at all.
  Every offered group is held to it (`ReadyMadePlacementTests`): placed through the tile's own plan on a
  1080p, a 150 % 1440p and a 1280 × 720 display, the grid on and off, it lands every widget loose, selected,
  clean to load validation, with no group key in the state, its page the page of several.
- **[S-2472]** **Rules** every recipe keeps (`ReadyMadeGroupsTests`): every kind installed and every
  config property one its kind has; two widgets or more, a Header not counted (one widget is no group, with a header over it or without: CPU, Memory, GPU,
  Disk, Battery, Stocks, Exchange rates, Now playing and Now playing, large went on 2026-12-24; each widget itself is in the add menu); no two boxes overlapping; every widget touching
  another, so the recipe draws as one panel ([S-2240]); the whole within a 1280 × 720 work area. A build
  lacking one of a recipe's kinds leaves the recipe out whole.
- **[S-2473]** **The add page** ([S-13610]): the starters first on Start ([S-11703]), every recipe under
  **Ready-made** in its subject ([S-13611]), a tile each: its joined panel's picture, its name and
  how many widgets it places ("4 widgets"); picked as a widget's tile is. The search finds recipes with
  the widgets, by name, description and the names of the widgets they hold, under their own heading
  ([S-13615]).
- **[S-2474]** **The seeds**: **This PC** (one column of one width, network's 344: CPU, memory, disk and network, each reading with its history under its item
  (Graph below, the network's the Download widget's under it), [S-11090]; owner, 2026-11-15: "the this pc group should be one column not multiple"), **My day**
  (the clock on top, the date, the next event, the day and the tasks under it as one panel, [S-11409], [S-22915]) and **Weather station** ([S-11172]: the
  reading, its facts, the forecast and the rain in the next hour, stacked), each with its kinds'
  default configs. The weather, sky and money family adds its own ([S-11172]).
- **[S-11209]** **My files** (files family): the Documents folder as a list (300 × 270) on the left;
  beside it the files opened last, six rows (316 × 270): each box the size its kind's sizing
  makes of that config, the two as tall as one another, so they join into one panel (the Shortcuts
  grid between them went with that widget, 2026-11-13).
  Its home is Files.
- **[S-11409]** **The lists' and the office's groups** (the atoms split from old kinds come back as
  these, joined into one panel at their natural sizes): **Next event** (`nextMeetings`: the next event
  over the day, 320 wide, 150 + 230, [S-22915]), **Inbox and tasks**
  (`inboxAndTasks`: Mail beside Tasks, 300 + 300), and **My day** rebuilt as [S-2474] says. Tests
  `ReadyMadeGroupsTests` (the rules of [S-2472]).
- **[S-20450]** **A headed list is drawn at its head and whole rows**: in every box the product itself gives one, a gallery
  card ([S-17220]) or a ready-made group's member, the head's 30 and a whole number of the kind's rows, as many as the box held before the
  kind had a head. A body that fills any height (a month, a note, a fence) has no row to cut. Tests `HeadedBoxesTests.S20450_`.
- **[S-11340]** *(Now playing and Now playing, large, the groups: retired 2026-12-24, one widget under a header is no group, [S-2472].)*
- **[S-11341]** **Sound**: the volume (300 × 60, its title bar and its bar, [S-21013]) over the mixer (300 × 150, its title bar and four apps).
- **[S-11342]** **Quick settings**: Wi-Fi, Bluetooth, Do not disturb and Night light, four Medium tiles
  (120) in a row.
- **[S-11343]** **Power**: Lock, Sleep, Restart and Shut down, four Medium tiles (120) in a row.
- **[S-2475]** Debug: `--render recipe <id> <out.png> [--states kind=state,..] [--theme light|dark] [--edit]
  [--scale <n>]` draws a recipe placed: a scene built from it (`ReadyMadeScene`), its widgets touching on a
  sample wallpaper, no edit chrome, so the picture is the panel; `--edit` draws it in edit mode, the placed
  widgets selected under the bar with their page hung from the bar's entry. A widget given no
  state shows its "sample" preview where it has one.
- **[S-11606]** **A recipe is one panel** (`ReadyMadeGroupsTests`, every recipe): each widget's box is a
  size its kind takes for the recipe's config (placing it moves nothing, [S-2446]), and the
  boxes fill the recipe's bounds with no notch. Every recipe is looked at in `--render recipe` (a contact
  sheet of all of them): no double line, no spare air, and text edges in line from one atom to the next.
- **[S-12485]** **Every ready-made group comes with its Header widget** (owner, 2026-11-16: "the groups should
  already include preplaced matching headers") where its name is not written already ([S-21303]): `ReadyMadeGroup.Widgets` puts a
  Header widget ([S-9600]) across the group's top, joined to the members under it as one panel, its title the recipe's name in the
  language it is placed in, or its shorter `Title` ("Weather" over the weather station, "CPU" over CPU details, "Now playing" over its
  large one), and no icon. Tests `ReadyMadeGroupsTests.S12485_`.

Not live-verified: dragging several selected widgets, a selected widget's handles grabbed where another card
covers them ([S-1597]), a selection handed to another display, placing a recipe on a display with a taskbar or a
scale other than 100 %.

## Context menus (R4-MENUS)

Every right-click menu in the app — a widget's card, an item inside a widget, empty surface in edit
mode, a view chip — and how a click on a card in edit mode is told from a drag.
Owning files: `Themia.Sdk/Shell/MenuLayout.cs` (`ContextMenuLayout`, `QuickCommand`, `MenuSection`); `Themia.Core/Shell/ContextMenus.cs` (`ShellMenus`, `CardGestures`);
`Widgets/ItemMenu.cs` (the one builder), `WidgetCard.cs` (card menu, click), `DesktopWindow.Menu.cs`
(surface menu; every card menu opens there, `OpenCardMenu`), `Gallery/MenuRender.cs`; `Gallery/MenusCheck.cs`; `Shell/MenuLayout.cs`, `Shell/KeyChord.cs`, `Shell/MenuArt.cs` (SDK) and `Shell/MenuArtIcons.cs`.
Tests: `ContextMenuTests`, `MenuShortcutAndArtTests`, `DesktopDeleteTests`.

- Every one of these menus closes on a press anywhere else on screen, the desktop and other apps
  included ([S-816]).
- **[S-23690]** **Every menu has a top bar, and every bar one order** (owner, 2026-12-25: "the widgets at the moment dont
  have a nice similar right click context menu. they all look somewhat different in structure. first of all, all should
  have a topbar, and then there should also be the similar actions in the similar places in the topbar as well"). The slots,
  as data (`QuickCommand`): Cut, Copy, Paste, a text's formats, Rename, Share, Duplicate, Delete, then the two that are
  there whatever was right-clicked in the widget, **Refresh** (of every widget, [S-23824]) and **Settings**, the gear always last. One command alone is a bar
  too. A slot has one icon (`ItemMenu.QuickGlyph`) whatever its caller calls it ("Dismiss" is Delete's), the caller's words
  its tooltip and accessible name. The one exception is Windows' own: the empty desktop's menu ([S-5548]), the two small menus of a drawn
  rectangle ([S-13007], [S-13018]) and every submenu are lists. Tests `S23690_`.
- **[S-23691]** **Under the bar the lines stand in one order of groups** (`MenuSection`, said by each line, sorted by
  `ContextMenuLayout.Split`, never by a widget): what opens something, what acts here, what copies something beside the
  bar's Copy, all one block; what takes something away for good, red, a block of its own; Bring to front and Send to back;
  the shared lines. Dividers stand between the blocks, the rule's own. A menu none of whose lines says a group (a file's, a
  note text's) keeps its caller's order. Tests `S23691_`.
- **[S-23692]** **A widget's menu is the same on every widget** (`ShellMenus.ForCard`). In use: the bar **Rename,
  Refresh, Settings**; the widget's own lines; **Edit mode, Add widget, Desktop ›**. In edit mode: the bar **Cut, Copy,
  Rename, Delete, Settings**; Paste and Refresh, which the bar has no room for ([S-25160]); Create fence from selection, where several desktop
  icons are selected ([S-25163]); Combine as tabs while several fences are ([S-25052]); Bring to front, Send to back, Copy style, Paste style ([S-24994]); Edit mode (checked), Add widget; no line of the
  widget's own (they are for using it), so that menu is the same to the word everywhere. A slot a widget has nothing for is
  **greyed, never left out**, as Explorer greys Paste: the icons keep their places from one widget to the next. A widget's
  own Copy ("Copy quote", a person's "Copy name") or Paste (a fence's) joins the bar in its slot. **Desktop ›** holds what
  a right-click on empty desktop offers (`DesktopBackground.OnWidget`: without Edit mode and Add widget, which stand beside
  it, and without Show more options), so a desktop full of widgets still has it ([S-14321]). Tests `S23692_`.
- **[S-23693]** **An item's menu has the same bar, its own actions in it**: Copy, Rename, Delete where the item has them,
  then its widget's Refresh (where it has one) and Settings, put there by `ItemMenu` from the card the item stands in
  (`IMenuHome`), never by the widget; no item menu lists a Refresh line. An item with nothing of its own opens the card's
  menu. A menu with Cut is a file's or a text's, Windows' own bar, and gets neither. A picture of the Gallery and the person of the
  Contact card fill their card: their lines are on the card's menu, not on a second one.
- **[S-23694]** **A line earns its place** (owner, 2026-12-25: "not all of the widgets need to show more options or other
  context menu actions as well"). **Show more options** (Windows' classic menu) is on real files and folders and what stands
  for one on the desktop ([S-5582]) alone. No line repeats the bar, a setting of the widget's page, or what a click on the
  card does: gone are the metrics' and icon widgets' "Open Task Manager" and the like, the Recycle Bin's and the drive card's
  Open (a click, or Enter, opens each), Roll up (the title bar's click and chevron, [S-20162]), the mail folder, the task
  list shown while the title bar has its picker ([S-24562]), the mixer's and the volume's "Follow the default output" and the camera's Rotate (settings). Kept: what the
  click does not do (the disk meters open Task Manager, so "Open C: in Explorer" stays), and controls whose buttons may be
  hidden ([S-18690]).
- **[S-23695]** **A desktop icon's bar never changes shape either**: Cut, Copy, Rename and Delete stand on every icon's
  menu (Paste on a folder's, Share on files', as Windows), greyed where not every selected icon is something the command
  can act on: This PC, a drive, a web address, a selection of files and own icons. Rename is greyed with several selected, in
  the folder widget too. Tests `DesktopCommandsTests.S5582_`, `FolderMenuTests.S6416_`.
- **[S-23697]** `Themia.exe --check menus <out.json> [--kinds a,b] [--png <dir>]` (Debug) reads the menus of every kind on
  its sample (the card in use, in edit mode with one and several selected, the first item, the file lists' own) and holds
  each to [S-23690]..[S-23694]: a bar, its order, the shared lines the same and last, nothing twice, one icon for one wording
  across all widgets, Show more options on files alone; PASS or FAIL. `--png` draws each.
- **[S-25160]** **The bar holds five commands at most** (owner, 2027-01-02: "there should be a maximum of 6 entries in the context menu toprow,
  optimally only 5"), in every menu: `ContextMenuLayout.MostInRow`, kept by `Split`, so no menu can have more. What does not stand in it is a line
  of the list, in its place there with its icon and key: no command is lost. A menu with a search box has the box beside them. Moved by it: **Paste**
  and **Refresh** of a widget's menu in edit mode (Paste stays in the bar of empty surface, of a folder and of a fence), **Strikethrough** and
  **Code** of a note's text. Tests `ContextMenuTests.S25160_` (every set of commands there is), `--check menus` (every kind), `--check menu-row`.
- **[S-25161]** **Which stay** is one order (`ContextMenuLayout.Importance`): Cut, Copy, Delete, Rename (a file's bar in Explorer), Settings, Paste, then
  Bold, Italic, Share, Refresh, Duplicate, the other formats. Where each stands is [S-23690]'s order alone, so it keeps its place from menu to menu.
  Tests `ContextMenuTests.S25161_`.
- **[S-25162]** **One line of words** (owner, 2027-01-02: "the top row in the context menu should not show two lines, only one line"): Windows' own
  button is 60 wide whatever its word, so "Cut 3 widgets" stood on two lines and German broke words apart ("Ausschnei-den"). A button is as wide as
  its word, 60 at least (`MenuRowWidths`); the bar has 460 for them, and with Windows' text size up to half as much again. Where that is not enough the
  longest words give way first and end in an ellipsis. With several widgets selected the bar says Cut, Copy and Delete by the one word (`ItemMenuEntry.Word`).
  The whole words are the tooltip, as ever. Tests `ContextMenuTests.S25162_`; `--check menu-row` opens every menu of the shell in all forty languages at
  the normal and the largest text size: one line of buttons, one line a word, none cut at the normal size.
- **[S-25164]** **No line of a menu is cut**: the list under the bar may be 600 wide (`MenuRowWidths.List`), more than the bar; Windows ends it at 440, which cut the longest lines, in Malayalam
  and Tamil "Create fence from selection". `--check menu-row` measures every line of the lists and submenus in all forty languages at the normal text size.
- **[S-25165]** **A menu that will not open never ends Themia**: Windows refuses one now and then (E_FAIL, seen among hundreds opened one after another). Every menu and
  flyout opened from code goes through `FlyoutShow.At`: refused, it is tried once more on the next frame (`SecondTry`), then given up with a line in the log, and whoever waits for
  it to close is told. Tests `SecondTryTests.S25165_`.
- **[S-25166]** **A menu leaves nothing behind**: closed, one with a bar lets its lines go, which held it and the two windows it stood in for as long as Themia ran. `--check menu-handles` opens one with a bar, one with a search box and one without 200 times each and counts the windows and handles.
- **[S-25167]** **Themia ends when it is told to** (`AppEnd`, the one way out of the app and of a check): WinUI waits on its way out for its own work in the background, and one
  begun as the last widgets went may never end. Everything is saved by then, so after 5 s the process ends by itself, with a line in the log. `--check desk-files --part clicks`
  stood for good there.
- **[S-25163]** **Create fence from selection in edit mode** (owner, 2027-01-02: "create fence from selection is not available in edit mode"): in the menu
  of a selected widget while several desktop icons are among the selected, by the code and the rules of the locked desktop's ([S-13008], [S-24965],
  [S-24966]). Other widgets selected with them stay where they are, as an area drawn over both takes the icons alone ([S-13018]). One undo step; the
  fence is selected then. Tests `ContextMenuTests.S25163_`, `DesktopGridTests.S25163_`, `--check desk-select`.
- **[S-1740]** One menu, Windows 11 File Explorer style: a `CommandBarFlyout`, always expanded, with
  the common commands as a **row of icons** on top and the labelled list below. The row's commands
  and order: Cut, Copy, Paste, a text's formats (Bold, Italic, Strikethrough, Code, Heading, the bulleted, numbered and
  check lists, Quote: the note's text menu, [S-14772], as Windows' text menus put Bold and Italic after Paste), Rename,
  Share (the folder widget's files, [S-6416]), Duplicate (items and views only, never a widget, [S-1743]), Delete,
  Refresh (a widget's own, [S-15830]), Settings ([S-23690]). Each icon (Explorer's picture, [S-1754]; letters where the icon font has none, the note's "H" and
  "1.", in the text's face) stands over its name, as Explorer's
  (owner, 2026-12-30: "the right click on the desktop topbar does not follow how it would look on the vanilla desktop"; WinUI's own labelled
  bar): Rename, Refresh and Settings by that one word, however long the caller's ("Widget settings"), the others by the caller's ("Copy
  subject") unless they only count what is selected ([S-25162]). A text's bar, the one with formats, is icons alone, as Windows' text menus. The whole label is the tooltip
  (with the shortcut, "Copy (Ctrl+C)", [S-1753]) and the accessible name. A disabled command stays in its
  place, greyed, so the row never shifts. A second entry claiming the same command, a toggle and a
  submenu stay in the list; a text format alone may say it is in force, lit as Windows lights a checked command of its
  row (`ContextMenuLayout.IsFormat`, [S-14772]). `ItemMenu` is the only code that builds a context menu; no view builds a
  `MenuFlyout` for one by hand.
- **[S-24806]** **Windows' own menu settings are followed** (owner, 2026-12-30: "it should follow the file explorer settings. in other
  locations too"): Settings › Personalization › Context menu, which Windows 11 has from October 2026 and turns on PC by PC. Read as each menu is
  built (`ExplorerMenuSettings`, `ExplorerMenu.Of`; the user's `Enabled`, else Windows' `DefaultEnabled`, under
  `Explorer\ContextMenu\Preferences2`), never written. The commands shown in the list and not as icons (`DemoteTopBar`): **every** Themia menu with a bar has them as its
  first lines, in the bar's order, a divider under them, Delete not red; a text's menu and a menu with a search box keep their bar. Of the files'
  and the desktop's menus: Properties last (`MoveProperties`), Show more options (`ShowMore`; Shift+F10 opens it all the same) and Copy as
  path (`verbs\copyaspath`) only while on. Until the user has changed something there it is the standard menu: Windows ships those
  values, Show more options off, on PCs whose Explorer still shows it. Commands Themia's menus never had (Send to, Print, apps' own) are not added.
  Tests `ContextMenuTests.S24806_`; `--render menu --in-list`.
- **[S-1741]** *(Until 2026-12-25 a lone bar command was a labelled line, so half the widgets had no bar; one alone is a
  bar now, [S-23690].)* A menu with no bar command at all (a submenu, Windows' background menu) is the list alone, a
  `MenuFlyout`: a command bar flyout with no bar still draws an empty one above its list.
- **[S-1742]** A list whose lines say no group keeps its callers' order ([S-23691]); separators collapse (none leading,
  trailing or doubled), including where moving commands to the bar emptied a group.
- **[S-1743]** A widget card's menu in edit mode is [S-23692]'s: its bar acts on the selection ([S-1592]), Paste greyed with
  nothing to paste. There is no Move: dragging and the arrow keys move a widget. There is no
  Duplicate: Copy then Paste already does it ([S-1589]), and one command is enough. It opens where the right-click was
  (the Menu key and Shift+F10: at the selected card) through the surface's menu anchor, as every desktop menu ([S-14321]).
- **[S-24990]** **Copy style** (owner, 2027-01-02, of Fences' list: "13 should also be possible for other widgets, like a format painter"): in edit
  mode the look of one widget is taken and given to others of any kind, each with a click. What a widget's look is stands in one list,
  `CopiedStyle.Parts` (Core): its background (what it stands on, the card's colour and opacity), its picture and how much of it shows, its items' fill
  and text colour, the colours of its own parts, its scale, its alignment, and where its title bar stands. A part is set as the first has it, so a
  plain widget's style takes a look away. The widget is copied as it is taken: a later change of it changes nothing held.
- **[S-24991]** **What both have is carried, what the other lacks is left out**: items' colours between widgets that draw items now ([S-6573]), a
  scale where there is one (not a desktop icon's or a fence's, [S-6532]), an alignment where both align. What a widget shows, its data, its title's words, its size,
  its place and its layout (the Layout tab: style, density, icon size) never change. Desktop icons and fences take part with what they have.
- **[S-24992]** **A new field is decided**: each part names the stored fields it carries, `CopiedStyle.NotStyle` the others with why not, and a field of
  a widget's look, its title bar or a fence that is in neither fails `CopiedStyleTests.S24992_`.
- **[S-24993]** The colours of its own ([S-24915]) go by role: each role both have as the first has it, its own or the theme's again; a role the
  first has no part for stays as it was.
- **[S-24994]** Its ways in: **Copy style** in a widget's menu, its page's tools and **Ctrl+Shift+C**, for one widget (greyed with several); **Paste style** in the
  menu and **Ctrl+Shift+V** gives the style held to the selection, greyed until one was taken. Held for the session, apart from the widgets' clipboard.
- **[S-24995]** **It says that it is on**: every display's bar has the brush and "Click widgets, Esc to stop" as its lit entry in the selection's room,
  and the pointer over a widget is a cross. What hung from the bar closes as it begins, and no widget's page opens by itself meanwhile.
- **[S-24996]** A left press on a widget, its grips and with Ctrl too, gives the style and nothing else: no selection, no move, no resize. One change and one
  undo step a press, where the title bar stands with it; none where the widget has it all already. It goes on across displays and views.
- **[S-24997]** **It ends** with Esc (edit mode and the selection stay), a press on the bar's entry, a widget being placed, a view being added, and with edit mode.
- **[S-24998]** Debug: `--check paint-style <out.txt>` runs all of it on a real surface off-screen; renders `editbar-<theme>-painting`, `-painting-narrow`.
- **[S-1758]** Outside edit mode the card menu is for using the widget, not arranging it ([S-23692]): no Delete (a widget is
  held there, [S-12950]), no Cut, Copy or Paste of widgets and no layering: with nowhere to paste a widget outside edit mode
  they did nothing the user could see (user report 2026-10-17: "I right click and cut a widget, nothing happens").
  Empty surface stays click-through ([S-1744]). `ShellMenus.ForCard`; tests `S1758_`.
- **[S-14321]** **A widget's menu is the widget's and the desktop's** (owner, 2026-11-20: "the right click menu that
  appears when over a widget should be extended and look (in terms of style) the same as the one on the desktop"; asked
  what "extended" holds, the owner picked "Widget + desktop menu"). A right-click on a widget never loses the desktop's
  menu: since 2026-12-25 it is the card menu's **Desktop ›** submenu ([S-23692]; before, its thirteen lines followed the
  widget's own on every widget). What its lines bring lands at the click ([S-5591]). The right-click selects nothing
  ([S-12950]) and gives the desktop the keys as a right-click on empty desktop does ([S-5550]). **One path, one look**: every card menu, in and outside edit mode (edit
  mode's content as [S-1743]), opens as the desktop's menus do, through the surface's menu anchor at the pointer
  (`DesktopWindow.OpenCardMenu`, `OpenMenuAt`), never on the card. Why they looked different: a flyout takes its theme
  from the element it is opened on (its nearest ancestor with one; `--render menu` showed it, the same menu on a card and on
  an anchor beside it pixel for pixel alike, on another element in another theme not), and the card's right press, unlike
  the desktop's, left the keys and the foreground with no one when the widget takes no keys (a press on a card ends the
  desktop's hold of them), so its menu opened over a surface in the background while the desktop's opened over the
  foreground one. `--render menu` (`card-desktop-actions`,
  `-glass`, beside `desk-background`). Live pass still needed: the real right-click on a
  widget on the desktop, its look against the background menu's, the keys in it.
- **[S-15830]** **Refresh** in the bar (owner, 2026-11-21: "add a top row for the right click menus on
  the widgets if it makes sense. for example for the delete button or the refresh button") stands on every widget whose view has a
  command with the refresh glyph, whatever its words (`WidgetAction.Quick`: "Refresh", a kit's "Refresh · updated 5 min ago", the
  tooltip); greyed for a widget with nothing to refresh. What it refreshes is every widget ([S-23824]). F5 and Ctrl+R in a widget that
  has the keys do the same; on the desktop they are the desktop's.
- **[S-23824]** **One Refresh, every widget** (owner, 2026-12-25: "when manually refreshing one widget it should refresh the data of all widgets
  actually, especially if they have the exclamation mark already"; it overrules the widget's own of [S-15830] and [S-23690]). `AppHost.RefreshWidgets`
  runs the Refresh of every widget shown on every display, the one asked on first, as one round (`RefreshRound`, Core); Windows' location is
  asked again where it gave none. In a round a source is asked once however many widgets read it; a synced one that answered in the
  last 10 seconds is left, unless it failed; the syncs start when every widget has asked, those in trouble first, their back-off
  over; a service that said "slow down" keeps its wait. A widget knows of no other: a source asks `RefreshRound.Asks` before it reads. A
  camera's Refresh breaks off its picture, so it runs only where it is asked for (`WidgetAction.Alone`). Each widget shows the ring in its corner until its
  sources have answered (`WidgetCard.ShowRefreshing`; a list's or a calendar's own status shows its own). Retry on a message stays that widget's.
  Tests `SyncEngineTests.S23824_`, `--check refresh`.
- **[S-23420]** **A widget's Rename is an icon of the bar** (owner, 2026-12-25: "widget rename (of the header for example)
  context menu action should go into the toprow of context menu actions as single icon"): the line of its view's commands
  with the rename glyph (`WidgetAction.Quick`: a title bar's "Rename", [S-20164], a fence's "Rename fence", a task list's "Rename list…"),
  its words the tooltip and the accessible name; in and outside edit mode, for one widget only ([S-15833]), greyed for a widget with no name to change
  (no title bar, a hidden one, a name that is not the user's word); a Header's title is one ([S-23700]). Renders `card-desktop-rename`, `card-edit-rename`.
- **[S-15832]** **Widget settings** (the gear, always the bar's last, on an item's menu too, [S-23693]) opens the widget's
  options: from the locked desktop edit mode on, the widget selected and the selection's page opened beside it
  ([S-2340], as the Set up button opens it, [S-1862]) (`DesktopWindow.RequestSettingsFor`,
  `AppHost.ShowWidgetSettings`); in edit mode the page alone. An own icon's Alt+Enter opens its page ([S-5582]).
- **[S-15833]** **Several selected** is edit mode's alone ([S-1592], [S-12950]): its bar acts on all of them, Rename and
  Refresh (one widget's each) greyed, the gear opening the page of them all ([S-11754]). The keys in the bar are the command bar
  flyout's own: the arrows move along it and down into the list, Enter runs, Escape closes, as in every menu with a bar
  ([S-1740]).
- **[S-1744]** In edit mode a right-click on **empty surface** (not a card, the toolbar or the view
  bar) opens the surface menu, **Paste** and **Settings** in its bar ([S-23690]), an action menu that holds no setting
  ([S-3590]): **Add widget** (opens the add page under the bar, [S-11707], whose tile then
  follows the pointer to be placed, [S-1587]), **Add icon** ([S-24160]) and **Select
  all** ([S-1582], off with no widget); then the ways into the bar's menus in the bar's order,
  **Display** and **View**, with the bar's Settings (each opened under its button on that display, [S-3540],
  [S-3534]); and Done, which leaves edit mode ([S-65], [S-24410]). Snap is not here: it is the bar's alone ([S-3516]). Outside edit
  mode empty surface is click-through; while placing, the right-click cancels the placement and opens
  nothing.
- **[S-1745]** In edit mode a press on a card that travels half a grid cell or more (`CardGestures.MovesInEdit`, [S-23754])
  is a drag; less is a click, which selects ([S-1580]). A click no longer follows an open settings
  window to the widget's page (retired 2026-10-19 with the widget pages, [S-6536]): the properties
  menu stands beside the selection instead.
- **[S-1746]** A widget's menus never change how it looks: no view, layout, sort, size, label,
  column, format or "show X" switches on the card menu or an item menu. Those are options and live on
  the widget's properties menu only ([S-3719]), with the card's own header, background and title
  ([S-3707]). The menus keep commands the user
  runs while looking at the widget: refresh, pause, eject, clear ([S-23694]).
- **[S-1747]** Debug: `--render menu <outDir> [--theme light|dark]` opens the card menu (edit mode, one
  widget; desktop, three widgets; desktop, a widget with view commands, [S-1758]; the bar's cases:
  `card-desktop-one`, `card-desktop-actions`, `card-edit-actions`), the surface menu, two sample item menus, the folder widget's file, Open with,
  folder and background menus (a real view over read-only Windows folders) and the desktop's own menus ([S-5548], [S-5582], `desk-*`:
  a file, a link, a folder, several files, This PC, the Recycle Bin, an own icon on a path, on a web address and on an app layout,
  several own icons, a selection of both sources, the background menu and its View, Sort by and New submenus, built by the rules
  and builders a right-click runs over stand-in icons) for real, off-screen, and writes each open popup to a PNG (the icon row
  and its list are two popups: `<name>-1.png` and `<name>.png`; transparent, since acrylic does not render to a bitmap).
- **[S-1748]** A menu opened by the pointer opens down and to the right of it (top-left corner at the
  pointer), as Explorer's does, and flips only to stay on screen. A menu opened from the keyboard sits
  under its anchor's left edge.
- **[S-1753]** Every shortcut a menu shows (beside a line, in an icon's tooltip "Cut (Ctrl+X)", a notice's "Ctrl+Z")
  is a `KeyChord` written by the one formatter `KeyChordText` (Core), the way Windows 11 and File Explorer write it:
  modifiers Ctrl, Alt, Shift in that order, then the key, joined by "+" ("Ctrl+Shift+C", "Alt+Enter", "Shift+F10",
  "Delete", not "Del"). The modifier words and Enter / Delete come from the language layer as Windows localizes
  them ("Strg+Umschalt+C", "Entf", "Maj+F10"); letters and F1..F12 are written as on the key. No caller types
  shortcut text.
- **[S-1754]** Menu icons are File Explorer's two-tone pictures (grey body, blue part; user report 2026-10-16: our
  one-colour glyphs did not look like Explorer's): a line whose Segoe glyph shows a picture Explorer has (Cut, Copy,
  Paste, Rename, Share, Delete, Settings, open, open with, new window, file location, pin, ZIP, copy as path, link,
  properties, show more options, new, new folder, select all, align to grid, refresh, undo, redo, sort, view,
  paste shortcut, pin to Start, empty Recycle Bin, display settings, personalize;
  `MenuArtRules.ForGlyph`) draws Explorer's picture in the icon row and the list, in the theme the menu draws in.
  Every other line keeps its glyph, as Explorer's own lines without art do. A disabled line keeps the glyph (greyed
  by the menu), and so do high contrast (the glyph follows the user's contrast colours) and a glyph that turns
  round right to left. The view drop-down's New view / Duplicate use the same pictures.
- **[S-12952]** **One leading column** (owner, 2026-11-17: "there is one column too much on the left side in the
  context menu"): every Themia menu has one leading slot, as Windows 11's desktop menu. A line shows its icon there; a
  toggle shows the check in that same slot while on and nothing while off (its own glyph is
  not drawn, as Explorer's View › Auto arrange icons); the chosen line of a set (View › sizes, Sort by) shows the dot
  (`MenuMarks.Slot`). `ItemMenu` builds plain items only: never a `ToggleMenuFlyoutItem`, `RadioMenuFlyoutItem` or
  `AppBarToggleButton`, each of which makes WinUI reserve a check column beside the icons. The view bar's select menu
  too (2026-11-17): the shown view's line shows the dot in the slot where every other view shows its mark (`ViewBar.ViewMenu`);
  no file is excepted. Tests `ContextMenuTests.S12952_`; `--render menu` and `--render viewbar` draw them.
- **[S-23970]** **Edit mode keeps its icon** (owner, 2026-12-25: "edit mode in context menu should also get an icon"): the line **Edit mode**
  ([S-65]) is an ordinary command, its pencil in the slot in every right-click menu outside edit mode, and carries no state: that edit
  mode is on is plain from the screen. Test `ContextMenuTests.S23970_`; `--check menus` wants the pencil on each.
- **[S-24410]** **In edit mode the line is Done** (owner, 2026-12-26: "in the edit mode desktop context menu it should also be called Done with a
  check mark to close the edit menu"): the same line, in the desktop's and in a widget's menu, reads **Done** under the check of the edit bar's
  button, and leaves edit mode. Test `ContextMenuTests.S24410_`; `--check menus` wants it in every widget's menu there.
- **[S-1755]** The pictures are Windows', never shipped with Themia: the standard-contrast `theme-light` /
  `theme-dark` SVGs under `%WINDIR%\SystemApps\MicrosoftWindows.Client.FileExp_cw5n1h2txyewy\FileExplorerExtensions\Assets\images`,
  one file per picture (`MenuArtRules.FileName`), each read once per theme and kept. A Windows without
  them (older builds) keeps the glyphs everywhere; logged once, as absent, not as an error.
- **[S-1756]** A picture file is a trust boundary: drawn only when it is at most 64 KB of UTF-8 with an `<svg>`
  root and no script, external reference, entity or foreign object (`MenuArtRules.IsPlausibleSvg`); anything
  else, a read error or a picture that does not decode is logged and the line keeps its glyph.
- **[S-24260]** **A menu has its ground from its first frame** (owner, 2026-12-26: "sometimes when doing a right click and open context
  menu, it is transparent at first. fix this as well"): WinUI 1.8 draws a menu's words on nothing (`MenuFlyoutPresenterBackground` and
  `CommandBarFlyoutBackground` are see-through) and leaves the ground to a desktop acrylic, which Windows composes apart from the words, so it
  could come frames later, mostly the first time or on a busy PC. Now every right-click menu, its submenus and the view bar's menu draw their
  own ground, the opaque colour that acrylic falls back to (#2C2C2C dark, #F9F9F9 light, the window colour in high contrast), in the same
  picture as the words, and ask for no acrylic. One place: `App.xaml`. `--check menu-ground <outDir>` opens each kind three times and
  reads its ground as it opens and in its first picture, PASS or FAIL.
- **[S-24598]** **A menu is whole in its first picture** (owner, 2026-12-26: "the context menu does not appear all at once, right now it takes
  quite a while until the topbar divider shows up for example"): the bar of icons and the list under it are two windows, and WinUI slid the list
  out from under the bar for a quarter of a second, their dividing line last, and the bar in by itself. A menu with a bar now opens and closes with
  no move at all (`ItemMenu`'s `BarMenu`, the one place such a menu is built); a plain list keeps Windows' one move of the whole menu.
  `--check menu-ground` opens each kind three times in windows of its own and compares every picture from the first to the last, PASS or FAIL
  (the first is taken a frame after the bar's window stands: WinUI makes the list's one in the frame after);
  the ring that says where the keys go is left out, Windows draws it a frame after the menu took them.
- **[S-1757]** A picture costs kilobytes: it is rasterized at the 16-DIP icon slot at its screen's scale, rounded up
  and at most 64 px (`MenuArtRules.RasterPixels`), and decoded once per theme and raster size into one source every
  menu line showing it shares. Explorer's SVGs carry only a viewBox, and a source given no raster size drew each
  line at 2858² px, 32 MB held until a collection (user report 2026-10-17: 1 GB after opening some menus).
- **[S-1751]** In edit mode a widget's own content is inert (`CardGestures.ContentTakesInput`): the
  card turns hit-testing off for its header and view, every widget's alike, so a press, right-click,
  long press or hover lands on the card and selects, drags ([S-1745]) or opens the card menu
  ([S-1743]). No item menu (a mail, a file, a shortcut, a task), hover action, row click, button or
  drag out of a widget fires there; outside edit mode they all work as before. One guard on the card,
  not one per view.

Needs a live pass (pointer and focus on the real desktop): the surface menu opening only on empty
surface and at the pointer, Add widget's picker at the click then placing, the right-click that
cancels a placement opening no menu, keyboard use of the menus (arrows across the icon row and into
the list, Menu key / Shift+F10 on rows), submenus opening beside their line, a double-click still
leaving edit mode, and both menus on a second display with another DPI.

## Opening what a widget is about (CARD-OPEN)

Issue 75 ("click a widget to open its app"), as the user decided on 2026-11-07. Each widget's own
target is in its module's `SPEC.md` ([S-2010]..[S-2045]: the meters, details and settings-page
widgets, Clock and Alarm, Music, the file widgets, weather and Stocks); the host
has no table of kinds. Widgets with nothing sensible to open (notes, habits, countdowns, toggles and
power buttons, whose whole body is their button) open nothing, and neither does an account widget's
card: its items open, each by its own click ([S-2005]).

- **[S-2008]** **A desktop icon moves without edit mode** (owner, 2026-11-15: "when dragging widgets it goes into full
  edit mode, i dont want that, it should not actually go into edit mode but show the grid slightly around where i drag
  the widget to"; for icons alone since 2026-12-25, [S-12950]): outside edit mode a left press on a desktop icon (Ctrl
  or Shift may be held, they shaped the selection) that moves past the drag threshold ([S-1745]) **moves it**
  (`CardGestures.MovesLocked`, `WidgetCard.LockedMove`): from where it was pressed, with the whole selection when it is
  in it ([S-11879]), snapped to the grid and kept in reach as an edit-mode move is ([S-1584], [S-06], [S-6608]), handed
  to another display's view where the pointer lets go there ([S-1591]), one undo step. **Edit mode stays off**: no bar,
  no page, no handles, no full grid; the local grid shows round where the block lands ([S-11874]). A press that does not
  move stays the icon's own click. Every other widget is moved, resized, set and added in edit mode (the Edit mode line,
  the hotkey). Not in a debug render's preview. Tests `DesktopGridTests.S2008_` (the regression: the locked press starts
  no edit-mode press, only the move).
- **[S-12950]** **Widgets are locked outside edit mode** (owner, 2026-12-25: "locking widgets should not be a separate
  thing anymore. the widgets should always be locked when not in edit mode. (except for the icon widgets)"): outside
  edit mode only desktop icons (the `desktopItem` kind, both sources, [S-5600]; the icons in a fence too) are moved,
  selected or deleted. Every other widget, a fence's card included, stays where it is: a press on it is its own click or
  gesture whatever part it lands on, a drag from it moves nothing, and no gesture selects it. Edit mode holds nothing.
  **One rule** (`WidgetLock`, Core): `IsIcon` says which widgets are the desktop's, `Holds(editMode, isIcon)` is asked
  by the press (`CardGestures.MovesLocked`), the selection's keys (`DesktopPicks.KeyOf`) and Delete
  (`DesktopDelete.Of`). It is no setting: there is no toggle, menu line or preference; a state file that still holds
  `preferences.lockWidgets` loads with the key dropped, one repair line ([S-1050]). *(From 2026-11-17 to 2026-12-25 Lock
  widgets was a setting, off by default, with a line in three menus.)* Tests `DesktopGridTests.S12950_`,
  `FirstDragTests.S12950_`, `DesktopDeleteTests.S12950_`, `ContextMenuTests.S12950_`, `SettingsMenuTests.S12950_`,
  `ShellSettingsTests.S12950_`; `--check first-drag` (every kind).
- **[S-12953]** **Locked widgets are not selected** (owner, 2026-11-19: "when the widgets are locked you should also not
  be able to select them except for the desktop icons of course"): outside edit mode a widget card is **not in the
  desktop's one selection** ([S-11877]): no click, Ctrl/Shift+click, band, Ctrl+A, arrow or type-to-find reaches it, it
  draws no selection, and no move carries it (`DesktopPicks.KeyOf` gives it no key). A fence is a widget here, its items are
  icons ([S-13011]); a band catches icons only. Edit mode keeps its own selection and selects everything. Tests
  `DesktopGridTests.S12954_`.
- **[S-12954]** **Icons are selected by every gesture** (owner, 2026-11-19: "the desktop icons should also be selectable in
  locked mode. make sure of that"): outside edit mode the desktop icons (free, in a fence, both sources) have click,
  Ctrl+click, Shift+click (the range in the desktop's order), the band, Ctrl+A, the arrows and type-to-find, and a drag of
  the selection carries them. A click on one icon of a selection selects it alone on the release ([S-6621]), also while the
  icons are laid out again between the press and the release (every repaint of the desk does; before, that relayout
  dropped the waiting press, so such a click kept the whole selection). Through the app's own wiring: `--check desk-select
  <out.txt>`, with real input `--live` (Debug; a real host and surface, every gesture above, PASS or FAIL). Tests
  `DesktopGridTests.S12954_`, `ItemSelectionTests.S6621_a_redraw_`.
- **[S-13060]** **The first press moves an icon; a widget's press is its own** (owner, 2026-11-19: "sometimes when i hover
  over a widget an try to drag it it does not work on the first try"; for icons alone since 2026-12-25, [S-12950]): outside
  edit mode a left press on a desktop icon moved past the drag threshold moves it ([S-2008]) on that first press, also the
  first one after another app had the foreground (the lease's foreground waits for the release, [S-13017]); a press in its
  open rename box is the text's (`CardGestures.MovesLocked`). On any other widget no press moves the card, whatever part
  it lands on. **One threshold** (`PressGesture.DragThreshold`, 3 DIPs on either axis; `CardGestures.DragThreshold` is it)
  for the card and every part that waits for its release. A row is focused on the tap, never the press (the details'
  lists, the removable drives); a slider's or the seek bar's track does not act on the press (`TrackPress`): a click jumps
  to where it was pressed, on the release (`SliderTrack.ValueAt`, where WinUI's slider puts it), and a drag follows the
  pointer from the threshold on (`TrackSlider`, the family's one slider, now playing's seek slider too). *(Until
  2026-12-25 a drag from any part of a widget moved the widget.)* Tests `FirstDragTests.S13060_`; `--check first-drag
  <out.txt> [--kinds a,b]` (Debug) presses every kind's row, button, track, thumb, text box, chart and empty spot through
  the card's own press, move and release on a real host and surface: an icon moves, every other widget stays, PASS or FAIL
  per kind and spot (posted mouse messages reach no XAML event). Real input: **not confirmed on a live desktop**.
- **[S-11874]** **The local grid** (`LocalGrid`, Core; `LocalGridOverlay`): while a block moves, on the locked desktop
  or in edit mode, or is resized or placed there ([S-23581]), the grid's lines are drawn **only round the box it lands
  in**, their strength falling with their place round it ([S-11886]: a rectangle grown evenly out of the box) to
  nothing at `LocalGrid.RadiusCells` (6 cells) past it, on the lines the edit-mode overlay draws
  (`GridGeometry.CrispLine`), the target's own cells lit in the accent's wash; in ten strengths (`LocalGrid.Steps`),
  under the cards: one small picture of the box and its fade ([S-24304], `LocalGridPicture`), drawn again when the block
  reaches another cell, fading in as the move starts (`LocalGrid.FadeInMs`, 120 ms)
  and out, slower, as it lands (`FadeOutMs`, 360 ms), an opacity transition. Not while the block is going to another
  display ([S-78]). Tests `DragPipelineTests.S11874_`; `--render drag` draws it (`drag-move-*`).
- **[S-11886]** **Fainter, wider, rectangular, slower out** (owner, 2026-11-15: "the light grid … should be less
  visible"; "should fade out a little slower"; later the same day: "the fade out of the grid should be bigger, and it
  should also not be round anymore"): the strongest line is `LocalGrid.PeakOpacity`, **0.2** (half the first 0.4).
  A line's strength is `LocalGrid.Strength`: 1 on the target box, then smoothstep of the point's distance from the
  box's edges taken per axis as the larger of the two, to 0 at `RadiusCells` (**6**, twice the first 3) cells, so
  the fade keeps the box's rectangle and grows evenly outward (no ellipse); the neighbours' borders ([S-11881]) fade
  by the same strength. A line is drawn at `PeakOpacity` times its strength rounded up to a tenth: layer k of
  `LocalGrid.Levels` holds the lines where the strength is above (k-1)/10 (the box grown by where the smoothstep falls
  to that), at the opacity that over the layers under it makes PeakOpacity × k/10.
  The fade-out takes `FadeOutMs` (360) against the fade-in's 120. Tests `DragPipelineTests.S11886_`.
- **[S-11890]** **A move touches only what changed** (owner, 2026-11-19: "dragging widgets on the desktop does not
  feel that responsive / fluid"): a move in edit mode or on the locked desktop (`DesktopWindow.PreviewMove`) draws its
  first pointer step at once, then coalesces the pointer's moves to **one step a rendered frame**, the latest winning
  (`PointerFrames`, on `CompositionTarget.Rendering`; a drop takes a waiting step first). A step (`BlockMove.Step`)
  says whether the block reached another cell: only then the moving cards' canvas offsets move (`WidgetCard.FollowMove`: the
  cell and the glass shape shift by the same pixels; the frost and the glass's tint follow the offset, [S-2114]),
  no size, resize grips, relayout, state change or event; the cards are freed from their neighbours by one join pass
  on the first step ([S-2244]) and joined again by one on the drop, none between (the moving cards keep their places
  to one another, [S-2457]); the local grid and the border marks ([S-11874], [S-11881]) change with them, or when the
  hand-off preview comes or goes. The drop: one store of the rects, one join pass, one undo step. `--check drag-bench <out.txt>` (Debug)
  times each stage (`DragProfile`) over a 120-frame pointer path on a real surface of 21 widgets (joined rows, icons),
  an icon on the locked desktop and widgets in edit mode, solid and Liquid glass. Tests `DragPipelineTests.S11890_`.
- **[S-11891]** **The dragged cards stick to the grid** (owner, 2026-11-19: "now the items dont stick to the grid
  anymore when moving in the preview. they should always stick to the grid"; replaces the same day's glue to the
  pointer): while dragged a block is drawn at the one translation it lands at, the snapped move ([S-1584]: on the grid, one cell at a time, [S-24500], as large as it was, [S-24502], [S-24503]; kept in reach, [S-6608]; on the lines at any scale, [S-11892]; over any card that stays,
  [S-11959] retired), stepping cell by cell; the local grid lights that
  box ([S-11874]), and the drop leaves it there. Tests
  `DragPipelineTests.S11891_`.
- **[S-11881]** **A move outside edit mode shows the borders** (owner, 2026-11-15: "when moving the widgets around in non edit
  mode it should show the borders too"): while icons move on the locked desktop they show their
  corner marks (edit mode's look, [S-31b], on the surface's marker plates), and every other card near where it lands
  shows its own at the local grid's strength where it comes nearest the target (`LocalGrid.Borders`: `Strength` at
  the point of its box nearest the target's centre, 1 where it touches it; past the fade none), so the neighbours'
  marks fade as the grid does (`WidgetCard.ShowMoveMarks`, `DesktopWindow.ShowMoveBorders`). Gone as the block
  lands or the move becomes the shell's drag. Tests
  `DesktopGridTests.S11881_`; `--render drag` draws it (`drag-move-*`: an icon moving, the cards near where
  it lands by their distance; `drag-groupmove-*`: several icons moving).
- **[S-24780]** **Every way an icon moves shows them** (a report, 2026-12-29: sometimes no corners). The shell's own drag, which a move
  becomes once it passed over a folder, a program or an app's window ([S-13026]), shows the local grid where the icons would land
  and the corners near it as the move did, over a fence and on free desktop, on every display; so does a move aimed at another
  display. What stands at home while it is dragged shows none. A card whose marks are built after it got its size lays them out at once.
  Check: `--check desk-files <out> --part drags`.
- **[S-11889]** **Desktop icons show the corners where placing is going on** (owner, 2026-11-15: "the desktop
  icons should also show the corners"; 2026-11-16: "when highlighting a folder it should not show the corners"): an
  icon draws the same corner marks as a widget round its grid box (its cell, [S-11875]) and over its highlight in
  edit mode (selected and as a neighbour, [S-31b]) and in a locked move, moving and near where the block lands,
  fading with the local grid ([S-11881]); **hovered, selected or highlighted on the locked desktop it shows its
  highlight alone** ([S-6627]). One rule
  (`SelectionRules.MarksShown(editing, selected, moveAlpha, icon, framed)`: edit mode, a move's strength, or selected
  and not an icon; never one of a selection's frame of several, [S-14310], which an icon is only in edit mode). Tests
  `GroupMarksTests.S11889_`; `--render drag` draws it (`drag-lasso-*`: the selected icons in their highlight alone).
- **[S-11878]** **When an icon's move leaves the desktop** (`DesktopDragOut.Starts`, Core): a move held by a desktop
  icon becomes the shell's drag of the selection ([S-5549]: XAML's item drag, from the icon, with the press still
  down) only when what it carries gives another target something (`DesktopCommands.Drag`'s files) and the pointer is
  **off Themia's desktop** (past every surface's work area: the taskbar, a gap; or over an app's window on the
  desktop: `WindowFromPoint`'s top-level window neither a surface nor the shell's `Progman`/`WorkerW`) or **over a
  drop target on it** that is not the desktop itself (an icon that takes files, `IDesktopIconView.TakesDrops`: a
  folder, a program, the Recycle Bin, an own icon waiting for its target; a widget that takes drops,
  `IWidgetDropTarget`); the moving cards are looked through. Then the cards go back where they started, nothing is
  stored (`DesktopWindow.CancelMove`), and the drag runs as [S-5549] says; let go back on empty desktop it moves the
  block there ([S-5546]). Everywhere else on the desktop, other displays included, it stays the move. A card held
  is never dragged out. Tests `DesktopGridTests.S11878_`.
- **[S-2000]** Outside edit mode a **plain left click** on a widget (no Ctrl, Shift or Alt), one that
  none of the view's own buttons, rows, links, sliders or boxes took, **opens what the widget is
  about at once** (`CardGestures.Opens`): the press must reach the card unhandled and so must its
  tap (`WidgetCard.OnTapped`), so a control that takes either keeps its click. Nothing waits: a
  double-click is nothing of the card's ([S-65]), and its second click opens nothing again. A
  widget that shows its Set up button ([S-1862]) and a debug render's preview ([S-1251]) open
  nothing; in edit mode a click selects ([S-1745]). A click that opened nothing (refused, missing,
  the shell said no) is logged; the desktop stays as it was.
- **[S-2001]** The widget decides, through its view: a view implements the SDK's `IWidgetOpens`
  (`CardOpen? Opens`, read on the click so it follows what the view shows now: the playing app, the
  folder it is in). Null opens nothing (not set up, no data yet, nothing fits); a view with nothing
  to open at all does not implement it. The shared views ask their module's part: `MeterPart.Opens`
  (default nothing). What is opened is a `CardOpen`, built only through its
  factories, and opened only through `IWidgetHost.Launcher.OpenCard`.
- **[S-2002]** A `CardOpen` is one of three kinds, each with its own gate, checked when it is built
  and again by the launcher on the literal value: a **target** `LaunchTargets` accepts (`Target`,
  `Web` for https pages only (an http page opens nothing), `Place` for a folder, file or `shell:`
  location, `SystemProgram` for a bare `.exe` name in the system folder: Task Manager), a **Settings
  page** (`Settings("sound")` → `ms-settings:sound`, the name lower-case letters, digits and dashes
  only), or an **app** (`App`). Windows' Clock app is its Apps-folder item
  (`shell:AppsFolder\Microsoft.WindowsAlarms_8wekyb3d8bbwe!App`, `CardOpen.ClockApp`).
- **[S-2003]** An app is the AppUserModelID another process reported (the media session's
  `SourceAppUserModelId`, `NowPlaying.AppId`): untrusted, so a packaged app's id becomes its
  Apps-folder target and a desktop app's own id (`Spotify.exe`, `Chrome`) passes only as ASCII
  letters, digits and `. - _` (no leading dot or dash, no `..`, at most 128). The launcher brings a
  running desktop app's visible window to the front (restored when minimised) and otherwise opens
  its Apps-folder item.
- **[S-2004]** A widget's own clicks stay its own: a kit row (`KitList`, plain and checked), a
  an item (`ItemList`), a calendar event, a header's button, the Quote widget's
  next-quote click and every WinUI control (buttons, sliders, toggles, links, which handle their
  presses) mark the click handled, so the card never opens on top of them. Empty space between
  them, the header's icon and title, and a widget's readouts are the card's.
- **[S-2005]** **An account widget's card opens nothing** (owner, 2026-12-18, WR-113: "the others should only open the
  webpage or app when you click the item itself like an email or meeting entry, not just anywhere." Of the task widget
  the day before: WR-112, [S-18854]). The mail, calendar, contacts and meetings widgets, lists and the single Contact
  and Meeting alike, are no `IWidgetOpens`: a click on the head, on the room under the last item, on a message or on a
  face with nothing to show does nothing. What opens is the item clicked, by its own click ([S-2004]): a message, an
  event or a meeting in its calendar ([S-1268]), a person, who is written to ([S-1277]). No module of them names a card
  target (`CardTargets`, each module's own tests).
- **[S-2006]** Weather widgets open MSN Weather's forecast for the widget's own place
  (`WeatherPages.Forecast(config, locale)`, SDK, beside `WeatherConfig`), in the UI language's
  market (`de-de`, …, `en-us` for English and any other), in its unit; the place travels as MSN's
  `loc` parameter (base64 JSON of the name and the coordinates to four places), because a name alone
  lands on whichever town MSN guesses. No place, no page.

Needs a manual pass (the live desktop): a click on each widget with a target ([S-2010]..[S-2045])
outside edit mode opens it once and at once; a click on a row, a button, a slider or a link does only what it did; a
click on an account widget's card beside its items opens nothing, a click on an email, an event, a meeting or a person
does what it did ([S-2005]); a
double-click does not enter edit mode; Ctrl+Alt+W and launching Themia again still do; in edit mode
a click still selects.

## A widget full screen (FULL-SCREEN)

For the owner's words of 2026-12-25: "fullscreen scratchpad has a different background color which should not be. you should also be able to make the
notes fullscreen as well".

- **[S-23710]** **One full screen for every widget that has one** (`FullScreen`, Sdk.WinUI.Kit): the live part of its view (the scratchpad's pad, the
  note's text) moves, never copied, into a windowed popup over the whole display and back; the card has none meanwhile, so nothing is
  edited in two places. At the top a toolbar in a flyout's sheet (`ChromeFrame`): the widget's own tools, a divider, Exit full
  screen. "Full screen" is one line on the widget's menu ([S-23691]), always there, and one glyph; a kind also has it in its title bar where WR-69's three buttons leave
  room. That button and Escape leave it; so do the card's removal and a switch of view. Themia's own window over a display never pauses Themia (`FullScreenApps` leaves out this process).
- **[S-23711]** **It stands on the card's own ground** (`IWidgetSurface.OpenFullScreen`, `WidgetCard.FullScreen`): the card's layers again, a display
  large, painted whenever the card is, by the same rule (`FillInk`: the user's colour, a preset's, the accent's share, Liquid glass's tint), the blurred wallpaper where it lies behind the
  card. So at each place of the screen it is the card's colour. *(It was the solid control fill, one grey for every design.)* It is always opaque, so where the card is see-through
  it is the nearest opaque ground: with the wallpaper known but not blurred on the cards, the blurred one; with none known, the card's colour whole; for a widget on no card, the card it would stand
  on (`WidgetGrounds.FullScreen`). Liquid glass is as clear as on the card, less so only where the text would be hard to read elsewhere on the display. The rim, glow, lens, grain and border are a card's and left out.
  Tests `WidgetGroundTests.S23711_`; `--check full-view`.
- **[S-23713]** **It has the keys while it is open**: the lease ([S-800]) is its card's, asked for as it opens, on every press in it and after a question
  asked over it. When another app comes to the front, or edit mode begins, it closes and takes no keys back; a question of Themia's own does not close it.
- **[S-23717]** **`Themia.exe --check full-view <outDir> --wallpaper <picture>`** puts a note and a scratchpad full screen by their menu line in eleven looks and measures the ground against the card's
  at the same place (at most 2 of 255 apart where the card is opaque or blurred), a PNG of each; then takes a note's text there and back, short, scrolled and from a card too small for it.
