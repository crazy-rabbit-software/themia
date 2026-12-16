# Brightness

The module `brightness` ([S-6911]): the display brightness, one slider. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections (Windows' panels [S-4400]) and the brightness
service's and rules' root tags: how a display is reached [S-4441] (the host's `BrightnessService`), which
displays one slider sets [S-4442] and the keys [S-4444] (the SDK's `BrightnessRules`), the newest level
winning [S-4443]; the slider's look is the volume tile's (`VolumeRules`, [S-2731]).

Owning files: everything in this folder: `BrightnessModule.cs` (descriptor, view factory, menu
lines, JSON context), `BrightnessConfig.cs` (the screens it dims), the SDK's `LevelRow` (the row's
measures and sizing, pure), `BrightnessView.cs` (the row: the sun, the level and the slider, the levels through
`IWidgetHost.Brightness`, its own display through it too), `BrightnessMenu.cs`
(its properties-menu lines), `Preview/` (Debug renders: `--state sample|dim|unavailable|pending`), `Localization/Locales/` (its own
`BrightnessStr`, 30 languages). Tests: its config under the root's rules is the module host's
`WindowsPanelsHostTests`, its menu `Tests/BrightnessMenuTests.cs`, its face `Tests/BrightnessFaceTests.cs`.

- **[S-4440]** Kind `Brightness` (123), add menu Devices & power ([S-3511]), glyph the sun. One slider, no display names
  (Karpo §35, §103: no flyout), drawn as one item of the bases ([S-19755]).
- **[S-19755]** **One item of the bases** (the session lead's design, told the owner 2026-12-09: "Volume and Brightness are the
  item with a slider where the item's second line is"), the Volume's ([S-19750]): its Style picker (`BrightnessStyle`) is
  **Thin row** (the default, nearest the one row it had: the sun, the name, the slider, the level on one 30 line), **Row** (the
  sun, the title "Brightness" over the slider part, the level as the value block, 60 tall) and **Tile** (the sun, the level, the title, the level as the
  bar along its foot; no slider: the wheel and the keys set it). Its sizing is the base's own (`BrightnessFace.Sizing`), the
  value's room held to "100 %" (WR-15); on the thin row the name gives way down to 181, as the Volume's ([S-18656]). The level follows the slider while it is dragged; a reading never moves a held thumb.
  With several displays (`--state sample`) it stays one item with one level: the slider sets them together ([S-4442]), so the
  level is the one the slider shows (its own display's, else the first's). Renders `--state sample|zero|mid|full|dim|unavailable|pending`.
  This replaces the one row of [S-17184], its one look before (no style existed). Tests `BrightnessFaceTests.S19755_`.
- **[S-19756]** Its item (`BrightnessFace.Item`): the level the value, the slider and the tile's bar; no level keeps the face
  (WR-48, [S-4445]): the sun and the slider disabled at the middle, "--" disabled, the reason the card's tooltip (none while
  the displays are not looked at yet). Tests `BrightnessFaceTests.S19756_`.
- [S-17184] (one row, the SDK's `LevelRow`) retired by [S-19755].
- [S-2152] (the level as a 28 Readout over the slider, the card 120 tall) retired by [S-17184].
- **[S-4445]** No display has a brightness (or, with "Only the screen it's on", not that one): the
  slider drawn disabled, at the middle ([S-1940], [S-1941], user request 2026-10-19), the level "--" disabled,
  "No display brightness to set" as the row's tooltip and the slider's name; no key or wheel moves it.
  Until the displays have been looked at it draws the same default, "--" beside the disabled slider, without a
  reason ([S-12813]: never an empty card; never a wrong level).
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
