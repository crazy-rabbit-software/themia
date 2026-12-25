# Pomodoro

The module `pomodoro` ([S-6911]): a focus and break timer that runs through its phases, its ringtone
sounding on each flip. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and
what the pomodoro shares with the alarm (the ringtones themselves [S-1461]..[S-1463], the cue's player
[S-153], reached through the SDK's `SoundCue`; the keyboard lease [S-800]) and with the timers (their one card [S-21510]..[S-21518], a time in the smallest boxes [S-21550]).

Owning files: everything in this folder: `PomodoroModule.cs` (descriptor, view factory, menu
lines, JSON context, glyph), `PomodoroConfig.cs` (the phases, Repeat, the sound),
`PomodoroCycle.cs` (the cycle as arithmetic, the nudge, the key map `PomodoroKeys`),
`PomodoroSections.cs` (the sectioned progress), `PomodoroPlan.cs` (the round, when the phase ends, what comes next),
`PomodoroWords.cs` (its lines), `PomodoroCard.cs` (what the card is told), `PomodoroView.cs`, `PomodoroMenu.cs` (its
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
  a running instance can sound the cue. What persists is the config: the phases, Repeat and
  the sound ([S-8112]), in the state file as every widget's config does.
  While it runs it stays attached where a full-screen app pauses its display (`IWidgetKeepsTime`, [S-23641]), so its phases
  go on and ring. Checked by `--check full-screen` ([S-23644]).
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
  (`PomodoroCycle.Advance`), each flip loading the next in full ([S-151]); the kind tells the rounds ([S-21560])
  and picks its cue ([S-152]). `Repair`: no phases is the classic cycle ([S-8113]), more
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
  nudge included), 2 between two; the phases done
  filled and faded, the current one filling from its start with its progress in the full accent, the ones to come the track; breaks in a
  colour of their own ([S-21565]). Tests
  `PomodoroSectionsTests`.
- **[S-8116]** *(Retired: the caption "Focus · 3 of 8", which counted the breaks; the round, [S-21560].)*
- **[S-6035]** *(Retired: the Ring, Bar and Digits styles.)*
- **[S-8117]**, **[S-16600]**..**[S-16606]**, **[S-16608]**, **[S-14281]** *(Retired with the face that filled the card,
  its ring, bar, arrangements and Controls blocks: [S-21566].)*
- **[S-18704]** *(Retired: one item on the bases with its styles Row, Thin row, Tile and Gauge; [S-21566]. A stored style is dropped at load,
  said in the log ([S-21585]).)*
- **[S-21560]** **The round**: a focus phase says which of the cycle's focus phases it is, "Focus" and "2 of 4" in the title bar, "Focus 2 of 4" or "Focus 2" in a card one line
  high; a break says its name. The person's own names stand where the kinds' do.
- **[S-21561]** **The time on the clock** is the running timer's alone: when the phase ends (now and its rest, held while a tick falls up to 2 s early or late):
  "Short break at 10:51 AM", "Break at 10:51 AM", "Until 10:51".
- **[S-21562]** *(Retired 2026-12-25 with the timers' new design, WR-197: the list of the phases to come.)*
- **[S-21563]** **Standing** it says "Paused", or "Ready" at a phase not begun, its figure secondary, and no time of the clock anywhere, as each second would
  move them.
- **[S-21564]** After the last phase comes the first where the cycle repeats, else "Done at 10:51 AM".
- **[S-21565]** **The bar** is the cycle ([S-8115]): focus phases in the accent, breaks in green, dim while they are to come and faded once past, so which is which shows
  without a word. Tests `PomodoroCardTests.S21565_`.
- **[S-21566]** **The timers' card** (root [S-21510]; WR-197; the owner's pick, 2026-12-25: "Buttons above the bar"): the title bar says the phase, its round and the time left; under it what comes
  next, with Start or Pause, Reset and Skip; the nudges ([S-8111]) are the menu's and the keys', every control that acts a line of the card's menu. A new card is 300 by
  130 with its title bar, which is the phase and is not renamed. Tests `PomodoroCardTests.S21566_`.
- **[S-21567]** *(Retired 2026-12-25 with the timers' new design, WR-197: facts beside the figure.)*
- **[S-21568]** **Whole at every size** (root [S-21512]): from 20 to 800, with its title bar, without it and transparent, in every state. Tests `PomodoroCardTests.S21568_`.
- **[S-21569]** **The box alone decides what stands** (root [S-21549]): focus or a break, running or not, the buttons and the bar keep their boxes. With the title bar hidden
  the round is not said: the bar shows it. Tests `PomodoroCardTests.S21569_`.
- **[S-1466]** The time left `M:SS`, never coloured; it holds the room of the longest phase's widest time, "88:88" at least (`PomodoroCard.Widest`). Skip loads the next phase in full,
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
  not, outside edit mode (the menu's lines and the keys). One rule
  (`PomodoroNudge`): the time left and the phase's length move together, so the time already gone and
  its section's share of it stay put, and an idle phase starts 5 minutes shorter or longer; the current
  section is drawn as long as the phase now runs ([S-8115]). A press that would leave less than the
  least (1 minute) or make the phase longer than its most (180 minutes, [S-8101]) does nothing, its
  line gone: a nudge is 5 minutes or nothing. The nudge is this phase's alone, run state like the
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

Debug renders (`--state`): `sample` (the second focus, 9:24 left, running), `idle` (a fresh cycle),
`paused` (the sample standing), `break` (the second short break going, 3:12 left), `between` (the moment after a flip: the second
short break loaded in full, going), `last` (the long break going, 11:05 left), `least` (a fresh 5-minute break).

Needs a manual pass: a whole cycle on the live desktop with a sound (the cue on each flip, nothing
on start, pause, reset or skip; the stop at the end with Repeat off), and the phases list's drag on the
page.
