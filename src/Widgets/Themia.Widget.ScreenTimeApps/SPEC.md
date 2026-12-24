# Screen time apps (screenTimeApps)

The module `screenTimeApps` ([S-6911]): the apps the screen time of a day, a week or a month went to, busiest first, as a list over the
one tracker. Its tags are [S-7400]..[S-7499], [S-21160]..[S-21169], and the apps' rules it brought with it from
the screen-time module ([S-3350], [S-3353], [S-3354], [S-3356], [S-11510]). The root `SPEC.md` holds what the
screen-time widgets share ([S-450], [S-453], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325], [S-3355], [S-21140]..[S-21143]).

Owning files: `ScreenTimeAppsModule.cs` (descriptor, size, the JSON context), `ScreenTimeAppsConfig.cs`
(the settings), `ScreenTimeAppsMenu.cs` (the page), `ScreenTimeAppsShown.cs` (everything the list can say, in words, pure), `ScreenTimeAppsItems.cs` (the apps as the shared list's items, pure), `ScreenTimeAppsArrangement.cs` (what of
it stands in a box and where, pure), `ScreenTimeAppsView.cs` (the list), `Samples/`, `Preview/` (Debug renders: `--state
sample|hovered|selected|packaged|12m|23h59m|168h|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-7400]** **The app list is a widget of its own** (owner, 2026-12-12, WR-85: "the screentime widget is wrong with the
  style. the style right now gives what it shows, but it should say how it shows it"; asked where the list goes, "an own
  widget"): `screenTimeApps`, beside Screen time (`screenTime`) as Top processes is beside CPU. No Style: one list in one look. It has items
  (`WidgetTraits.HasItems`), publishes the app hovered and picked (`HoveredApp`, `SelectedApp`) and follows them and the day picked (`SelectedDate`,
  [S-11928]). Tests `ScreenTimeAppsKindTests.S7400_`.
- **[S-7401]** *(Retired 2026-12-23: the parts Daily average and Share of total; the card's width decides what an item says, [S-21164], [S-21165]. A stored
  `hiddenParts` is dropped loudly.)*
- **[S-7402]** **Its place in the add tree** ([S-6907]): System, the lists' run (group 1, rank 4); Screen time stands in the readings' run (group 0): the
  same step as Top processes' from CPU. Tests `ScreenTimeAppsKindTests.S7402_`, `AddMenuTests.S17430_`.

## The list

- **[S-3350]** **Every app is an item**, busiest first, none left out: its icon (the program glyph while it loads or has none; no icons at all where no app has one, [S-21153]), its name, its time over the
  period, and what the card's size adds. The item's menu hides the app ([S-3322]). Tests `ScreenTimeAppsTests`.
- **[S-21160]** **Its words** (`ScreenTimeAppsShown`): each app's time, its share of the period's whole time, in a window its time today ("47m today") and, in a week, in the
  week before; for a day what is usual for it ("usually 1h 46m", [S-21140]).
- **[S-21161]** **No apps**: "Recorded while Themia runs" without a tracker, else that the period had no activity, in the first item's place; the day can still be
  stepped. Tests `ScreenTimeAppsTests.S21161_`.
- **[S-21162]** **The title bar and the list from 160 x 100** (WR-4): from 100 x 130 (where no app has a picture: once the names fit, [S-21166]) the apps are the shared list's items (`ItemList`, [S-21591]..[S-21608]);
  it scrolls all of them, the card's foot cuts the last one, which fades; no line for the rest, no foot line. At the title bar's end one phrase, "7 days, 23h 8m",
  narrower "7 days", narrower "7d"; a day without room for its date is "Today" or its weekday, "Mon"; for a day its two steps from 240 wide, where the widest day has room beside them ([S-454]). A new card is 300 x 330: ten items. Tests
  `ScreenTimeAppsTests.S21162_`, `S3351_`.
- **[S-21163]** **One height for a list** (the lists' density): Compact 30, a new one's, or Regular 60. No Dense: a stored one is kept and
  drawn Compact. Compact: the icon at 16, the name, from 300 wide the bar of its share, 40 wide, and the time at the end. Under 240 wide, in either density, the
  two-line item of 40, the time under the name, so that it never leaves for a long name; beside it the share, but where a long language's longest time takes the line whole. Tests `ScreenTimeAppsTests.S21163_`,
  `ScreenTimeAppsKindTests.S21163_`.
- **[S-21164]** **The Regular item**: the icon at 32, the name and the time, the bar, the share and today's time under it; where it has the room the share with the
  week before. Tests `ScreenTimeAppsTests.S21164_`.
- The bar is always the app's share of the whole period, so it agrees with the percentage; it is the shared item's, alike for every app.
- **[S-21165]** **Wider cards.** Compact from 390 x 200, however wide, is the shared list's wide form: a line of titles and the columns App, the period, Today (a day:
  Usually), Share and Week before, which leave from the last while the names keep their room; a column nobody fills is not there. It stays one column: columns of names and times would say less than it.
  Regular items stand in the shared list's columns from 1000 wide, each at least 500, where it still says the week before. Tests `ScreenTimeAppsTests.S21165_`.
- **[S-21166]** **Smaller cards** are the busiest app: its icon alone, with its hours, with its time, with its name from where that has 80, with the period; from
  240 x 60, where a name has 120 beside the longest time, the Regular item with the whole time ("33% of 23h 8m in 7 days"). From 50 x 100 as many apps as stand whole, each its icon (its name where no app has one) over its time. A wider card never shows less of a name: the list's larger letters, and the icon before them, come only where every name still stands whole in what is left, or has 136 of it (the room of a card 160 wide); until then the small letters stay and the icon waits. On two lines the time stands at the right only beside the period, else at the left under the name. Every form is chosen by the longest a time gets
  (`ScreenTimeAppsShown.Longest`: "167h 59m", "23h 59m") and a day's name ("Wed, Nov 25"), never by the time or the day shown; hours alone are rounded. Tests `ScreenTimeAppsTests.S21166_`.
- **[S-21167]** **The days under the list**: in a week or a month, from 280 wide, when every item stands whole and 80 are left, the days of the app picked, else of the
  busiest, take what is left at the card's foot: all of it up to 170, past that all but a gap of 24 under the list (each day's time over its bar where the bars have the room; "Visual Studio Code, day by day", its peak at the right, the bars of [S-21143]). The title is never cut: narrower it is the app's name alone. Tests
  `ScreenTimeAppsTests.S21167_`.
- **[S-21168]** **Transparent**, each item stands on a card of its own, a block apart, with its insets inside it ([S-20054]); a card that is one app stands on one.
  Tests `ScreenTimeAppsTests.S21168_`.
- **[S-11510]** Its natural size: ten Compact items under the title bar, 300 x 330, for either density. Tests `ScreenTimeAppsTests.S11510_`.
- **[S-3356]** Its page (`ScreenTimeAppsMenu`): the Content tab has **Period**, then the shared hidden apps ([S-3323]);
  the Layout tab **Density** (Compact, Regular). Tests `ScreenTimeAppsMenuTests`.
- **[S-3353]** Linked focus in the links' one look ([S-11901]): the item of the app pointed at has the hover fill, the item
  picked the selected fill and the accent pill; hovering an item hovers its app (Screen time follows
  it), a click selects it (again: lets go), the space beside the items clears. A past day pinned goes back to today from the
  card menu.
- **[S-3354]** Keys: Up/Down, PgUp/PgDn, Home/End move the cursor, which lights the app and brings its item in; Enter selects; Left /
  Right step the day (a day period); Escape lets the cursor go.
- View links: with the period Day it shows the day selected on the view, as far as its steps reach ([S-11928]).
- **[S-20414]** Its title bar (root [S-18800], [S-20290]; owner, 2026-12-22, WR-149) has no search, "Screen time apps" its title until renamed. Rolled up, its overview is
  the icons of the period's five busiest apps, nothing without a history. Tests `ScreenTimeAppsTests.S20414_`.

*(Retired: [S-3357], its parts; [S-19331] and [S-20798], the day's line over the items and the headline of a card without one; [S-20013], [S-21162] says it.)*

Needs a manual pass: the list on a live desktop (real apps tracked and listed with their icons, an app lit across Screen time
and its apps, the wheel, the keys through the lease), never in a render or a test, which track nothing.
