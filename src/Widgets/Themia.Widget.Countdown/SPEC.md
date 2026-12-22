# Countdown

The module `countdown` ([S-6911]): one target, its name and the time to go (or gone), as one item on the bases ([S-18703]). Its tags are this file's alone; the root `SPEC.md` holds the host's sections
(styles [S-6000], the item bases [S-18640], the timers on them [S-18700], setup [S-1860],
the shared ticker [S-155], the ladder rules [S-660]..[S-666]).

Owning files: everything in this folder: `CountdownModule.cs` (descriptor, view factory, menu
lines, JSON context), `CountdownConfig.cs` (with `CountdownFormat`), `CountdownFormatter.cs` (the
words), `CountdownLayout.cs` (its value width, item, gauge, sizing and progress), `CountdownView.cs`,
`CountdownMenu.cs` (its properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own
`CountdownStr`, 30 languages). Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

- **[S-140]** A countdown reads its name ([S-6037], [S-18703]), the duration and the absolute
  local target. A target in the past is not hidden: it reads "… ago" in the critical role, because how
  long ago a deadline went is the thing you want to know.
- **[S-141]** `auto` picks the coarsest unit that still says something: "in a moment", "N mins",
  "Nh Nm" (or "N hrs" on the hour), "Nd Nh" (or "N days" on the day), and past a week just days.
  Under a minute in the past is "just now", never "in a moment ago". The explicit formats keep their
  zero components, because a fixed shape is what makes a column of durations readable.
- **[S-142]** The one-second cadence is bought only by the format that shows seconds; every other
  format re-letters twice a minute, and a countdown with no target does not wake at all.
- **[S-143]** *(Retired: one target per widget, [S-6036]; there are no rows to keep.)*
- **[S-144]** A cleared, impossible or non-existent (DST-skipped) target leaves the countdown pointing
  where it did. Writing "now" is what the original did, and it silently retargeted a timer mid-edit.
- **[S-6030]** *(Retired: the Text, Ring and Flip styles; [S-18703]. Debug: `--state sample`, a launch in three
  days, set two days ago.)*
- **[S-6031]** *(Retired: the Ring style; the gauge draws the share gone, [S-18703].)*
- **[S-6032]** *(Retired: the Flip style, [S-18703].)*
- **[S-6036]** A countdown widget counts to **one** target (user decision): `CountdownConfig` is its
  name (one line, at most 60 characters; shown over the face in the header's look, [S-12481]; no
  line while it is empty), its target (an instant kept in UTC), its format and when
  the target was set (`Created`, [S-1448]). Several countdowns are several widgets; there is no
  timer list, no row and no menu or key of the widget's own. A new widget has no target and shows
  the Set up button ([S-1860]); setting one (`Retarget`) starts its progress from then. A
  hand-edited file is repaired loudly: an unknown format reads Auto, a name of several lines or
  too long is cut to one short line.
- **[S-6037]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under its Style, **Size** and **Progress bar** ([S-11303]); Appearance ([S-3723]), then, each group behind a divider, **Name** (typed, at most 60 characters, empty
  for Untitled), **Date** (typed, or picked from the month's days in its card, [S-20124]; the day in the language's
  medium form in its box; with no target yet the time is midnight, so a typed day counts to its start), **Time** (typed
  in either clock, or picked from the hours and minutes, [S-20124]; greyed while there is no day), each keeping the other part of the
  target, a new target restarting its progress ([S-1448]) and a DST-skipped one changing nothing
  ([S-144]); then **Format** (Auto, Days only, Days · Hours · Min, Days · Hours · Min · Sec).
  (Tests `CountdownMenuTests`.)
- **[S-1445]** *(Retired: one target per widget, [S-6036]; removing a countdown is removing its widget.)*
  The format is chosen on the properties menu only ([S-1746]); original C-60 and C-61 are moot.
- **[S-1446]** *(Retired: one target per widget, [S-6036]; nothing is featured and there is no "Next" line.)*
- **[S-1447]** *(Retired: the face by the tile's size.)* A reading's shape is its figures as 8s
  (`CountdownLayout.Shape`). No controls: there is nothing to start or stop. The whole instant is the item's
  tooltip.
- **[S-11303]** *(Retired: the timers' sized face and its Progress bar setting, [S-18703]: the bar is drawn
  wherever the span is known.)* The value is sized on the widest reading its format writes in the language for
  its own target's day count ([S-11803]), every figure an 8, ahead or gone by (`CountdownLayout.Widest`: Auto's
  widest of its wordings, "88 days ago" in English for a target under 100 days away), so nothing moves as it
  counts. Tests `CountdownLayoutTests.S18703_`.
- **[S-18703]** **One item on the bases** (WR-59, WR-63; [S-18700]). Its Style picks the base: Row (the default),
  Thin row, Tile, Gauge; no migration (an unknown stored style is repaired at load), no alignment (the base
  places its parts). The item: the countdown glyph, the event's name ("Untitled" without one), the target's date
  line ("Dec 14, 4:00 PM", [C-03]), the time left as its value (gone by, critical, [S-140]), the share of the span
  gone as its bar where it is known ([S-1448]; else none), across the item's foot ([S-18695], WR-65); no controls. On the gauge the arc is that share (unknown:
  the track alone), the time left in it, the name under. Without a target the card asks to be set up ([S-1862]).
  Tests `CountdownLayoutTests.S18703_`.
- **[S-1448]** `CountdownConfig.Created` (set with the target on the properties menu): the bar and the gauge's
  arc ([S-18703]) run from then to the target. Unknown (unset) or not before the target: no bar, the gauge's
  track alone.
- **[S-1986]** *(Retired: one target per widget, [S-6036]; with no list the countdown takes no keys.)*

Needs a manual pass: the four styles at their min, natural and max on the live desktop (showcase views, [S-1810]).
- **[S-11803]** **Sized for its own target** (2026-11-12): the readout is sized on the widest wording the
  countdown's own target makes, not on its format's widest ("999 days ago" made an Auto card about 600
  wide at Medium and a large ring): the day count has as many figures as the target was days away when
  it was set (`CountdownLayout.DayFigures`, at least two, so "88 days ago" fits once it is past), within
  a day it is hours and minutes. A pure function of the
  config: the card changes when the target or the format changes, never as the clock runs. A target
  more than 99 days past on a card sized for two figures is cut with its ellipsis. A moment has no "ago" form ("just now" says it), so "in a moment ago", once the widest English wording, sizes nothing. Tests
  `CountdownLayoutTests.S11803_`.
