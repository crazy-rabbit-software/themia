# Volume

The module `volume` ([S-6911]): an output device's volume: its level, its slider and its mute, and where it is large enough its outputs and what is playing. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the slider's rules, the
SDK's `VolumeRules` and `AudioRules` with their root tags ([S-1226] the keys, [S-1234] stepping,
[S-2731] the axis, [S-2732] the wheel, [S-2733] Home and End).

Owning files: everything in this folder: `VolumeModule.cs` (descriptor, view factory, menu lines,
JSON context), `VolumeConfig.cs` (the device and whether it may set the level), `VolumeCard.cs` (what
its card shows at a size, pure), `VolumeView.cs` (that card drawn by the SDK's `LevelCardView` over the shared `AudioFeed`), `VolumeMenu.cs` (its properties-menu lines), `Localization/Locales/`
(its own `VolumeStr`, 30 languages). Tests: its device choice beside the mixer's is the module host's
`AudioHostTests`, its menu `Tests/VolumeMenuTests.cs`, its card `Tests/VolumeCardTests.cs`.

- **[S-2730]** Its controls: a mute button (glyph by level, crossed out while muted) and the 0..100 slider. No level meter. Options
  ([S-2734]): output device and "Allow changes". Renders `--state sample|one|quiet|zero|full|muted|fixed|unavailable|missing|pending`.
- **[S-21013]** **The level's card** (root [S-21007], Brightness's pair; owner, 2026-12-23: a card says what its size has room for; no
  Style any more): a new one is 300 x 60, "Volume 62 %" with the output it is of, the mute at the end, the slider under them, the slider in
  the same place as Brightness's. Muted it says "Muted" and "Back to 62 %" and its slider stands at that level in the tertiary colour;
  dragged, it is heard again. Without "Allow changes" a bar stands in the slider's place, there is no button and no output is pressed.
  From 600 wide the slider and the mute stand in the left half whether or not an app plays; the right one is what plays, empty while nothing does.
  A saved `style` is no property any more and is passed over. Tests `VolumeCardTests.S21013_`.
- **[S-21014]** **The outputs** (only those of the audio snapshot): from two on, rows under the line from 300 x 120 (a block's from 200 x 160),
  the one in use first with a filled ring, at most four; a press makes one Windows' default as the settings do ([S-1222]). The line says
  no output then: the row does. Tests `VolumeCardTests.S21014_`.
- **[S-21015]** **What is playing** (root [S-21004]): one row, "Playing", under all the outputs a card lists; where three apps or all of them fit, a row an
  app with its icon (no lead column where no app's icon is known) and its level as a bar that is only read, under the caption "Playing now" ("7 apps playing" where not all have a row); from 600 wide in the right half. With one
  output the line says how many play. The apps are read only by a card that has room to say them. Tests `VolumeCardTests.S21015_`.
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
