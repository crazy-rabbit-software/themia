# Text (text)

The module `text` ([S-6911]), once the design elements family (text, divider): a widget that shows no data, only what the
person puts there (owner, 2026-11-21: "there should also be additional design elements that you can add too. like icons or
own text or dividers ... if there is nothing add this widget type to the widgets too"). Its tags are [S-10100]..[S-10199], [S-21282]..[S-21289], [S-24280], [S-24281] and [S-24473], this file's alone; the root
`SPEC.md` holds the host's sections.

Owning files: everything in this folder.

- **[S-10100]** A design element is a widget like any other, placed alone (2026-11-22: the forecast it could also be part
  of is one widget again, [S-6163]; the owner's 21 Nov request for own text stands, the divider went 2026-12-17, [S-10103]).
  Both, the text and the icon, are on the add page under Notes & tools. With one kind left the project is no family (a
  family declares several kinds, [S-6901]): it is `Themia.Widget.Text`, named after its id, so a stored text keeps its id.
- **[S-10101]** **Text** (`text`): the person's own words, a header and a body
  ([S-24280]), drawn as [S-21282]..[S-21285] says. 300 x 130 when new. Its title bar's place and roll-up are every title bar's (root [S-20290]).
- **[S-24280]** **The header and the body are two inputs** (owner, 2026-12-26: "for the text widget there should be two independent inputs for the header and the
  body"): the page asks for a **Header** (one line, at most `HeadLayout.MaxTitle`, the title bar's own `Head.Title`) and a **Body** (a box of several lines, `Text`). Neither ever
  changes the other and either may be empty: without a header there is no title bar and the body has the card; a header alone is the bar over a blank card. Until this day
  the first typed line was the header; words stored before are the body, whole. Tests `ElementsTests.S24280_`.
- **[S-24281]** **Both are typed over in the card**: a double-click on the header renames it where it stands (its menu's Rename too), one anywhere else types over the body, on
  the step its words take as they are typed. Enter keeps the header and starts a line in the body; leaving either keeps it, Escape takes it back. Tests `ElementsTests.S24281_`.
- **[S-24473]** **Nothing moves as either is typed over** (owner, 2026-12-26: "there should not be any layout shift when clicking into it to edit"): the box has the words' type,
  place, alignment and lines, on every display scale, and an empty body's box says what the card said. The body's is a rich text box holding plain text (`WritingBox`): the
  platform's plain one sets its lines at its face's own pitch, not the words', and every line after the first moved. The caret stands where the person pressed, so words
  longer than the card stay where they are. Tests `ElementsTests.S24473_`, `--check typed-text`.
- **[S-16430]** **Own text stands at the left until an alignment is chosen**: its first line begins at the inset, as every other widget's
  title. Test `ElementsTests.S16430_`.
- **[S-16431]** **Own text without a header and a body** says its name over "Add your words", unavailable, at most a title (20) in any
  box. Tests `ElementsTests.S16431_`, `WordArrangementTests.S16431_`.
- **[S-10102]** **The Icon widget** (`icon`, its own module, [S-15010]) is a design element too: there is one icon widget, on the icon base ([S-15003]), never a second here.

## Its face

- **[S-21282]** **The words fill the card in one size** (owner, 2026-12-25, WR-194) (`WordFill`, the quote's too): every line on the largest step on which all of them stand
  whole, 40, 28, 20, 14 or 12; one line alone up to 96. Line breaks are kept, a blank line is a gap. They begin at the top, and stand in the middle of a card under
  70 high and as one line alone. A larger card never sets them smaller. Tests `WordArrangementTests.S21282_`.
- **[S-21283]** **The header is the title bar** (`TextElementView.Said`). With the bar hidden the card says the body alone. From 90 high the
  bar has its room; in a lower card the header stands semibold over the body, on its step: 300 x 60 holds three lines. Tests `ElementsTests.S21283_`.
- **[S-21284]** The words take the card's alignment.
- **[S-21285]** **What 12 does not hold** ends after a whole word with an ellipsis, on whole lines, and the tooltip says all of it; nothing counts what is left out.
  Tests `WordArrangementTests.S21285_`.
- **[S-21286]** **The least box** says the first word, or its beginning.
- **[S-21288]** **Its settings**: Header, Body (a box of several lines: Enter starts a new one, leaving the box keeps what was typed;
  `SettingsAsk.Lines`) and Weight, the body's (Regular when new, Semibold).

Needs a manual pass: each at its min, natural and max on the live desktop (showcase views, [S-1810]).
