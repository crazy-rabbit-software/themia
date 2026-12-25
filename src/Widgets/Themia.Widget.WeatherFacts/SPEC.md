# Weather facts (WEATHER-FACTS)

The family project `Themia.Widget.WeatherFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the weather's
readings where the user says they are, **one widget a fact**. Atoms ([S-11170]): with the reading (`weatherNow`, "Weather
summary") they make the ready-made groups "Weather" and "Weather station" ([S-11172], [S-2474]). Its tags are this file's
and [S-722]; the root `SPEC.md` holds the host's sections and what the weather widgets share (the request [S-720], the
place [S-2840]..[S-2853], Refresh [S-730], the sync [S-2663]).

Owning files: everything in this folder: `WeatherFactKinds.cs` (the kinds as data, `MetricKind`: each one's id, row name,
name, description, search words, glyph and hours; each one's module and config), `WeatherFactModule.cs` (the family's
module over the SDK's `MetricModule`: the place's line, the view, the JSON context), `WeatherFactConfig.cs`,
`WeatherFactRules.cs` (the facts' order, which have hours, which take a day), `WeatherFactSky.cs` (what a record is made from: the reading, the
hours, the moment, the clock), `WeatherFactCards.cs` (what each fact says: its record), `WeatherFactView.cs` (the single metric's `MetricView`
over the SDK's `SkyFeed`: the reading and the place's hours), `Samples/`, `Preview/` (Debug renders: `--state
sample|nohours|rain|storm|summer|stale|dayahead|polar|noplace|loading|offline|failed`, the same sample reading and place as the reading's), `Localization/Locales/` (its own `WeatherFactsStr`: the fact names
with their translations, and the words of the records). Tests: `Tests/WeatherFactTests.cs`, `Tests/WeatherFactCardsTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-722]** The readings (`WeatherFactKind`, in this order): the temperature, the day's high and low, feels like, humidity, wind,
  precipitation (the last hour's amount while it rains, else today's chance), pressure, UV index, cloud cover, gusts, sunrise, sunset. A reading
  the service did not send is "--" and says so ([S-13902]).
- **[S-22361]** **A record a fact** (`WeatherFactCards.Of`): what each kind says on the one card ([S-21960]), from the reading, the place's hours
  and its days. A time comes from the hours only: a full hour ("3 PM", "noon", "midnight"), from a day away on the weekday; how far a course
  goes is said only where the held hours show it turn ([S-22360]). Without the hours the day speaks ("13° 6° today"). A row does not repeat the
  sentence, but a day's row stays when the sentence says the same words of another day: a week has no hole. The hours are asked by a card with room for a sentence, one answer with every weather card at the place ([S-21971]). Until
  they are here the graph keeps its place ([S-21977]). An answer kept
  over midnight starts with today. Tests `WeatherFactCardsTests.S22361_`.
