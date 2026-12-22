# Pomodoro

The module `pomodoro` ([S-6911]): a focus and break timer that runs through its phases, its ringtone
sounding on each flip. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and
what the pomodoro shares with the alarm (the ringtones themselves [S-1461]..[S-1463], the cue's player
[S-153], reached through the SDK's `SoundCue`; styles [S-6000], the Readout [S-6702], the Controls
[S-6716], the one-readout block [S-12808], the scale-down floor [S-12833], the keyboard lease [S-800]).
It is one item on the bases ([S-18640], its controls [S-18690], [S-18704]): it has no Size.

Owning files: everything in this folder: `PomodoroModule.cs` (descriptor, view factory, menu
lines, JSON context, glyph), `PomodoroConfig.cs` (the style, the phases, Repeat, the sound),
`PomodoroCycle.cs` (the cycle as arithmetic, the nudge, the key map `PomodoroKeys`),
`PomodoroSections.cs` (the sectioned progress), `PomodoroFace.cs` (its item, gauge, controls and
sizing), `PomodoroView.cs`, `PomodoroMenu.cs` (its
properties-menu lines), `Preview/` (Debug renders), `Localization/Locales/` (its own `PomodoroStr`).
Tests: `Tests/` (run by `tests/Themia.Modules.Tests`).

From the original's own tags (`main`'s pomodoro, its S-01, S-02, S-04; written down at the move
from the tests that pinned them under those numbers, which are the root's geometry tags here):

- **[S-8101]** A phase is 1 to 180 minutes: a stored 0, a negative or a larger number is clamped, so a
  damaged file never flips once a second for ever (the original's S-01).
- **[S-8102]** A fresh cycle is its first phase in full; the readout is the minutes and the seconds
  padded to two ("25:00", "0:05", "180:00"), never a negative clock (the original's S-02).
- **[S-8104]** Progress is the elapsed share of the phase, kept within 0..1 when the lengths
  change mid-phase (the original's S-04).

- **[S-150]** Pomodoro run state — which phase, seconds left, running — lives in the view instance and
  is never persisted. The same widget on two monitors is two independent timers, which is also why only
  a running instance can sound the cue. What persists is the config: the phases, Repeat, the style and
  the sound ([S-8112]), in the state file as every widget's config does.
- **[S-151]** At zero the next phase of the cycle loads in full, still running. One second remaining is
  the last second, not a spare one.
- **[S-152]** The cue sounds on the flip alone and announces the phase being *entered*: ascending
  into focus, descending into either break (`PomodoroCycle.Entering`). Nothing sounds on start, pause,
  reset or a skip.
- **[S-155]** The 1 Hz subscription exists only while the timer runs, and the callback the shared
  ticker makes at subscribe time is swallowed: that immediate fire is right for a view that renders
  the time and wrong for one that *is* the tick.
- **[S-8112]** **Phases** (owner, 2026-11-20: "pomodoro timer you should be able to define phases that
  he runs through, the progress bar should be a sectioned one that shows all the phases in one progress
  bar sectioned."): the config holds an ordered list of phases (`PomodoroConfig.Phases`,
  `PomodoroPhaseSpec`), each a **kind** (`PomodoroPhaseKind`: Focus, Short break, Long break; read
  leniently, an unknown name is Focus), a **name** of the person's own (none or blank: the kind's; at
  most 32 characters) and a **length** ([S-8101]). The timer runs through them in order
  (`PomodoroCycle.Advance`), each flip loading the next in full ([S-151]); the kind colours its section
  ([S-8115]) and picks its cue ([S-152]). `Repair`: no phases is the classic cycle ([S-8113]), more
  than 16 keep the first 16, a length is clamped, a name trimmed and cut, blank cleared. A phase that
  is gone after an edit (fewer phases) starts the cycle again at its first. No backwards-compatible
  reading of the old `workMinutes`/`breakMinutes`/`size` keys ([S-1050]). Tests
  `PomodoroCycleTests.S8112_`, `PomodoroConfigTests`.
- **[S-8113]** The default is the **classic cycle**: Focus 25 and a Short break 5, four times, the
  fourth break the Long break, 15 (eight phases, `PomodoroConfig.Classic`).
- **[S-8114]** **Repeat** (on by default): after the last phase the cycle starts again at its first,
  still running; off, the last phase's end loads the first phase and stops the timer (its cue still
  sounds: it is a flip). A skip past the last phase does the same, silently. A flip never waits for a
  press: the timer runs on through the phases as it always flipped (no "wait for start" setting existed,
  so none was added).
- **[S-8115]** **One sectioned progress** (owner, 2026-11-20, as [S-8112]; `PomodoroSections`): a
  section per phase, its length its share of the whole cycle (the current phase's as it runs now, a
  nudge included), a gap of the family's least space (4, `FamilySpace.S1`) between two; the phases done
  filled, the current one filling from its start with its progress, the ones to come the track. A focus
  section fills in the accent, a break's in the calm role (the secondary text's, never the accent, never
  green): the colour says the kind, no word does ([S-6706] holds for the text). The gauge
  draws them as its segments ([S-18704]) and the item's bar at its foot is cut in them too (WR-66, owner 2026-12-11: "for
  the pomodoro timer it should still show the individual segments on the bottom"; [S-18696]; a cycle of one phase: the one
  bar). Tests `PomodoroSectionsTests`, `PomodoroFaceTests.S8115_`.
