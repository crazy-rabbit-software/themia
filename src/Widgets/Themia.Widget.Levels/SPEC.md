# Levels (volume and brightness)

The family project `Themia.Widget.Levels` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the two widgets that are one level on one
thick bar, `volume` and `brightness`.

## Volume

The module `volume` ([S-6911]): an output device's volume: its level as one thick bar, and its mute. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the slider's rules, the
SDK's `VolumeRules` and `AudioRules` with their root tags ([S-1226] the keys, [S-1234] stepping,
[S-2731] the axis, [S-2732] the wheel, [S-2733] Home and End).

Owning files: everything in this folder: `VolumeModule.cs` (descriptor, view factory, menu lines,
JSON context), `VolumeConfig.cs` (the device and whether it may set the level), `VolumeCard.cs` (what
it says and how far its bar is, pure), `VolumeView.cs` (the SDK's `LevelBar` under its title bar, over the shared `AudioFeed`), `VolumeMenu.cs` (its properties-menu lines), `Localization/Locales/`
(its own `LevelsStr`, 30 languages). Tests: its device choice beside the mixer's is the module host's
`AudioHostTests`, its menu `Tests/VolumeMenuTests.cs`, its card `Tests/VolumeCardTests.cs`.

- **[S-2730]** Its controls: a mute button (glyph by level, crossed out while muted; one click one change, root [S-23844]) and the 0..100 bar. No level meter. Options
  ([S-2734]): output device and "Allow changes".
- **[S-21013]** **In the system widgets' style** (WR-195, root [S-22840], Brightness's pair): the title bar says "Volume" and "62%" at its end,
  the body is the mute and the one thick bar, which is dragged. A new one is 300 x 60; a larger one is the same one larger, with nothing more
  on it: the output, the list of outputs and the apps that play are Windows' page's and the Mixer's. Muted the title bar says "Muted" and the bar
  stands grey at the level it goes back to; dragged, it is heard again. Without "Allow changes" the bar is only read and the speaker is an icon, no button ([S-22965]).
  With the title bar hidden the bar and its button have the card. A saved `style` is no property any more and is passed over. Tests
  `VolumeCardTests.S21013_`.
- [S-21014] (the outputs as rows) and [S-21015] (what is playing) retired by [S-21013]: a level's card says its level.
- **[S-21016]** **No level** (none connected, the chosen one gone, Core Audio not answering): the message base (root [S-18670]) in place of the card, in the
  Mixer's words ("No output device", "No output"; "Dock is not connected", "Not connected"; "Sound is not available", "Not available"; `VolumeCard.State`), "Volume: " before the sentence where the card has the room. Until Core Audio first answers the figure is "--". Tests
  `VolumeCardTests.S21016_`.
- [S-19750], [S-19751] (one item of the bases, its Style Thin row, Row or Tile) retired by [S-21013].
- [S-17225] (one row, Brightness's, the SDK's `LevelRow`) retired by [S-19750], that by [S-21013].
- [S-2151] (the level as a 28 Readout over the controls, the device's name under it, the card 136 tall) retired by [S-17225].
- **[S-2734]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Output device** (the shared search of
  [S-1222]; only where there is a choice, [S-1236]), a divider, **Allow changes** (a switch) and,
  while changes are allowed, as a note, how the keys work ([S-1226]: the keys are ignored without,
  so the note is not there).
- **[S-2025]** A click on the card ([S-2000]) opens Windows' Sound page (`ms-settings:sound`); the
  slider and the mute button keep their clicks ([S-2004]); the module decides it
  (`VolumeModule.Opens`).

Needs a manual pass: the tile on a live desktop (the level moved by Windows' own slider and by the
tile, muted, a second device chosen and unplugged, the keys and the wheel), never in a render: a
render's slider is inert.

## Brightness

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
`LevelsStr`, 30 languages). Tests: its config under the root's rules is the module host's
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
