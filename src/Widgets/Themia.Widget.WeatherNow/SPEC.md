# Weather summary (WEATHER)

The module `weatherNow` ([S-6911]), named **Weather summary** ([S-13904]): what it is like out where the user says they are, and what is coming, from
open-meteo. Its id stays `weatherNow`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what the weather widgets
share (the request [S-720], the place [S-728], [S-2260], the stored answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2853], the glyphs
[S-733]; the background web sync [S-2663]; the words [S-21189]; the meters' card it stands on [S-22600]..[S-22613], [S-22950]..[S-22957]).

Owning files: everything in this folder: `WeatherNowModule.cs` (descriptor, view factory, JSON context), `WeatherNowConfig.cs` (its place and its
title bar), `WeatherNowFacts.cs` (what the title bar says and the hours' bars, pure), `WeatherNowRound.cs` (the hours' columns and the line over them, pure), `WeatherNowView.cs` (it reads the reading and the hours through
`IWidgetHost.Weather` and hands them to the card), `WeatherNowMenu.cs` (its
properties-menu lines), `Samples/`, `Preview/` (Debug renders: `--state sample|stale|loading|offline|failed|noHours|night|noPlace`),
`Localization/Locales/` (its own `WeatherNowStr`). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- [S-722]: with the readings in the weather facts family's `SPEC.md` (`Themia.Widget.WeatherFacts`).
- **[S-13904]** Its name is **Weather summary** in the catalogue, the add page and the selection's page, in every language (owner, 2026-11-19: "the
  weather widget should be called weather summary or similar"); its title bar says "Weather". Test `WeatherNowTests.S13904_`.
- **[S-11100]** **What it shows** is the weather now and in the coming hours; the place is never named ([S-12801]: the group's Header widget's to
  name). Pressure, cloud cover and the next days have their own widgets and are not on it.
- **[S-21190]** **One look for every size**, on the meters' card (`MeterFrameView`, [S-22957]): no Style and no Item choice, a title bar as the lists have; a new
  card 300 x 200. A saved Item choice (`base`) is no part of it any more: the card opens as this look in its box. Tests `WeatherNowTests.S21190_`.
- **[S-21191]** **The title bar says it** (WR-200, `WeatherNowFacts.Of`): the sky as its glyph (a clear night's is the moon) and in words, at the right end today's high and low, quiet, and the temperature. In a
  narrow bar the high and low go first, then the sky has its one word. An answer kept over midnight says no high and low of yesterday. Tests `WeatherNowTests.S21191_`.
- **[S-21192]** **The hours** (`WeatherNowFacts.Ahead`, `Bars`, [S-22951]): the next 24 from the one under way, each as high as its temperature; one with rain or snow in the
  accent, a dry one grey. What fell in an hour is stamped at its end, so an hour's rain is the next stamp's. The first is the reading the title bar says. Hours not held, or none
  that is now: no bars; a card without a title bar says the temperature then. Tests `WeatherNowTests.S21192_`.
- **[S-23380]** **Columns one can read** (WR-220: "the temperature graph on the bottom is not really usable"; `WeatherNowRound`, root [S-22967]): as many hours as have room, each a column with its
  temperature over its bar, its sky and its time under it, the first "Now". Always the same day ahead: a column stands for one hour, two, three, four, six, eight or twelve, the
  fewest whose texts have room (300 wide: six, four hours apart), at the temperature of its first; rain in any of them is the column's colour and its sky. As an area or a line
  the points stand over the middle of the columns and the temperatures free over them. On a lower card the line over the hours ([S-21195]) goes first, then the skies; the
  temperatures and the times go together, and the 24 hours' bars are left alone, as on a card too narrow for two columns. Tests `WeatherNowTests.S23380_`.
- **[S-23381]** **A wet hour shows what falls in it**: the sky's code is a moment's, the rain an hour's, so an hour with rain whose own code is a dry cloud takes the sky of the stamp its rain
  has. Test `WeatherNowTests.S23381_`.
- **[S-21195]** **Over the hours a line** (WR-199, `WeatherNowRound.Said`): what it feels like, today's chance of rain, the wind and the humidity, each by its glyph (what it feels like by its name), as
  many as stand whole, the last to go first. In the card's tooltip they are all in words. An answer kept from before the hours had a `weather_code` shows no sky. The graph's type is a setting
  (root [S-22966]). Tests `WeatherNowTests.S21195_`.
- **[S-21193]** *(Retired 2026-12-25 by [S-21191], the meters' card.)*
- **[S-21194]** *(Retired 2026-12-25 by [S-21192], the meters' card.)*
- **[S-6174]** Its options are all on the properties menu ([S-3719]); it has no settings page: Appearance ([S-3723]) and the title bar's, then
  **Location**, the weather family's search ([S-3722], `WeatherPlaceRows`, Clear location under it, [S-2848]). The temperature unit (Settings, Language
  and region) is followed and has no line ([S-3590], [S-3749]); how often the weather is asked is its Refresh line, one value for every weather widget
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

Needs a live pass: the widget against the real service, offline with a restored shelf, the first-run
desktop's reading.
