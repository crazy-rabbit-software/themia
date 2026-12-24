# Air quality (ONLINE-2)

The module `airQuality` ([S-6911]) answers one question: is the air here fine, and does it stay so? Its id stays `airQuality`.
Its tags are this file's alone; the root `SPEC.md` holds the host's sections, the weather group's one card
([S-21180]..[S-21188]) and the shared fact row ([S-21003]), and what the online widgets share (the air reply's wire [S-5102] in the
SDK's `AirQuality.cs`, the air hours [S-14603], the stale rule [S-5160], the offline shelf [S-5161]; the background web sync [S-2663];
the online widgets' message [S-6734]). One reading a widget (UV, a pollutant, a pollen) is the `airFacts` module's.

Owning files, all in this folder: `AirQualityModule.cs` (descriptor, view factory, JSON context, its glyph),
`AirQualityConfig.cs`, `AirQualityMenu.cs`, `AirLayout.cs` (its size); the pure rules (what the hours say is the SDK's, `Widgets/AirOutlook.cs`)
`AirText.cs` (every word), `AirFacts.cs` (the facts and their columns), `AirSheet.cs` (what the card says in each form),
`AirCurve.cs` (the curve and the band marks); `AirQualityView.cs` (reads the reading and the air hours through
`IWidgetHost.Weather`, the SDK's `SkyFeed`, and draws the curve and the marks); `Samples/`, `Preview/` (Debug renders:
`--state sample|poor|verypoor|extreme|steady|nohours|stale|loading|offline|failed`); `Localization/Locales/` (its own `AirQualityStr`). The rules it shares with the air facts are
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
- **[S-5105]** UV: WHO categories (under 3 low, 3–6 moderate, 6–8 high, 8–11 very high, 11+ extreme),
  "Low, 1" on this card.
- **[S-5106]** Pollen (Europe, in season): levels from grains/m³ (low, moderate, high) at trees
  (alder, birch, olive) 1, 10, 100; grass and mugwort 1, 10, 50; ragweed 1, 5, 20; the worst type first
  (`AirQualityRules.Pollen`).
- **[S-5108]** Its options are all on the properties menu ([S-3719]); it has no settings page: Appearance ([S-3723]), the title bar
  ([S-21238]), then behind a divider each Location (the weather family's search, [S-3722]) and Index (Auto / European / US, [S-20384]
  a plain choice), and last the credit of its data (root [S-20393]): the Copernicus service (CAMS) and Open-Meteo.
- **[S-21230]** **What the coming hours say** (`AirOutlook` in the SDK, pure: one rule for every widget that says it; tests `AirOutlookTests` in Core). Fine air (the first two bands) holds until the first hour in a
  worse band, a dip to a better one ends nothing; any other air holds until the first hour in a better one, a worse one ends
  nothing. What follows is brief only where it is over within six, the hours show its end, and nothing worse comes
  straight after it (the card does not say it). With no change in the hours held the card says no more than they do: "through Saturday", the last day whose night
  they reach, "all week" only with seven days of them, the band alone where they end today. The hour
  under way is the reading's, not its forecast's. Without the hours (or with one alone) only the reading speaks: no until, no peak,
  no days, no curve. The hours are the place's air hours ([S-14603]), asked for at the reading's own cadence ([S-5101]).
- **[S-21231]** **A moment is named by its part of the day** (`AirMoment`): later today its hour ("3 PM"); from 17:00, or in the night
  after, "tonight"; then "tomorrow morning", "Friday evening". Morning from 5:00, afternoon from 12:00, evening from 17:00, night from
  22:00. The small hours belong to the night before them. Shorter, a moment is its day alone ("tomorrow", "Friday").
- **[S-21232]** **The sentence** (`AirText`) names the day: "Fair until Friday" under a title bar, "Air is fair until Friday" where none
  names the subject. **Its line, one wording in every form**, says what comes and when: "Moderate on Friday evening"; "Then moderate" where the
  sentence has said the whole moment ("until tonight") or no more fits. Air that stays as it is says how high its index goes ("Up to 30"),
  and nothing where it goes no higher than the reading.
  With no hours the line is the worst pollen, else the UV, and nothing over rows that say it. A sentence too narrow for its end
  ("Air is fair", "Hazardous air": the subject stays) leaves it to the line: with fine air what comes and when, down to "Moderate on Fri" or "Fair, 11 AM", else "Until Fri" (not over an old reading), with bad
  air how long ("Until tonight"). In a card too narrow for one line its end
  stands on two ("Until / Fri", "Through / Sat"), both or neither;
  a taller one adds what comes ("Then / moderate"), then every fact of [S-21234], its name over its value, the days last, each from
  where a panel as high has the row that says it. The band's word is written down to the legible floor before it goes, and its end and what comes with it. Every sentence is a whole translatable pattern. **A band has one name on the card**: three long ones their short
  word (Hazardous on both indexes, Risky, Very bad), the official name in the tooltip alone. The room of a wording is held for the longest
  weekday, part of the day and hour of the language (`AirText.Held`, [S-21182]): the card's form is the same on every day of the week.
- **[S-21233]** The figure's name is "EU index" or "US index", never "EAQI" nor a range; "EU" or "US" under the figure where the line
  beside it needs the room.
- **[S-21234]** **The facts** (`AirFacts`), the most useful first: the worst pollen, the UV, the highest index ahead with its word and its
  time (shorter "Moderate, 46, Fri 7 PM", down to "Moderate": when goes before how bad, for the days' rows say when), the second pollen; then each of four days' worst ("Moderate, up to 46"). Days that all say one thing are not listed, nor a peak its line says. What the answer does not hold is left out and the
  rest move up: outside Europe there is no pollen. A name of two words has one of one word for a narrow row ("Highest", "Grass"), so no
  name is cut. A forecast that names none says "None in the air", last.
- **[S-21235]** In one column the days follow what holds now; in two or three what holds now is the first (its order as above), the days the second; without days what is
  known of now is dealt out side by side. Each column is cut from its foot, so a wider or a taller card holds every fact a smaller
  one does.
- **[S-21236]** **The curve** (`AirCurve`): the index over the coming 88 hours, 64 under 260 wide, from edge to edge, each hour at its
  time. Its scale runs from an eighth of the last fine index to 1.3 times it, higher when the hours go higher. A hairline stands
  where the fine bands end (40, on the US index 100) with the word for what begins there: over it, at the end the curve leaves free, or under
  it where the curve is over it at both; with no room for the word there is no hairline, for a line without a name says nothing. The
  line is quiet over a faint wash, as every forecast course of the group, with one accent dot at now; only over that hairline it is
  Caution, past the fourth band Critical, cut exactly where it crosses. The course begins at the dot. On the axis
  "Now", and each midnight whose day's name has its room, with a tick; a tick without a name is not drawn.
- **[S-21237]** **The band marks** (`AirMarks`): six, 4 high, 2 apart, only the current one lit, in its band's colour. They stand at a
  tile's foot and in one full line under the answer of every row and larger card, before the curve.
- **[S-21238]** **The card** is the weather group's one card ([S-21180]); `AirSheet` fills it: from the number alone at 20 x 20 to the
  sentence, the facts and the curve. What a box says every box that contains it says too: the number
  from the least on, how long the air holds, and what comes after fine air, from the first that has room for it. Its title bar is the lists' and can be hidden. A reading kept
  through a failed refresh stays ([S-21240]); with none, "--" and why ([S-21187]).
- **[S-21239]** **One look**, no Style choice. A saved widget that names the gauge it once had loads as this one, its other settings
  kept, the key dropped and logged like any the build does not know ([S-1050]). A new card is 300 x 160 (`AirLayout`), its title bar's 30 in it.
- **[S-21240]** **An old reading** (kept through a failed refresh) has its index secondary in every box, wherever it stands: alone, beside its
  band, in the narrow card, at a tile's foot, over the marks, in the row that names it. Its warning glyph stands on the card's first line, where the
  frame puts it ([S-21186]): in the title bar with since when, else at that line's end or before its figure; under the words only in a card so narrow
  that no line leaves it room, and not at all beside a bare number, which says it by its colour.

Needs a live pass: the widget against the real service (a place in and outside Europe for the index), offline with a restored shelf.
