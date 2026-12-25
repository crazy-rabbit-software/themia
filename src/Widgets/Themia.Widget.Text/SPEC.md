# Text (text)

The module `text` ([S-6911]), once the design elements family (text, divider): a widget that shows no data, only what the
person puts there (owner, 2026-11-21: "there should also be additional design elements that you can add too. like icons or
own text or dividers ... if there is nothing add this widget type to the widgets too"). Its tags are [S-10100]..[S-10199] and [S-21282]..[S-21289], this file's alone; the root
`SPEC.md` holds the host's sections.

Owning files: everything in this folder.

- **[S-10100]** A design element is a widget like any other, placed alone (2026-11-22: the forecast it could also be part
  of is one widget again, [S-6163]; the owner's 21 Nov request for own text stands, the divider went 2026-12-17, [S-10103]).
  Both, the text and the icon, are on the add page under Notes & tools. With one kind left the project is no family (a
  family declares several kinds, [S-6901]): it is `Themia.Widget.Text`, named after its id, so a stored text keeps its id.
- **[S-10101]** **Text** (`text`): the person's own words, drawn as [S-21282]..[S-21285] says: the first typed line is the title bar, the
  others fill the card. 300 x 130 when new. Its page: Words (a box of several lines), Weight; its title bar's place and roll-up are every title bar's (root [S-20290]).
- **[S-16430]** **Own text stands at the left until an alignment is chosen**: its first line begins at the inset, as every other widget's
  title. Test `ElementsTests.S16430_`.
- **[S-16431]** **Own text without words** shows its name in the title bar and "Add your words" in the body, unavailable, at most a title (20) in any
  box. Tests `ElementsTests.S16431_`, `WordArrangementTests.S16431_`.
- **[S-10102]** **The Icon widget** (`icon`, its own module, [S-15010]) is a design element too: there is one icon widget, on the icon base ([S-15003]), never a second here.
- **[S-10103]** *(Retired 2026-12-17, owner: "remove the spacer widget", docs/WIDGET-RULES.md WR-109, the Divider taken as
  the spacer; root SPEC [S-6278]. There is no divider widget; a stored one drops on load as an unknown kind, [S-1900].)*
  **Divider** (`divider`): a hairline in the track role through its box's middle along its long side, edge
  to edge: across a box wider than tall, down one taller than wide; nothing to set; at least one grid cell. Its view
  owns the card's top edge (`IWidgetTopEdge`): the line stands in the card's middle, not half an inset under it, and a
  card one cell tall draws it.

## Its face

- **[S-21282]** **The words fill the card in one size** (owner, 2026-12-25, WR-194) (`WordFill`, the quote's too): every line on the largest step on which all of them stand
  whole, 40, 28, 20, 14 or 12; one line alone up to 96. Line breaks are kept, a blank line is a gap. They begin at the top, and stand in the middle of a card under
  70 high and as one line alone. A larger card never sets them smaller. Tests `WordArrangementTests.S21282_`.
- **[S-21283]** **The first typed line is the title bar** (`TextElementView.Said`), so the body says the rest. With the bar hidden all lines are alike. From 90 high the
  bar has its room; in a lower card the first line stands semibold over the others, on their step: 300 x 60 holds three lines. Tests `ElementsTests.S21283_`.
- **[S-21284]** The words take the card's alignment.
- **[S-21285]** **What 12 does not hold** ends after a whole word with an ellipsis, on whole lines, and the tooltip says all of it; nothing counts what is left out.
  Tests `WordArrangementTests.S21285_`.
- **[S-21286]** **The least box** says the first word, or its beginning.
- **[S-21289]** *(Retired by [S-21282].)*
- **[S-21287]** *(Retired 2026-12-25 by [S-21283]: First line as headline is the title bar, shown or hidden.)*
- **[S-21288]** **Its settings**: Words (a box of several lines: Enter starts a new one, leaving the box keeps what was typed;
  `SettingsAsk.Lines`) and Weight (Regular when new, Semibold).

Needs a manual pass: each at its min, natural and max on the live desktop (showcase views, [S-1810]).
