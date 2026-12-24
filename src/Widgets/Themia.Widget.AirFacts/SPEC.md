# Air facts (AIR-FACTS)

The family project `Themia.Widget.AirFacts` ([S-6901], `[assembly: ThemiaWidgetFamily]`): UV, the pollutants and pollen at a place, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root `SPEC.md` and the air index's `SPEC.md` hold what they share (the reply [S-5102], the interest [S-5101], UV and pollen [S-5105], [S-5106], the stale rule [S-5160]).

Owning files: everything in this folder: `AirKinds.cs`, `AirMetric.cs` (module, config base and view over the air answer and
the air hours, the JSON context), `AirUv.cs` (the UV's module, config and view over the weather's answers) and `AirUvRecord.cs` (what it says), `AirRecord.cs` (what each kind says, a pure record), `AirWords.cs` (its phrases), `AirAhead.cs` (what the coming
hours say), `AirFactRules.cs` (which number of the answer a kind shows), `Samples/` (the index's sample day, its air hours the air graph's),
`Preview/` (`--state sample|poor|worst|clean|overseas|nohours|stale|loading|offline|failed`; the UV has `summer` and no `overseas`), `Localization/Locales/` (its own `AirFactsStr`).
Tests: `Tests/AirMetricTests.cs`, `Tests/AirRecordTests.cs`, `Tests/AirUvTests.cs`.

- **[S-11135]** The readings: the air quality index, the UV index, PM2.5, PM10 and ozone (µg/m³: a whole number from 10, one decimal under it), the
  worst pollen in the air ([S-5106]), then each pollen alone (alder, birch, grass, mugwort, olive, ragweed). Each reads the same air answer as the
  index at the same place (`AirInterests`, [S-5101]), but the UV, which reads the weather's ([S-22407]).
- **[S-22401]** **Each kind is one record** (`AirRecord`), pure: the answers, the clock and the scale in, the card's record ([S-21961]) out. The
  index, the UV, the pollutants and all pollen are live (300 x 60), a single pollen a moment (300 x 30).
- **[S-22402]** **A step says its word and its number** ("Fair 25", "Low 1", "Moderate 12/m³"), its segments ([S-22400]) under it; past a level the
  figure and the segment take the colour together. A box too narrow for both keeps the number large and says the word under it, so no larger box
  loses what a smaller one says. The least box says a pollutant's number as the larger ones do (7.7, never 8); under its name, where the unit has
  no room beside the number, the unit stands on the line under it. The index without its hours draws its bands where its course would be.
- **[S-22403]** The index's first context is how long its band holds and what follows, by the air card's own rule ([S-21230], `AirOutlook`)
  and in its words: "until Friday evening", "then moderate"; with no change "through Saturday" as far as the hours reach, "all week" only over seven
  days of them. Its name says that it is the air's in every box with a name, and which scale the number is on where there is room: "Air quality,
  EU index", "EU air", "Air". Never "EU index" alone, which says neither.
- **[S-22404]** **What comes** (`AirAhead`, over the SDK's `HourCourse`): a pollutant's note is its highest hour ahead ("19 on Friday", "75 at
  1 PM"), else how low it goes; where that is the last hour held it says "rising" or "falling" and no value ([S-22360]); none where it stays the same as written. Rows: the index's highest hour ("46 on Friday, 7 PM", the air card's
  words), then each of the next three days' highest; a pollutant's rest of today first, never the hour the note already names. Steady air, every coming day written as now, has none of them. The graph is the
  hours ahead from the reading on, on a scale fixed by kind and widened in whole steps; a hairline stands where the third band begins (over it the
  line is in caution) or at the guide. The hours are asked for by a box that has a context ([S-21971]), once a place, the air card's own answer.
- **[S-22405]** **A pollutant is held against the WHO's guide** ([S-21968]: PM2.5 15, PM10 45, ozone 100 µg/m³) **over the guide's own time**: the
  mean of the next 24 hours, for ozone the highest mean of 8 hours in a row within them, three quarters of the hours there. It is a comparison and
  has no colour. Over it, the note says from which day it is under it again. With too few hours the card names the guide and judges nothing.
- **[S-22406]** Every number, hour and day is the app's formatter's; each phrase is a whole translatable pattern (`AirWords`). A full hour is said
  as the weather says it: "7 PM", "noon", "midnight".
- **[S-22407]** **The UV is the weather family's fact** (`weatherUv`, that module's S-22369): the weather's reading, hours and days at the place, one answer
  with every weather card there, said in the same words and drawn alike in every box. One widget project never references another, so its record
  (`AirUvRecord`) is its own; `AirUvTests` lays both cards out in every box and is red where one of them changes alone.
- **[S-22408]** **A pollen** has the scale None, Low, Moderate, High, where its next level begins ("moderate from 10", "high from 50") and the worst
  other one; all pollen names the worst and the next. Under one grain is None and says its number like every step ("None 0/m³"), its segment grey.
  Every edge is read off the one rule ([S-5106]).
- **[S-22411]** **A thing has one name and is said once.** A band of the index is called the same in every box and row, by the table's short word where it
  has two ("Risky", never "Unhealthy for sensitive groups" in one box and "Risky" in the next). No pollen in the air is "None" and no sentence that
  says it again. A pollen inside a sentence is written as one ("only grass", "Birch, then grass"; German keeps its capital).
- **[S-22410]** **Each live figure and dated phrase holds the room of its widest value** ([S-21976]): three digits, every step's word, the widest
  weekday of the language. A card's parts never come or go with the day or with a digit.
- **[S-22409]** **No reading**: "--" and why: loading, offline, "Europe only" for a pollen the service does not forecast, "No value for this place".
- **[S-11136]** *(Retired by [S-14680]: one row, no pick to size.)*
- **[S-11137]** *(Retired by [S-14680]: no Facts pick on the menu.)*
- **[S-14680]** **A widget a reading** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."; and: "split the air facts into individual widgets too."): `airUv` "UV level", `airPm25` "PM2.5", `airPollen` "Pollen", `airPm10` "PM10", `airOzone` "Ozone", `airAlder` "Alder pollen", `airBirch` "Birch pollen", `airGrass` "Grass pollen", `airMugwort` "Mugwort pollen", `airOlive` "Olive pollen", `airRagweed` "Ragweed pollen",
  the family **Air facts** under Weather (`AddFolderId.AirFacts`). A reading kept through a failed refresh stays and the
  card says since when ([S-21969]); with none "--" and why ([S-22409]); the place is in the tooltip. Its options: Appearance, Location (the weather family's search, [S-3722]); Refresh on its card menu. A click on the card, Enter and the card menu's first line ("Open on MSN Weather") open the forecast for its place, as
  the air graph's ([S-14706], [S-14707], `MetricOpens.Weather`). The graphs of the index, the pollutants and the UV take the hours their
  Hours setting says ([S-21973]).
- **[S-14685]** **The air graph is these metrics' graphs** ([S-14710], [S-14713]): PM2.5, PM10, ozone and the **air quality
  index** (`airIndex`, "Fair 25", the index on the place's scale, European in Europe, else the US index, [S-5103], first in
  the family's order) draw their graph over the place's air hours (one, two or four days, four by default, [S-21973]). A placed air graph is the metric of the measure it drew, the index (and NO₂, which has no metric) the index's.

Needs a live pass: the cards against the real service (a place in and outside Europe).
