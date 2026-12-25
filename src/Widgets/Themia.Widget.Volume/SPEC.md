# Volume

The module `volume` ([S-6911]): an output device's volume: its level as one thick bar, and its mute. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the slider's rules, the
SDK's `VolumeRules` and `AudioRules` with their root tags ([S-1226] the keys, [S-1234] stepping,
[S-2731] the axis, [S-2732] the wheel, [S-2733] Home and End).

Owning files: everything in this folder: `VolumeModule.cs` (descriptor, view factory, menu lines,
JSON context), `VolumeConfig.cs` (the device and whether it may set the level), `VolumeCard.cs` (what
it says and how far its bar is, pure), `VolumeView.cs` (the SDK's `LevelBar` under its title bar, over the shared `AudioFeed`), `VolumeMenu.cs` (its properties-menu lines), `Localization/Locales/`
(its own `VolumeStr`, 30 languages). Tests: its device choice beside the mixer's is the module host's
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
