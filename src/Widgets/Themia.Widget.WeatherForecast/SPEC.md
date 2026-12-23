# Weather forecast (WEATHER)

The module `weatherForecast` ([S-6911]): the next few days at a place, from open-meteo. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections and what both weather widgets share
(Weather: current conditions and forecast: the request [S-720], the day labels [S-721], the stored answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2848],
the glyphs [S-733]; the background web sync [S-2663]; the family's blocks [S-6700]..[S-6734]).

Owning files: everything in this folder: `WeatherForecastModule.cs` (descriptor, view factory,
settings rows, JSON context, its glyph), `WeatherForecastConfig.cs` (with its styles),
`WeatherForecastView.cs` and its `.Layouts.cs`, `.Curve.cs` parts (the forecast through `IWidgetHost.Weather`, its days on
the item base's `ItemList`, the curve on the Chart block, the message base ([S-18670])), `ForecastItems.cs` (a day as the item base's
item in each style, its parts, its measures), `WeatherForecastLayout.cs` (each style's sizes), `ForecastDays.cs` (the days
with nothing read, the problem glyph's lines), `ForecastCurve.cs`,
`WeatherForecastMenu.cs` (its properties-menu lines: the weather family's `WeatherPlaceRows.LocationLine`,
precipitation and days), `Preview/` (Debug renders: `--state sample`, the SDK's `WeatherSample`), `Localization/Locales/`
(its own `WeatherForecastStr`, 30 languages, its style names included). Tests: `Tests/` (run by
`tests/Themia.Modules.Tests`).

- **[S-724]** The forecast's look is its style ([S-6163]): a kind of list (Table, the default; Horizontal list; Grid;
  List) or the temperature curve. Without a forecast the style keeps its days from today, "--" and the unknown
  sky, why as their tooltip ([S-12813], `ForecastDefaults.Unread`).
- **[S-725]** Table (what Rows was, owner 2026-11-23: "the current weather forecast row view will be the new table view"): a
  row a day, its parts in the item base's aligned columns ([S-16945], [S-16956]): the day's sky glyph as its 16 lead, the
  day ("Today" in BodyStrong, never the accent), the range bar (the day's low to its high on the scale of the days laid,
  what the row leaves and never under 32 % of the row, at most 140) and "low high" at its end; the sky in words with its
  chance and amount ("Light rain · 80% · 4.2 mm", the precipitation on) is the **Conditions** part, a column of its own
  where shown (what was the second line, [S-11147]). The parts and their order are the page's ([S-16950]); column titles
  are off by default.
- **[S-726]** Horizontal list (`rowList`, the Row list until [S-20020]; what Columns was): the days side by side in columns of 60 from the card's left edge, from its top
  edge to its foot ([S-16942]): the day, the sky's 32 glyph, the high, the range standing up in the room the parts leave,
  the low and, with the precipitation on, its amount at the foot, a line kept blank on a dry day so the columns line up.
- **[S-727]** Today is its day's name in BodyStrong (rows, columns, the curve, the grid): no accent,
  no fill under it (the accent is for a selection, and today is not one, [S-6706]). Precipitation is
  text in the secondary role, never the accent: the amount ("0.3"), blank on a dry day.
- **[S-6163]** The forecast's styles, `WeatherForecastConfig.Style` (`ForecastStyle`): **Table** ([S-725], the default),
  **Horizontal list** ([S-726]), **Temperature curve** ([S-6164]), **Grid** ([S-6171]) and **List** (the item base's rows in
  their density, [S-20020]). A stored `rows`, `columns` or `columnList` is no style any more and loads as the default.
- **[S-6164]** **Temperature curve** (`ForecastCurve`): the days as columns, each with its day and the
  sky's 16 glyph under it; under them one chart across the columns (the Chart block's series, [S-6717]):
  each day's high a point on its column's middle with its figure (Caption, primary) over it, joined by
  the accent line with its wash, smooth and monotone between two days (Fritsch–Carlson, drawn as twelve
  straight steps a day, so its top is a day's high, never a bump the forecast did not say); the lows the
  series' second line (tertiary) on the same scale, their figures (Caption, secondary) under their
  points; the precipitation's amount under each column (if shown). The chart's band takes the height
  the other parts leave. The scale is the coldest low to the warmest high; one temperature all week is a
  flat line in the middle. A day without a value breaks the line. Time runs left to right in every
  language.
- **[S-6171]** **Grid**: the days as the item base's cards of 80 × 100 ([S-16944]): the day, the sky's 32 glyph, the high
  beside the low (no other fact), centred, the whole columns the width holds, the lines down, each whole.
- **[S-6172]** *(Retired 2026-10-29, group G3: the temperature now is the current conditions' fact, not
  the forecast's ([S-666]); the curve's now mark and the dot on today's range bar are gone, and the
  forecast no longer reads the current-conditions reading.)*
- **[S-19016]** **The forecast:** `ForecastDetail.Precipitation` (shown on a new card): the chance and amount after the sky in
  words, the row list's foot (its note), the curve's line under each column; the grid's cells draw none, so the grid
  does not offer it. It is no one slot in every style, so it is a detail, not the note's part. (SPEC PARTS, [S-19010], [S-19011].)
- **[S-6173]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page: Appearance ([S-3723]), then behind a divider each Location (the weather family's search, [S-3722], as the
  current conditions', [S-6174]); the Layout tab is a list's ([S-20021]), its precipitation a detail in the
  Details card there (`ForecastDetail`, [S-19016]); how many days is the card's ([S-14410]: no Days line); the temperature unit is ⚙'s, followed, no link row ([S-3590], [S-3749]); how often it is asked is the Refresh line every weather widget shares (root [S-20660]). (Tests `WeatherForecastMenuTests`.)
- **[S-2036]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], `WeatherForecastModule.Opens`); nothing
  while it has no place (it shows Set up then).