- **[S-8116]** The **caption**: the current phase's name and its place in the cycle, "Focus · 3 of 8"
  (`PomodoroCycle.Caption`; a cycle of one phase says its name alone), Body in the secondary text, the item's
  name; "Next: Short break 5:00" its second line ([S-18704]).
- **[S-6035]** *(Retired: the Ring, Bar and Digits styles; [S-18704].)*
- **[S-8117]**, **[S-16600]**..**[S-16606]**, **[S-16608]**, **[S-14281]** *(Retired with the face that filled the card,
  its ring, bar, arrangements and Controls blocks: the Pomodoro is one item on the bases, [S-18704].)*
- **[S-18704]** **One item on the bases** (WR-59, WR-63; [S-18700]). Its Style picks the base: Row (the default),
  Thin row, Tile, Gauge; no migration (an unknown stored style is repaired at load). The item: the phase's glyph
  (focus the Pomodoro's, a break the timer's), the caption "Focus · 3 of 8" ([S-8116]) as its name, "Next: Short
  break 5:00" (`PomodoroCycle.NextLine`; none in a cycle of one) as its second line, the time left as its value,
  the whole cycle as its bar, a segment a phase in its colour ([S-8115], WR-66), across the item's foot ([S-18695], WR-65). Its controls ([S-18690]): Start or Pause (the
  primary), − and + (greyed where the nudge cannot go, [S-8111]), Reset, Skip; the Row, the thin row and the gauge
  keep Start, Skip, Reset (WR-69: three at most, [S-18697]), the tile Start alone at its top right (WR-68); − and +
  are the card's menu's; every enabled one is a line of the card's menu. On the gauge the
  arc is the whole cycle, a segment a phase in its colour (the phases done full, the current by its progress),
  the time in it, the caption under, the five controls under the ring. One value width, the longest phase's
  ("88:88", `PomodoroFace.Worst`, `TileWidest`). Tests `PomodoroFaceTests.S18704_`.
