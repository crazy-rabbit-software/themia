# Brightness

The module `brightness` ([S-6911]): the display brightness as one thick bar. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections (Windows' panels [S-4400]) and the brightness
service's and rules' root tags: how a display is reached [S-4441] (the host's `BrightnessService`), which
displays one slider sets [S-4442] and the keys [S-4444] (the SDK's `BrightnessRules`), the newest level
winning [S-4443]; the slider's look is the volume tile's (`VolumeRules`, [S-2731]).

Owning files: everything in this folder: `BrightnessModule.cs` (descriptor, view factory, menu
lines, JSON context), `BrightnessConfig.cs` (the screens it dims), `BrightnessCard.cs` (what it
says and how far its bar is, pure), `BrightnessView.cs` (the SDK's `LevelBar` under its title bar, the levels through
`IWidgetHost.Brightness`, its own display through it too), `BrightnessMenu.cs`
(its properties-menu lines), `Preview/` (Debug renders: `--state sample|same|three|dim|unavailable|pending`), `Localization/Locales/` (its own
`BrightnessStr`, 30 languages). Tests: its config under the root's rules is the module host's
`WindowsPanelsHostTests`, its menu `Tests/BrightnessMenuTests.cs`, its card `Tests/BrightnessCardTests.cs`.

- **[S-4440]** Kind `Brightness` (123), add menu Devices & power ([S-3511]), glyph the sun; no flyout
  (Karpo §35, §103). Its card: [S-21010].
- **[S-21010]** **In the system widgets' style** (WR-195, root [S-22840], Volume's pair): the title bar says "Brightness" and "70%" at its end, the
  body is the sun ([S-22965]) and the one thick bar, which is dragged and sets every screen the widget dims ([S-4442]); it stands at the level of the screen the widget is on, else the
  first. A new one is 300 x 60; a larger one is the same one larger, with nothing more on it. With the title bar hidden the bar has
  the card. A saved `style` is no property any more and is passed over. Tests `BrightnessCardTests.S21010_`.
- [S-21011] (a slider a screen) and [S-21012] (the battery and night light under them) retired by [S-21010]: a level's card says its level.
  One screen alone is a widget on it with "Only the screen it's on" ([S-4446]).
- [S-19755], [S-19756] (one item of the bases, its Style Thin row, Row or Tile) retired by [S-21010].
- [S-17184] (one row, the SDK's `LevelRow`) retired by [S-19755], that by [S-21010].
- [S-2152] (the level as a 28 Readout over the slider, the card 120 tall) retired by [S-17184].
- **[S-4445]** No display has a brightness (or, with "Only the screen it's on", not that one): the message base (root [S-18670]) in place of the card ("No screen
  here can be dimmed" or "This screen cannot be dimmed", then "No screen to dim", "No screen"; `BrightnessCard.State`); no key or wheel moves anything. Until
  the displays have been looked at the figure is "--" and no reason is said (never an empty card, never a wrong level). Tests
  `BrightnessCardTests.S4445_`.
- **[S-4446]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Screens it dims** (All screens / Only the
  screen it's on, [S-4442]).
- **[S-4447]** Screens it dims is offered only where it changes what is dimmed
  (`BrightnessRules.OffersScreens`, [S-6070]): with two displays with a brightness or more, or while
  "Only the screen it's on" is chosen (so it can go back to every screen); with one, both set that
  display (or the own choice sets none), so the line is not there. Until the displays have been
  looked at it is offered. The menu reads the host's last answer (`BrightnessDisplays`, installed at
  start, as `DriveList` is).
- **[S-2027]** A click on the card ([S-2000]) opens Windows' Display page (`ms-settings:display`);
  the bar keeps its clicks ([S-2004]); the module decides it (`BrightnessModule.Opens`).

Needs a manual pass: a laptop panel and a DDC/CI monitor (two displays, mixed DPI, "only the screen
it's on"), the keys and Windows' quick settings moving the panel while the widget shows.