- **[S-11145]** **An atom** ([S-11170]): its **Days** (1..14, a new one 5; `WeatherForecastConfig.Days`,
  also what it asks for) decide what it shows in every style, and they are the card's (owner, 2026-11-20: "Anything
  that's just 'how many of the same item' (days, hours, weeks, processes) follows the card's size", [S-14410]): no
  menu line sets them and none is stored ([S-14502]): the card shows every day it reaches at their one size, the last
  cut ([S-14810]); the curve's days share the width, none cut ([S-20742]). Nothing else sheds or appears with the box (a bar or
  the chart longer, a column or cell wider). Days and lines out of range are repaired.
- **[S-11146]** **Sizes** (`WeatherForecastLayout.Sizing`): the item base's in its arrangement ([S-16954]) with the days'
  measures (`ForecastItems.Cells`): the table a row of 30 a day under no titles (a new one 320 × 150), the row list a column
  of 60 a day at one height (190 with the rain, 170 without: its 184 and 164 in whole cells; a new one five, 300 wide), the grid cells of 80 × 100 (a new
  one 3 × 2), the list the base's in its density; the curve a 60 column a day in a new card, the chart
  104 under the days' parts (other sizes: [S-20742]). Every style takes every grid cell; a resize stores no days ([S-14502]).
  Tests `ForecastItemsTests.S16974_S11146_`, `ForecastCurveTests.S11146_S14410_`.
