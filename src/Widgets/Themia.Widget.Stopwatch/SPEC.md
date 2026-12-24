# Stopwatch (KARPO-2)

The module `stopwatch` ([S-6911]): a stopwatch after Karpo (`karpo-app`, `docs/widgets.md` §84 and
§92). Its tags, [S-4600]..[S-4605], [S-11302], [S-18701], [S-18702] and [S-21551]..[S-21557], are this file's alone; the root `SPEC.md`
holds the host's sections (the keyboard lease [S-800], the shared ticker [S-155]) and what the timers share: their one frame
([S-21510]..[S-21516]), a card's small table ([S-21580]), a time in the smallest boxes ([S-21550]).

Owning files: everything in this folder: `StopwatchModule.cs` (descriptor, view factory, JSON
context, glyph), `StopwatchConfig.cs`, `StopwatchRules.cs` (the record, the state, the text and the
key map `StopwatchKeys`), `StopwatchLaps.cs` (what the laps say), `StopwatchCard.cs` (what the frame is told, the table, the sizing),
`StopwatchView.cs`, `Preview/` (Debug renders: `--state sample|idle|fresh|paused|pausedFresh|laps|hours|tenHours`),
`Localization/Locales/` (its own `StopwatchStr`). Tests: `Tests/StopwatchTests.cs`, `Tests/StopwatchLapsTests.cs`,
`Tests/StopwatchCardTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-4600]** A stopwatch (add menu: Time, [S-3511]) on the timers' one frame ([S-21555]). No settings page ([S-1750]) and no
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
  tenth ("1:02:03"). A lap taken always carries its tenth, the one under way only while paused. The figure's step is picked from the
  width it holds ([S-21559]), so nothing moves as it counts; it stops at 99:59:59.9.
- **[S-4604]** Keys (the lease, [S-800]): Space or Enter start and pause, Right takes a lap, Home resets;
  the letters L and R do the same (type-ahead, `StopwatchKeys.Letter`).
- **[S-4605]** *(Retired: the face by the tile's size, the laps' column from an expanded width; [S-11302].)*
- **[S-11302]** *(Retired: the face on the timers' sized face with its lap rows under the Controls row; [S-21555].
  Each stopwatch widget is still its own stopwatch, [S-4602].)*
- **[S-18701]**, **[S-18702]** *(Retired: one item on the bases with its styles Row, Thin row, Tile and Gauge, its laps as thin rows; the
  arc said the seconds again. [S-21555]. A stored style is dropped at load, said in the log ([S-21585]).)*
- **[S-21555]** **The card**: the total is the figure; its title "Stopwatch" (the user's own word where they renamed it), "paused" after it where the title bar has the room, else, or with the bar hidden, the lap's line under the figure says it: "Paused, lap 6";
  Start, Pause or Resume, Lap and Reset in the title bar, in a row or on a tile. Beside the figure the lap under way ("Lap 6", 0:31) and the average
  lap; before the first lap neither, and "No laps yet" in the strip's place, paused "Paused" there and not in the title. In a row "Lap 6, 0:31" under the name and in a thin row after it, paused "Paused, lap 6,
  0:31.0", idle "Ready"; a lap's name never stands before the total alone. Where "Stopwatch" has no room it is "Total", never its state. A new card is 300 by 130 with its title bar. No start time: the record keeps when the current run began, which is
  another moment after a pause. Tests `StopwatchCardTests.S21555_`.
- **[S-21551]** A lap has its length, its running total and its share of the longest lap; the one under way stands on top, newest first after it.
- **[S-21552]** The fastest and the slowest of the finished laps are marked from three on, compared by the tenth as they are written: of two alike the
  earlier one, of laps all alike none.
- **[S-21553]** The average is the finished laps' alone.
- **[S-21554]** **The lap strip** ([S-21514]): a segment a lap, as long as the lap, the last twelve; the finished ones faded, the one under way full; a lap's
  number under its segment, or every second or third lap's where they are too many for the width, counted back from the one under way: which one has its
  number never follows a lap's length. One that would touch the next is left out. Tests `StopwatchLapsTests`.
- **[S-21556]** **The lap table** has the taken laps, under the strip in a card with room for its heading and a row, from 560 wide in a column of its own; the
  lap under way is the fact over it and no row. The strip stands over or beside it: a larger card never shows fewer laps. Tests `StopwatchCardTests.S21556_`.
- **[S-21557]** Its columns ([S-21580]): the lap, "fastest" and "slowest" after its name, its time, the total, under a heading; from 340 wide a bar as long as
  its share too; in a box under 236 no total. It scrolls. Tests `StopwatchCardTests.S21557_`.
- **[S-21558]** **A larger card never says less**: at every box from 20 to 800, with its title bar, without it and transparent, in every state,
  one step wider or higher it keeps its name, its figure, what that means and its button, and no text is cut. Tests `StopwatchCardTests.S21558_`.
- **[S-21559]** **The box alone decides the form**: the figure holds an hour's width ("8:88:88", as wide as the tenth of a stopped one), so running, paused and
  past one hour every part stands where it did; from ten hours it holds a digit more. From 300 by 130 on
  it has its two facts and its strip with the title bar and without it (root [S-21519]). Tests `StopwatchCardTests.S21559_`.

Not ported: Karpo's 100 ms tick in an open folder; a running time here is whole seconds.

Needs a manual pass: a running stopwatch
across a restart of the packaged build.
