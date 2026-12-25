# Focus session

The module `focusSession` ([S-6911]): the app's one focus session, a countdown that holds Windows' do
not disturb while it runs. Its tags are this file's alone; the root `SPEC.md` holds the host's sections
and what the session shares, with their root tags: one session for the app ([S-4421], the host's
`FocusSessionService` behind `IWidgetHost.Focus`), its clock and tick ([S-4422]), do not disturb held
and handed back ([S-4423], host-side through the quick-setting hub, never the widget), Windows' own
focus followed ([S-4424], [S-4425]); the rules are the SDK's `FocusSessionRules`.

Owning files: everything in this folder: `FocusSessionModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `FocusSessionConfig.cs` (length, do not disturb), `FocusSessionView.cs`
(its clock, its session through the host, the keys), `FocusSessionPlan.cs` (what a session means, its lines), `FocusSessionCard.cs`
(what the timers' card is told), `FocusSessionMenu.cs` (its properties-menu lines), `Preview/` (Debug renders:
`--state sample|idle|unchanged|unavailable|windows|long|uneven`), `Localization/Locales/` (its own
`FocusSessionStr`). Tests: `Tests/FocusSessionPlanTests.cs`, `Tests/FocusSessionCardTests.cs`, `Tests/FocusSessionMenuTests.cs` (run by
`tests/Themia.Modules.Tests`); its config under the root's length rule is the module host's
`WindowsPanelsHostTests`. The card is the timers' ([S-21510]..[S-21518]).

- **[S-4420]** Kind `focusSession`, add menu Time ([S-3511]), 300×130, glyph Karpo's focus
  target (F272). Config: `Minutes` (5–240, default 30, Windows' own) and `DoNotDisturb` (default on);
  a length out of range in a hand-edited file is pulled into it and logged.
- **[S-4426]**, **[S-11305]**, **[S-18706]** *(Retired: the ladder by the tile's size, the timers' sized face with its Ring, one item on the bases
  with its styles Row, Thin row, Tile and Gauge; [S-21575]. A stored style is dropped at load, said in the log ([S-21585]).)*
- **[S-21570]** A session's length is its own (its start to its end; it may come from another widget), never this card's setting.
- **[S-21571]** It says its end, so it is never taken for the pomodoro: "Ends 11:00 AM", "Until 11:00", the first that fits; at rest "Would end 11:12 AM", which a minute's
  tick moves on.
- **[S-21572]** **Do not disturb** as Windows says it: on, off (switched off by the person), or Start will turn it on. The card says a word of it only where Windows refuses it: the
  session runs without it and says so, with a warning: "Until 11:00 AM, not muted", "Not muted".
- **[S-21573]** *(Retired 2026-12-25 with the timers' new design, WR-197: the session in blocks of five minutes with their times; one plain bar, [S-21575].)*
- **[S-21574]** **Windows' own session** gives no end: while it runs and none of Themia's does, the card says that sentence, with no time, no bar and no button (Start
  stays in the menu); in a narrow card "On in Windows". There is no state "not available on this PC": Themia's session is its own countdown and runs on every PC; only do not disturb can
  be refused ([S-21572]).
- **[S-21575]** **The timers' card** (root [S-21510]; WR-197): the title bar says "Focus session", "Focus" where that has no room, and the time
  left (its length, quiet, before it runs); under it when it ends; the bar is the time gone. It ticks by the second only while a session runs. A
  new card is 300 by 130 with its title bar. Tests `FocusSessionCardTests.S21575_`.
- **[S-23304]** **Start and End stand in the title bar** (root [S-23301]; WR-230), at the right after the time. Windows' own session, which Themia cannot
  end, has neither. Test `FocusSessionCardTests.S23304_`.
- **[S-21576]** **Whole at every size** (root [S-21512]) and **the box alone decides what stands** (root [S-21549]), in every state. Tests `FocusSessionCardTests.S21576_`.
- **[S-4427]** Keys: Space/Enter start or end; Up/Right/+ and Down/Left/− change the length while idle.
- **[S-4428]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Length** ([S-20381]) and **Turn on do not disturb** (a
  switch). (Tests `FocusSessionMenuTests`.)
- **[S-20381]** **Length** is a length with its unit (root [S-20125], "1h 30m"), 5 minutes to 4 hours in 5-minute steps. Test
  `FocusSessionMenuTests.S4428_S20381_`.

Needs a manual pass: the widget on a live desktop ([S-4420], [S-4427], [S-4428]: a session started and
ended from two focus widgets, do not disturb turned on and handed back, Windows' own focus shown, the
keys through the lease), never in a render or a test, which start nothing.
