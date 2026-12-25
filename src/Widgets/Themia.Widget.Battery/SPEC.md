# Battery

The module `battery` ([S-6911]): how long this PC's battery lasts, on the meters' card (the root's [S-20950]..[S-20965]: `MeterFrame`, `MeterLayout`,
`MeterFacts`). Its other facts one by one are `batteryFacts`, and the ready-made groups "Battery" and "Battery details" put it over them. Its tags
are this file's alone; the root `SPEC.md` holds the SDK's `BatteryRules` ([S-1180] the charge and the no-battery decision)
and `BatteryDetailRules` ([S-2425] the times to full and to empty).

Owning files: everything in this folder: `BatteryModule.cs` (descriptor, sizing, menu lines, view factory, JSON context),
`BatteryConfig.cs` (its title bar, its time span, what it asks the hub), `BatteryAnswer.cs` (the time it has and its words), `BatteryCourse.cs` (what the
hour behind says), `BatteryFacts.cs` (all of it as the card's facts), `BatteryView.cs` (the card over the hub's battery), `Samples/`
(the gallery's sample: a made-up battery), `Preview/` (Debug renders: `--state sample|charging|low|last|widest|unestimated|held|filling|started|waiting|unavailable`),
`Localization/Locales/` (its own `BatteryStr`). Tests: `Tests/BatteryTests.cs`, `Tests/BatteryOpenTests.cs`, `Tests/BatteryAnswerTests.cs`,
`Tests/BatteryCutTests.cs`.

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-21440]** **The time it has** (`BatteryAnswer`): on battery Windows' own estimate, else the pack's (its drain over what is left);
  charging the pack's time to full. An estimate that is not positive or past two days is noise and none. Without one no time is said
  and nothing is made up. Its standings: not read yet, not answered, no battery, no charge said, on battery, charging, fully charged,
  plugged in and held.
- **[S-21441]** **Its words** (`BatteryWords`), each list from the longest wording to the shortest: "3h 41m left" with "Lasts until
  14:23" (the clock as this PC will show it, none from a day on, where the time left says it), "1h 2m to full" with "Full at 11:44" (shorter "Full 11:44"): every wording says the time, none falls back to the state;
  without an estimate the charge with "On battery", "Charging", "Fully charged" or "Plugged in, not charging"; without a charge why, in the figure's place ([S-20967]). Its times are the
  app's one wording (`Formatting.Duration`, `LocaleFormat.Time`), the least one minute.
- **[S-21442]** **What the hour used** ("13% used in the last hour", charging "35% gained in the last hour"): the held series' first charge
  against its last, over the minutes it holds; nothing with under a minute held, with no change, or where the charge went the other
  way (just unplugged after a charge). The hub keeps the series from the readings the widget asked for before, one a second: 3600
  points in memory, no further read of the battery.
- **[S-21443]** **The way ahead**: from the charge now a straight line to empty (charging: to full) at the estimated moment; none without an
  estimate. The rule is the SDK's (`ChargeCourse`, [S-21460]).
- **[S-21444]** The leading figure and the track turn Critical at or under 20 % (`BatteryAnswer.Low`, Windows' battery saver's default) while it is
  not charging; at every other charge neither has a colour but the text's and the accent.
- **[S-21445]** **One design**: the item's Row, Thin row and Tile, and the choice of its parts, are gone. A placed battery that still names one
  (`base`, `hiddenParts`, `partOrder`, an older `style`) loads as the one design in its box, the key dropped with one repair line ([S-1050]).
- **[S-21446]** **Its card** (`BatteryFacts`): the time leads in Big 28 ("3h 41m left"), the charge at its end, "Lasts until 14:23" and "13% used in the
  last hour" (shorter "13% used in 1h", without its span only under a legend) under it, the graph at the foot (0 to 100 %, a dot at now, the way ahead dashed; its legend "Last hour" and "Empty" or "Full").
  Without an estimate, and in the forms with one figure (under 90 high, under 100 wide), the charge leads and the time is the line beside
  the name; such a row has the track in the graph's place. The two never stand large together. In those forms both are said wherever they
  have room (from 60 wide in two lines, from about 90 in one): the word "charge" goes first, in a low card the name too, then the words round the time ("3h 41m"). Without a charge: why, nothing else.
  Its first two rows stand from 200 high, before the graph grows. Every live figure is held at its widest (`BatteryWords.Widest`, a time's parts at two digits, "25m" and "3h" as wide as both parts), so the card's form never follows the time left.
  300 × 130 on a new card; its name has no short form: where it does not fit, the figure stands alone. Its page has the **Time span** ([S-20965]) and no style.
- **[S-21447]** **Its rows**, each only where the pack says it: Power drawn now (Power taken now while charging), whole watts from 10 on, Energy left (Energy while charging)
  "52 of 67 Wh", Health "95% of new", Charge cycles.
- **[S-2022]** A click on the card ([S-2000]) opens Windows' Power & battery page (`ms-settings:batterysaver`); the module
  decides it (`BatteryModule.Opens`); the frame lights the whole card ([S-20958]); with roll-up on, a click on
  the title rolls it.

Retired: [S-6272] (the Number, Battery and Ring styles), [S-17182] and [S-17183] (the device item and its three forms).

Needs a manual pass: the card on a laptop (charging with a rate, discharging, full on mains) and on a desktop with no
battery.
