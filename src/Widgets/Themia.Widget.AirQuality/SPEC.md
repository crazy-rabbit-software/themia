# Air quality (ONLINE-2)

The module `airQuality` ([S-6911]) answers one question: is the air here fine? Its id stays `airQuality`.
Its tags are this file's alone; the root `SPEC.md` holds the host's sections, the meters' card it stands on
([S-22600]..[S-22613], [S-22950]..[S-22957]), and what the online widgets share (the air reply's wire [S-5102] in the
SDK's `AirQuality.cs`, the stale rule [S-5160], the offline shelf [S-5161]; the background web sync [S-2663];
the online widgets' message [S-6734]). One reading a widget (UV, a pollutant, a pollen) is the `airFacts` module's.

Owning files, all in this folder: `AirQualityModule.cs` (descriptor, view factory, JSON context, its glyph),
`AirQualityConfig.cs`, `AirQualityMenu.cs`, `AirLayout.cs` (its size); `AirIndexFacts.cs` (what the title bar says and the index on its
scale, pure); `AirQualityView.cs` (reads the reading through `IWidgetHost.Weather` and hands it to the card); `Samples/`, `Preview/` (Debug renders:
`--state sample|poor|verypoor|extreme|stale|loading|offline|failed`); `Localization/Locales/` (its own `AirQualityStr`). The rules it shares with the air facts are
the SDK's: `Themia.Sdk/Widgets/AirQualityRules.cs` (bands, tones and roles, UV, pollen, `AirInterests`) and
`AirQualityScale.cs`. Tests: `Tests/`; the wire's own stay Core's (`OnlineWidgetsTests`, `S5102_`).

- **[S-5100]** Air quality at a place. A weather-family config (`AirQualityConfig : WeatherConfig`): the shared place picker
  ([S-2840]); the card never names the place, that is the group's Header widget's to say ([S-12801], [S-9604]); no place is the
  Set up state ([S-1860]).
- **[S-5101]** The sync asks for it under its own interest (`AirInterest`, `AirInterests.For`, which the
  air facts share: one request a place; the weather case never claims it). Cadence: the shared weather
  cadence ([S-3780]) but never faster than hourly (`OnlineCadence.Air`): CAMS values are hourly in
  Europe, three-hourly elsewhere.
- **[S-5103]** The index is a setting: Automatic (default), European (EAQI) or US (AQI). Automatic goes by the **place**, not the
  user's region (the index is about the air there): European inside CAMS Europe's domain, 30°N–72°N and 25°W–45°E, US everywhere
  else. One reply carries both indices.
- **[S-5104]** Bands: European 0–20 Good, –40 Fair, –60 Moderate, –80 Poor, –100 Very poor, above Extremely poor; US 0–50 Good,
  –100 Moderate, –150 Unhealthy for sensitive groups, –200 Unhealthy, –300 Very unhealthy, above Hazardous (a boundary value is in
  the better band). The first two bands are fine (the accent: no success green, [S-6706]), the next two Caution, the last two
  Critical (`AirQualityRules.ArcRole`). The band's word stands wherever its number does, and colour is never the only sign.
- **[S-5105]** UV (the air facts' and the weather facts'): WHO categories (under 3 low, 3–6 moderate, 6–8 high, 8–11 very high, 11+ extreme).
- **[S-5106]** Pollen (Europe, in season): levels from grains/m³ (low, moderate, high) at trees
  (alder, birch, olive) 1, 10, 100; grass and mugwort 1, 10, 50; ragweed 1, 5, 20; the worst type first
  (`AirQualityRules.Pollen`).
- **[S-5108]** Its options are all on the properties menu ([S-3719]); it has no settings page: Appearance ([S-3723]), the title bar
  ([S-22961]), then behind a divider each Location (the weather family's search, [S-3722]) and Index (Auto / European / US, [S-20384]
  a plain choice), and last the credit of its data (root [S-20393]): the Copernicus service (CAMS) and Open-Meteo.
- **[S-21230]** **What the coming hours say** (`AirOutlook` in the SDK, pure: one rule for every widget that says it; tests `AirOutlookTests` in Core). Fine air (the first two bands) holds until the first hour in a
  worse band, a dip to a better one ends nothing; any other air holds until the first hour in a better one, a worse one ends
  nothing. What follows is brief only where it is over within six, the hours show its end, and nothing worse comes
  straight after it (the card does not say it). With no change in the hours held the card says no more than they do: "through Saturday", the last day whose night
  they reach, "all week" only with seven days of them, the band alone where they end today. The hour
  under way is the reading's, not its forecast's. Without the hours (or with one alone) only the reading speaks: no until, no peak,
  no days. It is the air facts' rule (`Themia.Widget.AirFacts`, [S-22403]); this card asks for no hours.
- **[S-21231]** **A moment is named by its part of the day** (`AirMoment`): later today its hour ("3 PM"); from 17:00, or in the night
  after, "tonight"; then "tomorrow morning", "Friday evening". Morning from 5:00, afternoon from 12:00, evening from 17:00, night from
  22:00. The small hours belong to the night before them. Shorter, a moment is its day alone ("tomorrow", "Friday").
- **[S-21232]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21233]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21234]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21235]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21236]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21237]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-21238]** *(Retired 2026-12-25 by [S-22961], the meters' card.)*
- **[S-23391]** **Two styles** (WR-220: "air quality should get a gauge layout as well"; `IMeterStyle`, the system widgets' names): Bar, a new card's, and Gauge, the band up the left, over the top and
  down the right of the card. The same scale, the same point on it ([S-23390]) and the same title bar; a card too low for the band has the bar. Tests `AirQualityTests.S23391_`.
- **[S-21239]** It stands on the meters' card (`MeterFrameView`, [S-22957]). A new card is 300 x 160 (`AirLayout`), its title bar's 30 in it.
- **[S-21240]** *(Retired 2026-12-25 by [S-22600]..[S-22613], the meters' card.)*
- **[S-22961]** **The index among its bands** (WR-200, `AirIndexFacts`): the title bar says the band's short word, quiet, and the index; under it the scale's six
  bands, always in their colours, the one the index is in at full strength, and a point at the index ([S-23390]). The word is the band of the number
  as it is written. Which index it is, and the band's official name, are on hover. Tests `AirQualityTests.S22961_`.

Needs a live pass: the widget against the real service (a place in and outside Europe for the index), offline with a restored shelf.
