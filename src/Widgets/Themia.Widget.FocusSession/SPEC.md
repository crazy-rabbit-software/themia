# Focus session

The module `focusSession` ([S-6911]): the app's one focus session, a countdown that holds Windows' do
not disturb while it runs. Its tags are this file's alone; the root `SPEC.md` holds the host's sections
and what the session shares, with their root tags: one session for the app ([S-4421], the host's
`FocusSessionService` behind `IWidgetHost.Focus`), its clock and tick ([S-4422]), do not disturb held
and handed back ([S-4423], host-side through the quick-setting hub, never the widget), Windows' own
focus followed ([S-4424], [S-4425]); the rules are the SDK's `FocusSessionRules`.

Owning files: everything in this folder: `FocusSessionModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `FocusSessionConfig.cs` (length, do not disturb), `FocusSessionView.cs`
(the item, its control through its host, the keys), `FocusSessionLayout.cs` (its item,
gauge, control, status and sizing), `FocusSessionMenu.cs` (its properties-menu lines), `Preview/` (Debug renders:
`--state sample|running|quiet|unavailable|windows|long`), `Localization/Locales/` (its own
`FocusSessionStr`, 30 languages). Tests: `Tests/FocusSessionTests.cs`, `Tests/FocusSessionMenuTests.cs` (run by
`tests/Themia.Modules.Tests`); its config under the root's length rule is the module host's
`WindowsPanelsHostTests`.

- **[S-4420]** Kind `FocusSession` (122), add menu Time ([S-3511]), 240×200, glyph Karpo's focus
  target (F272). Config: `Minutes` (5–240, default 30, Windows' own) and `DoNotDisturb` (default on);
  a length out of range in a hand-edited file is pulled into it and logged.
- **[S-4426]** *(Retired: the ladder by the tile's size, the time alone on XS as its button and the
  ring from Expanded both ways; [S-11305].)*
- **[S-11305]** *(Retired: the timers' sized face and its Ring setting; [S-18706].)* The value is sized for the widest
  reading of its length ("88:88", "8:88:88" from an hour: a session started elsewhere longer than that is drawn as
  it comes). Tests `FocusSessionTests.S18706_`.
- **[S-18706]** **One item on the bases** (WR-59, WR-63; [S-18700]). Its Style picks the base: Row (the default),
  Thin row, Tile, Gauge; no migration (an unknown stored style is repaired at load). The item: its glyph (the accent
  while it runs), "Focus session", the status line (do not disturb, Windows' focus, or what Start will do;
  `FocusSessionLayout.Status`) as its second line, the time left as its value (its length before it runs), the
  session's progress as its bar (empty before it runs), across the item's foot ([S-18695], WR-65). Its one control: Start, or End session while it runs, also
  on the card's menu; the length is the menu's and the keys' ([S-4427]). On the gauge the arc is the session's
  progress, the status under the time. Tests `FocusSessionTests.S18706_`.
- **[S-4427]** Keys: Space/Enter start or end; Up/Right/+ and Down/Left/− change the length while idle.
- **[S-4428]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then **Length** ([S-20381]) and **Turn on do not disturb** (a
  switch). (Tests `FocusSessionMenuTests`.)
- **[S-20381]** **Length** is a length with its unit (root [S-20125], "1h 30m"), 5 minutes to 4 hours in 5-minute steps. Test
  `FocusSessionMenuTests.S4428_S20381_`.

Needs a manual pass: the widget on a live desktop ([S-4420], [S-4427], [S-4428]: a session started and
ended from two focus widgets, do not disturb turned on and handed back, Windows' own focus shown, the
keys through the lease), never in a render or a test, which start nothing.
