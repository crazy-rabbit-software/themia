# Sun (SKY-SPLIT)

The module `sun` ([S-6911]): the sun's day where the observer is: the next sunset or sunrise, and how much of the day is over. Its single times are the
`sunTimes` atom's; its id stays `sun`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections, the meters'
card ([S-22600]..[S-22613], [S-22950]..[S-22957]) and the pair's shared rules (Sun and moon: the astronomy [S-160]..[S-169], a body's track [S-21270],
the two kinds and their shared place [S-3100], [S-3101]).

Owning files: everything in this folder: `SunModule.cs` (descriptor, view factory, menu lines, JSON context), `SunConfig.cs`,
`SunLayout.cs` (its size), `SunSky.cs` (what is so at a moment), `SunFacts.cs` (what the title bar says of it, and the gauge),
`SunView.cs`, `SunMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/` (Debug renders),
`Localization/Locales/` (its own `SunStr`). Tests: `Tests/SunTests.cs`, `Tests/SunMenuTests.cs`.

- **[S-21250]** **What it shows** (WR-200): the next sunset, once the sun has set the next sunrise, and how much of the day or the night is over. All of it is computed on the PC
  from the place and the clock (`SunSky.Of`, pure), again every minute; nothing is fetched.
- **[S-21251]** **The title bar** (`SunFacts.Of`): "Sunset", at the right end "in 5h 57m", quiet, and "4:39 PM"; at night "Sunrise" with its own. In a narrow bar the time to it goes
  first, then the name is "Set" or "Rise". A span is rounded down and its last minute is "<1m", never "0m". Times and spans have the room of the widest there is
  ([S-22444]), so nothing moves as the minutes run down. Tests `SunTests.S21251_`.
- **[S-21252]** **The gauge** ([S-22952], the meters' band) is filled from sunrise to now in the sun's yellow, full at sunset; at night from sunset to now in the moon's colour. Tests
  `SunTests.S21251_`.
- **[S-21254]** **Where nothing rises or sets** the title bar says "Sun" and "Light all day" or "Dark all day", the gauge full or empty; the date of the next sunset or sunrise is on
  hover. Tests `SunTests.S21254_`.
- **[S-21255]** **One look.** The day bar and the base styles (thin row, row, tile) went on 2026-12-23: a small or flat card has its
  own form of the one design. A saved widget naming one opens as the one look: the config has no
  style, so the name is not read, and the properties menu has no Style choice ([S-6002]). Tests `SunTests.S21255_`.
- **[S-21256]** **The title bar** is the lists' own (`IHeaded`, root [S-20160]..), over a card of at least 100 by 60; its settings
  are the lists' lines.
- **[S-21257]** **Size**: a new one 300 by 160 with its bar, 300 by 130 without (`SunLayout.Sizing`); any other box is the card's.
  Tests `SunTests.S21257_`.
- **[S-15809]** **A cleared place keeps the face** ([S-2848], [S-1881]): the Debug state `noPlace` draws the sun with its place
  cleared; the card says what to do about it ([S-15814]).
- **[S-15814]** **The Set up is the card's message** ([S-1862], [S-18670]): not set up, the card shows the message in the set-up tone
  in place of the face, laid in the whole card (owner, 2026-12-10, WR-44).
- **[S-3107]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance ([S-3723]) and the title
  bar's lines; then behind a divider **Location**, the sky's shared search ([S-3101]): the place's city (or its coordinates) at the
  line's end; under the answers Clear location ([S-2848]), Latitude and Longitude while there is a place, each a number in its range
  (root [S-20394], [S-171]).

Needs a manual pass: the card at sunset on the live desktop (showcase views, [S-1810]).

## Sun times (SUN-TIMES)

The family project `Themia.Widget.Sun` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the sun's times where the observer is, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the pair's shared rules (the astronomy [S-160]..[S-169], the civil twilight, noon and daylight change [S-1490], the shared place [S-3100], [S-3101]).

Owning files: everything in this folder: `SunKinds.cs`, `SunMetric.cs` (module, config base and view, the JSON context),
`SunTimeRules.cs` (each time's record at an instant, from the SDK's `SunCards`), `Samples/`, `Preview/` (`--state sample`, `early`, `late`, `polarDay`, `polarNight`),
`Localization/Locales/` (its own `SunStr`). Tests: `Tests/SunMetricTests.cs`.

- **[S-11115]** The times: sunrise, sunset, daylight (its length), solar noon, dawn and dusk (civil), each worked out from the
  sky for the observer at an instant, each the next one to come; one that does not happen (inside the polar circles) is "--" with its
  reason ([S-161], [S-22441]).
- **[S-14690]** **A widget a time** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `sunrise` "Sunrise", `sunset` "Sunset", `daylight` "Daylight", `solarNoon` "Solar noon", `dawn` "Dawn", `dusk` "Dusk", the family **Sun times** under Weather
  (`AddFolderId.SunTimes`), worked out again each minute. Its options: Appearance and
  the sky's shared Location ([S-3101]). With the graphic (`sun`) its rise, set and daylight make the ready-made group "Sun"
  ([S-11172]). A sun time opens nothing on a
  click and lights nothing under the pointer: the Sun widget opens nothing either ([S-14706]).
- **[S-22445]** **What a card says** is the SDK's one rule for every card about the sun (`SunCards`, the root's [S-22441], [S-22442]) on
  this PC's clock; the family gives the names only. Where a small card has no room for the name, sunrise is "Sun ↑", sunset "Sun ↓" so it is told
  from the moon's beside it ("Rise" and "Set" only where that has no room), solar noon
  "Noon" and daylight "Light" or "Day". Tests `SunMetricTests.S22445_`.
- View links: the card is its place and goes with today ([S-24530], [S-24533], [S-24540]).

Needs a live pass: the cards on a live desktop at a far northern place.
