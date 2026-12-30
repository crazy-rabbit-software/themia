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
its host, the debounce, its head) with `NotesView.Forms.cs` (its text or a small card) and `NotesView.Picker.cs` (the head's note
picker, "…" and search), `NoteReading.cs` (the note's lines without their marks, for the small cards and the count), `NoteForms.cs` (the forms and the
small cards laid), `NotePhrase.cs` ("3 left", "Edited yesterday"), `NoteSmallView.cs` (their view), `MarkdownEditor.cs` (the text and
its menus), `NoteType.cs` (its type), `NoteRtf.cs` (a whole note as one rich text), `Markdown/` (`NoteMarkdown`, `NoteLinks`, `NoteEditing`, `NoteHistory`, `NoteText`: the grammar, the links, the keys and
commands, undo, the lines to redraw), `NotesLayout.cs` (the sizing, whole lines), `NoteSearch.cs` (what the head's search finds, pure), `NoteMenus.cs` (which action
stands where: the selection's menu, the text's menu, the head's picker and "…"), `NotesMenu.cs` (its properties-menu lines), `Preview/`
(Debug renders: `--state sample|writing|search|searching|searchClosed|title|selection|context|picker|more|notsaved|confirm|long|text|empty|gone|code|marks`),
`Localization/Locales/` (its own `NotesStr`, 40 languages). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`); the
store's are Core's `NoteStoreTests` and `LocalStoreFixtureTests`.

- **[S-23540]** **The note is one text, read and written in** (owner, 2026-12-25: "the notes widget changes its style based on editing or viewing. i dont
  like that, i want it changing its style immeadiately, being a wysiwyg editor but with markdown. it should always show the annotating elements like
  the # or * but it should show them in a less visible color. basically there should not be any layout shift when clicking into it to edit."). The
  same control ([S-1366]) stands before, during and after: the note's markdown source, each line set as what it is while it is typed
  ([S-23541]), its marks always there, tertiary ([S-1358]). A click puts the caret at the character clicked; no character moves for it, nor as the keys
  leave, and the scroll stays where it was. The control has one colour in every state, its hint too: else it set the whole text in another one as it took
  the keys, over every mark's (Themia light on a dark Windows). An empty note's hint stands on the line the
  first letter will. Nothing in the view asks whether the text has the keys but the keyboard's lease. A note's first heading
  that is its name stands too, as any line: it is the note's text. Tests `NoteEditorTests.S23540_`; `--check still-text` ([S-23547]).
- **[S-23541]** **Its type** (`NoteType`, pure) is the family's: Body 14 on 20, a heading of the first level Title 20 on 28, of the second and third
  BodyStrong, a bold span BodyStrong, code Consolas; the marks of a run on the run's own size. In a card with no room for a title bar the first
  level is BodyStrong too: larger it stood a word a line. Every line 2 over and under. Tests `NoteTypeTests.S23541_`; render `--state marks`.
- **[S-23543]** A wrapped line of a list or a quote stands under its words, not under its mark: indented as wide as the mark is drawn, at most 80; none
  behind a tab. Tests `NoteTypeTests.S23543_`.
- **[S-23544]** **Where the text stands**: in every card from 100 × 90, under the title bar from 160 wide, alone in a narrower one (`NoteForm.Text`). A smaller card
  has no two lines of it and says what is in the note ([S-21721]); a click there opens nothing, since it could only put something else in its place.
  Tests `NoteFormsTests.S23544_`.
- **[S-23545]** The control takes colours, face and sizes as values, not the family's brushes: the card tells the view when the design was applied
  (`IWidgetLookAware`), and the text is drawn again where one of them changed (theme, card colour, text levels, weights, tracking, font, text size).
  Tests `NoteTypeTests.S23545_`; `--check still-text`.
- **[S-23714]** **Full screen** (owner, 2026-12-25: "you should also be able to make the notes fullscreen as well") is on the widget's menu and first in the title bar's "…", in the
  words and with the icon the scratchpad has (root [S-23710]). It is no button of its own there: the bar has its three already (WR-69). Not for a note that cannot be written in. Tests `NoteMenusTests.S20236_`.
- **[S-23715]** **The note full screen** is the card's own text control, moved: one text, one undo history, saved as ever ([S-128]), and nothing to write in on the card
  meanwhile. Its lines are at most 600 wide in the middle of the display (`NoteForms.FullInset`), which scrolls over its whole width. In the toolbar stand the note's name, the picker ([S-1364]) and
  the words of a write that failed ([S-1362]). From a card of any size, one too small for its text too. The line at the top and the caret come along; back on the card, a note nobody scrolled
  stands where it stood to the pixel, else at the line read last, the caret in sight where something was typed (`NotePlace.Back`). A note deleted elsewhere meanwhile, or unreadable, closes it.
  Tests `NotesLayoutTests.S23715_`, `NoteFormsTests.S23715_`; `--check full-view` (root [S-23717]).
- **[S-23910]** The text control outlives its card (Windows lets go of it late), so the card takes every handler off it as it
  goes, and its menu. One left on it kept the card: each switch away from a view with a note left a whole card in memory.
- **[S-23546]** **Links** (`NoteLinks`, pure): `[words](address)` and an address typed as it is (`https://`, `http://`, `www.`; a sentence's punctuation after it is not
  its), its words underlined, its marks and address as every mark. Only http, https, www and mailto are links; anything else is the text it is. Ctrl+click
  opens one, as in an editor; a click alone writes in it; the menu of a right-click on one has "Open link". Opened by the host's launcher, never by the
  view. Tests `NoteMarkdownTests.S23546_`, `NoteMenusTests.S23546_`.