- **[S-11147]** *(Retired by [S-16974]: the table's second line is its **Conditions** part, shown or not and ordered in the
  page's parts; a stored `lines` is dropped at load.)*
- **[S-12403]** **The days fill the content** ([S-12400]): in the table each range bar takes what the widest day and the widest
  value leave, the same length on every row, never under its share ([S-16956]); the row list's standing bars take the
  height the other parts leave; the curve the chart the width and the height left; the grid's cells their one size.
- **[S-14815]** **Every style's days stand from the card's edges** (owner, 2026-11-21; docs/WIDGET-RULES.md WR-2, WR-3, WR-4): a
  day is the item base's item, its box from the card's edges with its padding inside it, touching or, Transparent, a block apart
  ([S-16954]); the grid's columns the whole ones the width holds, the room past them empty at the right edge ([S-16438]);
  the curve's columns from the card's top edge to its foot, sharing its width ([S-20742]). Every edge on a whole device pixel.
- **[S-16439]** **The curve's plot is edge to edge** (owner, 2026-11-19: "Plot edge to edge", the plot and its fill reach
  the card's edges, the labels stand inside it, over the plot): the highs' and the lows' lines are held out from the first
  day's point to the card's left edge and from the last day's to its right edge, the days' columns' end or the card's where
  it is wider than its days (`ForecastCurve.Edged`; a gap in the days stays a gap; one day alone a line across), and the
  chart's box runs from its band's top to the card's foot, its wash under the highs down to the foot, the rain's figures
  standing over it. Before, the fill stood 30 DIP in from each side, its foot 32 over the card's with the rain under it,
  and one day drew no plot. Test `ForecastCurveTests.S16439_`.
- **[S-16440]** **No forecast goes by the one rule** ([S-18672]): a forecast kept through a failed refresh stays with the
  corner glyph (WR-54); with none, the lists (rows, thin rows, grid, Row list) show the message (a failed load the problem
  tone with Retry, loading quiet); the curve, a graph, keeps its face with "--" while loading or offline and is the message on
  a real error alone (WR-53: "Keep face with "--""). Its least holds the message ([S-18674]: the curve, the grid and the Row
  list 104 wide, were 60, 80 and 60).
- **[S-16441]** **The rows are the same in every state**: a day row is only drawn with a day to show; a stale forecast's
  glyph is the kit's status in the card's corner (WR-54), never in a row's lead.
- **[S-16590]** **The temperature bars line up** (owner, 2026-11-23: "for the weather forecast widget the temperature bars
  should be aligned to each other"): the table's columns are every row's ([S-16956]): the values in tabular figures, their
  column the widest value's, the bar before it, the lead one width whatever sky it holds; the row
  list's standing bars share their top and foot (each part above and under them one line on every column). Test
  `ItemBaseTests.S16956_`.
- **[S-16591]** **The days past the card are scrolled to** (owner, 2026-11-23: "the weather forecast lists are not scrollable
  although they should be"): in every style but the curve every fetched day (all 14) is laid at its one size and scrolled to
  by whole days, the item base's scroll ([S-16955], `ItemScroll`): the wheel and the touchpad a day (or a grid's line) a
  notch, the keys a day, a page, the first or the last; the last turn stands the last day at the far edge; the rows fade
  at the foot while more are below. The bars scale against every day laid, so a scroll never redraws them. The curve is
  the week's one chart and does not scroll. Tests `ItemScrollTests`.

- **[S-16974]** **The forecast on the item base** (owner, 2026-11-23: "the weather should be integrated into the same component
  too ... weather should not loose any features"): a day is an item (`ForecastItems.Item`) in every style but the curve:
  its sky the lead (in every state: a stale forecast's glyph is the kit's status at the top end, [S-16441]), the day the title (today strong), the range bar ([S-16949]: its empty track without figures, [S-16440]), and in
  the table and the lists the conditions under it and "low high" at its end, in the row list the high over the standing bar,
  the low under it and the rain at its foot, in the grid the high beside the low. Its page: [S-20021] (a day's parts are Sky,
  Day, Conditions, Range, Low and high in order: the table's columns). A click on the card opens the forecast's page ([S-2036]); a day publishes
  and lights its day on the view ([S-11924]). Tests `ForecastItemsTests`.
- **[S-18780]** **The lists' days are the row bases at their own heights** (docs/WIDGET-RULES.md WR-19, WR-21): in the List a
  day is the row of its density ([S-20020]: Regular 60, Dense 40, Compact one line, 30), as every list of those densities; the
  range bar is the row base's bar part under the day's "low high" at its end, the figures centred over it, every day's
  end one width so the bars stand at one place (`ForecastItems.Shape`: the bar at the value, even ends, as the drives' and
  the batteries' rows). A new List is 300 x 300, a Compact one 300 x 150. Before, the bar lay under the row and made
  the rows 80 and 40 (natural 300 x 400). The table, the row list's day columns, the grid's 80 x 100 cell and the curve
  keep their shapes. Tests `ForecastItemsTests.S18780_`.
- **[S-18781]** **A figure clears its line over its whole width** (WR-20: "Nothing is drawn over text"): the curve's high
  figure stands half the stroke over the highest point of the highs' line under the figure's box, a low's half the stroke
  under the lowest point of the lows' line under it (`ForecastCurve.FigureTop`, `Reach`), not over the line's height at the
  day's point: on a steep stretch the line ran into the figures' feet ("12°", "14°" at 600 x 384). Tests
  `ForecastCurveTests.S18781_`.
- **[S-18782]** **The default reading shows whole** (WR-10): a day with neither figure read says "--" at its end in the table
  and the lists (`ForecastItems.LowHigh`), never "-- --", which its column cut to "--…" at every size. A day with one figure
  keeps both places ("-- 13°"). Tests `ForecastItemsTests.S16440_S16441_S18782_`.
- **[S-20020]** **Its styles are kinds of list** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the other list
  widgets as well."; root [S-19925]): Table, Horizontal list, Grid and List are the days in one kind of list each
  (`IListLayout.ListKind`), the temperature curve is no list (none). They are picked from the dropdown "List type" (root
  [S-19926]). The Column list was the List's Compact density under a name of its own, so it is no style any more: how compact
  a List is is its **Density** (WR-114; `WeatherForecastConfig.Density`, Regular on a new one, drawn as before; Compact what
  the Column list drew; Dense new). The Horizontal list keeps the day's column (WR-49 "Keep it") and the Grid the day's
  80 × 100 cell: a day is no icon with a name, so neither stands desktop icon cells nor offers an item style or size
  (`BaseCells`). Tests `ForecastItemsTests.S20020_`, `ListDensityKindsTests`.
- **[S-20021]** **Its Layout tab is every list's** (root [S-19927]): under List type a List's Density and Each item shows; a
  Horizontal list's and a Grid's Each item shows; a Table's Columns and Column titles; the curve none of these; then the
  Details card ([S-19016], none in the grid). The Content tab holds the place. Tests
  `WeatherForecastMenuTests.S20021_`.
- **[S-20063]** **The Temperature curve when Transparent**: its plot keeps the card's whole width, both ends of its lines on the
  card's edges as on a card, and only its top moves out (`IWidgetInset`). Before, the widget took the days' side padding back
  from the plot too and cut its right end off.

Needs a live pass: the widget against the real service (1 and 14 days), offline with a restored shelf.
- View links: a day publishes and lights the day under the pointer and marks the day selected on the view ([S-11924], [S-11927]).
- **[S-20416]** The forecast has the head (root [S-18800], [S-20290]; owner, 2026-12-22: "forecast should also get the same header") in
  every style, without a search, "Forecast" its title until renamed; its band is counted in every size, the days keep theirs (a
  wrapped grid's cells fixed, the gap at the right). Rolled up, its overview is the skies of the next days, today first, as many as a new
  card shows (`ForecastItems.Overview`), nothing without a forecast. Tests `ForecastItemsTests.S20416_`.
- **[S-20417]** The curve under the head: its days' names keep the inset over them on a card, its plot still runs to the card's three other
  edges (to the head's line with the head at the foot). Transparent, the head stands edge to edge as the plot does, and
  the room over the days' names is taken back only where no head stands over them.
- **[S-20742]** **The curve at every size** (WR-157; `ForecastCurve.Plan`, `ForecastCurveForm`): a curve is a chart, so its days share the
  card's width from edge to edge, one a 60 column (14 at most, two from 96 wide), none cut and no plot past the last. By its
  height it is the days, their skies, highs, lows and rain; without the rain; without the lows; without the skies; its
  lines never less than 22 between the warmest and the coldest. A smaller box is today
  alone as a lone row ([S-20604]): its sky, its name, the sky in words, the high with the low beside it, at the least the high's
  figure. Its natural (five days, 300 x 196 and its head) is unchanged. Tests `ForecastCurveTests.S20742_`.
- **[S-20799]** **Its headline** (root [S-20793]) is today's high under its sky, in every style but the curve, which has its own small forms;
  the curve asks for 96 by 84 under a head (root [S-20791]) and has the whole card below that. Its grid's, columns' and table's days
  stand whole (root [S-20795]).
- **[S-20748]** **The days before the title bar, and a column of days** (`ForecastCurve.Room`, `ForecastCurveForm.Column`): the title bar gives
  way (root [S-20791]) where what is left under it is no curve, so 300 x 100 shows five days as 240 x 120 shows four. A card too narrow for two days beside each other stacks them, each its name over its high, as
  many as its height holds at 40 (a gap between two, three at least), sharing it. Today alone gives up its low before its high loses the degree
  sign. In a tall card the lines rise no higher than the card is wide, the wash running on to its foot. Tests `ForecastCurveTests.S20748_`.
