# Quote (PJ)

The module `quote` ([S-6911]): a line worth rereading, from the user's own list (seeded with the
original's sixteen), on a rotation. Entirely offline: no quote service, no fetch, no cache. Its tags,
[S-21290]..[S-21297] among them, are this file's alone; the root `SPEC.md` holds the host's sections (styles [S-6000], the rows a
style offers [S-6074], setup [S-1860], the keyboard lease [S-800] and the one view of the widgets of words, [S-21280], [S-21281]).

Owning files: everything in this folder: `QuoteModule.cs` (descriptor, view factory, menu lines,
JSON context), `QuoteConfig.cs`, `QuoteRotation.cs` (which quote shows and when, the bundled list),
`QuoteText.cs` (what the card says: the quote in its marks, its author, which quote comes when),
`QuoteView.cs` (picks the quote; `QuoteArrangement` of the SDK says where its words stand),
`QuoteMenu.cs` (its properties-menu lines), `Localization/Locales/` (its own `QuoteStr`, 30 languages).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-1495]** Quote: the bundled list is the original's sixteen in its order, so a daily unshuffled
  rotation shows the original's quote for the day (`QUOTES[localDay % 16]`, regression-tested). The
  card menu's Show another quote shows a random *other* quote (`QuoteRotation.RandomStep`); a tap steps to the next.
  Both stay ephemeral (original S-02).
- **[S-5711]** Show another quote is on its card's right-click menu (`QuoteView.ContextActions`, the
  Reset glyph), only with two quotes or more ([S-12481]: no card header, so no header button).
- **[S-1990]** Quote keys, only with two or more quotes: Right, Space or Enter the next quote (what a tap does), Left the
  one before, the item lit under the pointer while it steps. Ephemeral, like the tap.
- **[S-11306]** **Its card**: 300 x 130 when new, whatever its list; the quote on the left until an alignment is chosen ([S-6583]). Its author is
  the part `QuotePart.Author` (SPEC PARTS, [S-19000]), left out everywhere while hidden. While the list is empty the card shows the
  message base in the face's place, "Add a quote" and Set up ([S-1862], WR-44). Debug renders: `sample` (a Wednesday on which the bundled order shows
  Newton), `tree` (the longest of the sixteen), `long`, `unsigned`, `off` (What comes next off), `none` (an empty list). Tests `QuoteTextTests`.
- **[S-20396]** **Refresh is a slider with its steps** (WR-129): Refresh Every hour, Every day, and last On click
  only. Tests `QuoteMenuTests.S20396_`, `S1502_`.
- **[S-1502]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Its parts' card, Details holding **Show author** and, with two quotes or more, **What comes next** ([S-19003], [S-21294]), Appearance ([S-3723]), then **Quotes**, the editable list ([S-3729]) in the
  rotation's order: each quote by its text, a submenu of Rename… (its text; never empty), Author…
  (empty takes it off; the author at the end of its line) and Remove, the lines dragged to reorder ([S-3732]); while there
  are none the sentence that the widget will say so; Add… asks for a new quote's text (256 at most).
  Then, under a divider, only with two quotes or more to turn between
  (one, or none, shows the same whatever they say: [S-6070]), **Shuffle** (a switch), **Reshuffle**
  (a new seed, only while shuffling, [S-6074]) **Refresh** ([S-20396]: Every hour / Every
  day).
  (Tests `QuoteMenuTests`.)

## Its face

- **[S-21290]** **One design** (`QuoteArrangement`; Plain and Large quotation marks are gone: a saved one naming either loads as this, one
  line in the log): the quote in its language's marks on the step its box holds, at most 40, down to 12, then who said it under it, quieter,
  without a dash. The least boxes show the opening mark alone. With no quote at all the face is the message base's
  "No quote" (`QuoteView.Bar`), never blank; on a desktop the card's own Set up stands in its place ([S-1862]).
- **[S-21291]** **A quote steps down before it is cut**: it stands whole on the largest step that holds it and its author. Where 12 does
  not hold it, its opening words stand, as many whole lines as there is room for over the author, an ellipsis after the last word, never
  inside one; a larger box says more of it, and the tooltip all. The opening mark, with who said it, stands only where not one line
  does (two words at least). A coming quote is whole or not there.
- **[S-21292]** **The author never leaves before the quote's last words do**: under the quote, at the quote's own
  alignment; in a low box right after its last word, never pinned to the other side: the name stands on one side in every size; by
  the surname where the name does not stand (`QuoteText.Surname`: "da Vinci"), the full name on a smaller step before the surname on a
  larger. A name is whole or not there: left out where the mark stands alone, or where the box is narrower than the surname.
- **[S-21293]** **In a wide box the coming quotes stand beside it**, in a column of their own, while the quote keeps the larger step.
- **[S-21294]** **A larger card says what comes next** (What comes next, on by default, with two quotes or more): up to three under a
  hairline, as many as stand whole, each the quote in the lines it takes over when it turns up and who said it ("Tomorrow, Nelson
  Mandela", then the weekday; hourly "At 11:00"; turning on a click only, "Next"): by the surname in a narrow box, in two lines if it
  must, the day alone where not even that stands. They are the rotation's own coming quotes ([S-21296]). Off, a line under the author
  says when it turns ("Next one at midnight"), where it stands whole.
- **[S-21295]** The quote, its author and the coming ones take the card's alignment. A short quote's lines are balanced, none a word alone where
  another break holds as few lines.
- **[S-21296]** **A shuffled lap shows every quote once** (`QuoteRotation.Order`): each lap through the list is dealt by its number and the
  seed, the same on every start and every PC, and never begins with the quote the lap before ended on.
- **[S-21297]** **Copy quote** on its card menu puts the quote in its marks and its author on the clipboard.

Needs a manual pass: at its min, natural and max on the live desktop (showcase views, [S-1810]).
