# Weather forecast (WEATHER)

The module `weatherForecast` ([S-6911]): which of the next days are good, and when does it rain, from open-meteo. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections and what the weather widgets share
(the request [S-720], the day labels [S-721], the stored answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2848],
the glyphs [S-733]; the background web sync [S-2663]; the weather's words [S-21189]; the answer frame it stands on [S-21180]..[S-21188]).

Owning files: everything in this folder: `WeatherForecastModule.cs` (descriptor, view factory, JSON context), `WeatherForecastConfig.cs` (with its
styles), `ForecastSay.cs` (its sentences), `ForecastPlan.cs` (its forms, where the days stand), `ForecastRow.cs` (a day's
parts), `ForecastCurve.cs` (the curve, laid out), `ForecastDaysView.cs`, `ForecastDayView.cs` and `ForecastCurveView.cs` (the days drawn), `WeatherForecastView.cs`,
`WeatherForecastMenu.cs`, `Samples/`, `Preview/` (Debug renders: `--state sample|stale|loading|offline|failed|noPlace`), `Localization/Locales/` (its own
`WeatherForecastStr`). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-21210]** **Its sentence** (`ForecastSay`) stands at the end of the title bar in every style, quiet, and never in the body, which is the days alone (WR-202): the longest dry run of two days or more that starts by the day
  after tomorrow ("Dry tomorrow to Sunday", "Dry from Friday" where it runs to the last held day, "Dry all week"), else the next dry day ("Saturday
  stays dry"), else "Rain every day". The card's tooltip adds the wet days, today's first ("Rain today and again on Monday"), or that no rain is in sight. A wet day
  is the group's one ([S-21189]); snow is said as snow where every day named has it; a day whose rain is not known is neither wet nor dry. Every
  sentence has shorter wordings, the one that fits beside the title is drawn, and it leaves before the title does ([S-22485]).
  Rolled up, the skies stand in its place; without a title bar the tooltip alone says it. Tests `ForecastSayTests.S21210_`, `ForecastPlanTests.S21210_`.
- **[S-21211]** **One arrangement** (`ForecastPlan`): a new card is 300 x 214 (the grid 320 x 234), its title bar in it. The days start at the card's top edge and
  are rows of 30 in every card from 60 wide, the same in every style: under 160 wide the day and its high, between them the sky from 80 wide, then before the high the low
  (`ForecastWidths.Narrow`: on Caption, or on the legible floor where that keeps the sky), from there the table's. A card under 60 high is one line, from 200 wide of
  as many days beside each other as it has hundreds. A grid is one from 160 wide, a curve from 120, where the days have 100 of height ([S-21215]); below that both are
  the table. Under 60 wide, or where the language's names have no room there, it is today alone: the high, over it the sky, between them the name, as far as the card holds
  them whole; under 40 wide the sky comes first. The title bar stands wherever what a style draws has its room under it, a table's one row included (root [S-24471]). Where the names stand and two of them have room, days follow under each other in blocks of 60. Tests `ForecastPlanTests.S21211_`.
- **[S-21218]** **An old forecast** ([S-21186]) is marked once: by its title bar, else by the warning glyph in the top line of the days, wherever they are
  scrolled to. In a table or in small rows with room for it every row keeps the glyph's room at its end, a line of days after its last. Where there is none no other row changes and no high moves: in the marked one the glyph stands in
  the low's place, or, where rows say no low, in the name's, never the sky's or the high's. In a grid it stands in the corner of the line's last cell, in
  the curve beside the last sky, in today alone beside the sky, under it, or small beside the high. A card of 20 x 20 has no room beside its sky: its tooltip says it.
  Its figures are secondary. Tests `ForecastPlanTests.S21218_`.
- **[S-21212]** **Table**: a row of 30 a day, touching, its parts in columns at one place on every row: the day (today strong), the sky, the chance of a
  wet day, the low, the bar from low to high on the scale of all held days, the high. From 380 wide the sky in words, from 450 the rain's amount; under
  260 no bar, the low beside the high. A part steps back sooner where the language's own widths need it. A dry day says neither chance nor amount. The list is
  cut by the card's foot under the lists' fade and scrolls by whole days (the wheel, the touchpad, the keys). Tests `ForecastPlanTests.S21212_`.
- **[S-24474]** Each of the table's columns is as wide as the widest it ever says in the language (every day's name, "100%", "288 mm", "-88°" and "108°"), so other days
  never move, add or drop one (`ForecastWidths.Of`). Test `ForecastPlanTests.S24474_`.
- **[S-21213]** **The days run down columns only where each says all that a single one says there** (`ForecastWidths.SaysAsMuch`: the bar, the sky in
  words, the amount), at least 300 wide, so with the usual widths from 900: the first column first, each the same whole number of rows; they do not
  scroll. A wider table never loses a part. Tests `ForecastPlanTests.S21213_`.
- **[S-21214]** **Grid**: cells of 80 x 100 whatever the card (day, sky, high and low, the chance of a wet day), as many whole ones as fit, the room left at
  the right; on no card a block of the grid apart, closer (4 at least) where only that keeps the last line whole, each on a card of its own. Tests `ForecastPlanTests.S21214_`.
- **[S-21215]** **Temperature curve** (`ForecastCurve`): a day for every 60 of width, sharing it, 14 at most, not scrolled: its name, its sky, and across all
  of them the highs and the lows as two quiet lines from edge to edge on one scale (what is predicted is never the accent), each figure clear of its line
  over its whole width. From 150 of the days' room rain is a bar on the axis in the accent, 10 mm its full height, the chance under it; from 220 of the days' room the amount
  over the chance, from 270 the day's strongest wind. A day with no figure breaks its line. Time runs left to
  right in every language. Tests `ForecastPlanTests.S21215_`.
- **[S-21216]** **What it remembers**: its place, its style, its title bar. No parts, no density, no column titles, no precipitation switch: the card's size
  decides. A card saved as List opens as the Table, one saved as Horizontal list as the Temperature curve; the log says so. Tests
  `ForecastPlanTests.S21216_`, `WeatherForecastMenuTests`.
- **[S-6173]** Its options are all on the properties menu ([S-3719]): Appearance ([S-3723]) and the title bar's, then behind a divider the location (the weather
  family's search, [S-3722], [S-6174]); how many days is the card's ([S-14410]: no Days line); the **Temperature unit** is one
  value for all widgets ([S-24372]); how often it is asked is the Refresh line every weather widget shares (root [S-20660]). Tests `WeatherForecastMenuTests`.
- **[S-2036]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], `WeatherForecastModule.Opens`); nothing
  while it has no place (it shows Set up then).
- **[S-20416]** **Its title bar** is the lists' (root [S-18800], [S-20290]), without a search, "Forecast" its title until renamed. Rolled up, its overview
  is the skies of the next five days, today first; nothing without a forecast. Tests `ForecastSayTests.S20416_`.
- View links: a day publishes the day under the pointer, stays while the others step back for one pointed at in another widget, and marks the day selected ([S-11924], [S-11927]). The card is its place, too ([S-24540]).

Needs a live pass: the widget against the real service, offline with a restored shelf.
