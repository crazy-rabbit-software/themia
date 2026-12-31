# Icon (icon)

The module `icon` ([S-6911]), named **Icon**: one icon the person picks (owner, 2026-11-21: "you should also create a new
widget that just shows a selectable icon."), an icon kind on the icon base (root `SPEC.md`, Icon widgets (ICONS),
[S-15000]..[S-15006]). Its tags are [S-15010]..[S-15019] and [S-21310]..[S-21312], this file's alone; the root `SPEC.md` holds the host's sections.

Owning files: everything in this folder: `IconWidgetModule.cs` (the kind, its module, its lines, the JSON context),
`IconWidgetConfig.cs` (the pick, the name and their repair, `IconChoice`), `IconWidgetView.cs` (its view on the icon face),
`Samples/` (the icon picked, the star with none), `Preview/` (Debug renders: `--state sample|picked|named|longname`), `Localization/Locales/` (its own `IconStr`).
Tests: `Tests/IconTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-15010]** **What it shows** is its icon, filling its card, and the name the person gave it, if any ([S-21310]..[S-21312]), 80 square when new. Its colour is the item text's (Appearance › Item text, [S-6540]). It reads nothing, so it is
  never unavailable; it opens nothing, so it lights nothing under the pointer ([S-15004]). At home under Notes &
  tools, after the Header widget ([S-9600]): a decoration the person sets, as a title is.
- **[S-15011]** **The icon** is its config's (`IconWidgetConfig.Glyph`): one character of the icon font, a Segoe Fluent
  glyph from the one icon picker; none (a new one, or Default picked) draws the star. A stored glyph that is not one
  character of a private use area (a hand-edited file) is cleared to the default, loudly (`Glyphs.IsIcon`, the one rule of a stored icon). A copy
  keeps the pick.
- **[S-15012]** **Its lines** are **Icon** and **Name** ([S-15013]). Icon is the one icon picker inline in its card ([S-1803], [S-9602]), searched, its
  first cell Default (the star); folded, its row shows the icon chosen among a few ([S-24844]). A pick sets and saves at once. Its
  other options are the Appearance page's ([S-3723]).
- **[S-15013]** **Its name** is one line of at most 80 characters, none on a new one; typed on its page, empty clears it, kept by a copy; a
  stored one of several lines is made one, loudly (`IconChoice.Named`).

## Its face

- **[S-21310]** **The glyph fills the card** (owner, 2026-12-25, WR-194) (`IconArrangement`): all of its short side but the inset, 8 under 100, 12 from there, less in a tiny one (2 at
  least), in the middle. A larger card never draws it smaller. Tests `WordArrangementTests.S21310_`.
- **[S-21311]** **Its name**, where the person gave one, stands under it at 12, as the names of the desktop's icons and of a fence's, 6 under the glyph, which fills what that
  leaves; cut after a word and whole in the tooltip.
- **[S-21312]** **In a low box the name stands beside the glyph** where both stand whole, from 80 wide and under 70 high; else a low or narrow
  box has the glyph alone, at most 24, so neither shrinks as the card grows.

Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]).
