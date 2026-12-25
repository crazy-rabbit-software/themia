# Power buttons (R7-POWER)

The project `Themia.Widget.Power` ([S-6901]): the power
button, one kind whose config holds which of the seven actions it runs. What it is built on is the host's and the SDK's
(root `SPEC.md`, Power and Bluetooth: the actions [S-1910], the button [S-1911]..[S-1916], the Win32 calls
[S-1243], previews [S-1251]; the view `PowerButtonView` over the pressed cards' plan ([S-21050]..[S-21052], [S-21061], [S-21065], [S-23971]), the config `PowerButtonConfig`
and the rules `PowerButton`, `PowerButtonFacts` and `PowerActionRules` in the SDK, the backend on `IWidgetHost.Power`).

Owning files: everything in this folder: `PowerModule.cs` (the actions as data, their presets and merges, the
module, the JSON context), `Localization/Locales/` (its own `PowerStr`: each action's caption, its name copied
from the host's table, the kind's name and its Action line). Tests: `Tests/PowerTests.cs`, `PowerButtonFactsTests` (run by
`tests/Themia.Modules.Tests`).

- **[S-17400]** One kind, `power` (owner, 2026-12-08: "One widget per thing; you pick WHAT it shows ... and its SHAPE ...
  in settings"): its config's `action` (shutdown, restart, sleep, hibernate, lock, signOut, screenOff; written by its
  camelCase name, Lock at first; a name this build does not know is repaired to Lock, said) is its page's one line,
  **Action**, every action by its name. Changing the action
  redraws the card with that action's glyph and name and disarms it. Shut down, restart, sign out and hibernate arm on the
  first click and run on the second ([S-1913]); a button is a one-readout widget ([S-6737]).
- **[S-17401]** It is offered as a widget per action, its presets ([S-16680]): each the action's name, caption, glyph and
  search words, at home in Devices & power › Power buttons, which the gallery shows in Quick settings, lock first and the
  display last ([S-16726]); the gallery JSON, the ready-made Power group and any pick name one `power/<action>`.
- **[S-17402]** A placed widget of the seven kinds that were (`shutdown`, `restart`, `sleep`, `hibernate`, `lock`,
  `signOut`, `screenOff`) becomes the power button of that action on load, alone in its own box, its id and look
  kept ([S-16690], `MergeFold.Alone`, the `action` set).
- **[S-17403]** *(Retired 2026-12-23 by [S-21060]: no styles; a flat card is one line by its own form.)*
- **[S-21060]** **One design, no Style** (owner, 2026-12-23, WR-173: styles that differ in shape alone go): the card's box picks the form
  ([S-21051]). It lands at 110×100, a tile, as a quick toggle does. A `style` or `size` in the file is
  an unknown key: dropped on load, and that is logged. Test `PowerTests.S21060_`.
- **[S-21062]** **What each state says** (`PowerButtonFacts`): at rest the name and what a press does, short on a tile ("Closes all apps",
  "Apps stay open", "Saves, then off", "A key wakes it"), whole on a line, with "needs 2 clicks" where it arms; armed [S-21064]; on
  its way "Working", inert, its rows kept; failed [S-1915]; unavailable the name tertiary, "Off on this PC" or "Hibernation is turned off on this PC", no rows.
- **[S-21063]** **The rows**: what stops playing (shut down, restart, sign out) or keeps playing (lock, display) by name ([S-21004]), how long the PC has
  run (shut down, restart), the battery and its time left (sleep, hibernate). A row with nothing to say is left out. The feeds are followed only while a
  row has room.
- **[S-21064]** **Armed** the name is "Click again to shut down" where it fits, "Click again" on a tile with "to shut down" under it (a language
  without that phrase: the action's name), "Again?" where neither fits, and on a small button its icon in the critical colour over the line (root [S-23971]); the consequence stays under a line.
  On a Transparent card it lies on a plate of its own ([S-21059]).
- **[S-21066]** A failure is its title and its reason apart (`PowerActionRules.FailureTitle`, `FailureReason`), each a sentence of its own; a tile says the reason in fewer words (`ShortReasons`), and a card too
  small for the title the action's name, else "Failed".

Needs a manual pass: each action itself on a real desktop (never in a render or a test, [S-1251]).
