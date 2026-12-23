# Screen time apps (screenTimeApps)

The module `screenTimeApps` ([S-6911]): the apps the screen time of a day, a week or a month went to, busiest first, as row
items over the one tracker. Its tags are [S-7400]..[S-7499], this file's alone, and the apps' rules it brought with it from
the screen-time module ([S-3350], [S-3353], [S-3354], [S-3356], [S-3357], [S-11510]). The root `SPEC.md` holds what the
screen-time widgets share ([S-450], [S-453], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325], [S-3355]); the
SDK's `ScreenTimeWiring` holds what every screen-time view joins (the tracker, the day navigation, the app links, the view's
dates).

Owning files: `ScreenTimeAppsModule.cs` (descriptor, sizing, the day line, the JSON context), `ScreenTimeAppsConfig.cs`
(the settings and its parts `ScreenTimeAppsPart`), `ScreenTimeAppsMenu.cs` (the page), `ScreenTimeAppItems.cs` (an app's
item, pure), `ScreenTimeAppsView.cs` (the list), `Samples/`, `Preview/` (Debug renders: `--state
sample|hovered|selected|packaged|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-7400]** **The app list is a widget of its own** (owner, 2026-12-12, WR-85: "the screentime widget is wrong with the
  style. the style right now gives what it shows, but it should say how it shows it"; asked where the list goes, "an own
  widget"): `screenTimeApps`, beside the Screen time reading (`screenTime`, the period's total alone) as Top processes is
  beside CPU. No Style: it draws one list in one look. It has items (`WidgetTraits.HasItems`), publishes the app hovered and
  picked (`HoveredApp`, `SelectedApp`) and follows them and the day picked (`SelectedDate`, [S-11928]). Its settings are
  the period and its parts; a stored `screenTime` in the retired style `apps` is not read into it (the app is
  unreleased, [S-1050]: it is repaired to Screen time's default style, [S-6004]). Tests `ScreenTimeAppsKindTests.S7400_`.
- **[S-7401]** **Its parts are the apps' figures** ([S-19000]..[S-19009]): `ScreenTimeAppsPart` (Daily average, Share of
  total; a new card leaves out the share) on its own table, `ScreenTimeAppsParts`, both in the Details card. Screen time's
  reading has no parts left: they were each app's. Tests `ScreenTimeAppsKindTests.S7401_`.
- **[S-7402]** **Its place in the add tree** ([S-6907]): System, the lists' run (group 1), where Screen time's list stood
  (rank 4); the reading stands in the readings' run (group 0): the same step from its reading as Top processes' from CPU.
  The gallery's System tab holds it where the Apps face stood, under the reading's graph. Tests
  `ScreenTimeAppsKindTests.S7402_`, `AddMenuTests.S17430_`.

## The list

- **[S-3350]** **The apps are row items** (WR-25, WR-30, `ScreenTimeAppItems`, on the SDK's `ItemList`): each app's icon its
  lead (the program glyph while it loads or has none; Other the apps glyph), its name, its figures under it as far as they
  are on ([S-453]: Share of total "34%", over a window Daily average "1h 8m/day", joined by " · "), its time over the period
  as its value; the tooltip says it all. The item's menu hides the app ([S-3322]; never Other, never in a render). The day's
  line with its steps stands over the items on a day period ([S-454]). Nothing recorded or no activity is the message base
  ([S-18670]). Tests `ScreenTimeAppsTests.S3350_`, `S453_`.
- **[S-3356]** Its page (`ScreenTimeAppsMenu`): the Content tab has **Period**, then the shared hidden apps ([S-3323]);
  the Layout tab ([S-20013]) its parts in the Details card ([S-19003]): **Daily average** (over a window only, [S-6074]: a
  day's average is its time) and **Share of total**. No Lines: an item is the row base, its figures its
  subtitle. Tests `ScreenTimeAppsMenuTests`.
- **[S-3357]** **Share of total does something** (owner, 2026-12-11: "share of total does not do anything"): it stood on a
  row's second line, which the default one-line row never drew, so it only reached the tooltip. Now the items always have
  the line under the name for their figures, and the share is there while it is on. Tests
  `ScreenTimeAppsTests.S3357_`.
- **[S-20013]** **One layout with every list, and no Rows** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the
  other list widgets as well."; WR-124: "the amount visible is always just dictated by the size of the container/widget."): an
  `IListLayout` of one kind, its row items, with one face an item, so its Layout tab has neither "List type" (root [S-19926])
  nor Density but its Details card. It stores no rows (`IKitRows`, root [S-19929]): a new card stands five items, and its
  height alone decides how many are seen, with no most (the retired rows' twenty held a taller card at twenty). Tests
  `ScreenTimeAppsTests.S20013_`, `ScreenTimeAppsMenuTests.S20013_`.
- **[S-11510]** **Its items** ([S-2438], [S-14810]): five on a new card ([S-20013]) at the row base's 60, plus the day's line on
  a day period, 220..∞ wide (a new one 300). Each item keeps its size; the card shows as many whole items as it holds
  (`ScreenTimeAppItems.Held`), the last Other when apps are left over ([S-3351]): nothing scrolls, the items add up to the
  total. Tests `ScreenTimeAppsTests.S11510_`.
- **[S-3353]** Linked focus in the links' one look ([S-11901]): the item of the app pointed at has the hover fill, the item
  picked the selected fill and the accent pill; hovering an item hovers its app (Screen time's reading and its graph follow
  it), a click selects it (again: lets go), the space under the items clears. A past day pinned goes back to today from the
  card menu.
- **[S-3354]** Keys: the list's (Up/Down, PgUp/PgDn, Home/End move the cursor, which lights the app; Enter selects); Left /
  Right step the day (a day period); Escape lets the cursor go.
- View links: with the period Day it shows the day selected on the view, as far as its steps reach ([S-11928]).
- **[S-19331]** *(Retired 2026-12-16: nothing is stretched, [S-19602]; the day line's band is whole cells of the card's one grid.)* **Screen time's app list counts its day line and its items down the card's grid** (`ScreenTimeAppsView`):
  the band over the items in whole cells down, the items held on the card's grid, not the default one.

Needs a manual pass: the list on a live desktop (real apps tracked and listed with their icons, an app lit across Screen time
and its apps, the keys through the lease), never in a render or a test, which track nothing.
- **[S-20414]** The list has the head (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149) over the day's line and the items, without a
  search, "Screen time apps" its title until renamed. Rolled up, its overview is the icons of the period's five busiest apps
  (`ScreenTimeAppItems.Overview`), nothing without a history. The head's band is counted in every size. Tests
  `ScreenTimeAppsTests.S20414_`.
- **[S-20798]** **Its headline** (root [S-20793]) is the app the most time went to, with its time. The day's line leaves before the rows do.
  A card of one row names that app too, never "Other" with the whole time.
