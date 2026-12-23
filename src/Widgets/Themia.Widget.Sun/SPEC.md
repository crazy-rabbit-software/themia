# Sun (SKY-SPLIT)

The module `sun` ([S-6911]): the sun's day where the observer is, as a **graphic**: its path across
the sky, or the day as a bar. An atom ([S-11170]..[S-11172]): its times are the `sunTimes` atom, the
old card the ready-made group "Sun"; its id stays `sun`. Its tags are this file's alone; the root
`SPEC.md` holds the host's sections and the pair's shared rules (Sun and moon: the astronomy
[S-160]..[S-169], the two kinds and their shared place [S-3100], [S-3101]; styles [S-6000]).

Owning files: everything in this folder: `SunModule.cs` (descriptor, view factory, menu lines,
JSON context), `SunConfig.cs`, `SunLayout.cs` (its sizes), `SunForms.cs` (what a card holds of it), `SunBar.cs` (the day bar drawn), `SunDayBar.cs` (the day bar's marks),
`SunFace.cs` (the base styles' one item and their sizes), `SunView.cs`, `SunMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/` (Debug renders),
`Localization/Locales/` (its own `SunStr`). Tests: `Tests/SunTests.cs`, `Tests/SunMenuTests.cs`.

- **[S-170]**, **[S-3102]** *(Retired by [S-11110]: no rows and no ladder in the sun; its times are the
  sun times' atom, [S-11115].)*
- **[S-11110]** **What it shows** is the graphic alone, in the style's look, filling its box
  (the card, a plot edge to edge, [S-15812]), with the day's two times in room it leaves free ([S-20778]); a card too small for the
  drawing takes another form ([S-20775]). A picture says what it is; a Header
  widget over it names it ([S-12481]). In a group it runs to a foot a mate joins ([S-12483]).
- **[S-11111]** **Sizes** (`SunLayout.Sizing`): a new one 280 wide, the arc 152 tall (half its content's width), the day bar one dot tall in the
  inset (36); any other box is the card's ([S-20775]). The arc fits its box in every season ([S-11806], root): the horizon near the foot
  (the night's dip under it), the day's curve up to the top ([S-15806]).
- **[S-6045]** The sun's styles ([S-6000]), `SunConfig.Style` (`SunStyle`; and the base styles, [S-19860]): **Arc** (the default: the
  path, [S-167], from the Chart's tokens: where the sun has been the accent at the stroke over its 16 %
  wash, the stretch still to come the Track role at the stroke, the night stretch a Track hairline,
  the horizon a Track hairline, the sun a 12 dot in the accent, tertiary below the horizon) and **Day
  bar** ([S-6046]). The old Times style is the `sunTimes` atom. Debug: `--state sample` pins the sample
  place at the sample moment.
- **[S-6046]** **Day bar** (`SunDayBar`): the local day (the machine's zone, midnight to midnight,
  a 23- or 25-hour day that long) as the Chart's 4 track (`ChartBar`, the Track role), the daylight its
  accent fill between sunrise and sunset, now a 12 dot on it (primary in daylight, tertiary at night),
  the track inset by the dot's half either end so the dot at midnight is not cut. Each mark is its
  instant's share of the day in real time; a sunrise or sunset not on this day fills from or to the
  bar's end; polar day fills the whole bar, polar night none of it. ([S-15812]: the track runs the card's whole
  width, the daylight's wash its whole height.)
- **[S-15806]** *(Its marker's inset retired by [S-15812]: the path now reaches the plot's edges too.)* **The arc is a
  plot edge to edge**: its plot is the card's whole box (`PlotMark`) and the path runs the box's whole width
  (`SunPathPlot.For`: no longer 13 %..87 % for a number strip that went with the times). Tests `SunPathGeometryTests.S15806_`.
- **[S-15807]** *(Retired by [S-15812]: the day bar is a plot, not a bar scaled as one in the inset.)*
- **[S-15812]** **Both styles are a plot, the card edge to edge** (owner, 2026-11-19, asked whether a graph's plot should
  reach the card's edges: "Plot edge to edge": the plot and its fill reach the card's edges; WR-1, WR-3; the centring
  exemptions do not relax graphs: "Lists, graphs and items are not relaxed"). The arc's horizon and path run from the
  card's left edge to its right and from its top (noon) to its foot (the night's lowest), the daylight's wash from the
  sunrise on the left edge; the day bar is the day from the card's left edge to its right: the Chart's 4 track across the
  card's middle, the daylight its accent fill on it over a wash of it from the card's top to its foot, now a 12 dot on
  the track (`SunLayout.DotAt`: its centre a half dot inside the card's sides). The sun's marker on the arc is drawn where
  it stands, so at the card's edge (noon on its top) the card cuts it. Before, the arc's path stood the marker's half (6)
  in from every side and the day bar was a 12 track in the inset, centred: 58 DIP over and under it at 330 × 130.
  Tests `SunTests.S15812_`.
- **[S-15808]** *(Retired by [S-20775]: the least widths and heights its sizing stated went with the ranges.)*
- **[S-20775]** **The sun's forms** (WR-156, WR-157; `SunForms`, data): the next event's time is the one thing; the other time, the day drawn and the AM or PM
  join it and stay, and no time gets smaller as the card grows (root [S-20767]). At the least the sun's glyph; then the glyph with the next event's time beside or under
  it. A plot stands where the figures of both times stand in a row at 9: the **arc** from 48 tall, its times in the sky's top corners where those are free of the path in every
  season, else in a row under it; the **day bar** across the card from 36 tall, its times under it, down the card from half as tall again as wide, its times beside
  it. A flatter card is a strip: sunrise, the daylight as a bar, sunset ([S-20776]); a narrow column the same down the card. No drawing stands without its times but
  on a day that has none, or in a column no time stands in. The AM or PM joins where both times stand whole at 11. A plot stretches with its card. Tests `SunFormsTests.S20775_`.
- **[S-20776]** **The strip and the column**: one drawing across or down, the daylight as a flat bar with the sun on it between its two times, at least 40 of
  it in a strip; the stretch the sun has done is the accent, as the arc's. Held to the language's widest time. Tests `SunFormsTests.S20776_`.
- **[S-20777]** **The marks grow with the card**: the strokes and the sun's dot at their own size in a new card, larger and smaller with the
  axis that grew least, never under two thirds (`SunForms.Marks`). Test `SunFormsTests.S20777_`.
- **[S-20778]** **A plot says its times** (WR-158): sunrise and sunset, secondary, one size a card (`SunForms.Time`), larger with the marks. A new card says them too, in room its drawing
  leaves free, which is drawn as it was: the arc's in its two free top corners, the day bar's under its track outside the daylight (`SunForms.TimesAt`). Tests
  `SunFormsTests.S20778_`.
- **[S-15809]** **A cleared place keeps the face** (WR-10, [S-2848], [S-1881]): the sun with its place cleared runs under
  the card's compact Set up line, its face drawn for the default place. The Debug state `noPlace` draws it so: a render
  whose state draws a config the card would set up while the card's own would not stands it under that line
  (`WidgetCard.SetupForPreview`, `IWidgetPreviewState.DrawnConfig`).
- **[S-15814]** **The Set up is the card's message** ([S-1862], [S-18670]): not set up, the card shows the message in the set-up
  tone in place of the plot, laid in the whole card (owner, 2026-12-10, WR-44). Before 2026-12-10 a compact Set up line stood
  over the plot inside the card's top inset (`IWidgetTopEdge.SetupOver`, `WidgetCard.SetupUnder`: gone).
- **[S-19860]** **The base styles** (the design system's bases, WR-25, WR-59): beside Arc and Day bar the Style picker offers
  **Thin row**, **Row** and **Tile** (`BaseStyles`, their words and glyphs the bases' own; no base line beside it, [S-18686]);
  Arc stays the default and first. Each draws one item on its base (`SunFace`, `ItemFace`), nothing laid out of its own: the
  sun glyph; what comes next, Sunrise or Sunset, its title; that event's time its value (the meridiem its unit); the event after
  it at its time and the length of the daylight of the next event's day its detail ("Sunrise 5:31 AM · 16h 4m daylight"; the
  row's second line, held whole; the thin row's one line and the tile, whose 110 would cut it, carry the title and time alone). Inside the polar
  circles, where nothing rises or sets, the title is "Daylight" and the value the day's length ("24h", "0h"), no detail. Its card
  is its base's (`BaseStyles.Sizing`: the row 60 tall, the thin row 30, the tile 110 × 100), its least holding the widest
  title, detail and time whole (WR-10). It is worked out again on the sun's tick. A base style keeps the card's top inset (the
  plot styles own the top edge). The sun times family's kinds (dawn, sunrise, noon, sunset, dusk, daylight) each show one time;
  this item is what they do not: the next event with the rest beside it, so no new kind of theirs was made. The day bar as the
  row's graph part was left out: an item's graph is a series of values, the day bar a span of the day with a marker.
  Tests `SunTests.S11110_S19860_`, `S19860_`.
- **[S-3107]** Every option is on the properties menu ([S-3719]); there is no settings page: Style and
  Appearance ([S-3723]), nothing under Style; then behind a divider **Location**, the sky's shared
  search ([S-3101]): the place's city (or its coordinates) at the line's end; under the answers Clear
  location ([S-2848]), Latitude and Longitude while there is a place, each a number in its range
  (root [S-20394], [S-171]).

Needs a manual pass: both styles at min, natural and max on the live desktop (showcase views, [S-1810]).
