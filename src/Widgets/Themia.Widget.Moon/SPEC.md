# Moon (SKY-SPLIT)

The module `moon` ([S-6911]): the moon where the observer is: how much of it is lit, and when it is full or new. Its single times are
the `moonTimes` atom's; its id stays `moon`. Its tags are this file's alone; the root `SPEC.md` holds the meters' card
([S-22600]..[S-22613], [S-22950]..[S-22957]) and the pair's shared rules (the astronomy [S-160]..[S-169], a body's track [S-21270], the shared place [S-3100],
[S-3101]).

Owning files: everything in this folder: `MoonModule.cs` (descriptor, view factory, menu lines, JSON context), `MoonConfig.cs`,
`MoonLayout.cs` (its size), `MoonFacts.cs` (what the title bar says and the moons it draws, pure), `MoonView.cs`, `MoonMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/`
(Debug renders), `Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonTests.cs`,
`Tests/MoonMenuTests.cs`.

- **[S-21260]** **What it shows** (WR-200): the moon from tonight to the next full or new one. All of it is computed on the PC (`MoonFacts.Of`, pure), again every minute;
  nothing is fetched. One look, no Style choice.
- **[S-21261]** **The title bar**: "Moon", at the right end how much is lit, quiet, and "Full in 7 days" or "New in 13 days"; in a narrow bar "98%" alone. Only the day of the full moon
  is "100%". Every wording has the room of the longest. Under it the moons ([S-22954]). Tests `MoonTests.S21261_`.
- **[S-21262]** **The day of a full or new moon** is that day from midnight to midnight where the observer is: "Full today", and that moon alone is drawn. A turn is said by its
  day, never by a clock time: the model is good to a day ([S-04]). Tests `MoonTests.S21262_`.
- **[S-21263]** *(Retired 2026-12-25 by [S-21260], the meters' card.)*
- **[S-21264]** *(Retired 2026-12-25 by [S-21261], the meters' card.)*
- **[S-21265]** *(Retired 2026-12-25 by [S-22954], the meters' card.)*
- **[S-21266]** **The title bar** is the lists' own (`IHeaded`, root [S-20160]..), over a card of at least 100 by 60; its settings are
  the lists' lines.
- **[S-21267]** **Size**: a new one 300 by 160 with its bar, 300 by 130 without (`MoonLayout.Sizing`); any other box is the card's.
  Tests `MoonTests.S21267_`.
- **[S-3108]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance ([S-3723]) and the title bar's
  lines, then behind a divider **Location**, the sky's shared search ([S-3101], as the Sun's [S-3107]).

Needs a manual pass: the card while the moon is up on the live desktop (showcase views, [S-1810]).
