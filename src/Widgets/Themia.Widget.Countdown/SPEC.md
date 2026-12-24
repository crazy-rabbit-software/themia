# Countdown

The module `countdown` ([S-6911]): one target, its name and the time to go (or gone), on the timers' frame ([S-21530]). Its tags are this file's alone; the root `SPEC.md` holds the host's sections
(the timers' frame [S-21510], setup [S-1860],
the shared ticker [S-155], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `CountdownModule.cs` (descriptor, view factory, menu
lines, JSON context), `CountdownConfig.cs` (with `CountdownFormat`), `CountdownFormatter.cs` (the target's
words and the pickers' values), `CountdownShown.cs` (what it says on the frame), `CountdownSpan.cs` (the wait as a strip), `CountdownView.cs`,
`CountdownMenu.cs` (its properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own
`CountdownStr`, 30 languages). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-140]** A countdown reads its name ([S-6037], [S-18703]), the duration and the absolute
  local target. A target in the past is not hidden: it reads "2 days ago", in the plain
  text and never a figure under zero, because how long ago a deadline went is the thing you want to know.
- **[S-141]** *(Retired: the wordings "3d 5h", "5 hrs", "in a moment"; the units by what is left are [S-21531].)*
- **[S-142]** It is worded again every second only where it says seconds (that format, and Auto within the last hour), else twice a
  minute; a countdown with no target does not wake at all (`CountdownShown.Tick`).
- **[S-143]** *(Retired: one target per widget, [S-6036]; there are no rows to keep.)*
- **[S-144]** A cleared, impossible or non-existent (DST-skipped) target leaves the countdown pointing
  where it did. Writing "now" is what the original did, and it silently retargeted a timer mid-edit.
- **[S-6030]** *(Retired: the Text, Ring and Flip styles; [S-18703]. Debug: `--state sample`, a launch in three
  days, set two days ago.)*
- **[S-6031]** *(Retired: the Ring style; the gauge draws the share gone, [S-18703].)*
- **[S-6032]** *(Retired: the Flip style, [S-18703].)*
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
- **[S-1445]** *(Retired: one target per widget, [S-6036]; removing a countdown is removing its widget.)*
  The format is chosen on the properties menu only ([S-1746]); original C-60 and C-61 are moot.
- **[S-1446]** *(Retired: one target per widget, [S-6036]; nothing is featured and there is no "Next" line.)*
- **[S-1447]** *(Retired: the face by the tile's size, a reading's shape as 8s; the step is the frame's, root [S-21512].)* No controls: there is
  nothing to start or stop. The whole instant is the card's tooltip.
- **[S-11303]** *(Retired: the timers' sized face, then a value sized on the widest reading of its format; [S-21530].)*
- **[S-18703]** *(Retired 2026-12-23, WR-171: one item on the bases and its styles Row, Thin row, Tile, Gauge; [S-21530]. A stored style is dropped
  at load, with one line in the log.)*
- **[S-21530]** **One design, on the timers' frame** (`CountdownShown`, root [S-21510]; WR-170, WR-172), 300 by 130 before anyone resizes it: its
  name in the title bar, the time left, beside it the day and the time it counts to (the year only in another one), the wait as a strip
  under it, and in a higher card the day it was set and how much of the wait is over. Past its moment: how long ago, "Was on", no strip.
  Without a target the card asks to be set up ([S-1862]). Tests `CountdownShownTests.S21530_`.
- **[S-21531]** **The units are those that matter by what is left**: days and hours ("3d 5h", in a panel from 400 wide the minutes too where
  they cost no smaller figure), within a day hours and minutes, within an hour minutes and seconds; the smallest cards say from 100 days on
  days alone. A format
  of its own says its own units; Days only says the hours on its last day, never "0d". Tests `CountdownShownTests.S21531_`.
- **[S-21532]** **The wait as its strip** (`CountdownSpan`): from the moment the target was set to the target, a segment a day as long as its
  share; more than 14 days in weeks from the day it was set, more than 14 weeks in months, more than 24 months in years; past faded, the
  present one in the accent as far as it is over. A card under 200 high names its two ends, a higher one every segment (root [S-21514]); a wait within one
  day its two times. Tests `CountdownShownTests.S21532_`.
- **[S-1448]** `CountdownConfig.Created` (set with the target on the properties menu): the strip, the running line and "38 % of the wait is over"
  run from then to the target. Unknown (unset) or not before the target: none of them.
- **[S-1986]** *(Retired: one target per widget, [S-6036]; with no list the countdown takes no keys.)*

Needs a manual pass: the last hour's seconds and the moment itself on the live desktop.
- **[S-11803]** *(Retired: a card sized for its own target; every card has the size its user gave it, [S-21530].)*
