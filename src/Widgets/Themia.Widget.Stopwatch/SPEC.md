# Stopwatch (KARPO-2)

The module `stopwatch` ([S-6911]): a stopwatch after Karpo (`karpo-app`, `docs/widgets.md` §84 and
§92). Its tags, [S-4600]..[S-4605], [S-11302], [S-18701], [S-18702] and [S-21551]..[S-21559], are this file's alone; the root `SPEC.md`
holds the host's sections (the keyboard lease [S-800], the shared ticker [S-155]) and what the timers share: their one card
([S-21510]..[S-21518]), a time in the smallest boxes ([S-21550]).

Owning files: everything in this folder: `StopwatchModule.cs` (descriptor, view factory, JSON
context, glyph), `StopwatchConfig.cs`, `StopwatchRules.cs` (the record, the state, the text and the
key map `StopwatchKeys`), `StopwatchLaps.cs` (what the laps say), `StopwatchCard.cs` (what the card is told),
`StopwatchView.cs`, `Preview/` (Debug renders: `--state sample|idle|fresh|paused|pausedFresh|laps|hours|tenHours`),
`Localization/Locales/` (its own `StopwatchStr`). Tests: `Tests/StopwatchTests.cs`, `Tests/StopwatchLapsTests.cs`,
`Tests/StopwatchCardTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-4600]** A stopwatch (add menu: Time, [S-3511]) on the timers' card ([S-21555]). No settings page ([S-1750]) and no
  Style: its title bar's lines are its only settings.
- **[S-4601]** One start button: idle starts, running pauses, paused resumes. Lap only while running (at
  most 999), Reset from any state but idle. A lap is a total; its length is the difference to the one
  before. Lap and Reset are greyed (the disabled role) where they do nothing, never taken away, so the
  row never moves.
- **[S-4602]** The stopwatch is the widget's config (`phase`, `bankedMs`, `startedAt`, `lapsMs`),
  written on every press and read back on attach: a running stopwatch is still running after a restart.
  In a session it counts on the monotonic clock (the performance counter), so setting Windows' clock or
  the zone never moves it. `startedAt` is written from the monotonic run time (now less how long the run
  has lasted) and read back clamped, so a clock set back while Themia was closed reads as no time
  passed, never as negative time. A damaged record (running with no start, laps out of order) is read
  safely and repaired loudly at load. Two views of one widget (one view on two displays) share it: a
  press in one is taken by the other at once.
- **[S-4603]** Written "0:00", "12:34", "1:02:03", whole seconds begun not rounded, while it runs (the
  shared ticker wakes it once a second and only while it runs, [S-155]); paused, with the tenth after
  the language's decimal sign ("12:34.5") under an hour, the time secondary; from an hour no time has a
  tenth ("1:02:03"). A lap taken always carries its tenth, the one under way only while paused. It holds two figures of minutes from the start, so nothing moves as it counts; it stops at 99:59:59.9.
- **[S-4604]** Keys (the lease, [S-800]): Space or Enter start and pause, Right takes a lap, Home resets;
  the letters L and R do the same (type-ahead, `StopwatchKeys.Letter`).
- **[S-4605]** *(Retired: the face by the tile's size, the laps' column from an expanded width; [S-11302].)*
- **[S-11302]** *(Retired: the face on the timers' sized face with its lap rows under the Controls row; [S-21555].
  Each stopwatch widget is still its own stopwatch, [S-4602].)*
- **[S-18701]**, **[S-18702]** *(Retired: one item on the bases with its styles Row, Thin row, Tile and Gauge, its laps as thin rows; the
  arc said the seconds again. [S-21555]. A stored style is dropped at load, said in the log ([S-21585]).)*
- **[S-21555]** **The card** (root [S-21510]; WR-197; the owner's pick, 2026-12-25: "Lap bars, buttons above"): the title bar says "Stopwatch" (the user's own word where they
  renamed it) and the total; under it the lap under way ("Lap 6, 0:31", paused "Paused, lap 6, 0:31.0", before the first lap "No laps yet" or "Paused") with Start,
  Pause or Resume, Lap and Reset; the laps fill the rest ([S-21554]). A new card is 300 by 130 with its title bar. No start time: the record
  keeps when the current run began, which is another moment after a pause. Tests `StopwatchCardTests.S21555_`.
- **[S-21551]** A lap has its length and its share of the longest lap; the one under way first, newest first after it.
- **[S-21552]** *(Retired 2026-12-25 with the timers' new design, WR-197: the fastest and the slowest lap marked.)*
- **[S-21553]** *(Retired 2026-12-25 with the timers' new design, WR-197: the average lap.)*
- **[S-21554]** **A column a lap** ([S-21514]): the last twelve, as high as the lap is long against the longest of all, the finished ones faded, the one under way in the accent; the
  chart has room for twelve and fills from the left. Before the first lap one column grows for a minute and then stays; an idle stopwatch has none. Tests
  `StopwatchCardTests.S21554_`.
- **[S-21556]**, **[S-21557]** *(Retired 2026-12-25 with the timers' new design, WR-197: the table of the laps.)*
- **[S-21558]** **Whole at every size** (root [S-21512]): from 20 to 800, with its title bar, without it and transparent, in every state. Tests `StopwatchCardTests.S21558_`.
- **[S-21559]** **The box alone decides what stands** (root [S-21549]): running, paused, past an hour, with laps or without, the buttons and the chart keep their boxes.
  Tests `StopwatchCardTests.S21559_`.

Not ported: Karpo's 100 ms tick in an open folder; a running time here is whole seconds.

Needs a manual pass: a running stopwatch
across a restart of the packaged build.
