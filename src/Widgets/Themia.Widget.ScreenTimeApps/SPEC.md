# Screen time apps (screenTimeApps)

The module `screenTimeApps` ([S-6911]): the apps the screen time of a day, a week or a month went to, over the one tracker, in six styles. The root
`SPEC.md` holds what the screen-time widgets share ([S-450], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325], [S-3355]) and the card
every system widget has ([S-22600]..[S-22613], [S-22690], [S-22691]).

Owning files: `ScreenTimeAppsModule.cs` (descriptor, size, the JSON context), `ScreenTimeAppsConfig.cs` (the settings), `ScreenTimeAppsMenu.cs` (the
page), `ScreenTimeAppsFacts.cs` (what the title bar says and each graph draws, pure), `ScreenTimeAppsItems.cs` (the apps as the shared list's items, pure),
`ScreenTimeAppsView.cs` (the graphs over `MeterFrame`, the list over `ItemList`), `Samples/`, `Preview/` (Debug renders: `--state
sample|hovered|selected|packaged|windows|12m|23h59m|168h|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-7400]** **The apps are a widget of their own** (owner, 2026-12-12, WR-85), beside Screen time as Top processes is beside CPU. It has items
  (`WidgetTraits.HasItems`), publishes the app hovered and picked (`HoveredApp`, `SelectedApp`) and follows them and the day picked (`SelectedDate`,
  [S-11928]). Tests `ScreenTimeAppsKindTests.S7400_`.
- **[S-7402]** **Its place in the add tree** ([S-6907]): System, the lists' run (group 1, rank 4). Tests `ScreenTimeAppsKindTests.S7402_`, `AddMenuTests.S17430_`.
- **[S-22660]** **Six styles** (`ScreenTimeAppsStyle`; owner, 2026-12-25, WR-210): Icons and bars (a new card's), Columns, List, Split bar, Split gauge, Areas. The
  same period in each. A stored `density` is dropped loudly.
- **[S-24633]** **A new card's size is its style's**, its title bar with it: six apps under each other (Icons and bars 300 x 220, List 300 x 210), Columns and Areas
  300 x 180, the Split bar 300 x 60, the Split gauge 300 x 100 (root [S-24630], [S-24631]). Another style never resizes a card that stands. Tests `ScreenTimeAppsKindTests.S24633_`.
- **[S-22661]** **The title bar says the period's whole time at its right end**, held at its widest; no body says it again. An app's name and time are on hover. The busiest app
  comes first in every style. Tests `ScreenTimeAppsTests.S22661_`.
- **[S-22662]** **Icons and bars**: an app a row of about 30, as many as stand whole: its icon, its bar against the busiest app's, and in a field from 200 wide its time at the
  right end. A field with no room for a bar beside the icon has the bar alone. Tests `ScreenTimeAppsTests.S22662_`.
- **[S-22663]** **Columns**: a bar an app, its icon under it, as many as have 27 each, ten at most. Tests `ScreenTimeAppsTests.S22663_`.
- **[S-22664]** **Split bar**: one thick bar, the seven busiest apps each in its icon's colour (root [S-22691], in every graph) and the rest as one part in the track's colour; an app's icon stands under its
  part where it is as wide as one. Tests `ScreenTimeAppsTests.S22664_`.
- **[S-22665]** **Split gauge**: the same parts along the system widgets' gauge ([S-22606]). Tests `ScreenTimeAppsTests.S22665_`.
- **[S-22666]** **Areas**: the same parts as areas as large as their share, over the whole field, each as near a square as it can be. Tests `ScreenTimeAppsTests.S22666_`.
- **[S-22667]** **List**: every app as a Compact item, its icon, name and time, the time held at its widest; it scrolls and its last item is cut by the card's foot. On a card under
  100 wide, where no name has room, it is Icons and bars. Tests `ScreenTimeAppsTests.S22667_`.
- **[S-3350]** **Every app's icon** is the program glyph while it loads or has none. A right click on an app, in every style, has the menu that hides it ([S-3322]).
  Nothing recorded, or no use in the period, says so in the graph's place. Tests `ScreenTimeAppsTests.S3350_`.
- **[S-3356]** Its page (`ScreenTimeAppsMenu`): the Content tab has **Period** (Day; Week, a new one's; Month), then the shared hidden apps ([S-3323]);
  the Layout tab the style. Tests `ScreenTimeAppsMenuTests`.
- **[S-3353]** Linked focus: the app pointed at or picked keeps its strength in a graph and the others step back ([S-11902]), in the list its item has the links' one look
  ([S-11901]). Pointing at an app hovers it (Screen time follows), a click selects it (again: lets go). A past day pinned goes back to today from the card menu. Tests `ScreenTimeAppsTests.S3353_`.
- **[S-3354]** Keys: Up/Down, PgUp/PgDn, Home/End move the cursor, which lights the app; Enter selects; Left / Right step the day (a day period); Escape lets the cursor go.
- **[S-24286]** Only a ground that changed is told on (`GroundsChanged`): the card answers it by laying its edges, which gives the view its
  ground again; told every time, a change of its background while it is shown went round until Themia ended. `--check settings` drives it.
- **[S-20414]** Its title bar (root [S-18800], [S-20290]; WR-149) has no search, "Screen time apps" its title until renamed, a short one under 200 wide.

*(Retired 2026-12-25 with the one list, WR-210: [S-21160]..[S-21168], [S-11510]. Retired before: [S-7401], [S-3357], [S-19331], [S-20013], [S-20798].)*

Needs a manual pass: the widget on a live desktop (real apps tracked with their icons, an app lit across Screen time and its apps, a click and the
menu on a bar, the wheel, the keys through the lease), never in a render or a test, which track nothing.
