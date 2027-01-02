# Weather summary (WEATHER)

The module `weatherNow` ([S-6911]), named **Weather summary** ([S-13904]): what it is like out now where the user says they are, from
open-meteo. Its id stays `weatherNow`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what the weather widgets
share (the request [S-720], the place [S-728], [S-2260], the stored answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2853], the glyphs
[S-733]; the background web sync [S-2663]; the words [S-21189]).

Owning files: everything in this folder: `WeatherNowModule.cs` (descriptor, view factory, JSON context), `WeatherNowConfig.cs` (its place),
`WeatherNowFacts.cs` (what the card says, pure), `WeatherNowFace.cs` (which of it a box shows, and where, pure), `WeatherNowView.cs` (it reads the reading through
`IWidgetHost.Weather` and draws the parts), `WeatherNowMenu.cs` (its
properties-menu lines), `Samples/`, `Preview/` (Debug renders: `--state sample|stale|loading|offline|failed|storm|night|noPlace`),
`Localization/Locales/` (its own `WeatherNowStr`). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- [S-722]: with the readings in the weather facts family's `SPEC.md` (`Themia.Widget.WeatherFacts`).
- **[S-13904]** Its name is **Weather summary** in the catalogue, the add page and the selection's page, in every language (owner, 2026-11-19: "the
  weather widget should be called weather summary or similar"). Test `WeatherNowTests.S13904_`.
- **[S-24910]** **The weather now and nothing else, in a layout of its own** (owner, 2027-01-01: "the weather summary should not show the graph anymore. it should
  just be a summary of the current weather condition. bigger icon, not the standard header, the weather summary widget can have its own layout and
  style in that regard"): no title bar, no graph, no Style. First the sky as a large icon, the temperature and the sky in words, then the place (the
  city's name), then three values of now: what it feels like, the wind, the humidity; one the answer does not hold is not there. Words too long for their
  line stand in smaller type before they say less ("Heavy freezing rain", then "Rain"). The coming hours, today's high and low and the
  chance of rain have their own widgets. The tooltip says all of it. Tests `WeatherNowTests.S24910_`.
- **[S-24911]** **One ladder of sizes** (`WeatherNowFace`): the temperature alone; with its icon; with the words; with the place; then larger, icon and temperature together, from 16
  and 14 to 68 and 40, 96 and 68, 136 and 96; the three values from an icon of 96 on, and at every height once they have room beside the widest line. A box takes
  the highest step one of five arrangements has room for (a line; icon and temperature beside two lines; the icon beside all the words; over them; over everything), so a larger
  card never says less nor smaller. What fits is asked of the widest temperature, so no weather changes the layout. It is one object, so it stands in the middle of the
  card's height, and under 100 wide in the middle of its width too. A new card is 300 x 200. Tests `WeatherNowTests.S24911_`.
- **[S-24912]** **Without a title bar the card itself says what is wrong**: an old reading stays, its temperature quiet, and the place's line says since when it holds, with the warning
  ("From 9:20 AM"; too narrow: the time; else the warning alone); loading and offline are "--" with why and no picture; a load that failed with nothing held is the
  message with Retry ([S-18673]); no place is the card's Set up ([S-1862]). Tests `WeatherNowTests.S24912_`.
- **[S-24913]** **A clear night is the moon**, by the sun at the place (`DeskThings.IsDark`), so a city far away is right; every other sky has one icon. Test `WeatherNowTests.S24913_`.
- **[S-24914]** A title bar and a graph type an older version saved are not read; the widget keeps its place and its box. Test `WeatherNowTests.S24914_`.
- **[S-25150]** **It has the app's Alignment** (owner, 2027-01-02: "for the weather widget you should also be able to choose alignment"; the setting [S-6580], its row
  [S-6584]): Left, Centre, Right, on and off a card. It changes where the parts stand, never what is said, its size or its height. Nothing picked: as
  before, from the left, and in a card under 100 wide in the middle ([S-24911]); Left picked there is the left, so each of the three does something
  (WR-136; the view is told whether it was picked, `ContentAlignment.Chosen`). An old reading, loading and offline follow it. The card's Set up and the
  message of a failed load are the app's own and stay centred, as in every widget. Tests `WeatherNowTests.S25150_`, `ContentAlignmentTests`.
- **[S-25151]** **Right is Left turned over** (owner, 2027-01-02: "you should move the icon and text when the alignment is changed in the weather summary widget. for example
  when right aligned so that the icon is right most."): the icon at the right inset, the temperature, the words and the place left of it and set
  right; where the icon stands over them all end at that inset; on one line the place is at the far left. Tests `WeatherNowTests.S25151_`.
- **[S-25152]** **Centre keeps the order of Left**: icon and text, with the values where they stand beside them, are one block in the middle of the card's width, as far from one edge as from
  the other; where the icon stands over the text both are centred on one axis. Test `WeatherNowTests.S25152_`.
- **[S-25153]** **The values follow and keep their order**: beside the weather they take the side away from the icon; under it, side by side, each is set as
  the weather is; a line each keeps its name at one end and its figure at the other. The warning of an old reading stays before its time. Tests
  `WeatherNowTests.S25153_`.
- **[S-6174]** Its options are all on the properties menu ([S-3719]); it has no settings page: Appearance ([S-3723]), then
  **Location**, the weather family's search ([S-3722], `WeatherPlaceRows`, Clear location under it, [S-2848]). The **Temperature unit** is one value for all widgets ([S-24372]); how often the weather is asked is its Refresh line, one value for every weather widget
  (root [S-20660]). Tests `WeatherNowMenuTests`.
- **[S-2035]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place, in the UI language's market and the unit shown
  ([S-2006], `WeatherNowModule.Opens`); nothing while it has no place (it shows Set up then).
- **[S-16434]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens MSN Weather on a click
  ([S-2035]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed (the card's own),
  never in edit mode or while it has no place.
- **[S-16200]** **The parts fold back into one summary** (owner, 2026-11-22: "before 19th. but the single metric widgets
  stay"): a state file's placed `weatherSky` and `weatherCondition` (the kinds are gone) become one Weather summary in
  place, once per group of touching parts (cells that meet along an edge, chained), its box the union of theirs, its id and
  place the first part's in the drawing order, at the first part's place in that order (`KindMerges`, `MergeFrom` of the
  removed kinds, [S-14713]). A `weatherTemperature` that touches such a group folds in with it (the temperature was the
  summary's own reading, so no second one stays beside it, `MergeFrom.Joins`); one that touches none stays the single
  metric it is. The card is then fitted to the summary's sizing as every loaded card is. One logged line a fold. Tests
  `KindMergesTests.S16200_`, `WeatherNowFoldTests`.
- View links: none; a card of now has no day in it ([S-24695]).

Needs a live pass: the widget against the real service, offline with a restored shelf, the first-run
desktop's reading.