- **[S-23547]** **`Themia.exe --check still-text <out.txt> [--long]`** measures every character's place in the card at rest, with the keys and the caret in the text,
  after a letter typed and taken back (its line drawn alone set as the whole note was), and at rest again, from the top and scrolled: four notes at six sizes, light and dark, in a serif, at text size 1.5 and
  without a title bar. Then a design changed under a standing note, and notes of 300, 1000 and 3000 lines typed in, with the time a letter takes (`--long`: these two alone).
- **[S-21710]** A new note is 300 × 230 (`NotesLayout.Sizing`: 300 × 200 of text under the head's 30); its card takes any size. A larger card shows more of
  the note, never larger type, and never a list of
  notes beside it (user decision; the head's picker switches notes, its search finds them, [S-20237]); nowhere a word count or "Saved"
  ([S-1362]). On a Transparent card title and text start at its edge (`IWidgetInset` None; the text keeps its own insets). The text runs at most 600 wide.
- **[S-21720]** **What a note says** (`NoteReading`, pure), for the small cards and "3 left": one line for each source line with something on it, in order,
  without its marks; a mark the editor does not know ([S-1350], [S-1351]) is text; a first heading that is the note's name is left out there, the name
  being said over it. It never writes. Tests `NoteReadingTests`.
- **[S-21721]** **A small note** (`NoteForms`, `NoteSmallView`): under 60 wide "3 left" or its number alone; under 30 high, and under 60 high, one line: the name, the
  open tasks after it, "3 left" at its end (under 160 wide the name and the number); 60 to 89 high from 100 wide two lines, "3 left" beside
  them where the first task still stands whole, else the number at the name's end, a long name cut before it; 60 to 99 wide "3 left", or the name and the number where both stand, over the open tasks.
  From 100 × 90 the text itself stands ([S-23544]). The lines stand 8 from the edge, 4 under 70 wide. A task there stands whole on as many lines as it needs, the last on those left; on
  one line a first task that stands whole is not cut for the start of a second, nor for the name's larger step. A
  name of which not five letters stand gives its place to what is left. A note with no open task shows its first lines
  there (a done task never, it would read as one to do) and no count; without room for the name its first letter. The hint of an empty note is whole or not
  there: the name says enough. Tests `NoteFormsTests`.
- **[S-21723]** **What the bar says beside the name** (`NotePhrase`): "3 left", nothing while no task is open; from 400 wide also when the note was
  last written, "3 left · Edited yesterday"; "Not saved, trying again" in its place from 280 wide ([S-1362]). It is the head's phrase ([S-21603]): it stands
  only where the name, it and the buttons all stand whole; where the longer words do not, "3 left" alone may, asked of every wording an age can take, so that none comes or goes as the hours pass. Never while searching or without a note. The bar says how long ago in words
  (`LocaleFormat.Relative`, one unit; yesterday and the days before it by the calendar), the picker beside each note, at the line's end ([S-21724]), as
  every list says an age (`KitText.Compact`: "18m", "3h", "2d", then the day). Tests `NotePhraseTests`.
- **[S-21725]** **The text control is made once its view stands in its window** (`MarkdownEditor.Make`, from `NotesView.BuildEditor` alone), with nothing
  waiting to be laid out. A `RichEditBox` runs the window's waiting layout inside its own constructor: made with each view, it laid out the
  card placed before it while the next was being built, and two notes placed together at 125 % failed (E_FAIL). The view is loaded before its first
  picture, so the text is there in it; a card that has no room for the text makes none. Until then the editor holds the text itself. The control puts its
  own face on all of its text as it is first laid out, so the lines are drawn again then ([S-7067]). Tests `NoteEditorTests.S21725_`.
- **[S-21724]** A menu line can say a few words at its end, where another has its key (`ItemMenuEntry.Detail`, shared).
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
- **[S-24807]** **The introduction** (owner, 2026-12-30: "on the first view for new installs add a notes widget which shows a very short
  introduction of how to use themia, (right click menu etc)"): a widget with `Introduces` set (the first-run Home's) makes "Welcome
  to Themia" as its first note instead of an empty one, and the flag goes. It names the menus' lines in the menus' own words, in the
  language of that moment, and is a note as any other. A note of that title already there (after a reset, which keeps the notes) is
  shown instead of a second. Test `NotesMenuTests.S24807_`.
- **[S-1347]** A widget whose note was deleted (anywhere) says "This note was deleted" ("Deleted" in a card without the room) as a set-up
  message ([S-18672]) with the button "Choose a note" (the head's picker; the title says the same, [S-20235]); it is never handed another note, and a pending edit to it is dropped (original S-36).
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
  leaves the caret on the box toggles it, length-preserving. The box is a mark, tertiary like
  the other marks (never the accent, [S-6706]). Marks are never struck, slanted or underlined themselves.
- **[S-1359]** The formats (the text's menus, [S-14772]): heading cycles H1 → H2 → H3 → body (level from the first
  touched line); bullet / numbered / task / quote apply to every touched line, replace any other block marker,
  and strip when every line already has them; the menus light the formats in force at the selection (a row's icon as
  Windows lights a checked command, a list line checked; a checked task's strike does not light Strike,
  `NoteMenus.IsOn`) (original S-27).
- **[S-1360]** Undo/redo is the editor's own (`NoteHistory`: Ctrl+Z, Ctrl+Shift+Z, Ctrl+Y, the menu):
  runs of single-character typing coalesce, Enter and pastes are steps of their own, no timers, 200
  steps. The control's own stack is off — it would also hold every formatting pass (original S-22).
- **[S-1361]** Only the lines an edit touched, plus lines whose parse changed (a fence opened or
  closed), are redrawn (`NoteText.LinesToRedraw`); a whole note (shown, or drawn in another design), and an edit of more than 50 lines, is
  set as one rich text (`NoteRtf`), the caret and the scroll kept, and read back: a text that came back as another is never taken for an edit. Its weights
  are set after it, run by run; a note of over 300 heavy runs has the control's own bold (700), which a rich text brings. A line's end is set as the line.
  Drawn run by run a note of 300 lines took 2.5 s, and one batch of it all brought the process down (0xC0000005 in the control). Replacements never split a surrogate pair.
- **[S-1362]** No word or character count, and no "Saved" (user requirement). The note's last write
  failing (the pool's save events) is said once: "Not saved, trying again" in the warning's colour as the bar's phrase, from 280 wide where it stands
  whole beside the name (the search button gives it its room, [S-21723]), else the problem glyph in the head (`KitStatus`) with those words as its tooltip; a small card has the glyph in the count's place ([S-21721]).
- **[S-1363]** The body is the text alone under the head ([S-20235]), in the card's inset (12, [S-6703]; 4 under a title bar). The text is set
  by [S-23541]; the markdown marks tertiary, a done
  task, code and a quote secondary (code in the family's code face as well, [S-7067]), everything else primary, given to the RichEdit as the roles' opaque
  colours on the card ([S-6738]). A note it cannot show (deleted, unreadable, no notes on this PC) is a
  message under the head ([S-6714]; the warning for an unreadable one).
- **[S-14268]** A picture of the note (its sample on the add page, a render: unbound, no pool) stands as the desktop
  does: the head naming the sample's note ("Groceries") with its picker, "…" and search icon, the buttons opening nothing, the
  text under it. Renders `--render widget notes --state sample|search|searching|confirm --sizes range`.
- **[S-1364]** The head's picker ([S-20236]) opens the note picker (every note, the shown one checked, then New note; the one part every such
  title bar has, root [S-24560], with a search box over many notes) at every size: on a card with no title bar it is a line of the card's menu (root [S-24562]); Rename… and Delete note… are the head's "…".
- **[S-1365]** A format runs on the note's selection: the selection's bar takes no focus, and a format from either
  menu gives the note the focus back first. Bold, italic, strikethrough, code, bulleted list, checklist and quote are
  Segoe Fluent glyphs checked against the font; heading and numbered list are lettered ("H", "1.", in the text's face,
  semibold) because the font has neither.
- **[S-1366]** The editor admits no formatting the markdown does not hold: rich-text accelerators off,
  every Ctrl chord other than clipboard, selection and caret keys swallowed (Ctrl+Alt passes: AltGr),
  no stock selection flyout nor stock context menu (each carries Underline): its own menus ([S-14772]), copy as plain
  text. Keys are not intercepted while an IME composition is open.
- **[S-20235]** **The note's head** (owner, 2026-12-22: "notes and calendar should get the same header as the list
  widgets."): the head base (root [S-18800]) on the card's top edge, the text under it. Its title is the shown note's name
  ("Note title" for a blank one, "Choose a note" while none is shown, `NoteMenus.Title`), always the note's own: the
  widget has no second title. Counted in the sizing by the head's 30 (`HeadLayout.Over`). Where it stands (top, bottom, not at all) is the head base's
  container's (`HeadFrame`, root [S-20290]). A card placed before keeps its size and its text stands 30 lower, one line and a half less of it seen; one
  under the new least height grows to it. Tests `NotesSizingTests.S20235_`, `NoteMenusTests.S20235_`.
- **[S-20297]** **Rolled up** (root [S-20160]) a note says how many notes this PC keeps, a glyph and the number: the picker behind the
  chevron chooses among them. The chevron and "…" go with the body.
- **[S-20236]** **The head's buttons**: the chevron ("Choose a note": every note, the shown one checked, then New note) and,
  while a note is shown, "…" (Full screen, Rename…, Delete note…; `NoteMenus.More`), then the search icon. The title is cut before a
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
- **[S-14773]** **Whole lines at the foot** (WR-5: no part row): the text ends where the last line that fits does, so
  no line is cut mid-height (`NotesLayout.CutLine`, measured on the laid-out lines whenever the text or the box
  changes while it stands at its top; scrolled, the foot is left alone, so nothing moves under the reader); the lines past it are the scrolling's. (Tests `NotesLayoutTests.S14773_`.)
- **[S-14772]** **The text's menus**: letting go of the left button over text it selected (a drag, a double-click; not a click, which places the
  caret or ticks a box, [S-1358]; not in a note that cannot be typed in) opens the selection's bar ([S-24591], [S-24592]). It takes no focus, so
  typing goes on in the text and closes it; so do a press in the text, Escape (which does nothing else) and the focus leaving for anything but a
  menu. A right-click in the text, Shift+F10 or the Menu key opens the text's menu (`NoteMenus.Text`, Context, [S-24593]): Cut, Copy, Paste and the
  marks (Bold, Italic, Strikethrough, Code) in its row, as Windows' text menus are; a paragraph's kinds (checked while in force), Undo, Redo and
  Select all in its list, each with its key; twelve icons were more than the row holds. The keys stay (Ctrl+B, Ctrl+I, Tab, the list
  continuations). The formats in the menu's row are `QuickCommand`s after Paste ([S-1740], `ContextMenuLayout.IsFormat`). Renders `--state
  selection|context` draw the sample with "Coffee beans" selected and each open (`<png>-popup<n>.png`). (Tests `NoteMenusTests`, Core's
  `ContextMenuTests`.)
- **[S-24590]** **What is selected is seen** (owner, 2026-12-26: "highlighting something in the notes widget is not possible, it does not show up as
  highlighted"): marked in the accent as long as the user is at it, also while the selection's bar or the text's menu is open; once the keys are
  elsewhere nothing stays marked. The bar had been a flyout, which took the keys from the text the moment the button was let go, and Windows' box
  draws no selection without them (`SelectedText`, for the menu, which does take them).
  In every text box the mark is the accent, or its first darker shade on which Windows' white selected words are read
  (`DesignLook.SelectedTextShade`: a yellow or a pale blue accent hid them). There is no highlighter format: Markdown has none.
- **[S-24591]** **The selection's bar is one low row** (owner, 2026-12-26: "too big, i would like it to be smaller / more dense"): 24 buttons on a
  sheet of 34, the common formats alone, as Word's and Notion's bars: Bold, Italic, Strikethrough, then Heading, Bulleted list and Task list
  (`NoteMenus.Common`), each with its tip, lit in the accent while in force at the selection ([S-1359]). Code, Numbered list and Quote are the text's
  menu's. (`SelectionBar`, a popup of its own that never takes the keys.)
- **[S-24592]** **The bar never covers what is selected** (owner, 2026-12-26: "place it in a way that it is not placed above the text that is
  highlighted"): it stands 8 over the selection's first line, else 8 under its last, else beside it, inside the display's work area, and on the
  next of these where the pointer is on the first, whose next click is the text's; where no side has room there is none (`SelectionBarPlace`, Core
  tests). It goes along as the selection changes (Shift with the arrows, Ctrl+A), after a format of its own, which leaves it open for the next one,
  and as the text scrolls; what is scrolled away takes no part. Seen by `--check text-selection`.
- **[S-24593]** **The text's menu leaves the selection to be read**: with something selected it opens under the selection at the pointer; where
  it has no room there, over it, or beside it (`SelectionBarPlace.MenuOf`: Windows drops the menu's list from its bar where that has room, over the
  selection onto it), never on it. With nothing selected it opens at the pointer, as every menu.

Needs a manual pass: full screen on a live desktop ([S-23715]: typing, Escape, the picker and the selection's bar over it, Alt+Tab, an input
method); the widget on a live desktop ([S-128]..[S-130], [S-1346], [S-1347], [S-1349],
[S-1364]..[S-1366], [S-14772], [S-20235]..[S-20237], [S-23540], [S-23546]: a word clicked on the card and left again by a click elsewhere and by Escape, nothing moving; a box ticked by a click; a link
Ctrl+clicked and opened from the right-click menu; typing saved and shown in a second widget of the same note, no fill or accent
line on the focused text box, the head's picker, "…", rename box, question and search (typed in,
a find opened, Escape), the selection's bar after a drag and a double-click and gone on typing,
a click and Escape, a format from it landing on the selection, the right-click and Shift+F10 menus, Clear and Delete with
their questions, an IME
composition, the properties menu's notes; G3: no border or accent line on hover and focus now that only the
border's thickness is cleared, [S-3962]; the marks tertiary and a done task secondary on a light card, [S-1363]), never in a
render or a test, which save nothing.
