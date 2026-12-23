# Moon (SKY-SPLIT)

The module `moon` ([S-6911]): the moon where the observer is, as a **reading** (how much of it is lit
and its phase). An atom ([S-11170]..[S-11172]): its rise, set and next full and
new moon are the `moonTimes` atom, the old card the ready-made group "Moon"; its id stays `moon`. Its
tags are this file's alone; the root `SPEC.md` holds the pair's shared rules (the astronomy
[S-160]..[S-169], the shared place [S-3100], [S-3101]; styles [S-6000]).

Owning files: everything in this folder: `MoonModule.cs` (descriptor, view factory, menu lines,
JSON context), `MoonConfig.cs`, `MoonLayout.cs` (its item and size), `MoonForms.cs` (what another card holds), `MoonView.cs`, `MoonMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/` (Debug
renders), `Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonTests.cs`, `Tests/MoonMenuTests.cs`.

- **[S-3105]** *(Retired by [S-11120]: no rows and no ladder; the rows are the moon times' atom, [S-11125].)*
- **[S-11120]** **What it shows** in a card of a row's shape (another's is [S-20780]): one item of the item
  base ([S-16957]; owner, 2026-12-08: "Same anatomy as the device widgets: icon, name + detail line, big value right ...
  Fixed sizes, no giant icons"; `MoonLayout.Item`, drawn by `ItemFace` as the battery's): its lead the moon drawn at its
  phase (`SkyMoonDisc`, [S-169]: mirrored for a southern observer, a role lower while below the horizon) at the item's
  glyph size, the widget's own picture through the lead's key (`MoonLayout.LeadKey`); its name the kind's own ("Moon",
  `MoonLayout.Title`; the owner's single readings: "the kind's own name as the title over one detail line"); its line the
  phase's name ("Waxing gibbous") before the next full or new moon, whichever comes first, on its day where the observer is
  ("Waxing gibbous · Full moon · Dec 24", `MoonLayout.Next`, [S-1491]); at its end how much of it is lit ("23%"), and that share as its bar under the disc
  (`MoonLayout.BarAt`, the one place to move it). A Header widget over it
  names it ([S-12481]); in a group it stands against a side a mate joins ([S-12483]). It takes no content
  alignment ([S-6581]): the item's parts stand where the item base puts them. The card opens
  nothing, so the item stays at rest under the pointer (WR-92, [S-16939]).
- **[S-11121]** **Sizes** (`MoonLayout.Sizing`): the item base's one face (`ItemLayout.Face`: one item tall,
  a taller card leaving room under it (root [S-20191]), a new one 300 wide, its least holding the moon, the line's start and "100%").
- **[S-20780]** **The moon's forms** (WR-156, WR-157; `MoonForms`, data over `FormGrowth`, root [S-20767]): the moon drawn at its phase is the one thing. The share joins it, then the phase's
  name, then the next full or new moon, and stay; beside it, under it or on one line after it, whichever draws the moon largest. A card of its new one's shape is the
  item ([S-11120]), which stands apart from that growth. A next event of the phase's own name (the days before a full moon) stands as its day alone, on the item too
  (`MoonLayout.Upcoming`). Tests `MoonFormsTests.S20780_`.
- **[S-6050]** *(Retired 2026-12-09, owner: "moon phase month should be removed" (WR-28): the moon has one look, the disc's item, and no Style choice.)*
- **[S-15673]** *(Retired by [S-15805]: the month's discs no longer stand on a fixed pitch whose box was its ink; its
  cells are the card's grid.)*
- **[S-15805]** *(Retired 2026-12-09, owner: "moon phase month should be removed" (WR-28): the moon has one look, the disc's item, and no Style choice.)*
- **[S-15810]** *(Retired by [S-11120]: the Disc is an item, which takes no alignment.)*
- **[S-15811]** *(Retired 2026-12-09, owner: "moon phase month should be removed" (WR-28): the moon has one look, the disc's item, and no Style choice.)*
- **[S-3108]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance
  ([S-3723]), then behind a divider **Location**, the sky's shared search ([S-3101], as the Sun's
  [S-3107]). It has no Style choice ([S-6050] retired).
- **[S-6051]** *(Retired 2026-12-09, owner: "moon phase month should be removed" (WR-28): the moon has one look, the disc's item, and no Style choice.)*

Needs a manual pass: the item at min, natural and max on the live desktop (showcase views, [S-1810]).
