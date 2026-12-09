# Moon (SKY-SPLIT)

The module `moon` ([S-6911]): the moon where the observer is, as a **reading** (how much of it is lit
and its phase) or this month's phases. An atom ([S-11170]..[S-11172]): its rise, set and next full and
new moon are the `moonTimes` atom, the old card the ready-made group "Moon"; its id stays `moon`. Its
tags are this file's alone; the root `SPEC.md` holds the pair's shared rules (the astronomy
[S-160]..[S-169], the shared place [S-3100], [S-3101]; styles [S-6000]).

Owning files: everything in this folder: `MoonModule.cs` (descriptor, view factory, menu lines,
JSON context), `MoonConfig.cs`, `MoonLayout.cs` (both looks' sizes), `MoonMonth.cs` (the month of
phases), `MoonView.cs`, `MoonMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/` (Debug
renders), `Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonTests.cs`, `Tests/MoonMenuTests.cs`.

- **[S-3105]** *(Retired by [S-11120]: no rows and no ladder; the rows are the moon times' atom, [S-11125].)*
- **[S-11120]** **What it shows**, the same at every size in its range: in the **Disc** style one item of the item
  base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device widgets: icon, name + detail line, big value right ...
  Fixed sizes, no giant icons"; `MoonLayout.Item`, drawn by `ItemFace` as the battery's): its lead the moon drawn at its
  phase (`SkyMoonDisc`, [S-169]: mirrored for a southern observer, a role lower while below the horizon) at the item's
  glyph size, the widget's own picture through the lead's key (`MoonLayout.LeadKey`); its name the kind's own ("Moon",
  `MoonLayout.Title`; the owner's single readings: "the kind's own name as the title over one detail line"); its line the
  phase's name ("Waxing gibbous") before the next full or new moon, whichever comes first, on its day where the observer is
  ("Waxing gibbous · Full moon · Dec 24", `MoonLayout.Next`, [S-1491]); at its end how much of it is lit ("23%"), and that share as its bar under the disc
  (`MoonLayout.BarAt`, the one place to move it). In **Phase month** the month's discs ([S-6050]). A Header widget over it
  names it ([S-12481]); in a group it stands against a side a mate joins ([S-12483]). Neither style takes a content
  alignment ([S-6581]): the item's parts stand where the item base puts them, the month is the card's grid. The Disc's item
  lights under the pointer as a list's item does (WR-13; the card opens nothing, so its list's own light is on).
- **[S-11121]** **Sizes** (`MoonLayout.Sizing`): the disc the item base's one face (`ItemLayout.Face`: one item tall,
  never taller, a new one 300 wide, its least holding the moon, the line's start and "100%"); the month a new card's
  size of seven columns and five rows of 28 cells (a 20 disc in each), the month's name 8 over them (212 × 180).
- **[S-6050]** The moon's styles ([S-6000]), `MoonConfig.Style` (`MoonStyle`): **Disc** (the default)
  and **Phase month**: one small disc a day of the month holding now, each that day's phase at its
  local noon (`MoonMonth`, [S-6051]; the [S-169] drawing, mirrored for a southern observer), in reading
  order in the month's day cells ([S-15805]), today ringed in the accent at the Chart's stroke, the
  month's name (Caption, secondary) over them. Each disc's tooltip names its day and phase. Debug:
  `--state sample` pins the sample place at the sample moment.
- **[S-15673]** *(Retired by [S-15805]: the month's discs no longer stand on a fixed pitch whose box was its ink; its
  cells are the card's grid.)*
- **[S-15805]** **The month's day cells are the card's grid** (WR-9, owner 2026-11-19: "the calendar does not follow this
  design philosophy for example. fix that"; WR-2, WR-3, WR-5): right under the month's name (Caption, in the inset at the
  card's top; no gap between it and the first line, WR-1) seven columns run from the card's left edge to its right and a line a week from under the name to the
  card's foot, every cell the same and touching, each one of the month's items (`ItemMark`); a cell holds its day's disc
  in its middle at the share of its cell's shorter side a disc had of its 28 pitch (20), today's ring the whole of it
  (`MoonLayout.Cells`, the view's `ApplySize`). At a new card's size (212 × 180) a disc is about 20 as before; a larger
  card has larger cells and discs; a smaller one goes down to where a disc is the glyph floor, 12 (WR-14), its name kept
  over the cells (119 × 113, `MoonLayout.Sizing`). Before, the discs stood on a fixed pitch centred in the card: 275 DIP of a 900 × 300
  card empty either side. Tests `MoonTests.S15805_`.
- **[S-15810]** *(Retired by [S-11120]: the Disc is an item, which takes no alignment.)*
- **[S-15811]** **The month's name inks on the card's top inset** (WR-1): its line's leading over its capitals reaches back
  over the inset (measured, `InkMeter.Line`), so its first ink stands 12 under the card's top as every face's, not 16;
  the cells start right under its line.
- **[S-3108]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance
  ([S-3723]), then behind a divider **Location**, the sky's shared search ([S-3101], as the Sun's
  [S-3107]). The month of phases offers no Longitude line ([S-6074]); nothing stands under Style.
- **[S-6051]** `MoonMonth.Days`: every day of the month holding now in the machine's zone, each with
  the phase at the middle of that local day (so a phase turning at 01:00 or 23:00 belongs to the day
  most of it is in), today marked once. Redrawn when the day changes, not on every tick.

Needs a manual pass: both styles at min, natural and max on the live desktop (showcase views, [S-1810]).
