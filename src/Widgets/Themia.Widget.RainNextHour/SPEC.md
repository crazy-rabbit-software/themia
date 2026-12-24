# Rain next hour (ONLINE-2)

The module `rainNextHour` ([S-6911]): will I get wet if I go now, for the next two hours at a place. Its tags are this file's alone; the root
`SPEC.md` holds the host's sections and what the online widgets share (the nowcast's wire and rules [S-5122]..[S-5124] in the SDK's
`RainNowcast.cs`, the stale rule [S-5160], the offline shelf [S-5161]; the background web sync [S-2663]; the weather's words [S-21189]; the answer
frame it stands on [S-21180]..[S-21188]).

Owning files: everything in this folder: `RainNextHourModule.cs` (descriptor, view factory, JSON context), `RainNextHourConfig.cs` (its place and
its title bar), `RainSay.cs` (its answers in words per form, its facts), `RainBars.cs` (its bars, laid out), `RainNextHourView.cs` (it reads the
nowcast and the days through `IWidgetHost.Weather` and draws the bars), `RainNextHourMenu.cs` (its properties-menu lines), `Samples/`, `Preview/`
(Debug renders: `--state sample|now|on|heavy|dry|noDays|stale|loading|offline|failed|noPlace`), `Localization/Locales/` (its own `RainNextHourStr`).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`); the nowcast's own tests stay Core's (`OnlineWidgetsTests`, `S5122_`..`S5124_`).

- **[S-5120]** Rain in the next two hours at a place, a weather-family config like [S-5100], no setting beyond the place, the location name and its
  title bar.
- **[S-5121]** `RainInterest`, and the weather's days at the same place (`WeatherInterest`: what follows the rain, the next wet days, [S-21202]); the weather cadence ([S-3780]). The sentence is re-read from the held
  nowcast every minute, so "in 30 min" counts down between fetches.
- **[S-21200]** **One look for every size**, on the answer frame: no Style, no trend, no chart type; a title bar as the lists have ([S-21188]) that says
  "Next 2 hours"; a new card 300 x 160. A card saved as Graph below, Graph behind, Row, Thin row or Tile opens as this look in its box, its place kept.
  Tests `RainNextHourTests.S21200_`.
- **[S-21201]** **Its answer** (`RainSay.Sheet`) reads the window's quarters ([S-5123], [S-5124]): rain on its way ("Rain in 15m", under it how hard,
  from when to when), raining ("Rain stops in 45m", or "Dry in 45m", until when; rain that comes back in the window is named instead), rain for
  the whole window ("Rain for 2h"; an end is named only where the quarter after it is known to be dry; every length is `Formatting.Duration`'s), dry ("Dry for 2h", under it the next wet day, or that none is in sight). How hard it rains outranks
  how much: the line goes smaller before it leaves the word out, and a row has its bars from where the whole line stands beside them. The minutes have their unit in every form but the Dot. A full hour is "11 AM", any other time "11:30 AM" (`RainSay.Clock`). The line never
  says what a row under it says. Rain that the day still holds is named, never denied. Beside a wet answer the rain that comes in one go, in mm, over the hour's chance. A window too short to speak
  for the hour says "Rain" and that it is not up to date. Every wording keeps the room of the longest span, time, word and weekday ([S-21182]). Tests `RainNextHourTests.S21201_`.
- **[S-21202]** **Its facts**: what follows the rain ("Dry until Monday"), the heaviest quarters of rain on its way, then the coming wet days
  ([S-21189]) one a row; with two columns the wet days have their own. The days are the weather's answer; not held, nothing is said of them.
  Tests `RainNextHourTests.S21202_`.
- **[S-21203]** **Its bars** (`RainBars`): eight equal slots over the card's width, a bar a wet quarter, at most 24 wide, on a fixed scale of 3 mm/h that
  only heavier rain raises, so a drizzle never draws as a downpour; a dry quarter a dash. From 74 high a hairline says where moderate rain begins
  (2.5 mm/h); its word stands over that line where the bars are as low, at the drier end first, else over bars little higher, never on one; where neither has room, neither line nor word. A time stands under the bar it is the start of. Dry, the graph is 44 high in every card, right under the words. The same bars stand small at a row's end and a tile's foot.
  Tests `RainNextHourTests.S21203_`.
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
