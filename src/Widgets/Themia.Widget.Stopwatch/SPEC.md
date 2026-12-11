# Stopwatch (KARPO-2)

The module `stopwatch` ([S-6911]): a stopwatch after Karpo (`karpo-app`, `docs/widgets.md` §84 and
§92). Its tags, [S-4600]..[S-4605], [S-11302], [S-18701] and [S-18702], are this file's alone; the root `SPEC.md` holds the host's
sections (the keyboard lease [S-800], the shared ticker [S-155], the item bases [S-18640], their controls [S-18690] and the timers on them [S-18700]).

Owning files: everything in this folder: `StopwatchModule.cs` (descriptor, view factory, JSON
context, glyph), `StopwatchConfig.cs`, `StopwatchRules.cs` (the record, the state, the text and the
key map `StopwatchKeys`), `StopwatchFace.cs` (its item, gauge, controls, sizing and lap rows), `StopwatchView.cs`,
`Preview/` (Debug renders), `Localization/Locales/` (its own `StopwatchStr`, 30 languages). Tests:
`Tests/StopwatchTests.cs`, `Tests/StopwatchFaceTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-4600]** A stopwatch (add menu: Time, [S-3511]): one item on the bases ([S-18701]), its laps under the
  Row ([S-18702]). No settings page ([S-1750]): its one setting is its Style.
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
  the language's decimal sign ("12:34.5") under an hour, the time secondary; from an hour a stopped time
  shows its hours and no tenth ("1:02:03"). Laps always carry their tenth. The Readout is sized for the
  widest it draws (every figure an 8: "88:88.8" or "88:88:88", the wider, `StopwatchFace.Worst`), so
  nothing moves as it counts; it stops at 99:59:59.9.
  Held to that widest time in tabular figures ([S-14319]), its colons and stop a figure wide each, the face is
  sized on it as drawn (`FigureTemplate.Tabular`): the least card holds "88:88:88" at the least scale (modelled with
  quarter-em colons, the held face stood 7 into the inset of its 201 card).
- **[S-4604]** Keys (the lease, [S-800]): Space or Enter start and pause, Right takes a lap, Home resets;
  the letters L and R do the same (type-ahead, `StopwatchKeys.Letter`).
- **[S-4605]** *(Retired: the face by the tile's size, the laps' column from an expanded width; [S-11302].)*
- **[S-11302]** *(Retired: the face on the timers' sized face with its lap rows under the Controls row; [S-18701],
  [S-18702]. Each stopwatch widget is still its own stopwatch, [S-4602].)*
- **[S-18701]** **One item on the bases** (WR-59, WR-63; [S-18700]). Its Style picks the base: Row (the default),
  Thin row, Tile, Gauge; the old big face is gone, no migration (an unknown stored style is repaired at load).
  The item: the timer glyph, "Stopwatch", the lap under way as its second line ("Lap 2 · 0:52"; none before the
  first lap), the elapsed time as its value ([S-4603]; paused secondary), no bar. Its controls ([S-18690]): Start,
  Pause or Resume (the primary), Lap, Reset, greyed where they do nothing ([S-4601]): on the Row's value row at its
  right edge (WR-67), inline on the thin row, the primary alone at the tile's top right (WR-68, its time under the
  title); every enabled one is a line of the card's menu. On the gauge the arc is a
  second hand (the seconds of the minute under way), the time in it, the lap line under, the controls at its foot.
  One value width, "88:88:88" (`StopwatchFace.Worst`, `TileWidest`). Tests `StopwatchFaceTests.S18701_`.
- **[S-18702]** **Its laps under the Row.** A Row card taller than its item lists the laps under it as thin rows
  (30 each, no bar), newest first, "Lap N" and its length; "No laps yet" until the first. As many as the card
  holds ([S-14410], never stored); the card reaches 10 rows (`StopwatchFace.MostLapRows`). The other styles show
  no laps. Tests `StopwatchFaceTests.S18702_`.

Not ported: Karpo's 100 ms tick in an open folder; a running time here is whole seconds.

Needs a manual pass: its min, natural and max on the live desktop (showcase views, [S-1810]); a running stopwatch
across a restart of the packaged build.
