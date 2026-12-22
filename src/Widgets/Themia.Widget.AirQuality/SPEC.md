# Air quality (ONLINE-2)

The module `airQuality` ([S-6911]): the air quality **index** at a place and its band. An atom
([S-11170]..[S-11172]): its UV, pollutant and pollen rows are the `airFacts` atom, the old card the
ready-made group "Air quality"; its id stays `airQuality`. Its tags are this file's alone; the root
`SPEC.md` holds the host's sections and what the online widgets share (the air reply's wire [S-5102]
in the SDK's `AirQuality.cs`, the stale rule [S-5160], the offline shelf [S-5161]; the
background web sync [S-2663]; the meters' gauge [S-6302]; the family's blocks [S-6702], [S-6717] and
the online widgets' state row [S-6734]).

Owning files: everything in this folder: `AirQualityModule.cs` (descriptor, view factory, settings
rows, JSON context, its glyph), `AirQualityConfig.cs` (with its styles), `AirQualityView.cs` (it reads
the reading through `IWidgetHost.Weather`, the SDK's `SkyFeed`), `AirLayout.cs` (both styles' sizes),
`AirText.cs` (the band's and the scale's words), `AirQualityMenu.cs`, `Preview/` (Debug renders:
`--state sample|poor|stale|failed`), `Localization/Locales/` (its own `AirQualityStr`). The rules it
shares with the air facts are the SDK's: `Themia.Sdk/Widgets/AirQualityRules.cs` (bands, tones and
roles, UV, pollen, `AirInterests`) and `AirQualityScale.cs`. Tests: `Tests/AirQualityTests.cs`,
`Tests/AirQualityMenuTests.cs`; the wire's own tests stay Core's (`OnlineWidgetsTests`, `S5102_`).

- **[S-5100]** Air quality at a place. A weather-family config (`AirQualityConfig : WeatherConfig`):
  the shared place picker ([S-2840]); the band alone on its line ("Good"): the place is the group's Header
  widget's to name ([S-12801], [S-9604]); no place is the Set up state ([S-1860]).
- **[S-5101]** The sync asks for it under its own interest (`AirInterest`, `AirInterests.For`, which the
  air facts share: one request a place; the weather case never claims it). Cadence: the shared weather
  cadence ([S-3780]) but never faster than hourly (`OnlineCadence.Air`): CAMS values are hourly in
  Europe, three-hourly elsewhere.
- **[S-5103]** The index is a setting: Automatic (default), European (EAQI) or US (AQI). Automatic
  goes by the **place**, not the user's region (the index is about the air there): European inside
  CAMS Europe's domain, 30°N–72°N and 25°W–45°E, US everywhere else. One reply carries both indices.
