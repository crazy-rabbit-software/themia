# Mixer

The module `mixer` ([S-6911]): per-app volume for an output device. Its tags are this file's alone;
the root `SPEC.md` holds the host's sections and what the audio widgets share: the Core Audio worker
([S-440], [S-1220], the host's `CoreAudio` behind `IWidgetHost.Audio`), the device choice ([S-1221],
[S-1222], the shared `AudioDeviceLine`), previews never writing ([S-1233]), and the rows' rules, the SDK's
`MixerRules`, `MixerFill` and `AudioRules` with their root tags ([S-441]..[S-447] the rows, their
names, grouping, order and writes, [S-1225] the keys, [S-1228] the quiet rows, [S-1234] stepping,
[S-3251] apps and nothing else, [S-1624] a row's second line).

Owning files: everything in this folder: `MixerModule.cs` (descriptor, view factory, menu lines,
JSON context), `MixerConfig.cs` (the device, what the list holds, how much an item shows), `MixerItems.cs` (an app as an item of
the bases, its menu), `MixerCard.cs` (the
card too small for the list, pure), `MixerSmallView.cs` (that card drawn), `MixerView.cs` (an `ItemList` over the shared `AudioFeed`; the app's icon
through the host's `AppIconSource`), `MixerLayout.cs` (its sizing and the quiet rows), `MixerMenu.cs` (its properties-menu
lines), `Preview/` (Debug renders: `sample`, `one`, `three`, `six`, `icons`, `glyphs`, `empty`, `unavailable`), `Localization/Locales/`
(its own `MixerStr`). Tests: its device choice beside the volume's is the module host's `AudioHostTests`, its menu
`Tests/MixerMenuTests.cs`, its items `Tests/MixerItemsTests.cs`.

- **[S-24420]** **An app is its icon, no name** (owner, 2026-12-26: "the mixer should not show the names of the applications on the left, it should
  only show their icons"): a row is the icon, the slider over all the room between, and the mute (root [S-21618]), in both item sizes and at every
  width. Every row has a lead, so the icons are one size in one column: an app without an icon has the glyph every list has for an app, the system
  sounds the bell. The name, with what the app is doing, is the row's tooltip; the slider's accessible name is the app's, the mute's "Spotify: Mute".
  There is no App icons switch: the icon is all that tells the rows apart. The sample's icons are made up (a letter on the app's colour). Tests
  `MixerItemsTests.S24420_`, `ListItemTests.S21618_`.
- **[S-19760]** **A list of the lists' items** (the session lead's design, told the owner 2026-12-09), drawn as the mixer always was
  ([S-2771]): every app is one item (`MixerItems`) in an `ItemList`: the app's icon as the lead, its slider ([S-21618]) and its mute
  as the item's one control at its end; no value. Its sizing is the list's (`MixerLayout.Sizing`: the rows keep their size, [S-14810]).
- **[S-21022]** **Each item shows** Compact (30 high, the default: the icon 16) or Regular (60: the icon 32), the lists' own words (`ItemDensity`; no Dense: 40 has no room for the large icon). It takes the
  Style picker's place and is stored as that was (`"style": "thin"|"row"`), so a saved mixer keeps its look. A new one stands five apps,
  300 x 180 with its title bar. Tests `MixerItemsTests.S21022_`.
- **[S-21021]** **What an app is doing is drawn, not written** (WR-195, root [S-22841]): an app that is heard (playing and not muted) has its
  bar in the accent; a silent one a grey bar; a muted one a grey bar at the level it goes back to and the crossed speaker. An app at 0 % plays
  (playing is what its session does, not its level) and is drawn as a muted one. The columns are every list's (two from 600, three from 900); the apps run down the first column, then on in the next ([S-21602]), while all of them stand in the card; where some are a scroll away they run
  across (`MixerItems.Flow`), so the first of the order are the ones in sight and a higher card never drops an app that a lower one showed. The title bar says how many are heard, "3 playing", in words from the width a 30 high card has them beside the name, under it the number alone ([S-22485]).
  A card under 100 high keeps to the apps that are heard (to all when none is), as Compact lines, as many as stand whole; one under 150 wide
  draws Compact lines too, whatever was chosen. Tests `MixerItemsTests.S21021_`.
