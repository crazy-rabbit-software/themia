# Quote (PJ)

The module `quote` ([S-6911]): a line worth rereading, from the user's own list (seeded with the
original's sixteen), on a rotation. Entirely offline: no quote service, no fetch, no cache. Its tags
are this file's alone; the root `SPEC.md` holds the host's sections (styles [S-6000], the rows a
style offers [S-6074], setup [S-1860], the keyboard lease [S-800], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `QuoteModule.cs` (descriptor, view factory, menu lines,
JSON context), `QuoteConfig.cs`, `QuoteRotation.cs` (which quote shows and when, the bundled list),
`QuoteText.cs` (the quote mapped to the text base's record: its kind, its face, its card, its punctuation),
`QuoteView.cs` (a face of the text base, root SPEC TEXTS; it lays nothing out),
`QuoteMenu.cs` (its properties-menu lines), `Localization/Locales/` (its own `QuoteStr`, 30 languages).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-653]** *(Retired: the quote on the step its area allows; its size is a setting, [S-11306].)*
- **[S-1495]** Quote: the bundled list is the original's sixteen in its order, so a daily unshuffled
  rotation shows the original's quote for the day (`QUOTES[localDay % 16]`, regression-tested). The
  card menu's Show another quote shows a random *other* quote (`QuoteRotation.RandomStep`); a tap steps to the next.
  Both stay ephemeral (original S-02).
- **[S-5711]** Show another quote is on its card's right-click menu (`QuoteView.ContextActions`, the
  Reset glyph), only with two quotes or more ([S-12481]: no card header, so no header button).
- **[S-1990]** Quote keys, only with two or more quotes: Right, Space or Enter the next quote (what a tap does), Left the
  one before: the text base's step ([S-14945], `TextView.Steps`, `TextRules.Press`), the item lit under the pointer while it
  steps. Ephemeral, like the tap.
- **[S-1496]** *(Retired: the ladder by the tile's size, the attribution given way and the lines that
  fit; [S-11306].)* The quote is primary, start-aligned, the block centred in its room ([S-12410]; at its natural box from the view's top; the same joined or alone, [S-12483]) (the widget's alignment
  moves it, [S-6583]); nothing else is drawn (the rotation caption is retired). While the list is empty the
  card shows the message base in the face's place, "Add a quote" and Set up ([S-1862], WR-44), its least held so the
  message stands whole (`MessageLayout.Holding`, at the face's natural height: the message never scales). Debug renders:
  `--state sample|tree` pin the bundled Newton and the plant-a-tree proverb (the longest of the sixteen); the text base's
  `long` is the sample six times over, cut at its lines.
- **[S-6404]** Quote's styles ([S-6000]), `QuoteConfig.Style` (`QuoteStyle`, `"style": "plain"`):
  **Plain** (the quote in the language's own marks) and **Large quotation marks**, in that order.
- **[S-6405]** Large quotation marks: one opening mark (the Quote glyph) in the secondary role (never the accent) over the
  quote: the text base's mark ([S-14939]: on the quote's step, 20, its ink 8 over the capitals), and the quote then
  carries no inline marks.

- **[S-11306]** **A face of the text base** (owner, 2026-12-16: "a look is a base or it does not exist"; root SPEC TEXTS):
  the quote is a text kind (`QuoteText.Kind`: no lead, the Title step, opening nothing) whose view (`QuoteView : TextView`)
  picks the quote and hands the base its record (`QuoteText.Shown`: the quote as its style sets it, its attribution the
  line under) and its face for the config (`QuoteText.Face`): **Lines** (2 to 6, a new one 3; under its Style, no Size
  since 2026-11-20, [S-2449] retired) the most lines a quote takes, its author the base's line under ([S-14937]; Caption,
  secondary) while its part `QuotePart.Author` shows (SPEC PARTS, [S-19000]), kept even for a quote without an author so
  nothing moves as the quotes turn, the Marks style's mark over it ([S-14939]). Its own module, not a `TextModule`: its
  card is its config's. **The card is set for its whole list** ([S-14938], WR-15: it does not change from quote to quote):
  the least width at which every quote wraps into its Lines (never narrower than a quote that fits a new card on one line
  asks, its author whole), 160 to 420 wide (the base's; it was 200..520), as tall as the most lines any quote takes there
  (a list of short quotes is one line tall), the author's line and the mark over them (`QuoteText.Sizing`, the base's
  `TextRules.Sizing`); a changed list or Lines keeps the card's size where the quote can stand in it (root [S-20068]). Every card size draws the same lines: under
  its natural the block scales down as one to its least (the author at 9, the mark at 12: WR-14, WR-18), over it up as one
  in its shape (`ScalesAsOne`, [S-17100], WR-17). A quote is cut (its last line, a word ellipsis) only where it needs more
  than its Lines even at 420, never because the card got smaller. A short quote in a list set for a long one stands scaled
  until the width stops it, the room left over and under it. No tier ladder is left. Tests `QuoteTextTests.S11306_`.
- **[S-20396]** **Refresh and Lines are sliders with their steps** (WR-129): Refresh Every hour, Every day, and last On click
  only; Lines "2 lines" to "6 lines". Tests `QuoteMenuTests.S20396_`, `S1502_`.
- **[S-1502]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under its Style its parts' card, Details holding **Show author** ([S-19003]), and **Lines** ([S-11306]), Appearance ([S-3723]), then **Quotes**, the editable list ([S-3729]) in the
  rotation's order: each quote by its text, a submenu of Rename… (its text; never empty), Author…
  (empty takes it off; the author at the end of its line) and Remove, the lines dragged to reorder ([S-3732]); while there
  are none the sentence that the widget will say so; Add… asks for a new quote's text (256 at most).
  Then, under a divider, only with two quotes or more to turn between
  (one, or none, shows the same whatever they say: [S-6070]), **Shuffle** (a switch), **Reshuffle**
  (a new seed, only while shuffling, [S-6074]) and **Refresh** ([S-20396]: Every hour / Every
  day).
  (Tests `QuoteMenuTests`.)

Needs a manual pass: both styles at their min, natural and max on the live desktop (showcase views, [S-1810]).
