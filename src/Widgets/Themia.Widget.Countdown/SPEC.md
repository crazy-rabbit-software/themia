# Countdown

The module `countdown` ([S-6911]): one target, its name and the time to go (or gone), on the timers' card ([S-21530]). Its tags are this file's alone; the root `SPEC.md` holds the host's sections
(the timers' card [S-21510], setup [S-1860],
the shared ticker [S-155], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `CountdownModule.cs` (descriptor, view factory, menu
lines, JSON context), `CountdownConfig.cs` (with `CountdownFormat`), `CountdownFormatter.cs` (the target's
words and the pickers' values), `CountdownShown.cs` (what it says on the card), `CountdownView.cs`,
`CountdownMenu.cs` (its properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own
`CountdownStr`, 30 languages). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-140]** A countdown reads its name ([S-6037], [S-18703]), the duration and the absolute
  local target. A target in the past is not hidden: it reads "2 days ago", in the plain
  text and never a figure under zero, because how long ago a deadline went is the thing you want to know.
- **[S-142]** It is worded again every second only where it says seconds (that format, and Auto within the last hour), else twice a
  minute; a countdown with no target does not wake at all (`CountdownShown.Tick`).
- **[S-144]** A cleared, impossible or non-existent (DST-skipped) target leaves the countdown pointing
  where it did. Writing "now" is what the original did, and it silently retargeted a timer mid-edit.
- **[S-6036]** A countdown widget counts to **one** target (user decision): `CountdownConfig` is its
  name (one line, at most 60 characters; the title of its bar, [S-21530]; renamed there too), its target (an instant kept in UTC), its format and when
  the target was set (`Created`, [S-1448]). Several countdowns are several widgets; there is no
  timer list, no row and no menu or key of the widget's own. A new widget has no target and shows
  the Set up button ([S-1860]); setting one (`Retarget`) starts its progress from then. A
  hand-edited file is repaired loudly: an unknown format reads Auto, a name of several lines or
  too long is cut to one short line.
- **[S-6037]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Appearance ([S-3723]), then, each group behind a divider, **Name** (typed, at most 60 characters, empty
  for Untitled), **Date** (typed, or picked from the month's days in its card, [S-20124]; the day in the language's
  medium form in its box; with no target yet the time is midnight, so a typed day counts to its start), **Time** (typed
  in either clock, or picked from the hours and minutes, [S-20124]; greyed while there is no day), each keeping the other part of the
  target, a new target restarting its progress ([S-1448]) and a DST-skipped one changing nothing
  ([S-144]); then **Format** (Auto, Days only, Days · Hours · Min, Days · Hours · Min · Sec).
  (Tests `CountdownMenuTests`.)
- **[S-21530]** **One design, the timers' card** (`CountdownShown`, root [S-21510]; WR-197), 300 by 60 before anyone resizes it (root [S-24630]): its name and the time left in
  the title bar, and the bar alone under it, filled by how much of the wait is over (the owner's pick, 2026-12-25: "Bar alone"). With the title bar hidden the line
  says the time left and the day and time it counts to (the year only in another one). Past its moment: how long ago, the bar full.
  Without a target the card asks to be set up ([S-1862]). Tests `CountdownShownTests.S21530_`.
- **[S-21531]** **The units are those that matter by what is left**: days and hours ("3d 5h"), within a day hours and minutes, within an hour minutes and seconds; where
  that has no room the largest unit alone. A format of its own says its own units; Days only says the hours on its last day, never "0d". Tests `CountdownShownTests.S21531_`.
- **[S-1448]** `CountdownConfig.Created` (set with the target on the properties menu): the bar runs from then to the target. Unknown (unset) or not before the
  target there is no bar, and the card says its day.
- View links: the card is the day it ends on (`HoveredDate`): it publishes it, and stands in the links' mark while that day is pointed at or picked in another widget ([S-24530], [S-24533]).

Needs a manual pass: the last hour's seconds and the moment itself on the live desktop.
