# Weather summary (WEATHER)

The module `weatherNow` ([S-6911]), named **Weather summary** ([S-13904]): the weather's **reading** where the user
says they are, from open-meteo: the sky, the temperature, the condition. An atom ([S-11170]..[S-11172]: the old card's
readings are the weather facts, a widget a fact ([S-13900]), the old card the ready-made group "Weather"); its id stays
`weatherNow`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what
the weather widgets share (the request [S-720], the place [S-728], [S-2260], the stored
answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2853], the glyphs [S-733]; the background
web sync [S-2663]; the family's blocks [S-6702] and the online widgets' state row [S-6734]).

Owning files: everything in this folder: `WeatherNowModule.cs` (descriptor, view factory, JSON
context), `WeatherNowConfig.cs` (its place and its item base), `WeatherNowView.cs` (it reads the reading through
`IWidgetHost.Weather`, the SDK's `SkyFeed`), `WeatherNowItems.cs` (its item, its shape and its sizes),
`WeatherNowMenu.cs` (its properties-menu lines), `Preview/` (Debug renders: `--state
sample|stale|failed`, the SDK's `SampleWeather` at `SamplePlace`), `Localization/Locales/` (its own
`WeatherNowStr`). Tests: `Tests/WeatherNowTests.cs`, `Tests/WeatherNowMenuTests.cs`,
`Tests/WeatherNowOpenTests.cs` (run by `tests/Themia.Modules.Tests`).

- [S-722]: moved with the readings into the weather facts family's `SPEC.md` (`Themia.Widget.WeatherFacts`).
- **[S-13904]** Its name is **Weather summary** in the catalogue, the add page and the selection's page, in every
  language (owner, 2026-11-19: "the weather widget should be called weather summary or similar", when the weather facts
  became a widget a fact, [S-13900]); its id stays `weatherNow`. Test `WeatherNowTests.S13904_`.
- **[S-723]** **Its face is one item on its base** ([S-16957], `ItemFace`, `WeatherNowItems`; owner, 2026-12-08, of the
  single readings: "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no giant
  icons"; a single reading's title is "the kind's own name ... over one detail line"): the sky's glyph, the kind's own name as
  its title ("Weather summary", `WeatherNowItems.Title`), the condition leading its line with how it feels and today's high
  and low ("Overcast · Feels 8° · 13° / 6°", a part the reply has none of left out), the temperature with its unit as the
  reading at its end, in the base the shared **Item** setting picks (Row, Thin row, Tile; [S-18645]). No bar: a temperature
  is no share. The place is never named ([S-12801]). No reading (WR-10, WR-11): the same item, the weather glyph, the kind's
  name over why as its line and "--" at its end with the unit a reading has ("°C", [S-12813]); never the glyph and a status
  line alone; a reading kept through a failed refresh: the status's problem glyph over the top end, the item's parts ending
  before it. (Before 2026-12-08: the sky leading the temperature on 28, the condition under it, scaled as one; that was
  retired with the ladder, [S-11100].) Tests `WeatherNowTests.S723_`.
- **[S-11100]** **What it shows** is the reading and nothing else, the same at every size in its range: the item of
  [S-723]. The readings are the weather facts' ([S-11105]), the days the forecast's: never drawn here. The place is the
  group's Header widget's to name, once ([S-12801], [S-9604]). It has no Style choice ([S-6160] retired). Test `WeatherNowTests.S11100_`.
- **[S-11101]** **Sizes** (`WeatherNowItems.Sizing`): its base's one face (`ItemBases.Face`: the row item 60 tall, the thin
  row 30, the tile 110 × 100), from the least that holds the sky, the start of its line and "-18°F" to a relaxed most, a new
  row 300; in a row extra width is room between the texts and the temperature and it does not scale as one; the tile grows
  scaled as one ([S-18685], WR-60). Tests `WeatherNowTests.S11101_`.
- **[S-6160]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-6161]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-6162]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-6174]** Its options are all on the properties menu ([S-3719]); it has no settings page. Its **Item** base
  ([S-18645]) and Appearance ([S-3723]), then behind a divider **Location**, the weather family's search ([S-3722],
  `WeatherPlaceRows`, Clear location under it, [S-2848]). What it follows and does not set, the
  temperature unit (⚙ › Language & region), has no
  line, no link row either ([S-3590], [S-3749]); how often the weather is asked is its Refresh line, one value for
  every weather widget (root [S-20660]). (Tests `WeatherNowMenuTests`.)
- **[S-2035]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], `WeatherNowModule.Opens`); nothing while
  it has no place (it shows Set up then).
- **[S-16432]** *(Replaced by [S-16447]: why as a Caption line at the foot at its own size kept the block from filling its
  card, T36/B39 at 300 × 164, the line a 122 × 16 box under a 270 DIP cloud at 900 × 300.)* A released hold forgets its
  mark (`HoldMark.Forget`), so a readout held once is judged by what it draws again.
- **[S-16447]** **No reading keeps the face** (WR-10: "the widget keeps its face ... and says why in a compact line"): the item stays, "--" at its end and why its line ([S-723]); not set up says nothing more (the card's Set up row). The readout styles' faces with no reading went with them on 2026-12-09 ([S-6160], WR-30). Tests `WeatherNowTests.S723_`.
- **[S-16453]** *(Replaced by [S-16455]: why laid in the place of the face's empty, scaled line under stood on that line's
  baseline at the foot, 139 DIP under the reading at 900 × 300, 165 at 520 × 600.)*
- **[S-16455]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-16456]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-16454]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-16433]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*
- **[S-16434]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens MSN Weather on a click
  ([S-2035]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed (`OpensLight`),
  never in edit mode or while it has no place.
- **[S-12401]** *(Retired 2026-12-09, owner: "no, either they are their own base or they get removed" (WR-30), of the looks that are no base; his pick for Weather now, 2026-12-08: "device item ... Fixed sizes, no giant icons": Large icon and Minimal are gone, the summary is its item on its base and has no Style choice.)*

- **[S-15020]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* A widget a part (`weatherSky`, `weatherCondition`, the facts' `weatherTemperature`).
- **[S-15021]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The sky as an icon kind (`weatherSky`).
- **[S-15023]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The condition as a text kind (`weatherCondition`).
- **[S-15024]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The groups started with the three parts; they start with the summary again.
- **[S-15025]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* A placed summary became its parts in place; the parts now fold back into it ([S-16200]).
- **[S-16200]** **The parts fold back into one summary** (owner, 2026-11-22: "before 19th. but the single metric widgets
  stay"): a state file's placed `weatherSky` and `weatherCondition` (the kinds are gone) become one Weather summary in
  place, once per group of touching parts (cells that meet along an edge, chained), its box the union of theirs, its id and
  place the first part's in the drawing order, at the first part's place in that order (`KindMerges`, `MergeFrom` of the
  removed kinds, [S-14713]). A `weatherTemperature` that touches such a group folds in with it (the temperature was the
  summary's own reading, so no second one stays beside it, `MergeFrom.Joins`); one that touches none stays the single
  metric it is. The card is then fitted to the summary's sizing as every loaded card is. One logged line a fold. Tests
  `KindMergesTests.S16200_`, `WeatherNowFoldTests`.

Needs a live pass: the widget against the real service, offline with a restored shelf, the first-run
desktop's bare reading.
