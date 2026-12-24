# Moon (SKY-SPLIT)

The module `moon` ([S-6911]): the moon where the observer is: when it is full, and whether it is up tonight. Its single times are
the `moonTimes` atom's; its id stays `moon`. Its tags are this file's alone; the root `SPEC.md` holds the weather group's frame
([S-21180]..) and the pair's shared rules (the astronomy [S-160]..[S-169], a body's track [S-21270], the shared place [S-3100],
[S-3101]).

Owning files: everything in this folder: `MoonModule.cs` (descriptor, view factory, menu lines, JSON context), `MoonConfig.cs`,
`MoonLayout.cs` (its size), `MoonSky.cs` (what is so at a moment), `MoonWords.cs` (what the card says of it), `MoonCard.cs` (which
words the frame gets), `MoonView.cs` (the disc and the path), `MoonMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/`
(Debug renders), `Localization/Locales/` (its own `MoonStr`). Tests: `Tests/MoonWordsTests.cs`, `Tests/MoonTests.cs`,
`Tests/MoonMenuTests.cs`.

- **[S-21260]** **What it shows** (WR-170..174): the moon drawn at its phase beside the weather group's answer, the phase and the
  next full or new moon; under it whether the moon is up tonight; at the right end the days to the next full or new moon; then the facts
  ([S-21264]) and the coming pass at the foot ([S-21263]). All of it is computed on the PC (`MoonSky.Of`, pure), again every minute;
  nothing is fetched. No month of discs (WR-28): the coming phases are rows. One look, no Style choice. The box alone chooses the
  form (the frame's, `AnswerPlan`). Tests `MoonTests.S21260_` walk every box from 20 to 800.
- **[S-21261]** **Its words** (`MoonWords`, pure, every sentence a whole translatable pattern): "Full moon tomorrow", on any other
  day the phase and the next of the two; under a title bar "Full tomorrow", as the bar names the moon, and
  there "Full on Thu": each sentence holds its room for every other of the year, so all of them stand at one size in a box. The smallest forms say
  "Full" or how much is lit, and no larger one drops it: it leads the line beside or under the phase, unless a
  row says it (`MoonTests.S21260_`). A form and a wording are chosen by the widest time, weekday, share and count of days
  (`MoonWords.Widest`, [S-22444]), so the card stands still from one night to the next (`MoonTests.S21261_`). Dates, shares and "in 15 days" are the app's one formatter's (`LocaleFormat`,
  `Formatting.Percent`). Tests `MoonWordsTests.S21261_`.
- **[S-21262]** **The days round a full or new moon** are said by day where the observer is: yesterday, today, tomorrow, in two days
  by its weekday. A day with a name of its own is said by that name in the small boxes too ("Full today", "Full" over "Today"); yesterday's and
  tomorrow's give way to the weekday where they do not fit, today's never. Outside them the moon is waxing or waning, whatever the eight names still call it ([S-164]). Tests
  `MoonWordsTests.S21262_`.
- **[S-21263]** **Tonight, and the path**: up now until its set, up tonight from its rise, or "Not up tonight" with its next rise
  where the whole pass is by day; where it does not set or does not rise the line says so and there is no path. The path is the
  pass's real one from its rise at the card's left edge to its set at the right (`SkyTrack.Points`): the accent over its wash where
  the sky is dark (the sun under the civil 6°), quiet where it is light, a dot at now while the moon is up. Its axis says Rise, from
  180 wide Midnight, and Set, from 260 wide with its time; "Up all night" stands in a graph of 70 or higher when the moon is up from
  dusk to dawn. It is never higher than half the card's width ([S-21270]). A small tile says "Up until 12:12" before it says "Until"
  alone. Tests `MoonWordsTests.S21263_`.
- **[S-21264]** **The facts**: the coming full and new moons the answer does not name, each led by its own small disc, how much is lit
  now, the hours of dark sky, the set and a third coming phase. Beside each other tonight's facts are the first column and the coming phases the second, never
  mixed. What still grows is never "100%": only the day of the full moon is. Tests `MoonWordsTests.S21264_`.
- **[S-21265]** **The disc** (`SkyMoonDisc`, root [S-169]) is the only picture and is never larger than the frame's (32): a larger card
  says more, it does not draw a larger moon. Every box has it but one: from 40 wide a box too small for both has the reading alone,
  which says what the disc shows. Tests `MoonTests.S21265_`.
- **[S-21266]** **The title bar** is the lists' own (`IHeaded`, root [S-20160]..), over a card of at least 160 by 130; its settings are
  the lists' lines.
- **[S-21267]** **Size**: a new one 300 by 160 with its bar, 300 by 130 without (`MoonLayout.Sizing`); any other box is the card's.
  Tests `MoonTests.S21267_`.
- **[S-3108]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance ([S-3723]) and the title bar's
  lines, then behind a divider **Location**, the sky's shared search ([S-3101], as the Sun's [S-3107]).

Needs a manual pass: the card while the moon is up on the live desktop (showcase views, [S-1810]).