- **[S-1466]** The time left `M:SS`, never coloured; its controls are [S-18704]'s. Skip loads the next phase in full,
  silently, keeping the running state ([S-8114] at the cycle's end).
- **[S-11304]** *(Retired 2026-11-20: the Size setting (Small, Medium, Large) is gone, owner: "the size
  should not be settable, it is set by the size of the widget." The card is the size: [S-8117].)*
- **[S-644]** *(Retired: no tile is too short for the Controls row; the card is the face and its row.)*
- **[S-1460]** Pomodoro `Sound` (`AlarmSound`: off + the original's twelve — chime (default),
  marimba, crystal, pluck, droplet, birdsong, zen, bell, gong, arcade, digital, buzzer; listed in
  that order, gentle → insistent) and `Volume` 0..100 (default 70, its line hidden while off). Unknown
  names read as chime (lenient converter); `Repair` clamps the volume. Changing either previews the
  focus cue. The old `Alarm` bool is gone (no compatibility).
- **[S-1467]** *(Retired: the XL "N sessions done" row (dots and count) and the session counter are
  gone; the sectioned progress says where the cycle stands, [S-8115].)*
- **[S-1987]** Pomodoro keys (`PomodoroKeys.Of`): Space or Enter start / pause, Right skips to
  the next phase, Home resets to the cycle's first: the three buttons in their order; + or Up and − or
  Down (`PomodoroKeys.Nudge`) are the nudges ([S-8111]), at a bound doing nothing. Nothing after the
  card left.
- **[S-8111]** The − and + nudge (issue 186, a student's request: change the time without going
  into the menu): − makes the **current** phase 5 minutes shorter, + 5 minutes longer, running or
  not, outside edit mode (the buttons take their own click, never the card's). One rule
  (`PomodoroNudge`): the time left and the phase's length move together, so the time already gone and
  its section's share of it stay put, and an idle phase starts 5 minutes shorter or longer; the current
  section is drawn as long as the phase now runs ([S-8115]). A press that would leave less than the
  least (1 minute) or make the phase longer than its most (180 minutes, [S-8101]) does nothing, its
  button disabled: a nudge is 5 minutes or nothing. The nudge is this phase's alone, run state like the
  rest ([S-150]), never the phase's stored length: the stored lengths are the standard every phase
  loads, a nudge is "a bit more of this one", and a write would change the standard from a button that
  says nothing about it (and, as run state is the instance's, race the same widget on another monitor).
  The next flip, a skip or a reset loads the stored length again; a changed length in the menu while
  stopped does too.
- **[S-20395]** **Its amounts are the shared inputs** (WR-129): a phase's Duration is a length of time (typed with its unit, or
  with - and +), said on the phase's line as in its box ("25 min", "1h 30m"); Alarm volume is a slider, 0 to 100 % in tens. A
  phase's line is known by its place, so the one open stays open as its length is stepped, and opens alone.
  Tests `PomodoroMenuTests.S20395_`, `S8110_`.
- **[S-8110]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page and no Size ([S-8117]). **Phases** ([S-8112]: the menu's editable list,
  [S-3729]): each phase a line of its name and length ("Focus · 25 min"), dragged or Ctrl+Up / Down to
  reorder ([S-3732]), opening Rename… (a name of its own; cleared, the kind's), **Kind** (Focus, Short
  break, Long break), **Duration** (a length of time, 1–180 min, root [S-20125], [S-20395];
  not "Length", Motion's word, [S-3592]) and Remove (greyed on the last phase); then Add a focus phase,
  Add a short break and Add a long break (R8's "Add a …"), each at its classic length, greyed at 16.
  **Repeat the phases** ([S-8114]), a switch. Under a divider **Alarm
  sound** (a choice of off and the twelve ringtones, [S-1460]) and **Alarm volume** (0–100 % in tens,
  only while a sound is chosen, [S-6074]); a new sound or volume previews the focus cue once. (Tests
  `PomodoroMenuTests`.)

Debug renders (`--state`): `sample` (the second focus, 9:24 left, paused), `idle` (a fresh cycle),
`running` (the sample going), `break` (the second short break going, 3:12 left), `paused` (the third
short break paused, 2:40 left), `between` (the moment after a flip: the second short break loaded in
full, going), `last` (the long break going, 11:05 left), `least` (a fresh 5-minute break, − disabled).

Needs a manual pass: a whole cycle on the live desktop with a sound (the cue on each flip, nothing
on start, pause, reset or skip; the stop at the end with Repeat off), the phases list's drag on the
page, and the face at its least, natural and large sizes on the showcase views ([S-1810]).
