# Moon (SKY-SPLIT)

The module `moon` ([S-6911]): the moon where the observer is: how much of it is lit, and when it is full or new. Its single times are
the `moonTimes` atom's; its id stays `moon`. Its tags are this file's alone; the root `SPEC.md` holds the meters' card
([S-22600]..[S-22613], [S-22950]..[S-22957]) and the pair's shared rules (the astronomy [S-160]..[S-169], a body's track [S-21270], the shared place [S-3100],
[S-3101]).

Owning files: everything in this folder: `MoonModule.cs` (descriptor, view factory, menu lines, JSON context), `MoonConfig.cs`,
`MoonLayout.cs` (its size), `MoonFacts.cs` (what the title bar says and the moons it draws, pure), `MoonView.cs`, `MoonMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/`
(Debug renders), `Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonTests.cs`,
`Tests/MoonMenuTests.cs`.

- **[S-21260]** **What it shows** (WR-200): the moon from tonight to the next full or new one. All of it is computed on the PC (`MoonFacts.Of`, pure), again every minute;
  nothing is fetched. One look, no Style choice.
- **[S-21261]** **The title bar**: "Moon", at the right end how much is lit, quiet, and "Full in 7 days" or "New in 13 days"; in a narrow bar "98%" alone. Only the day of the full moon
  is "100%". Every wording has the room of the longest. Under it the moons ([S-22954]). Tests `MoonTests.S21261_`.
- **[S-21262]** **The day of a full or new moon** is that day from midnight to midnight where the observer is: "Full today", and that moon alone is drawn. A turn is said by its
  day, never by a clock time: the model is good to a day ([S-04]). Tests `MoonTests.S21262_`.
- **[S-21266]** **The title bar** is the lists' own (`IHeaded`, root [S-20160]..), over a card of at least 100 by 60; its settings are
  the lists' lines.
- **[S-21267]** **Size**: a new one 300 by 160 with its bar, 300 by 130 without (`MoonLayout.Sizing`); any other box is the card's.
  Tests `MoonTests.S21267_`.
- **[S-3108]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance ([S-3723]) and the title bar's
  lines, then behind a divider **Location**, the sky's shared search ([S-3101], as the Sun's [S-3107]).

Needs a manual pass: the card while the moon is up on the live desktop (showcase views, [S-1810]).

## Moon times (MOON-TIMES)

The family project `Themia.Widget.Moon` ([S-6901], `[assembly: ThemiaWidgetFamily]`): the moon's times where the observer is, **one widget a fact**, each a
single metric on the one card (the root `SPEC.md`'s METRICS, [S-21960]..[S-21974]). Its tags are this file's; the root holds the pair's shared rules (the astronomy [S-160]..[S-169], moonrise and moonset [S-3104], the next full or new moon [S-1491], the shared place [S-3100], [S-3101]).

Owning files: everything in this folder: `MoonKinds.cs`, `MoonMetric.cs` (module, config base and view, the JSON context),
`MoonTimeRules.cs` (each time's record at an instant, from the SDK's `MoonPhase`), `Samples/`, `Preview/` (`--state sample`, `eve`, `late`, `full`, `week`, `fortnight`),
`Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonMetricTests.cs`.

- **[S-11125]** The times: the next moonrise and moonset ([S-3104]), the next full moon and the next new moon ([S-1491]) as dates, on the
  reading's lunation; what each says is [S-22450] and [S-22451].
- **[S-14695]** **A widget a time** (owner, 2026-11-20: "split all the other widgets that are alike to the weather and air facts into individual metrics too. use the same base component for all of them. you should also have the option to show trendlines as well or just the trend with arrows."): `moonrise` "Moonrise", `moonset` "Moonset", `nextFullMoon` "Next full moon", `nextNewMoon` "Next new moon", the family **Moon times** under Weather
  (`AddFolderId.MoonTimes`), worked out again each minute. Its
  options: Appearance and the sky's shared Location ([S-3101]). With the reading (`moon`) its rise, set and next full moon
  make the ready-made group "Moon" ([S-11172]). A moon time opens
  nothing on a click and lights nothing under the pointer: the Moon widget opens nothing either ([S-14706]).
- **[S-22450]** **Moonrise and moonset** (`MoonTimeRules`): the time, "in 4h 56m" (whole minutes, rounded down, the last one 1m), "tomorrow" or the weekday as its line where it is not today; until when it is up, or since when, and
  the lit share (100% only on the day it is full). A small card without room for the name says "Moon ↑" or "Rise". The picture is the next
  24 hours, now at the left end: when it is up, in the moon's colour. No event
  within a day: "--", "Up day and night" or "Not today". Tests `MoonMetricTests.S22450_`.
- **[S-22451]** **Full and new moon**: a date ("Dec 24"), all of its day "Today"; on a small card the
  days to go, always with their unit ("15d"), stand in for the date, in both notations the same moment; its room is the
  widest date's; the time to it counts days of the calendar and never hours, for the lunation is good to under a day. Then the lit share,
  growing or shrinking, and tonight's moon. On the day itself the share would say the phase again: its own card says when the moon is up
  tonight (the share only where it is not), the other phase's card "Full moon today". The picture is how much of the way from the last one is over. Tests `MoonMetricTests.S22451_`.
- View links: the card is its place and goes with today ([S-24530], [S-24533], [S-24540]).

Needs a live pass: the cards on a live desktop.