- **[S-21023]** **The apps that are heard come first**, then what plays at 0 %, then the muted, then the silent, each by name, the system sounds last (`MixerLayout.Ordered`), so a
  higher card only adds under them. While the pointer, a held thumb or the keyboard's cursor is on the list its rows stand as they did, and what is
  new comes after them: an app muted or dragged free never leaves from under the hand ([S-443]'s reason). Tests `MixerItemsTests.S21023_`.
- **[S-21020]** **A card too small for the title bar and an app** (under 100 wide, or so low that the app's button does not stand whole under the bar: 56) says how many apps are heard: in 20 x 20 the
  first one's icon, in 40 x 20 two (where none has an icon to show the mixer's glyph, then the glyph and their number: a number never stands without what it counts), then "3 playing", as a small square "3" over "playing", at 12 or 9 as they fit, as a line "Mixer" with "3 playing" at its end and
  from 260 wide up to three icons before it. It is the frame's small face ([S-21610]), so from there on the title bar always stands over the list and its count is never lost; none: the speaker, "No sound" (beside the name, whose sides give way to 4 for it), "No app is playing". It stands on a plate on every ground, so its words keep the inset on a transparent one too; no device is [S-19762]'s message. Tests `MixerItemsTests.S21020_`.
- **[S-19761]** **An app's item** (`MixerItems.Item`): the lead its own icon or the glyph (an app's,
  the system sounds' bell), never replaced and never a button; the mute's glyph the level's band, crossed out while muted, the
  slider then at the level it goes back to ([S-21021]); a quiet app says "(not playing)" in its tooltip ([S-1228]). Dragged
  above 0 a muted app unmutes ([S-447]). Its menu: Mute or Unmute, Reset to 100 %. Tests `MixerItemsTests.S19761_`,
  `MixerItemsTests.S2771_`.
- **[S-19762]** **Nothing to list says why.** No device (none, the chosen one not connected, Core Audio not answering) is the message base
  ([S-18670]) in every size, its reason the shorter the smaller the card ("No output device", "No output", the mark; `MixerItems.State`),
  never the words of a mixer that only has nothing to play. A device with no app to list says so on the message base too under the title bar: "No app is playing audio", "No app is playing", "No sound" (`MixerItems.Empty`); a
  card too small for the list says it beside the mixer's name ([S-21020]). The title bar stays. No item,
  key, menu or write. No master or device row ([S-3251]). Renders `--state empty|unavailable`.
- [S-448] (the stand-in System sounds row in place of no device) and [S-449] (the family's Row block) retired by
  [S-19760]..[S-19762].
- **[S-2771]** The mixer shows no volume number (user decision, [S-666]): a row is its icon,
  slider and mute button; the level is the slider's position and the mute glyph's band (crossed
  out when muted). A row of several sessions ([S-442]) is one row with no count of its own. No percent beside a row at any width. The slider's own
  drag tooltip is the only number, while dragging. Kept on the bases ([S-19760]): the item has no value part.
- **[S-11805]** **Rows read as separate** (2026-11-12): the mute is a button smaller than its row, so the buttons of stacked
  rows stand apart. On the bases the button is the controls part's ([S-19760]): on the thin row (30) the 22 square, 4 over and
  under it, so stacked buttons stand 8 apart (were 4: a 24 button in a 28 row); on the row item (60) the 28 slot square. The
  row keeps its height: its density decides it, never the control.
- **[S-20025]** **The card decides how many apps are seen** (owner, 2026-12-22, WR-124: "the amount visible is always just
  dictated by the size of the container/widget."; root [S-19929]): the mixer has no Rows setting and stores none (an
  `IKitRows`); a new one stands five apps. It has no List type (root [S-19926]): a mixer
  is one kind of list, a stack of sliders. Tests
  `MixerItemsTests.S20025_`, `MixerMenuTests`.
- **[S-11309]** **A list.** The card shows as many apps as it reaches and a resize stores none ([S-14500], [S-14502]): the
  playing apps, the rest a scroll away; the quiet apps under them, none with Only apps playing now ([S-1228]). Its Rows setting is
  retired by [S-20025]. Tests `MixerItemsTests.S11309_`. The keyboard's cursor is the
  list's ring; an item has the item layer's hover. Render `--state sample` (five apps, Edge's two sessions grouped, Discord
  silent, Steam muted), `one`, `three` (62, 100 and 0 %), `six` (one of them muted),
  `icons` (the six and an app without a name or an icon), `glyphs` (three without an icon).
- **[S-1235]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then in groups behind dividers: **Output device**
  (the shared search of [S-1222]; only where there is a choice, [S-1236]); which rows the list
  holds, **One row per app** ([S-442]), **Only apps playing now** and **System sounds** ([S-445]); and, as a note, how the keys work ([S-1225]). How much an item shows is **Each item shows** ([S-21022]); no Lines and no Rows line ([S-20025]).
- **[S-2026]** A click on the card ([S-2000]) opens Windows' Volume mixer page
  (`ms-settings:apps-volume`); the sliders and the mute buttons keep their presses ([S-2004]); the module
  decides it (`MixerModule.Opens`).
- View links: grouped, an item is its app, ungrouped a session of it; the system sounds none ([S-24530]). The pointer or the keyboard cursor on it
  publishes the app pointed at; an item stays, and the others step back, for the app pointed at in another widget, and lights for the app picked, never picking
  it ([S-11930], [S-11932]).

Needs a manual pass: the mixer on a live desktop (apps playing, one muted and dragged, a second
output device chosen and unplugged, the keys), never in a render: a render's sliders are inert.
- **[S-20415]** The mixer has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149), without a search, "Mixer" its title until
  renamed. Rolled up, its overview is how many apps are playing, each once however many sessions it has, a muted one and the system sounds not
  among them (`MixerItems.Playing`); nothing without a device. The head's band is counted in every size. Tests
  `MixerItemsTests.S20415_`.
