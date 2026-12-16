# Mixer

The module `mixer` ([S-6911]): per-app volume for an output device. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the rows' rules, the SDK's
`MixerRules`, `MixerFill` and `AudioRules` with their root tags ([S-441]..[S-447] the rows, their
names, grouping, order and writes, [S-1225] the keys, [S-1228] the quiet rows, [S-1234] stepping,
[S-3251] apps and nothing else, [S-1624] a row's second line).

Owning files: everything in this folder: `MixerModule.cs` (descriptor, view factory, menu lines,
JSON context), `MixerConfig.cs` (the device, what the list holds, its Style and Rows), `MixerItems.cs` (an app as an item of
the bases, its menu, the message base's states), `MixerView.cs` (an `ItemList` over the shared `AudioFeed`; the app's icon
through the host's `AppIconSource`), `MixerLayout.cs` (its sizing and the quiet rows), `MixerMenu.cs` (its properties-menu
lines), `Preview/` (Debug renders: `sample`, `one`, `three`, `six`, `long`, `empty`, `unavailable`), `Localization/Locales/`
(its own `MixerStr`). Tests: its device choice beside the volume's is the module host's `AudioHostTests`, its menu
`Tests/MixerMenuTests.cs`, its items `Tests/MixerItemsTests.cs`.

- **[S-19760]** **A list of the Volume's item** (the session lead's design, told the owner 2026-12-09: "the Mixer is a list of
  those items"): every app is one item of the bases ([S-19750], `MixerItems`) in an `ItemList`, as the Drives and Bluetooth
  lists are: the app's icon as the lead, its name as the title, its slider part ([S-19740]) and its level as the value ("62 %",
  the value's room held to "100 %" so every slider ends at one place, WR-15). Its Style picker (`MixerStyle`) offers **Row**
  (the default: the name over the slider, 60 a row) and **Thin row** (the name, the slider, the level on one 30 line); the old
  **Lines** setting (one or two lines a row) is that Style now (one line the Thin row, two the Row; the second line's words,
  what the app is doing, are the item's tooltip). Not offered: the Tile and the Grid (no slider on a tile, and the wheel scrolls
  a list, so a grid of apps could only mute), the Table and the Dense row (a row too short for the slider's 22 thumb). Its
  sizing is the base's list's (`MixerLayout.Sizing`, `ItemLayout.Sizing`: the rows keep their size, [S-14810]; never narrower
  than an app's lead, the start of its name, the slider's 80 and "100 %", [S-19744]). This replaces its one look before (the
  kit list of Row blocks with a mute button, [S-449], [S-11805]; no style existed). Tests `MixerItemsTests.S19760_`.
- **[S-19761]** **An app's item** (`MixerItems.Item`): the lead its own icon (App icons on, [S-19003]) or the glyph (an app's,
  the system sounds' bell), a press on it mutes or unmutes ([S-19745]; the mute button is gone with the row); muted, the
  crossed-out speaker leads, the slider stands at 0 and the level it returns to is drawn in the disabled role; a quiet app's
  name in the secondary role, "(not playing)" in its tooltip ([S-1228]). Dragged above 0 a muted app unmutes ([S-447]). Its
  menu: Mute or Unmute, Reset to 100 %. Tests `MixerItemsTests.S19761_`.
- **[S-19762]** **Nothing to list is the message base** (WR-44, WR-46): no device (none, the chosen one not connected, Core
  Audio not answering) a problem with its reason ("No output device"); a device with no app playing "No app is playing audio".
  No item, key, menu or write. Renders `--state empty|unavailable`. Tests `MixerItemsTests.S19762_`.
- [S-448] (the stand-in System sounds row in place of no device), [S-449] (the family's Row block, its mute button), [S-11805]
  (the mute button's inset) and [S-2771] (no volume number; the session lead's design shows the level, as the Volume does)
  retired by [S-19760]..[S-19762].
- **[S-11309]** **A list.** The mixer's **Rows** (1 to 12, a new one 4) is a setting on its menu, after the rows it holds (the
  shared setting's line); the card follows: Rows decide its natural height, the card shows as many as it reaches and a resize
  stores none ([S-14500], [S-14502]). The config's rows show the playing apps, the rest a scroll away; the quiet apps fill the
  rows left ([S-1228], `MixerLayout.Quiet`). Tests `MixerItemsTests.S11309_`, `MixerMenuTests`. The keyboard's cursor is the
  list's ring; an item has the item layer's hover. Render `--state sample` (five apps, Edge's two sessions grouped, Discord
  silent, Steam muted), `one`, `three` (62, 100 and 0 %), `six` (one of them muted), `long` (a name past its room).
- **[S-1235]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then in groups behind dividers: **Output device**
  (the shared search of [S-1222]; only where there is a choice, [S-1236]); which rows the list
  holds, **One row per app** ([S-442]), **Only apps playing now** and **System sounds** ([S-445]);
  what a row shows is its part `icons`, **App icons**, in the Content card at the top ([S-19003]); how many, **Rows**
  ([S-11309]); and, as a note, how the keys work ([S-1225]). Its look is the Style picker ([S-19760]); no Lines line.
- **[S-2026]** A click on the card ([S-2000]) opens Windows' Volume mixer page
  (`ms-settings:apps-volume`); the sliders and the leads keep their presses ([S-2004]); the module
  decides it (`MixerModule.Opens`).
- View links: grouped by app, an item is its app (the system sounds none; ungrouped, a session is none, [S-11965]); the pointer or the keyboard cursor on it
  publishes the app pointed at, and a row lights for the app pointed at or picked on the view, never picking
  it ([S-11930], [S-11932]).

Needs a manual pass: the mixer on a live desktop (apps playing, one muted and dragged, a second
output device chosen and unplugged, the keys), never in a render: a render's sliders are inert.
