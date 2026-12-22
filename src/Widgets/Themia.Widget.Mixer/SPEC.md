# Mixer

The module `mixer` ([S-6911]): per-app volume for an output device. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the rows' rules, the SDK's
`MixerRules`, `MixerFill` and `AudioRules` with their root tags ([S-441]..[S-447] the rows, their
names, grouping, order and writes, [S-1225] the keys, [S-1228] the quiet rows, [S-1234] stepping,
[S-3251] apps and nothing else, [S-1624] a row's second line).

Owning files: everything in this folder: `MixerModule.cs` (descriptor, view factory, menu lines,
JSON context), `MixerConfig.cs` (the device, what the list holds, its Style), `MixerItems.cs` (an app as an item of
the bases, its menu, the message base's states), `MixerView.cs` (an `ItemList` over the shared `AudioFeed`; the app's icon
through the host's `AppIconSource`), `MixerLayout.cs` (its sizing and the quiet rows), `MixerMenu.cs` (its properties-menu
lines), `Preview/` (Debug renders: `sample`, `one`, `three`, `six`, `long`, `empty`, `unavailable`), `Localization/Locales/`
(its own `MixerStr`). Tests: its device choice beside the volume's is the module host's `AudioHostTests`, its menu
`Tests/MixerMenuTests.cs`, its items `Tests/MixerItemsTests.cs`.

- **[S-19760]** **A list of the Volume's item** (the session lead's design, told the owner 2026-12-09: "the Mixer is a list of
  those items"), drawn as the mixer always was ([S-2771]): every app is one item of the bases (`MixerItems`) in an `ItemList`,
  as the Drives and Bluetooth lists are: the app's icon as the lead, its name as the title, its slider part ([S-19740]) and its
  mute as the item's one control at its end (`ItemControls`, the timers' icon button: the thin row's inline 22 square, the row
  item's 28 slot square); no value part. Its Style picker (`MixerStyle`) offers **Thin row** (the default, nearest its one-line
  look before: the name, the slider, the mute on one 30 line; a new mixer of four apps 300 x 120) and **Row** (the name over the
  slider, 60 a row); the old **Lines** setting (one or two lines a row) is that Style now (one line the Thin row, two the Row;
  the second line's words, what the app is doing, are the item's tooltip, [S-1624]). Not offered: the Tile and the Grid (no
  slider on a tile, and the wheel scrolls a list, so a grid of apps could only mute), the Table and the Dense row (a row too
  short for the slider's 22 thumb). Its sizing is the base's list's (`MixerLayout.Sizing`, `ItemLayout.Sizing`: the rows keep
  their size, [S-14810]; never narrower than an app's lead, the start of its name, the slider's 80 and the mute, [S-19744]).
  This replaces its one look before (the kit list of Row blocks, [S-449]; no style existed). Tests `MixerItemsTests.S19760_`.
- **[S-19761]** **An app's item** (`MixerItems.Item`): the lead its own icon (App icons on, [S-19003]) or the glyph (an app's,
  the system sounds' bell), never replaced and never a button; the mute's glyph the level's band, crossed out while muted, the
  slider then at 0 ([S-2771]); a quiet app's name in the secondary role, "(not playing)" in its tooltip ([S-1228]). Dragged
  above 0 a muted app unmutes ([S-447]). Its menu: Mute or Unmute, Reset to 100 %. Tests `MixerItemsTests.S19761_`,
  `MixerItemsTests.S2771_`.
- **[S-19762]** **Nothing to list is the message base** (WR-44, WR-46): no device (none, the chosen one not connected, Core
  Audio not answering) a problem with its reason ("No output device"); a device with no app playing "No app is playing audio".
  No item, key, menu or write. No master or device row ([S-3251]). Renders `--state empty|unavailable`. Tests
  `MixerItemsTests.S19762_`.
- [S-448] (the stand-in System sounds row in place of no device) and [S-449] (the family's Row block) retired by
  [S-19760]..[S-19762].
- **[S-2771]** The mixer shows no volume number (user decision, [S-666]): a row is its icon, name,
  slider and mute button; the level is the slider's position and the mute glyph's band (crossed
  out when muted). A row of several sessions ([S-442]) is one row with no count of its own. No percent beside a row at any width. The slider's own
  drag tooltip is the only number, while dragging. Kept on the bases ([S-19760]): the item has no value part.
- **[S-11805]** **Rows read as separate** (2026-11-12): the mute is a button smaller than its row, so the buttons of stacked
  rows stand apart. On the bases the button is the controls part's ([S-19760]): on the thin row (30) the 22 square, 4 over and
  under it, so stacked buttons stand 8 apart (were 4: a 24 button in a 28 row); on the row item (60) the 28 slot square. The
  row keeps its height: its style decides it, never the control.
- **[S-20025]** **The card decides how many apps are seen** (owner, 2026-12-22, WR-124: "the amount visible is always just
  dictated by the size of the container/widget."; root [S-19929]): the mixer has no Rows setting and stores none (an
  `IKitRows`); a new one stands four apps. Its Style stays a picker of pictures and is no List type (root [S-19926]): a mixer
  is one kind of list, a stack of sliders, and Thin row and Row are its item's looks ([S-19760]). Tests
  `MixerItemsTests.S20025_`, `MixerMenuTests`.
- **[S-11309]** **A list.** The card shows as many apps as it reaches and a resize stores none ([S-14500], [S-14502]): the
  playing apps, the rest a scroll away; the quiet apps fill the rows left ([S-1228], `MixerLayout.Quiet`). Its Rows setting is
  retired by [S-20025]. Tests `MixerItemsTests.S11309_`. The keyboard's cursor is the
  list's ring; an item has the item layer's hover. Render `--state sample` (five apps, Edge's two sessions grouped, Discord
  silent, Steam muted), `one`, `three` (62, 100 and 0 %), `six` (one of them muted), `long` (a name past its room).
- **[S-1235]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then in groups behind dividers: **Output device**
  (the shared search of [S-1222]; only where there is a choice, [S-1236]); which rows the list
  holds, **One row per app** ([S-442]), **Only apps playing now** and **System sounds** ([S-445]);
  what a row shows is its part `icons`, **App icons**, in the Content card at the top ([S-19003]); and, as a note, how the keys work ([S-1225]). Its look is the Style picker ([S-19760]); no Lines and no Rows line ([S-20025]).
- **[S-2026]** A click on the card ([S-2000]) opens Windows' Volume mixer page
  (`ms-settings:apps-volume`); the sliders and the mute buttons keep their presses ([S-2004]); the module
  decides it (`MixerModule.Opens`).
- View links: grouped by app, an item is its app (the system sounds none; ungrouped, a session is none, [S-11965]); the pointer or the keyboard cursor on it
  publishes the app pointed at, and a row lights for the app pointed at or picked on the view, never picking
  it ([S-11930], [S-11932]).

Needs a manual pass: the mixer on a live desktop (apps playing, one muted and dragged, a second
output device chosen and unplugged, the keys), never in a render: a render's sliders are inert.
- **[S-20415]** The mixer has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, "Mixer" its title until
  renamed. Rolled up, its overview is how many apps are playing, each once however many sessions it has, the system sounds not
  among them (`MixerItems.Playing`); nothing without a device. The head's band is counted in every size. Tests
  `MixerItemsTests.S20415_`.
