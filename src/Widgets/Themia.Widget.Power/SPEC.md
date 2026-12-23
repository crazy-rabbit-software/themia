# Power buttons (R7-POWER)

The project `Themia.Widget.Power` ([S-6901]): the power
button, one kind whose config holds which of the seven actions it runs. What it is built on is the host's and the SDK's
(root `SPEC.md`, Power and Bluetooth: the actions [S-1910], the button [S-1911]..[S-1916], [S-1919], the Win32 calls
[S-1243], previews [S-1251]; the view `PowerButtonView` (the family's Tile block, [S-6736]), the config `PowerButtonConfig`
and the rules `PowerButton` and `PowerActionRules` in the SDK, the backend on `IWidgetHost.Power`).

Owning files: everything in this folder: `PowerModule.cs` (the actions as data, their presets and merges, the
module, the JSON context), `Localization/Locales/` (its own `PowerStr`: each action's caption, its name copied
from the host's table, the kind's name and its Action line). Tests: `Tests/PowerTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-17400]** One kind, `power` (owner, 2026-12-08: "One widget per thing; you pick WHAT it shows ... and its SHAPE ...
  in settings"): its config's `action` (shutdown, restart, sleep, hibernate, lock, signOut, screenOff; written by its
  camelCase name, Lock at first; a name this build does not know is repaired to Lock, said) is its page's one line,
  **Action**, every action by its name; its style ([S-1919]: Tile, Round) is shared by every action. Changing the action
  redraws the tile with that action's glyph and name and disarms it. Shut down, restart, sign out and hibernate arm on the
  first click and run on the second ([S-1913]); a button is a one-readout widget ([S-6737]), 100×100 at first.
- **[S-17401]** It is offered as a widget per action, its presets ([S-16680]): each the action's name, caption, glyph and
  search words, at home in Devices & power › Power buttons, which the gallery shows in Quick settings, lock first and the
  display last ([S-16726]); the gallery JSON, the ready-made Power group and any pick name one `power/<action>`.
- **[S-17402]** A placed widget of the seven kinds that were (`shutdown`, `restart`, `sleep`, `hibernate`, `lock`,
  `signOut`, `screenOff`) becomes the power button of that action on load, alone in its own box, its id, look and style
  kept ([S-16690], `MergeFold.Alone`, the `action` set).
- **[S-17403]** **The Thin row style.** (Design-system round, 2026-12-16; WR-22, WR-25.) A third style, **Thin row** (`thin`),
  is one item of the thin row base (`PowerButtonFace`), 30 tall: the action's glyph, its name and the why line
  ([S-1913]..[S-1915]) after it, glyph and line critical while armed or failed, all disabled and muted where the machine
  cannot. Its least is the glyph alone, the words cut and then gone ([S-18656]). The row is the button (the room under it in a taller card is not, root
  [S-20520]) and arming is unchanged; the card lights as the one item under the pointer. No row item style: a 60-tall row with the name alone reads
  empty and its title moves up when the why line comes. Tile and Round stay the button ([S-18657], [S-17152]). Tests
  `PowerTests.S17403_`.

Needs a manual pass: each action itself on a real desktop (never in a render or a test, [S-1251]).
