# View switcher (viewSwitcher)

The module `viewSwitcher` ([S-6911]). Its tags are [S-24610]..[S-24619], this file's alone. How it stands on every view
([S-24620]) and the views it reads ([S-24621]) are the host's, in `docs/spec/edit-bar.md` beside the view bar.

Owning files: everything in this folder. Debug states: `sample`, `one`, `many` (twelve views, a late one shown), `long`,
`coloured`, `keys`. Tests: `Tests/ViewSwitcherTests.cs` (run by `tests/Themia.Modules.Tests`); on a real surface
`--check switch 1 <out.txt> --widget`.

- **[S-24610]** The view bar as a widget (owner, 2026-12-26: "implement a screen switcher widget again. it should also have
  different modes as the one on the screen has as well"; the one before went with [S-1902]). Its styles are the bar's own
  (`ViewBarType`: Inline, Select, Dots, Previous and next, One button), its labels too (icon and text, icon only, text only;
  none for the dots). Both draw the same parts (`ViewSwitchPart`) by the same rules (`ViewSwitchRules`): the marks, the
  colours, the pill, the "…" and its menu, the wheel, Shift+click back, the tooltips. Order, names, icons and colours are the
  views'. It lists every view, whatever the display's bar leaves out; hiding, the anchor and the size are the bar's alone, a
  card has its place and its size. Load repair puts labels it does not know to icon and text.
- **[S-24613]** A click shows the view on the display the card is on, the animation going out from the click as from the bar. A
  new one stands on every view (Show on every view, on), so it is still there after the click.
- **[S-24614]** Laid by the box alone (`SwitcherLayout`): Inline is a grid of equal cells that fills the card, a row, a column
  or both, whichever gives cells nearest a name's shape (4 to 1; an icon alone a square). Whole names first; then cut ones, never
  under 88 wide; then icons alone; then as many icons as fit and "…", the shown view always among them (alone where one part is all
  that fits). A run without a hole goes before a better shape; names under each other start on one line. The other styles fill the
  card with their button, which loses its name first and then all but its icon; the arrows stand over each other in a card higher than wide, and leave the view out where it has no
  room (it stands alone where the two of them have none); the dots stand in the middle of their run. The step is the bar's M, L or XL by how high a part is (from 32, from 72) and
  never one that cuts a name a smaller step holds. New: 320 x 40, about the bar's own size.
- **[S-24615]** A right-click on a view has the bar's entries for it: Duplicate view and View settings. On a style that shows one
  view alone every view stands above them, to pick at once.
- **[S-24616]** With the keyboard (a click on the card, [S-800]): the arrows, Home and End go through the views, a ring round the
  one they are on, and Enter or Space shows it; on a style with one view alone the arrows step, and Enter does what a click does.

Needs a manual pass: the mouse on the live desktop (click, wheel, Shift+click, right-click), and the animation from the click.
