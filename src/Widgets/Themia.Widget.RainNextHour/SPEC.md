# Rain next hour (ONLINE-2)

The module `rainNextHour` ([S-6911]): rain in the next two hours at a place. Its tags are this file's
alone; the root `SPEC.md` holds the host's sections and what the online widgets share (Air quality, rain
and exchange rates: the nowcast's wire and rules [S-5122]..[S-5124] in the SDK's `RainNowcast.cs`, the
stale rule [S-5160], the offline shelf [S-5161]; the background web sync [S-2663]).

Owning files: everything in this folder: `RainNextHourModule.cs` (its kind as a single metric's data, `RainKind`; the module
over the SDK's `MetricModule`; the JSON context), `RainNextHourConfig.cs`, `RainNextHourView.cs` (over the SDK's `MetricView`; it
reads the nowcast through `IWidgetHost.Weather`), `RainText.cs` (its words, its value and its quarters), `RainNextHourMenu.cs`
(its properties menu: the weather family's `WeatherPlaceRows.LocationLine` and the source line), `Preview/` (Debug renders:
`--state sample|now|dry|stale|failed`, and the metric's `arrow|line`), `Localization/Locales/` (its own `RainNextHourStr`, 40
languages). Tests: `Tests/RainNextHourTests.cs`, `Tests/RainNextHourMenuTests.cs`, `Tests/RainNextHourOpenTests.cs` (run by
`tests/Themia.Modules.Tests`); the nowcast's own tests stay Core's (`OnlineWidgetsTests`, `S5122_`..`S5124_`).

- **[S-5120]** Rain in the next two hours at a place, a weather-family config like [S-5100], no
  setting beyond the place, the location name and what every single metric with a series sets (its style, trend and chart
  look, [S-19400], [S-14603], [S-14703]).
- **[S-5121]** `RainInterest`; the weather cadence ([S-3780]). The sentence is re-read from the held
  nowcast every minute, so "in 30 min" counts down between fetches.
- **[S-19850]** **A single metric** (the design system, WR-22, WR-25, WR-89; root [S-19400]..[S-19403]): the widget maps the
  nowcast to the metric's record and lays nothing out (`RainKind.Kind`, a `MetricKind` with a series; `RainNextHourModule` a
  `MetricModule`, `RainNextHourView` a `MetricView`). Its styles are every metric's with a series: **Graph below** (the default
  and its picker's first, [S-19841]: it was a chart widget), Thin row, Row, Tile, Graph behind; no gauge (an amount has no
  stated range). Its sizing is the base's (`MetricRules.SizingOf`: a new card the row item over a plot of 60, 300 × 120; it
  was 300 × 148 of its own). Its graph is the one graph's (`MetricGraph.Minutes`): a column a quarter hour over the two hours,
  the bars by default (Area and Line on the page), each its share of heavy rain (`RainRules.BarShare`, [S-5125]), a dry quarter its rest ([S-19843]); its one span is the window, no span line. The arrow trend compares the total
  with the reading before, as every metric's ([S-14603]). The old layout of its own (`RainLayout`: the sentence on a Title
  line over its Body caption over the columns, the window's ends "Now" and the time two hours on under them) is gone; an
  item's graph writes no words, so the ends are not drawn ([S-17601]). Tests `RainNextHourTests.S19850_`.
- **[S-19851]** **Its words on the item** (`RainText`): the sentence its title ("Rain in 15 min", "Rain stops in 30 min",
  "Rain for the next 2 hours", "No rain in the next 2 hours"), the heaviest rain in the window and the hour's chance its detail
  (the subtitle, [S-19844]: "Light rain · 75% chance", a dry hour's chance alone, nothing when there is none), the window's
  total its value ("2.6 mm", a dry window "0 mm"). A window too short to speak for the hour has no value: its title the kind's
  name, "--" and its sentence ("No forecast for the next hour") as why. Without a nowcast the face stays (WR-48, WR-53):
  "--", why ("Loading…", "Offline") its subtitle, every quarter at its rest; a real error with nothing held is the message base
  with Retry (WR-44, [S-18673]); a place cleared the card's set-up message ([S-1862]); a nowcast kept through a failed refresh
  stays, the status's problem glyph saying so ([S-7042]). **The tile** ([S-19846]) draws the sentence's short form as its title,
  on its two title lines uncut ("Rain in 15 min", "Stops in 30 min", "Rain for 2 hours", "Dry for 2 hours";
  `RainText.TileHeadline`; root [S-20749]: a narrow card of any style too), no detail, the total its value; an outdated window keeps the kind's name there. Tests
  `RainNextHourTests.S19851_`.
- **[S-5125]** **A quarter's value is its share of heavy rain** (`RainRules.BarShare`: 7.6 mm/h is 1, a wet quarter never under 8 %,
  a dry one nothing, drawn as its rest, [S-19843]); the plot's top is the window's highest, at least a quarter of it (root [S-20745]). Test `OnlineWidgetsTests.S5125_`.
