# Alarm

The module `alarm` ([S-6911]): one alarm. Its tags are this file's alone; the root `SPEC.md` holds the
host's sections and what the alarm service and the rules share, with their root tags: the times and
days ([S-4621]), the next ring ([S-4622]), the alarm service and its book ([S-4623], the host's
`AlarmService` behind `IWidgetHost.Alarms`, reading every view's `IAlarm` configs), the words
([S-4624]), the ring ([S-4625], [S-4626]) and ringing only while Themia runs ([S-4627]); the rules are
the SDK's `AlarmRules`.

Owning files: everything in this folder: `AlarmModule.cs` (descriptor, glyph, view factory, menu
lines, JSON context), `AlarmConfig.cs` (the alarm, its repair, `IAlarm`), `AlarmShown.cs` (what it says on
the timers' card, root [S-21510]), `AlarmView.cs` (the card, the switch, Snooze and
Dismiss through its host, the keys), `AlarmMenu.cs` (its properties-menu lines),
`Preview/` (Debug renders: `--state sample|ringing|snoozed|off|once`), `Localization/Locales/` (its own
`AlarmStr`, 30 languages). Tests: `Tests/AlarmConfigTests.cs`, `Tests/AlarmShownTests.cs`, `Tests/AlarmMenuTests.cs` (run by `tests/Themia.Modules.Tests`); the
rules and the book under its config are the module host's `AlarmTests`.

- **[S-4620]** An alarm widget (add menu: Time, [S-3511]) is **one** alarm (user decision; several
  alarms are several widgets): a time (`"HH:mm"`, 24-hour in the file), the days it repeats on
  (`"mon"` … `"sun"`, Monday first; none means it rings once), on or off, a name, the sound (the
  timer's ringtones, default Bell), its level and the snooze (1–30 min, default 10), all in
  `AlarmConfig`. A new widget is 07:00, ringing once (no days), off, and needs no setting up.
- **[S-4628]** The time is its figure, the meridiem its unit ("6:45" and " AM"; a 24-hour time is all figure, root [S-21511]). Off, the time
  is secondary. The card menu holds its buttons: the switch, Snooze and Dismiss while it rings, Dismiss while it is snoozed. There is no
  alarm list *(the list's rows, [S-1281] fade and per-row keys retired with it)*.
- **[S-4629]** *(Retired: the face by the tile's size and the time alone on XS; the face is the
  timers' one face, [S-11301].)*
- **[S-11301]** *(Retired: its face on the timers' sized face, then a value sized on every figure an 8; [S-21520].)*
- **[S-18705]** *(Retired 2026-12-23, WR-171: one item on the bases and its styles Row, Thin row, Tile; [S-21520]. A stored style is dropped at
  load, with one line in the log.)*
- **[S-21520]** **One design, the timers' card** (`AlarmShown`, root [S-21510]; WR-197), 300 by 130 before anyone resizes it: its name and its time in the title
  bar with its switch ([S-23303]), under it when it rings and how long that is ("Tomorrow, in 20h 3m"), and its week as the bar. The length is the time that
  passes, over midnight and over a change of the clock; a time already past today is tomorrow's. Switched off its time is quiet, it says "Off, weekdays
  when on" and makes up no next ring. While it rings its time is in the caution colour and Snooze (the main one) and Dismiss fill the card; snoozed, its
  time is when it rings again, its line when it first rang, with Dismiss. Tests `AlarmShownTests.S21520_`.
- **[S-23303]** **Its switch is in the title bar** (root [S-23301]; WR-230), at the right after the time. What answers a ring stays in the card: Snooze and
  Dismiss while it rings, Dismiss while it is snoozed. Test `AlarmShownTests.S23303_`.
- **[S-21521]** **The week as its bar** (the owner's pick, 2026-12-25: "Week with day names"): seven sections from the region's first day, the next ring's in the
  accent, the other days it rings on faded, all of them grey while it is off; under each its day in two letters, else one, the next ring's in the primary text. One that rings
  once has its one day. Tests `AlarmShownTests.S21521_`.
- **[S-21522]** *(Retired 2026-12-25 with the timers' new design, WR-197: the rings after the next one as rows; a larger card says nothing more.)*
- **[S-4630]** Keys: Space or Enter switch the alarm, or dismiss it while it rings or is snoozed; S
  snoozes it while it rings; Escape lets go. The minute tick turns "Today" into "Tomorrow".
- **[S-4631]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then in groups apart (dividers, user request
  2026-10-19): when it rings: **Time** ([S-20380]), **Repeats on** (a switch per day of the
  week from the start of the week ⚙ › Language & region sets, [S-3770], [S-3590]; the days at the end
  of the line, a note that none rings once) and **Switched on**
  (a switch); what it says: **Name** (typed, at most 40 characters, empty clears it); how it sounds:
  **Sound** (a choice of off and the twelve ringtones, previewed once), **Volume** (0–100 % in tens,
  only while a sound is chosen, previewed once: silent, a level changes nothing) and **Snooze for**
  (1–30 min, [S-20380]); the note of [S-4627] last.
  (Tests `AlarmMenuTests`.)
- **[S-20380]** **Its time, level and snooze by the one input of each** (WR-128, WR-129): Time a time of day, typed in either clock or
  picked (root [S-20124]); Volume a slider in tens ([S-20123]); Snooze for a length with its unit ([S-20125]). Tests
  `AlarmMenuTests.S4631_S20380_`.
- **[S-2029]** A click on the card ([S-2000]) opens Windows' Clock app, where its alarms are
  (`CardOpen.ClockApp`); the widget's buttons keep their clicks ([S-2004]); the module decides it
  (`AlarmModule.Opens`).

Needs a manual pass: the widget on a live desktop ([S-4628]..[S-4631]: the readout and switch at every
size, a ring with its sound and its notification's Snooze and Dismiss, the keys through the lease, the
properties menu's sound preview), never in a render or a test, which ring nothing.
