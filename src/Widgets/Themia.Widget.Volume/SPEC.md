# Volume

The module `volume` ([S-6911]): an output device's volume, one row: the speaker, the level and the slider. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the slider's rules, the
SDK's `VolumeRules` and `AudioRules` with their root tags ([S-1226] the keys, [S-1234] stepping,
[S-2731] the axis, [S-2732] the wheel, [S-2733] Home and End).

Owning files: everything in this folder: `VolumeModule.cs` (descriptor, view factory, menu lines,
JSON context), `VolumeConfig.cs` (the device and whether it may set the level), `VolumeView.cs` (the
row: the speaker, the level and the slider through the shared `AudioFeed`; its measures the SDK's `LevelRow`, Brightness's), `VolumeMenu.cs` (its properties-menu lines), `Localization/Locales/`
(its own `VolumeStr`, 30 languages). Tests: its device choice beside the mixer's is the module host's
`AudioHostTests`, its menu `Tests/VolumeMenuTests.cs`, its face `Tests/VolumeFaceTests.cs`.

- **[S-2730]** The volume's controls: the speaker as the item's lead (glyph by level, crossed out when muted; a press mutes,
  tooltip Mute/Unmute, [S-19745]) and the 0..100 slider ([S-6716]: the rail Track, the value the accent), drawn as one item of
  the bases ([S-19750]). No level meter. Options ([S-2734]): output device and "Allow changes"; read-only greys the slider and
  the level, and the speaker is no control. No device (none, the chosen one not connected, Core Audio not answering) keeps the
  face (WR-48): the speaker and the slider disabled, the slider at the middle ([S-1940], [S-1941]), the level "--" disabled,
  the reason the card's tooltip ([S-12813]); no key, wheel or press does anything. Until Core Audio first answers the face is
  "--" beside the disabled slider. Renders `--state sample|zero|full|muted|unavailable`.
- **[S-19750]** **One item of the bases** (the session lead's design, told the owner 2026-12-09: "Volume and Brightness are the
  item with a slider where the item's second line is"): its Style picker (`VolumeStyle`) is the bases': **Thin row** (the
  default, nearest the one row it had: the speaker, the name, the slider, the level on one 30 line, [S-19742]), **Row** (the
  speaker, the title "Volume" over the slider part, [S-19741], the level as the value block, 60 tall) and **Tile** (the speaker, the level, the title, the
  level as the bar along its foot; no slider: a press on the speaker mutes, the wheel and the keys set the level). Its sizing
  is the base's own (`VolumeFace.Sizing`, `ItemBases.Face`: the row and thin row one height kept, at least the slider's 80 of
  travel, a new one 300; the tile 110 x 100); on the thin row the name gives way, cut by its ellipsis and then gone, down to 181
  (the speaker, the slider's least 80 and the value, [S-18656]; it went to 177 as one row before), the value's room held to "100 %" so the slider's end never moves (WR-15). The
  title is the kind's own name (a single reading's, WR-77); no device is named ([S-12801]: the page's Output device line says
  it). This replaces the one row of [S-17225], its one look before (no style existed). Tests `VolumeFaceTests.S19750_`.
- **[S-19751]** Its item (`VolumeFace.Item`): the level the value ("62 %"), the slider and the tile's bar; muted, the speaker
  crossed out, the slider and the bar at 0 and the level it returns to in the disabled role; read-only the slider greyed and
  the speaker no control; no device as [S-2730]. The level follows the slider while it is dragged, and a reading never moves a
  held thumb ([S-1220]). Tests `VolumeFaceTests.S19751_`.
- [S-17225] (one row, Brightness's, the SDK's `LevelRow`) retired by [S-19750].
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
