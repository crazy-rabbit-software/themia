# Brightness

The module `brightness` ([S-6911]): the display brightness, a slider a screen where its card has the room. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections (Windows' panels [S-4400]) and the brightness
service's and rules' root tags: how a display is reached [S-4441] (the host's `BrightnessService`), which
displays one slider sets [S-4442] and the keys [S-4444] (the SDK's `BrightnessRules`), the newest level
winning [S-4443]; the slider's look is the volume tile's (`VolumeRules`, [S-2731]).

Owning files: everything in this folder: `BrightnessModule.cs` (descriptor, view factory, menu
lines, JSON context), `BrightnessConfig.cs` (the screens it dims), `BrightnessCard.cs` (what its
card shows at a size, pure), `BrightnessView.cs` (that card drawn by the SDK's `LevelCardView`, the levels through
`IWidgetHost.Brightness`, its own display through it too), `BrightnessMenu.cs`
(its properties-menu lines), `Preview/` (Debug renders: `--state sample|same|three|dim|unavailable|pending`), `Localization/Locales/` (its own
`BrightnessStr`, 30 languages). Tests: its config under the root's rules is the module host's
`WindowsPanelsHostTests`, its menu `Tests/BrightnessMenuTests.cs`, its card `Tests/BrightnessCardTests.cs`.

- **[S-4440]** Kind `Brightness` (123), add menu Devices & power ([S-3511]), glyph the sun; no flyout
  (Karpo §35, §103). Its card: [S-21010].
- **[S-21010]** **The level's card** (root [S-21007], Volume's pair; owner, 2026-12-23: a card says what its size has room for; no Style any
  more): a new one is 300 x 60, "Brightness 70 %" over its slider. One slider sets every screen it dims ([S-4442]) and says what the
  others stand at: "Monitor 45 %", "2 screens" where they are alike, "2 others" ("1 other" once one of them has a line). A saved `style` is no property any more and is passed
  over. Tests `BrightnessCardTests.S21010_`.
- **[S-21011]** **A slider a screen** once a second line fits (260 x 120, a block's from 200 x 150, side by side from 600 wide, where one screen has the left half too, so its slider is as long on the battery as on mains): each says
  which screen it is ("Built-in", "Monitor", "Monitor 2"; where that does not stand whole "PC", "1", "2", never cut) and sets that one alone, through the same service ([S-4441]). With "Only the
  screen it's on" there is ever one. Tests `BrightnessCardTests.S21011_`.
- **[S-21012]** **What goes with it**: under the screens, while each means something, the battery ("62% · 3h 41m left", in a
  narrower card "62% · 3h 41m", then "62%": the charge always, the time where it fits and Windows has an estimate; nothing on mains) and that
  night light is on ("Warm since 07:30" within the day and from 260 wide, else "Warm"). A row whose shortest
  wording does not fit whole goes, and no other takes its place. Read only while the card has room for a row. Tests `BrightnessCardTests.S21012_`.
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
  the sliders keep their clicks ([S-2004]); the module decides it (`BrightnessModule.Opens`).

Needs a manual pass: a laptop panel and a DDC/CI monitor (two displays, mixed DPI, "only the screen
it's on"), the keys and Windows' quick settings moving the panel while the widget shows.
