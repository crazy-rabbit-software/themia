# Weather summary (WEATHER)

The module `weatherNow` ([S-6911]), named **Weather summary** ([S-13904]): what it is like out where the user says they are, and what is coming, from
open-meteo. Its id stays `weatherNow`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what the weather widgets
share (the request [S-720], the place [S-728], [S-2260], the stored answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2853], the glyphs
[S-733]; the background web sync [S-2663]; the words [S-21189]; the answer frame it stands on [S-21180]..[S-21188]).

Owning files: everything in this folder: `WeatherNowModule.cs` (descriptor, view factory, JSON context), `WeatherNowConfig.cs` (its place and its
title bar), `WeatherNowSay.cs` (its one line of news), `WeatherNowSheet.cs` (its wordings per form and its facts), `WeatherNowHours.cs` (its graph,
laid out), `WeatherNowView.cs` (it reads the reading and the hours through `IWidgetHost.Weather` and draws the graph), `WeatherNowMenu.cs` (its
properties-menu lines), `Samples/`, `Preview/` (Debug renders: `--state sample|stale|loading|offline|failed|noHours|night|noPlace`),
`Localization/Locales/` (its own `WeatherNowStr`). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- [S-722]: with the readings in the weather facts family's `SPEC.md` (`Themia.Widget.WeatherFacts`).
- **[S-13904]** Its name is **Weather summary** in the catalogue, the add page and the selection's page, in every language (owner, 2026-11-19: "the
  weather widget should be called weather summary or similar"); its title bar says "Weather". Test `WeatherNowTests.S13904_`.
- **[S-11100]** **What it shows** is the weather now and in the coming hours; the place is never named ([S-12801]: the group's Header widget's to
  name). Humidity, pressure and cloud cover have their own widgets and are not on it.
- **[S-21190]** **One look for every size**, on the answer frame: no Style and no Item choice, a title bar as the lists have ([S-21188]); a new card
  300 x 200. Its picture is the sky now; a clear sky between today's sunset and sunrise is the moon. A saved Item choice (`base`) is no part of it any
  more: the card opens as this look in its box. Tests `WeatherNowTests.S21190_`.
- **[S-21191]** **One line of news** (`WeatherNowSay.News`), the first that holds: it rains or snows: until when; a wet hour ([S-21189]) within twelve
  hours or yet today: from when; gusts of 50 km/h or more today: how strong, at what hour; a high tomorrow that differs by 5° or more: how much; else
  "Dry today", from six in the evening "Dry until morning". Rain already under way or an hour already begun says "soon", never a time that has passed.
  Without hours the day speaks ("Rain today, 75%"). Tests `WeatherNowTests.S21191_`.
- **[S-21192]** The sentence is the temperature and the sky ("9 °C, overcast"), its unit in every wording from a Tag on (the sky is said shorter, then goes; the bare "9°" stands in a Dot, in a Tag or a Stack too narrow for it), its line the news, then how it feels; beside it today's high and low,
  under 260 wide its first fact. In the narrowest boxes high and low stand in one line ("13° 6°"). Where only the news or the
  sky has room, rain and snow go before the sky, which the picture shows, and the sky before any other news; how it feels is written smaller, down to the legible
  floor, before the line leaves it out. Tests `WeatherNowTests.S21192_`.
- **[S-21193]** **Its facts**, in the order they join: tomorrow and how it differs, the wind with its strongest gust, today's rain, the UV index in
  words, the next sunset or sunrise, how it feels at its warmest. None says what the news over it says: the wind leaves out a gust that is the news,
  tomorrow its change, today's rain its chance, and how it feels goes from the line where its row stands. From 560 wide what holds today is the first group and the next five days the second. Tests `WeatherNowTests.S21193_`.
- **[S-21194]** **The hours**: a slot of two hours for every 50 of width, "Now" first, midnight named by its weekday; the temperature a quiet line with
  its figures clear over it, however steep it climbs, only rain in the accent, a bar a wet hour between its two hour marks, a share of 2.5 mm. In a low graph the figures and the rain, no
  line. The hours are the answer the weather graphs read ([S-5100]'s family feed); not held, the graph and what needs them go. Tests
  `WeatherNowTests.S21194_`.
- **[S-6174]** Its options are all on the properties menu ([S-3719]); it has no settings page: Appearance ([S-3723]) and the title bar's, then
  **Location**, the weather family's search ([S-3722], `WeatherPlaceRows`, Clear location under it, [S-2848]). The temperature unit (Settings, Language
  and region) is followed and has no line ([S-3590], [S-3749]); how often the weather is asked is its Refresh line, one value for every weather widget
  (root [S-20660]). Tests `WeatherNowMenuTests`.
- **[S-2035]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place, in the UI language's market and the unit shown
  ([S-2006], `WeatherNowModule.Opens`); nothing while it has no place (it shows Set up then).
- **[S-16434]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens MSN Weather on a click
  ([S-2035]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed (the answer frame's, [S-21188]),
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
