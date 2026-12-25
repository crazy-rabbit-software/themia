# Header (header)

The module `header` ([S-6911]). Its tags are [S-9600]..[S-9699], [S-21300]..[S-21304], [S-23700] and [S-23703], this file's alone; the root
`SPEC.md` holds the host's sections.

Owning files: everything in this folder. Debug states: `sample`, `plain` (with an icon), `placed`,
`captioned` (a long title and caption), `untitled`; `--check inline` draws each with its title being renamed, and the other
alignments. Tests: `Tests/HeaderTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-9600]** A title of the person's own over the widgets under it (owner, 2026-11-16: "you should be
  able to add your own header widget without it being tied to a widget"). No card has a header of its own
  ([S-12480]); this is the one way a title stands on the desktop. Its config: the title (`text`; empty
  draws the word "Title", so a new one is never a blank strip), the glyph before it (`glyph`, one Segoe
  Fluent glyph, or none, as a new one) and a caption (`caption`, a date, a note; none by default). Where it lies
  across its strip is the widget's alignment ([S-6581]: start, middle, end). Load repair keeps each text
  one line of at most 80 characters and drops a glyph that is not one private-use character.
- **[S-9601]** Drawn as [S-21300]..[S-21304] says: the lists' own title bar at 30 high, a heading in a higher card. 300 x 40 when
  new, whatever it says; any size after. The same joined to the cards under it or alone ([S-12483]). `HeaderText` says what it
  shows; `HeaderView` builds the bar from the head base and nothing of its own. Test `HeaderTests.S9601_`.
- **[S-9602]** Its page: Title and Caption, each typed in place in its box (owner, 2026-11-19: "the title and
  caption for example should show inline not under the additional menu"; `WidgetMenuLines.Text`, [S-2332]; empty
  clears it, kept as load repair keeps it), and Icon, the one icon picker ([S-1803]) inline in its card
  (`WidgetMenuLines.Icon`, `MenuIcon`), its first cell None. Test `HeaderTests.S9602_`.
- **[S-9604]** **The place of the widgets it heads** (owner, 2026-11-17: "a user would just put the location in
  the header if he wants to display it"): `HeaderConfig` holds the place every widget about one shares
  (`IPlaced`: the place and its name, or the device's; a group's page sets it once on the header and its mates,
  [S-11753]) and, while it holds one, shows its city beside or under the title ("Zürich"; the
  device's "My location"), never its region or country; without a place the title alone. It never waits for setup. The widgets under it name no
  place of their own ([S-12801]). Its page names the place by its **Location** alone, under a divider apart from the
  title and caption (`WeatherPlaceRows.Named`, marked shared; a place found replaces the device's): no Show the place
  switch and no Use my location (owner, 2026-11-19: "show the place should not be a caption setting, use my location
  neither"). The ready-made groups about a place place their header with no place yet; it names one once the
  group's is set ([S-12802]). Load repair trims the place's name and clears a place with one coordinate or one out
  of range. Tests `PlaceClearTests.S9604_`, `ReadyMadeGroupsTests.S12802_`, `HeaderTests.S9602_`.
- **[S-9603]** On the add page among the Notes subject's widgets (a title is words the person writes);
  a ready-made group comes with one preplaced at its top where its name is not written already ([S-12485], [S-21303]). Groupable like any widget: in a
  group it joins its mates as one panel ([S-2249]).

- **[S-23700]** **Its title is renamed where it stands** (owner, 2026-12-25: "widget rename (of the header for example) context menu action
  should go into the toprow of context menu actions as single icon"): Rename in the bar of its menu (root [S-23420]) and a double-click on it
  open the one inline box (root [S-13950]) in place of the title, in the lists' bar and in a heading alike, all of it selected. Enter or losing the keys keeps what is
  typed (one line, at most 80 characters), Escape takes it back; left empty, or as the quiet "Title" it opened with, it is cleared and the quiet word
  stands again (`HeaderText.Typed`). The glyph, the place and the caption stay where they are throughout; the title takes its new size when it is kept.
  Tests `HeaderTests.S23700_`; `--check inline --kinds header` in every form.
- **[S-23703]** A box that shows the glyph alone ([S-21302]) has no title to type over: its Rename is greyed, its page's Title stays.
- **[S-15563]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric
  widgets stay"; a repeater's row of places is gone with the repeater.)* A header with no title of its own named its place alone.

## Its face

- **[S-21300]** **It is the text of every title bar, and larger only in a higher card** (owner, 2026-12-25, WR-194): 14 semibold up to 50 high, from 54 up to 28, from 78 up to 40, from 120 up to 68, from 160
  up to 96 (`HeaderArrangement.Caps`), in the middle of its height. One step down until the title stands whole, in two lines from 40 high and three from 100; it is cut
  after a word only where 12 does not hold it. **Three cells high it is the lists' title bar** (`HeaderArrangement.Bar`, 30): drawn by the head base itself (`HeadFrame`),
  so its height, type, inset and hairline are the lists' by construction; under 100 wide, or with a title too long for the bar's type, its
  own line with the bar's hairline. A scaled card's box is its size divided by the scale: from 24 high it has the bar's form, from 36 the heading's
  (`BarFrom`, `HeadingFrom`), so a step of the scale turns neither into the other. Tests `WordArrangementTests.S21300_`.
- **[S-21301]** **What goes with the title** (the place's city, then the caption) stands at the line's end where it stands whole, else under the title in one line. A larger title
  never costs it: the title takes the largest step beside which most of it stands. Test `WordArrangementTests.S21301_`.
- **[S-21302]** **A picked icon** is 16 before the title, 32 from a title of 28, from 130 wide, however long the title is, at every height; a narrower box keeps its title to the width it
  has beside the glyph at 130, so the glyph's coming takes no word. To 40 wide it stands alone where the title does not stand whole. In a box under 20 it is
  as much smaller, 2 off every edge. A new header has none. The lists' bar takes it too (`HeadView.Lead`).
- **[S-21303]** **A name is written once.** That is data, never layout: a header hears of no neighbour. A ready-made group places no
  header where a member's own title bar says the group's title, the heading (40) where members have bars of their own and the lists' bar (30)
  where none has (`ReadyMadeGroup.Widgets`); the first-run desktop places none that repeats a widget's title. Tests `ReadyMadeGroupsTests.S21303_`.
- **[S-21304]** The title, its icon and the lines under it take the card's alignment; the lists' bar begins at its start always.

Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]).