- **[S-5104]** Bands: European 0–20 Good, –40 Fair, –60 Moderate, –80 Poor, –100 Very poor, above
  Extremely poor; US 0–50 Good, –100 Moderate, –150 Unhealthy for sensitive groups, –200 Unhealthy,
  –300 Very unhealthy, above Hazardous (a boundary value is in the better band). The first two bands
  are good (the index in the primary role, the gauge's arc in the accent: no success green, [S-6706]),
  the next two Caution, the last two Critical (`AirQualityRules.ArcRole`; the index's text by the gauge's rule over those
  bands, `GaugeSegments.TextRole`, [S-19681]); the band is
  always also written out.
- **[S-5105]** UV: WHO categories (under 3 low, 3–6 moderate, 6–8 high, 8–11 very high, 11+ extreme),
  "2.5 · Low" (drawn by the air facts, [S-11135]).
- **[S-5106]** Pollen (Europe, in season): levels from grains/m³ (low, moderate, high) at trees
  (alder, birch, olive) 1, 10, 100; grass and mugwort 1, 10, 50; ragweed 1, 5, 20; the worst type first
  (`AirQualityRules.Pollen`, drawn by the air facts, [S-11135]).
- **[S-5107]** *(Retired by [S-11130]: no readings and no ladder in the index.)*
- **[S-11130]** **What it shows**, the same at every size in its range: in the **Number** style one item of the item base
  ([S-16957], `ItemFace`, `AirLayout.Item`; owner, 2026-12-08, of the single readings: "Same anatomy as the device widgets:
  icon, name + detail line, big value right, bar under icon where there is a share. Fixed sizes, no giant icons"): the leaf,
  "Air quality", the band in words as its line ("Fair", cut with its ellipsis where the card is narrow), the index with its
  scale as the reading at its end ("25" " EAQI") and the index's place on its scale (`AirQualityRules.ScalePosition`) as
  its bar in the band's role (the accent, Caution or Critical; never green, the words carry it too). The bar stands under
  the row for now, its place one constant (`AirLayout.BarAt`). In the **Gauge** style [S-6170]. A reading kept through a
  failed refresh stays and the status's problem glyph says so ([S-7042], [S-12481]); with none, or an answer without this
  index, the face stays in its style: "--", the empty track (the gauge's empty ring) and why as its line
  ([S-12813]; the gauge said it with the Number's readout before). The card opens nothing, so the Number's item stays at
  rest under the pointer (WR-92, [S-16939]).
- **[S-11131]** **Sizes** (`AirLayout.Sizing`): the number one item tall (the item base's one face, `ItemLayout.Face`: 60,
  its bar standing at the item's side, [S-17180]; its number over its scale, [S-17600]), from the least that holds the leaf, the band's start and "500 US AQI" to a relaxed most;
  extra width is room between the texts and the index; it no longer scales as one. The gauge the gauge base's sizing
  ([S-17861]): its ring holding "500 US AQI" at 28 and the kind's name under it, one block centred in the ring, in the
  inset at its natural (220 × 170, whole cells, [S-17840]), scaled as one down to where the name's Caption is 9 with every
  part drawn (170 × 140, [S-17842]: the index, its scale and the name at every size). In a group the block stands against a side a mate joins ([S-12483]).
- **[S-5108]** Its options are all on the properties menu ([S-3719]); it has no settings page:
  Appearance ([S-3723]), then behind a divider each Location (the weather family's search, [S-3722])
  and Index (Auto / European / US, the current one with the dot), [S-20384] a plain choice,
  and last the credit of its data (root [S-20393]): the Copernicus service (CAMS) and Open-Meteo. (Tests `AirQualityMenuTests`.)
- **[S-5109]** Retired (G3, 2026-10-29): the band strip in six status colours is gone.
- **[S-6169]** The air index's styles ([S-6000]), `AirQualityConfig.Style` (`AirQualityStyle`):
  **Number** (the default) and **Gauge**.
- **[S-6170]** **Gauge**: the gauge base ([S-17860], the meters' gauge, [S-6302]; `AirLayout.Gauge`), its arc
  to the index's place on six equal bands (`AirQualityRules.ScalePosition`: the value placed linearly
  inside its band, the open last band as wide as the one before) in the accent, Caution or Critical by
  the band; the index and its scale on 28 (the scale at the index's size, [S-17841]) and the kind's name ("Air quality")
  its one line under it (Caption), one block centred in the ring (the owner's exception to [S-12801], [S-17860]). No
  band's word in the gauge (owner, 2026-12-09, WR-36: "there should not be a second text line like the air quality uses
  for the "Fair" word"): the arc's segments and the value's colour say the band (the value's arc drawn over each band in
  that band's colour, [S-18663], WR-43); without an index "--", the empty track, the name, and why on
  hover. The ring and its band are centred unless the widget is
  aligned elsewhere ([S-6582]; the alignment is the gauge's alone, `AlignApplies`). Its track is the six bands as the
  gauge's segments ([S-18660], `AirLayout.Bands`; owner, 2026-12-09, WR-36: "those segments should for example show the
  air quality segments"): each band its sixth of the arc, where the arc puts its indexes (so the open last band is as
  wide as the one before, as the arc's share has it), in its band's colour (the accent, Caution, Critical), the value
  arc in its band's (the band's own rule, so an index on a boundary keeps the better band's colour, [S-5104]); EAQI and
  the US scale alike, each on its own breakpoints. The base's box inks whole, its ring's
  top included: the face is centred on the ring's box, never on the index with the ring cut by the card's top edge.

Needs a live pass: the widget against the real service (a place in and outside Europe for the index),
offline with a restored shelf.
