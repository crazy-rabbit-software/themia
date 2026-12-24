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
- **[S-10101]** **Text** (`text`): the person's own words, drawn as [S-21282]..[S-21288] says: the first typed line leads, the
  others stand under it, what does not fit is counted. 300 x 60 when new. Its page: Words (a box of several lines), Weight, First line as
  headline; its size is the box's ([S-2449]).
- **[S-16430]** **Own text stands at the left until an alignment is chosen**: its first line begins at the inset, as every other widget's
  title. Test `ElementsTests.S16430_`.
- **[S-16431]** **Own text without words** shows its name, unavailable, and "Add your words" under it, at most a title (20) in any box; where the two do not both
  stand, the request alone, else the name, and nothing is counted. Test `ElementsTests.S16431_`.
- **[S-10102]** **The Icon widget** (`icon`, its own module, [S-15010]) is a design element too: there is one icon widget, on the icon base ([S-15003]), never a second here.
- **[S-10103]** *(Retired 2026-12-17, owner: "remove the spacer widget", docs/WIDGET-RULES.md WR-109, the Divider taken as
  the spacer; root SPEC [S-6278]. There is no divider widget; a stored one drops on load as an unknown kind, [S-1900].)*
  **Divider** (`divider`): a hairline in the track role through its box's middle along its long side, edge
  to edge: across a box wider than tall, down one taller than wide; nothing to set; at least one grid cell. Its view
  owns the card's top edge (`IWidgetTopEdge`): the line stands in the card's middle, not half an inset under it, and a
  card one cell tall draws it.

## Its face

- **[S-21282]** **The first typed line leads** (`TextArrangement`): line breaks are kept, and the first line stands on the step the box's height and width
  allow (`TextArrangement.HeightCaps`, `WidthCaps`: 12, 14, 20, 28, 40, 68 or 96), a step down at a time until it stands whole in its lines: a longer text is set smaller, a larger
  card larger. It is cut at a word only where 12 does not hold it.
- **[S-21283]** **The lines after it stand quieter under it**: 20 under a lead from 40, else 14 or 12; each typed line on lines of its own, a blank
  one a gap. A line is drawn whole or counted ([S-21285]), never cut, never squeezed,
  and under 100 wide never split inside a word (`TextArrangement.Breaks`); from there only a word 12 does not hold (a link).
- **[S-21284]** **In a low box the lines stand side by side**, the lead first and as many after it as stand whole. A first line too long for the
  line wraps from 50 high; what is still too long is cut after a word, never inside one. Under 100 wide a word wider than
  the box is never broken over two lines: the words before it stand, or it alone in one line with the engine's ellipsis.
- **[S-21285]** **What does not fit is counted** ("3 more"), at the end of the last line shown or on a line of its own; from 60 wide, where
  the first line leaves it room; else the tooltip alone says it. Every line is charged the height it
  draws, so none with room for it is left out; the first line steps up only where the count, and as many lines as on a smaller step, keep their room: a
  larger card may set it a step smaller, where that shows a line more, and never shows a line less.
- **[S-21286]** **The least box** says the first word, or its beginning.
- **[S-21289]** **It begins at the top inset**, the bare room under it; in the middle of a box under 100 on either side.
- **[S-21287]** **First line as headline** is on by default; off, every line stands on one step in one tone, one under another, or
  all on one line where a wide low box says more of them so.
- **[S-21288]** **Its settings**: Words (a box of several lines: Enter starts a new one, leaving the box keeps what was typed;
  `SettingsAsk.Lines`), Weight (Semibold, Regular), First line as headline.

Needs a manual pass: each at its min, natural and max on the live desktop (showcase views, [S-1810]).