- **[S-22362]** **Temperature** says how it feels, the sky and the next high or low; **Feels like** the air, the next high or low, the wind, the
  humidity and tomorrow; **Humidity** the dew point (Magnus' formula) and where it goes (from 5 %). Their rows begin with the night's lowest
  (humidity: highest), 6 PM to 8 AM. Tests `WeatherFactCardsTests.S22362_`.
- **[S-22363]** **High and low** says the temperature now and how tomorrow differs (between the highs as written), its rows the days as stretches
  of the week, a chance of rain from 50 % on. Test `WeatherFactCardsTests.S22363_`.
- **[S-22364]** **Wind** says its strength (Beaufort, `FactLevels.Wind`), where it comes from, its gusts, the strongest hour of the next day and
  night (past it the calmest), and within twelve hours when it turns to another of the eight points for two hours or more. No wind comes from
  nowhere. Tests `WeatherFactCardsTests.S22364_`.
- **[S-22365]** **Gusts** say their strongest hour and how they stand to the wind: twice it from 1.8 times, three times from 2.7, else the wind.
  Test `WeatherFactCardsTests.S22365_`.
- **[S-22366]** **Pressure** falls or rises by what changes in three hours (1 hPa as written), says until when and to where, and where it stands as
  tomorrow ends; its graph marks the normal 1013 hPa. The least box says the arrow alone, for which the hours are read in every box; without
  them it is the glyph, never four digits cut to three. Test `WeatherFactCardsTests.S22366_`.
- **[S-22367]** **Precipitation** is named by what it says: "Rain today" with the chance, "Rain, last hour" with the amount while it falls, "Snow"
  where the sky's code is snow. It says from when to when (the first run of wet hours, `WeatherWords.IsWet`), how much, and until when it is dry
  after; "dry" never beside a likely day. Hours that end in the rain do not say when it ends. Its graph is the chance an hour, a bar at the hour
  it is for: the service stamps its end. Tests `WeatherFactCardsTests.S22367_`.
- **[S-22368]** **The UV index** is its number; its word and the highest still to come are the line ("Low, up to 2 at 1 PM"), the five bands its graph ([S-22952]). Test
  `WeatherFactCardsTests.S22368_`.
- **[S-22369]** **What to do about the sun**: nothing under 3, sun cream from 3, shade from 8, until the index as written is under it again; early
  in the day the hour it reaches 3; in the dark when the sun rises. Tests `WeatherFactCardsTests.S22369_`.
- **[S-22370]** **Cloud cover** says until which day the sky stays as it is and what comes then (rain, snow and thunder come from a closed sky);
  "all week" only from seven held days. Test `WeatherFactCardsTests.S22370_`.
- **[S-22371]** **The graphs' scales are fixed** and widen by their step: temperatures 0 to 20 °C (30 to 70 °F), humidity and chance 0 to 100, wind
  and gusts 0 to 60, UV 0 to 8 with the line where moderate begins, pressure 1000 to 1020. Feels like has the air beside it, wind its gusts and
  gusts the wind, dashed. The dot at now is the figure on the card; an old figure is not now's. Tests `WeatherFactCardsTests`.
- **[S-22372]** **Sunrise and Sunset** are the shared card of the sun's moments (`SunCards.Of`, root [S-22441]) over the place's days (`WeatherSun`): the
  service's times on the days it sent, the sky's on every other. They are written by the place's clock, which the service does not name: it is what
  lies between the middle of its two times and the sun's highest there, to the quarter of an hour; where that is the reader's clock now, theirs.
  Open, not proven for a place on another clock: its zone is not known, so its rows weeks and months ahead can be an hour off. Where its hour is
  the PC's now they follow the PC's summer time, else they keep its present hour. The card is written again every minute. A day ahead is
  that day's time, its rows the days after it. Tests `WeatherFactCardsTests.S22372_`.
- **[S-22373]** **A fact's form follows no live value**: every figure, phrase and row keeps the room of its widest values (`WeatherFactHeld`),
  but the days of a week, which stand by the values they have ([S-21966]): the same
  record written again with the widest hour, the widest weekday and "midnight", its numbers at "-88°", "100%", "88.8 mm", "888" ("88" for the UV
  index, "8888" for a pressure), its direction the longest of the eight, its UV word the widest of the five. The days of cloud cover
  and of rain keep the room of the widest sky or amount, so a week stands together or not at all. A name
  that holds a day keeps the room of the widest weekday, from the seventh day on of the widest date. Tests `WeatherFactCardsTests.S22373_`.
- **[S-11105]** *(Retired by [S-13900]: no widget of picked facts.)*
- **[S-11106]** *(Retired by [S-13901]: one row, no pick to size.)*
- **[S-11107]** *(Retired by [S-13903]: no Facts pick on the menu.)*
- **[S-12402]** *(Retired by [S-13901]: one row fills the card.)*
- **[S-13900]** **A widget a fact** (owner, 2026-11-19: "weather facts shows all the weather facts but these should
  actually be separate widgets, all of them, each of those widgets should basically just hold one of the rows that the
  weather facts widget held. the weather widget should be called weather summary or similar. with changes like that the
  amount of "widgets" in the library will explode, because later we will split other widgets into smaller peaces
  too."): each reading of [S-722] is a kind of its own, in the facts' order: `weatherHighLow` "High and low",
  `weatherFeelsLike` "Feels like", `weatherHumidity` "Humidity", `weatherWind` "Wind", `weatherPrecipitation`
  "Precipitation", `weatherPressure` "Pressure", `weatherUv` "UV index", `weatherCloudCover` "Cloud cover",
  `weatherGusts` "Gusts", `weatherSunrise` "Sunrise", `weatherSunset` "Sunset" (the fact's name, in every language
  but "High and low"), each with its own description, search words and glyph (its row's). One project holds them, a
  family ([S-6901]); on the add page they are one family, **Weather facts**, under Weather (`AddFolderId.WeatherFacts`,
  [S-3511]), each at home there alone. The widget of picked facts (`weatherFacts`) is gone: a placed one is dropped on
  load, not converted, with one logged line counting them ([S-6908]). Tests `WeatherFactTests.S13900_`,
  `UnknownWidgetTests.S13900_`.
- **[S-13901]** **What it shows** is its fact's record ([S-22361]) on the single metric's one card ([S-21960]), natural 300 x 60 (the sun's times 300 x 30).
- **[S-13902]** With no reading the figure is "--" and why is its context ([S-21969]); a reading kept through a failed refresh stays and says
  since when ([S-7042], [S-12481]: the place is the reading's to name). Every fact card at one place reads the reading's answer: one request
  ([S-2663]).
- **[S-13903]** Its options are all on the properties menu ([S-3719]): Appearance, **Location** (the weather
  family's search, [S-3722]) and, where the service sends its fact by the hour, **Hours** ([S-21973]); its fact is its kind, never a setting; the temperature unit is
  ⚙'s, followed, no link row ([S-3749]); how often it is asked is the Refresh line every weather widget shares (root [S-20660]). A click on the card opens the forecast for its place, as the reading's
  ([S-2035]; every kind declares it, `MetricOpens.Weather`, [S-14706]), and so do Enter and the card menu's first line, "Open on MSN
  Weather" ([S-14707]); Refresh is on its card menu ([S-730]).

- **[S-14608]** *(Retired 2026-12-23 with the trend setting and the graph styles, [S-21970], [S-21972].)* **Trend** ([S-14603]; owner, 2026-11-20: "you should also have the option to show trendlines as well or
  just the trend with arrows."): feels like, humidity, wind, precipitation, pressure, UV and gusts draw an arrow and the
  graph styles ([S-19400]) over the place's hours (the weather graphs' one hourly answer, asked only while the arrow or a
  graph style reads them): the arrow this hour against the last ("previous hour"), rounded as shown, and the graph the hours
  from the last one on (where it was and where it goes); cloud cover, which the hours do not carry, an arrow from the last two readings the card saw;
  today's high and low and the sun's times none (no Trend line).
- **[S-13905]** **The weather graphs are these metrics' graphs** ([S-14710], [S-14713]): every fact with hours has its
  graph over the place's hours, on the card where its box has the room. **Temperature** (`weatherTemperature`, the temperature now, "14°", first in
  the facts' order) is the temperature graph's metric; a placed temperature, humidity, wind, pressure, UV or rain graph is its fact ([S-14713]).

- **[S-15560]** **A day ahead** (built 2026-11-21 with the composed forecast, kept as the facts' own setting when the forecast
  went back to one widget, 2026-11-22): the facts that mean something for a day ahead take a day from today (`IDayChoice`,
  `Day`, 0 today; the properties menu's **Day** after the place, Today, Tomorrow, In n days up to 13, marked as the shared
  `day` setting): high and low, precipitation, wind, UV, sunrise and sunset; feels like, humidity, pressure, cloud cover and
  gusts are the present's and hold none (a day stored on one is today after repair, as is a day past the forecast's
  fourteen, `WeatherReport.ForecastDays`). On a day ahead a fact reads that day's forecast from the same reply as today's (the
  current request asks for and keeps fourteen days, [S-720]): the high and low, the chance of rain (else the amount), the
  strongest wind, the highest UV, the sun's times; a day past the reply is "--". The day is in its name ("Wind, Friday"), what is said of the
  present and the hours goes, and its rows are the days after it. Tests `WeatherFactCardsTests.S15560_`.
- **[S-15561]** *(Retired 2026-11-21: the sky as a row of words; then the day part `weatherSky`, itself gone 2026-11-22 with
  the composed forecast.)*
- **[S-15562]** *(Retired 2026-11-21: the day as a metric row; then the day part `weatherDay`, itself gone 2026-11-22 with
  the composed forecast.)*

- **[S-13910]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Weather forecast (`weatherDays`), a container of day parts.
- **[S-13911]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its page (place, layout, spacing, start, days, Edit layout).
- **[S-13912]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its day box.
- **[S-13913]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its own view.
- **[S-13914]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Adding and removing parts.
- **[S-13915]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* A new forecast put together already.
- **[S-13916]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its day box and its size are one.
- **[S-13917]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its layout editing and the parts' shelf.
- **[S-13918]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Days, a count that scrolls.
- **[S-13919]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* The day parts (`weatherDay`, `weatherHigh`, `weatherLow`, `weatherSky` with a day).
- **[S-13920]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Temperature range (`weatherRange`).
- **[S-13921]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* A short text's card.
- **[S-13922]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; the weather forecast is one widget again, [S-6163].)* Its days' outlines in edit mode.

Needs a live pass: the cards against the real service, a group of fact cards placed and joined on the desktop.
