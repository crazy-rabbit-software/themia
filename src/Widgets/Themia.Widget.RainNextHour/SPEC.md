# Rain next hour (ONLINE-2)

The module `rainNextHour` ([S-6911]): will I get wet if I go now, for the next two hours at a place. Its tags are this file's alone; the root
`SPEC.md` holds the host's sections and what the online widgets share (the nowcast's wire and rules [S-5122]..[S-5124] in the SDK's
`RainNowcast.cs`, the stale rule [S-5160], the offline shelf [S-5161]; the background web sync [S-2663]; the meters' card it stands on [S-22600]..[S-22613], [S-22950]..[S-22957]).

Owning files: everything in this folder: `RainNextHourModule.cs` (descriptor, view factory, JSON context), `RainNextHourConfig.cs` (its place and
its title bar), `RainFacts.cs` (what the title bar says and the bars, pure), `RainNextHourView.cs` (it reads the
nowcast through `IWidgetHost.Weather` and hands it to the card), `RainNextHourMenu.cs` (its properties-menu lines), `Samples/`, `Preview/`
(Debug renders: `--state sample|now|on|heavy|dry|stale|loading|offline|failed|noPlace`), `Localization/Locales/` (its own `RainNextHourStr`).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`); the nowcast's own tests stay Core's (`OnlineWidgetsTests`, `S5122_`..`S5124_`).

- **[S-5120]** Rain in the next two hours at a place, a weather-family config like [S-5100], no setting beyond the place, the location name and its
  title bar.
- **[S-5121]** `RainInterest` alone, never the weather's days; the weather cadence ([S-3780]). The sentence is re-read from the held
  nowcast every minute, so "in 30 min" counts down between fetches.
- **[S-21200]** **One look for every size**, on the meters' card (`MeterFrameView`, [S-22957]): no Style, no trend, the graph's type to choose (root [S-22966]); a title bar as the lists have that says
  "Rain"; a new card 300 x 160. A card saved as Graph below, Graph behind, Row, Thin row or Tile opens as this look in its box, its place kept.
  Tests `RainNextHourTests.S21200_`.
- **[S-21201]** **The title bar says when** (WR-200, `RainFacts.Of`), read off the window's quarters ([S-5123], [S-5124]): "Starts in 30m", "Stops in 45m", "2h or more"
  where no end is in the window, "Dry for 2h"; in a narrow bar "45m" or "Dry". Every wording keeps the room of the longest span. Tests `RainNextHourTests.S21201_`.
- **[S-21202]** **A bar a quarter of an hour** (`RainFacts.Bars`, [S-22951]): the next eight, the one under way first, on a scale of 3 mm/h that only heavier rain raises, so
  a drizzle never draws as a downpour; a dry quarter is a quiet stub. Tests `RainNextHourTests.S21202_`.
- **[S-21203]** *(Retired 2026-12-25 by [S-21202], the meters' card.)*
- **[S-16435]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens the forecast on a click
  ([S-2037]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed, never in edit mode or while it has no place.
- **[S-5127]** Every option is on the properties menu ([S-3719]): Appearance ([S-3723]) and the title bar's, then the weather family's location search
  ([S-2840], [S-3722]) and the data's credit ([S-20393]). It has no settings page. Tests `RainNextHourMenuTests`.
- **[S-2037]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], `RainNextHourModule.Opens`); nothing
  while it has no place (it shows Set up then).
- **[S-16201]** **The parts fold back into one card** (owner, 2026-11-22: "before 19th"): a state file's placed `rainOutlook`
  and `rainTotal` (the kinds are gone) fold into Rain next hour in place, once per group of touching parts and rain cards
  (cells that meet along an edge, chained): one card at the union of their boxes, the group's rain card keeping its id and
  place, else its first part's (`MergeFold.Touching`, root [S-16230]); it is then fitted to the card's one height as every
  loaded card is. Test `RainNextHourTests.S16201_`.

Needs a live pass: the widget against the real service (a rainy hour, a dry one), offline with a restored shelf.