- **[S-5126]** *(Retired 2026-12-16 by [S-19850]: no layout of its own.)* The plot was the card's whole box, the sentence on
  one Title line at the inset over it, the caption under it, the time line at the card's foot.
- **[S-16435]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens the forecast on a click
  ([S-2037]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed (the metric's one
  item, [S-14705]), never in edit mode or while it has no place.
- **[S-16436]** *(Retired 2026-12-16 by [S-19850]: a dry quarter is the metric graph's rest, [S-19843].)* **Every quarter shows, a dry one too** (owner, 2026-11-19: "even if there is no rain in the
  next two hours ... it should show the default values in the graph"): a dry quarter is its rest, the least column in the
  Track role (`ChartModel.Rests`, `RainLayout.Chart`), never a gap or a bare hairline. From 2026-11-19 to 2026-12-12 each
  quarter stood in a track from under the sentence to the card's foot, the ends written over the tracks' feet on a scrim;
  the tracks went with [S-19110] (owner, 2026-12-12: "the screentime graph or rain graph should have the same look as the
  other bar charts"). Test `RainNextHourTests.S16436_`.
- **[S-16437]** *(Retired 2026-12-16 by [S-19850]: one face in every state is the metric's, [S-19851].)* **One face in every state, the sentence on the inset** (WR-1, WR-10): the sentence's capitals stand on the
  card's inset (`RainLayout.SentenceTop`: the inset less the room over the Title line's capitals; they stood 19.3 down); a
  dry window's sentence ("No rain in the next 2 hours") is the Title line and the hour's chance its caption, as a wet
  one's; with no nowcast the sentence is "--", unavailable, and why ("Can't reach the service") the caption, the quarters
  at rest under them. Test `RainNextHourTests.S16437_`.
- **[S-16450]** **The columns spread edge to edge** (owner, 2026-11-19: "Plot edge to edge"; the re-audit of 2026-11-23: at
  900 × 300 the first column stood 48 DIP in from the left, 96 DIP between them): the first column's left side on the
  plot's left edge, the last's right side on its right, the middles alike apart, each the one bar look's width
  (`ChartPlot.BarX`, `BarWidth`). Test `ChartPlotTests.S16450_`.
- **[S-16451]** *(Retired 2026-12-16 by [S-19850]: the base's sizing, no words scaled of its own.)* **A short card scales the words down** (WR-14, owner 2026-11-19: "for the widgets that can scale there
  should basically be no lower limit except for one that makes sense so you can still see the widget"): the sentence and
  its caption are drawn smaller as one where the card does not hold them over the plot's least (the ends' line and 8 of the
  columns, `RainLayout.PlotLeast`), down to the caption's 9 (`RainLayout.TextScale`, `OverAt`, their capitals on the inset);
  the card's least is the words at that scale over the plot's least (87 tall, 160 wide; it was 220 × 148, every desk size
  forced to 148). Test `RainNextHourTests.S16451_`.
- **[S-11140]** *(Retired 2026-12-16 by [S-19850]: its sizing is the base's.)* **An atom** ([S-11170]): the sentence, its caption and the bars, the same at every size
  in its range (no ladder, no part that comes or goes with the box). **Sizes** (`RainLayout.Sizing`):
  one height (148), 220..420 wide, a new one 300: the bars get wider. It follows the
  sync through the SDK's `SkyFeed` ([S-11171]).
- **[S-5127]** Every option is on the properties menu ([S-3719], user request 2026-10-19); there is
  no settings page: Appearance ([S-3723]), then behind a divider **Location** (the weather family's search, [S-2840],
  [S-3722]), and last the source's credit (root [S-20393]). How often the weather is asked is
  its Refresh line, one value for every weather widget (root [S-20660]).
- **[S-2037]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], the kind's `MetricOpens.Weather`); nothing
  while it has no place (it shows Set up then).

- **[S-14940]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Rain next hour is one widget again, [S-5126].)* A widget a part, the family Rain under Weather.
- **[S-14941]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Rain next hour is one widget again, [S-5126].)* The graph, the old card less its sentence and caption.
- **[S-14942]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Rain next hour is one widget again, [S-5126].)* The sentence as a text kind (`rainOutlook`).
- **[S-14943]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Rain next hour is one widget again, [S-5126].)* The total as a single metric (`rainTotal`, made by the split; no metric kind of it before).
- **[S-16201]** **The parts fold back into one card** (owner, 2026-11-22: "before 19th"): a state file's placed `rainOutlook`
  and `rainTotal` (the kinds are gone) fold into Rain next hour in place, once per group of touching parts and rain cards
  (cells that meet along an edge, chained): one card at the union of their boxes, the group's rain card keeping its id and
  place, else its first part's (`MergeFold.Touching`, root [S-16230]); it is then fitted to the card's one height as every
  loaded card is. Test `RainNextHourTests.S16201_`.

Needs a live pass: the widget against the real service (a rainy hour, a dry one), offline with a restored shelf.
