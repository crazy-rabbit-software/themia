# Notes

The module `notes` ([S-6911]): one markdown note from the notes kept on this PC, edited in place. Its
tags are this file's alone; the root `SPEC.md` holds the host's sections and the note store's root
tags: a note is a document the app owns ([S-1340]), atomic and single-writer files ([S-1341], the
rename retried, [S-49]), ids by shape ([S-1342]), the index's trust boundary ([S-1343]), titles
([S-1344]), missing told from empty ([S-1345]) and the one pool ([S-1348], the host's `NotePool`
behind `IWidgetHost.Notes` and, for the properties menu, `SettingsHost.Notes`); `NoteStore` and the
files stay Core's.

Owning files: everything in this folder: `NotesModule.cs` (descriptor, view factory, menu lines,
JSON context), `NotesConfig.cs` (the note shown), `NotesView.cs` (the note through
its host, the debounce, its head) with `NotesView.Picker.cs` (the head's note picker, "…" and search),
`MarkdownEditor.cs` (the editor and its menus), `Markdown/` (`NoteMarkdown`, `NoteEditing`, `NoteHistory`,
`NoteText`: the grammar, the keys and commands, undo, the lines to redraw), `NotesLayout.cs` (the
body's sizes and whole lines), `NoteSearch.cs` (what the head's search finds, pure), `NoteMenus.cs` (which action stands where: the selection's
menu, the text's menu, the head's picker and "…"), `NotesMenu.cs` (its properties-menu lines), `Preview/` (Debug renders:
`--state sample|search|searching|searchClosed|title|selection|context|picker|more|notsaved|confirm`), `Localization/Locales/` (its own `NotesStr`, 40
languages). Tests: `Tests/NoteMarkdownTests.cs`, `Tests/NoteEditingTests.cs`, `Tests/NotesLayoutTests.cs`,
`Tests/NoteMenusTests.cs`, `Tests/NoteSearchTests.cs`, `Tests/NotesMenuTests.cs`, `Tests/NotesSizingTests.cs` (run by `tests/Themia.Modules.Tests`); the
store's are Core's `NoteStoreTests` and `LocalStoreFixtureTests`.

- **[S-128]** The note is handed to the note pool on a 400 ms debounce and flushed on blur, on
  switching note and on detach; the debounce is a write-rate limit, not a correctness path. A change
  from elsewhere never overwrites an unflushed local edit ([S-1348]).
- **[S-129]** The editor's chrome is removed through the text control's own resource keys (the
  `RichEditBox` shares the `TextBox`'s), not its `Background`: the stock template's visual states
  assign the border element directly and outrank a local value, so the field would light up solid
  on hover.
- **[S-3962]** No hover state: the pointer-over fill is the rest one (clear), and the field's border is
  no thickness in every state, so it never lights up as the pointer crosses it. Nor on focus (user
  requirement): the focused fill is the rest one too, with no accent frame or line (the focused state's
  own border thickness is zero, and no system focus rectangle); the caret alone shows where the keys go.
  Through the same resource keys, theme roles only.
- **[S-130]** "Clear note" confirms in a dialog. The text is unrecoverable, so one click is not
  enough, and failing to show the dialog leaves the note alone. It empties the note's body (for every
  widget showing it); the note and its title stay.
- **[S-1346]** A desktop widget with no `NoteId` creates a note of its own on first show (named after
  the widget's label, else "Note") and saves the id. A preview card (a debug render) creates nothing: it
  shows an empty draft that is never saved (original S-32).
- **[S-1347]** A widget whose note was deleted (anywhere) says "This note was deleted" and where to
  pick another (the properties menu, or the head's picker, the title then "Choose a note", [S-20235]); it is never
  handed another note, and a pending edit to it is dropped (original S-36).
- **[S-1349]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Note** (the note shown at the end of its line;
  its submenu: a note when the shown note was deleted, the notes on this PC as a choice of one, each
  with when it was last written, "no notes" as a note; then Rename… for the note shown, New note
  (makes one and shows it) and Delete note, always confirmed ("Delete this note?", naming it under the question, [S-3727]); without a pool a
  note says notes are not available) and, under a divider, **Clear note** ([S-130], confirmed, greyed while
  the note is empty; not there while no note is shown, none kept on this PC or the one shown deleted,
  [S-6070]). The note has no text size of its own (G3, 2026-10-29: its Font size is gone): it is drawn in
  the family's steps at the text size every widget follows, ⚙ › Appearance › Text size ([S-3590],
  [S-6700]). The menu is built again on every change, so it follows the pool (original S-38). (Tests `NotesMenuTests`.)
- **[S-1350]** Block syntax, one line each: `#`..`###` (a space after the hashes), `- ` `* ` `+ `
  bullets, `1. ` / `1) `, `> `, `---` `***` `___` rules, and fences (every line between two fence
  lines is code). Indent depth: two spaces or a tab a level, capped at 6 (original S-15).
- **[S-1351]** Inline: bold `**`, italic `*` and `_` (word boundary only, so `snake_case` stays
  plain), strike `~~`, code (backticks, never nests) (original S-16).
- **[S-1352]** The spans of a line concatenate to exactly the source line; an unpartnered delimiter is
  literal text. The editor formats spans at their offsets and never rewrites text (original S-14/S-18).
- **[S-1353]** Every intercepted key and command is a pure `(text, selection) → (text, selection)` in
  `NoteEditing`; the control only applies the smallest replacement and places the caret.
- **[S-1354]** Enter continues `- `, `- [ ] ` (unchecked) and `1. ` (numbered on) when the caret is in
  the item's content; on an item holding only its marker it clears the marker. Shift+Enter is a plain
  newline (original S-19).
- **[S-1355]** Tab / Shift+Tab indent / outdent every touched line by two spaces; a tab outdents as one
  unit (original S-20).
- **[S-1356]** Ctrl+B / Ctrl+I wrap in `**` / `*`, unwrap when already wrapped (inside or just outside
  the selection), or insert an empty pair with the caret between (original S-21).
- **[S-1357]** Paste is plain text only, line endings normalised to `\n`. Native drag-and-drop is kept
  (RichEdit moves text correctly); whatever formatting a drop brings is overwritten when the touched
  lines are redrawn (original S-23, adapted).
- **[S-1358]** Tasks: `- [ ] ` / `- [x] ` (`X` too); a done item is struck and dimmed (secondary); a click that
  leaves the caret on the box toggles it, length-preserving. The box is drawn as a mark, tertiary like
  the other marks (never the accent, [S-6706]), rather than as an icon over the text — a `RichEditBox`
  cannot host one (original S-17, simplified).
- **[S-1359]** The formats (the text's menus, [S-14772]): heading cycles H1 → H2 → H3 → body (level from the first
  touched line); bullet / numbered / task / quote apply to every touched line, replace any other block marker,
  and strip when every line already has them; the menus light the formats in force at the selection (a row's icon as
  Windows lights a checked command, a list line checked; a checked task's strike does not light Strike,
  `NoteMenus.IsOn`) (original S-27).
- **[S-1360]** Undo/redo is the editor's own (`NoteHistory`: Ctrl+Z, Ctrl+Shift+Z, Ctrl+Y, the menu):
  runs of single-character typing coalesce, Enter and pastes are steps of their own, no timers, 200
  steps. The control's own stack is off — it would also hold every formatting pass (original S-22).
- **[S-1361]** Only the lines an edit touched, plus lines whose parse changed (a fence opened or
  closed), are redrawn (`NoteText.LinesToRedraw`); replacements never split a surrogate pair.
- **[S-1362]** No word or character count, and no "Saved" (user requirement). The note's last write
  failing (the pool's save events) is the problem glyph in the head before its search icon (`KitStatus`), its tooltip
  "Not saved", the family's rule for content kept through a failure ([S-6710]); the title gives the glyph its room.
- **[S-1363]** The body is the text alone under the head ([S-20235]), in the card's inset
  as the editor's own padding (12, [S-6703]; 5 under a title bar, [S-20847]), at least a title's line and one more. The widget is
  the one note at every size: there is no note list beside the text, at any size (user decision; the head's picker
  switches notes; its search shows the notes it found while it has words in it, [S-20237]). The note is drawn in the family's
  steps ([S-6700]): a first-level heading (the note's title) Title, 20 on its 28 line, smaller where
  its words need it ([S-20853]); every other line Body,
  14 on 20, lower headings BodyStrong; two weights (a bold span 600); the markdown marks tertiary, a done
  task, code and a quote secondary, everything else primary, given to the RichEdit as the roles' opaque
  colours on the card ([S-6738]). A note it cannot show (deleted, unreadable, no notes on this PC) is a
  message under the head ([S-6714]; the warning for an unreadable one).
- **[S-14268]** A picture of the note (its sample on the add page, a render: unbound, no pool) stands as the desktop
  does: the head naming the sample's note ("Groceries") with its picker, "…" and search icon, the buttons opening nothing, the
  text under it. Renders `--render widget notes --state sample|search|searching|confirm --sizes range`.
- **[S-1364]** The head's picker ([S-20236]) opens the note picker (every note, the shown one checked, then New note), at
  every size; Rename… and Delete note… are the head's "…".
- **[S-11206]** Converted to the sizing ([S-2438]): the text in a free range, 160..600 wide and 80..600 high (a new one
  300 × 200), under the head's band ([S-20235]: 160 × 110 at least, 300 × 230 new, `NotesLayout.Sizing`); the text
  wraps and scrolls. What a small card leaves out is [S-20847].
- **[S-20847]** **A small note** (`NoteForms`, root [S-20840]; the text it is written in keeps its size): the title bar and the text, from 140
  across and with room under the bar for a heading and two lines; else its words to read ([S-20854]). Where the user has hidden the title bar the text
  stands alone, from one line of it up. Under a title bar the text starts 5 below it, where a list's first line
  stands in its row, not the 12 of a card without one. Under 200 across the
  title bar's picker and "…" leave before its name is cut ([S-20236] above that). Tests `NoteFormsTests`. Renders `--state sample|long|empty|gone|notsaved`.
- **[S-20853]** **A title that would not hold its words, or would fill the card, is smaller** (`NoteForms.HeadingSize`, `HeadingSizeIn`): where its mark and first word, or its longest word, do
  not stand on one line it takes a smaller size, down to the text's. A mark never stands alone and no word is broken.
  It also gives way down to that size where all of it would take more than half of the text's room.
- **[S-20854]** **A note too small to write in shows its words** (`NoteGlance`, `NoteGlanceView`): its lines without their markdown marks, headings
  semibold, done tasks secondary; 14 from three lines of it, else 12, down to 9 for the first line's longest word to stay whole; in a
  low card one line, the lines after each other; in a narrow tall one that line turned a quarter; in the smallest the first letter.
  A line with a word too long for the card is cut at its end. The mark of a note not saved ([S-1362]) has its own place beside or under the words,
  and in a card for one of the two it stands alone. A click in a card of 96 × 52 or more opens the text to write in, until the keys leave it.
  An empty note keeps its hint.
- **[S-1365]** A format runs on the note's selection: the selection's bar takes no focus, and a format from either
  menu gives the note the focus back first. Bold, italic, strikethrough, code, bulleted list, checklist and quote are
  Segoe Fluent glyphs checked against the font; heading and numbered list are lettered ("H", "1.", in the text's face,
  semibold) because the font has neither.
- **[S-1366]** The editor admits no formatting the markdown does not hold: rich-text accelerators off,
  every Ctrl chord other than clipboard, selection and caret keys swallowed (Ctrl+Alt passes: AltGr),
  no stock selection flyout nor stock context menu (each carries Underline): its own menus ([S-14772]), copy as plain
  text. Keys are not intercepted while an IME composition is open.
- **[S-1367]** *(Retired: the widget never shows a note list beside the note, [S-1363]; the line's
  picker of [S-1364] picks, creates, renames and deletes.)*
- **[S-1368]** *(Retired: the debug widget gallery and its fixtures are gone, [S-1863].)*
- **[S-3963]** *(Retired 2026-11-20 by [S-14770]..[S-14772]: no formatting bar on a first line of its own; the
  formats are the text's menus, the picker and "…" the head's, [S-20236].)*
- **[S-14770]** *(Its overlaid row and its top edge replaced by [S-20235], the owner's head of 2026-12-22; the editor's own padding and the
  text's menus stand.)* **The text from the top, the edit row overlaid** (owner, 2026-11-20: "for the notes widget, the text
  should start all they way at the top with the correct space of course, the edit bar should be shrunk, actions that
  can be inlined into a menu that opens at the mouse location after selecting text should be. the name of the note
  should also be shown with the dropdown selector. the edit row should bascially be overlayed on the topright with the
  text"). The note's text starts at the card's top inset: the editor is the card's whole box (it owns the top edge,
  `IWidgetTopEdge`) with the inset as its padding on all four sides, and no row stands over it (WR-1). What the row held
  is the pill over the text's top end ([S-14771]) and the text's own menus ([S-14772]). The sizing has no row in it
  ([S-11206]: 80 and 200 high, a row lower). (Tests `NotesSizingTests`; gap and item checks: no top band.)
- **[S-14771]** *(Retired by [S-20235], [S-20236]: the pill over the text's top end, shown under the pointer, is the head,
  always there.)*
- **[S-20235]** **The note's head** (owner, 2026-12-22: "notes and calendar should get the same header as the list
  widgets."): the head base (root [S-18800]) on the card's top edge, the text under it. Its title is the shown note's name
  ("Note title" for a blank one, "Choose a note" while none is shown, `NoteMenus.Title`), always the note's own: the
  widget has no second title. Counted in the sizing by the head's 30 (`HeadLayout.Over`). Where it stands (top, bottom, not at all) is the head base's
  container's (`HeadFrame`, root [S-20290]). A card placed before keeps its size and its text stands 30 lower, one line and a half less of it seen; one
  under the new least height grows to it. Tests `NotesSizingTests.S20235_`, `NoteMenusTests.S20235_`.
- **[S-20296]** **The inset where the head is not**: the editor pads all four sides itself; the edge the head stands on counts as the head's
  (`IWidgetInset`: no top inset under it, no foot inset over it), so a Transparent note with its title bar at the bottom or hidden reaches the card's top edge
  with its text as any face does. The sizing without a head is the text's own (160 × 80 at least).
- **[S-20297]** **Rolled up** (root [S-20160]) a note says how many notes this PC keeps, a glyph and the number: the picker behind the
  chevron chooses among them. The chevron and "…" go with the body.
- **[S-20236]** **The head's buttons**: the chevron ("Choose a note": every note, the shown one checked, then New note) and,
  while a note is shown, "…" (Rename…, Delete note…; `NoteMenus.More`), then the search icon. The title is cut before a
  button goes: they are the only way to another note on the card. Rename… and a double-click on the title rename the note in the
  title's own place (root [S-18802]), for every widget showing it; Delete asks beside "…" ([S-1500]). Clear note stays the
  widget's page's ([S-130]). Tests `NoteMenusTests.S20236_`.
- **[S-20237]** **The head's search** finds among all notes on this PC, by name and text, every word typed in one or the
  other (root [S-18804]), in the picker's order, and shows them in the text's place on the row item base (dense, as a new contacts list): the note's name over a line of its text,
  the first line holding a word, its markdown marks left out, starting at a word near a find that stands far along it (`NoteSearch`;
  the note's first line where only the name holds the words). The number of rows is the card's, never a setting ([S-666]).
  They are items as any list's, so the widget has the Item background and Item text ([S-6570]); the note itself takes neither. A click on
  one, or Enter on it, opens the note and ends the search; "Nothing matches." while none does. What was just typed in the note is
  flushed first, so it is found too. The pool keeps every text it has read, so a note's file is read once at most, on the first
  letter; every further letter looks through texts in memory. Tests `NoteSearchTests.S20237_`; renders
  `--state search|searching|searchClosed`.
- **[S-14773]** **Whole lines at the foot** (WR-5: no part row). The text's lines under the top inset end on a whole line:
  where the inset's foot would cut a line mid-height, that line is not drawn and the foot's padding takes the room down to
  where the last whole line ends (`NotesLayout.CutLine`, measured on the laid-out lines whenever the text or the box
  changes). At the least size (the text's 160 × 80: 56 under the inset) the title (28) and one line (20) stand whole and the third,
  which showed 8 of its 20, does not. Scrolled, the text is the field's (the lines past the room are its scrolling).
  (Tests `NotesLayoutTests.S14773_`.)
- **[S-14772]** **The selection's menu at the pointer**: letting go of the left button over text it selected (a drag, a
  double-click; not a click, which places the caret or ticks a box, [S-1358]; not in a note that cannot be typed in)
  opens the selection's bar where the pointer let go, down and to the right of it ([S-1748]): the one menu look
  (`ItemMenu.ShowBar`, a `CommandBarFlyout`'s icon row) with every format the toolbar had, all of which act on the
  selection or its lines: Bold, Italic, Strikethrough, Code, Heading, Bulleted list, Numbered list, Task list, Quote
  (`NoteMenus.Formats`), each lit while in force at the selection ([S-1359]). It takes no focus, so typing goes on in
  the text and closes it; so do a press in the text, Escape (which does nothing else) and the focus leaving for
  anything but a menu. A right-click in the text, Shift+F10 or the Menu key opens the text's menu (`NoteMenus.Text`,
  Context): Cut, Copy, Paste and the marks (Bold, Italic, Strikethrough, Code) in its row, as Windows' text menus are; a
  paragraph's kinds (checked while in force), Undo, Redo and Select all in its list, each with its key; twelve icons
  were more than the row holds, and the command bar folded two into its list on its own, one still lit
  (`NoteMenus.RowMost`). The keys stay (Ctrl+B, Ctrl+I, Tab, the list continuations). The formats in a menu's row are
  `QuickCommand`s after Paste ([S-1740], `ContextMenuLayout.IsFormat`). Renders `--state selection|context` draw the
  sample with "Coffee beans" selected and each menu open (`<png>-popup<n>.png`). (Tests `NoteMenusTests`, Core's
  `ContextMenuTests`.)

Needs a manual pass: the widget on a live desktop ([S-128]..[S-130], [S-1346], [S-1347], [S-1349],
[S-1364]..[S-1366], [S-14772], [S-20235]..[S-20237]: typing saved and shown in a second widget of the same note, no fill or accent
line on the focused text box, the head's picker, "…", rename box, question and search (typed in,
a find opened, Escape), the selection's bar after a drag and a double-click and gone on typing,
a click and Escape, a format from it landing on the selection, the right-click and Shift+F10 menus, Clear and Delete with
their questions, an IME
composition, the properties menu's notes; G3: no border or accent line on hover and focus now that only the
border's thickness is cleared, [S-3962]; the marks tertiary and a done task secondary on a light card, which the
light renders draw in the primary role although the roles' opaque colours are right, [S-1363]), never in a
render or a test, which save nothing.
