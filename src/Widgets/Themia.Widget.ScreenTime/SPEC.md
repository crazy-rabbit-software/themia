# Screen time (how long the day was, and whether that is usual)

The module `screenTime` ([S-6911]): the screen time of a day, a week or a month over the one tracker, against what is usual, with its days as
bars and, as the card grows, its apps and its month. The root `SPEC.md` holds what the screen-time widgets share ([S-450], [S-454],
[S-458], [S-459], [S-3310], [S-3321]..[S-3325], [S-3355], [S-21140]..[S-21143]). Its apps as a list are a widget of their own, `screenTimeApps`
(`src/Widgets/Themia.Widget.ScreenTimeApps/SPEC.md`, [S-7400]).

Owning files: `ScreenTimeModule.cs` (descriptor, size, the JSON context), `ScreenTimeConfig.cs` (the settings),
`ScreenTimeMenu.cs` (the page), `ScreenTimeShown.cs` (everything the card can say, in words, pure), `ScreenTimeArrangement.cs` (what of it stands in a box
and where, pure), `ScreenTimeView.cs` (the view: it draws what stands), `Samples/`, `Preview/`
(Debug renders: `--state sample|hovered|selected|packaged|12m|23h59m|168h|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

## What it says

- **[S-11500]** **The question is "how long was today, and is that usual?"**: the time, what is usual for such a day ([S-21140]), then the days
  around it. Its name is "Screen time".
- **[S-11501]** **Its words** (`ScreenTimeShown`): a day says "Usually 4h 44m", "23h 8m in 7 days" and "Week before 24h 58m"; a week or a month its sum,
  "3h 18m a day" and the days before ("30 days before 107h 16m"). On a first day there is nothing usual and nothing before: those words are absent. A
  day without use yet reads "0m". Tests `ScreenTimeShownTests.S11501_`, `S21152_`.
- **[S-11502]** Its page: **Period** (Day, a new one's; Week; Month), then the shared hidden apps ([S-3323]). Tests
  `ScreenTimeShownTests.S11502_`.
- **[S-11503]** **Links** ([S-3310]): it follows the view's `HoveredApp`/`SelectedApp`. The app followed stands in the total's place: its icon and name in the
  title bar's end (small cards: its icon in the day's place), its time, its usual time, its share of the day, its own days. Left / Right still step the
  day. Tests `ScreenTimeShownTests.S11503_`.
- With the period Day it shows the day selected on the view, as far as its steps reach ([S-11928]).
- **[S-21150]** **One design, no style** (owner, 2026-12-23: styles cut freely, WR-170..174): the card's box decides what it draws, the user only the
  period and the title bar. Tests `ScreenTimeShownTests.S21150_`.
- **[S-21151]** A stored Style (`number`, `graphBehind`, `graphBelow`) or graph type is dropped loudly as an unknown key and the widget draws its one
  design; its period stays. Tests `ScreenTimeShownTests.S21151_`.
- **[S-21152]** **Nothing recorded** (no tracker): "--" in the tertiary role, "Recorded while Themia runs" under it, no steps and no bars; a small card says it shorter in the
  day's place ("Not recorded", "Off"). **No use in all the days shown**: "0m" the same way and one sentence ("No activity yet", of a past day or a window "No activity in this
  period"), no bars, no apps; the day can still be stepped. A card without the title bar says the day or days first, then the sentence where both have the room. Tests `ScreenTimeArrangementTests.S21152_`.

## Where it stands

All boxes are the whole card's, in DIP at the text size 100 %; a larger text size asks for a larger card. The rule
(`ScreenTimeArrangement`) is pure and returns placed parts (`ScreenTimeFace`), whole DIP each; the view only draws them.

- **[S-21144]** **A larger card never says less nor smaller.** Every card from 20 to 800 each way draws every label, name, app and part of the time at least as fully as those it contains; the days'
  sum alone stands where the days leave it room. From the smallest: under 60 wide the time alone, its rounded hours alone where that is what fits, never cut (20 wide the first form that fits now: "2h", "11", "108"; letters the app enlarged go back to their own size first; with less than 1.5 free at each side at 12 it stands at 9, and with less there too, as in the body of 16 a widget scale of 125 % leaves the least card, the kind's glyph stands); under 50 high one line,
  the day and the time, from 180 wide the name, the day with its usual, the time; 60 x 50 the day over the time, from 100 high the usual under them, from 100 x 100 the name over
  them all, from 160 high the days under them; from 100 wide and 50 high two lines, the days between them and the time where they have 48; from 120 x 100 the name, the time at 20, the day
  and its usual in four lines, the days beside them from 180 wide or under them from 160 high, named from 200; from 180 x 130 the panel ([S-21146]). The parts, the
  sizes and the form of the time (whole, its hours, their number) are chosen by the widest the words can get (`ScreenTimeShown.Longest`: "23h 59m", "24h", "167h 59m", "Wed, Nov 25"), never by the time or the day shown, and in every language: where a long one's whole time or usual has no room in the wider form, the card keeps the narrower one, and the whole time stands in smaller letters before only its hours do. The debug states
  `12m`, `23h59m` and `168h` show it. Tests
  `ScreenTimeArrangementTests.S21144_`, `ScreenTimeLanguageTests.S21144_`.
- **[S-21145]** **A new card is 300 x 130, its title bar counted**: the lists' title bar (`IHeaded`), kept from 180 x 130; at its end the day and its two
  steps ([S-454]), a window's length alone; narrow, the steps leave before the day, by the widest a day is called, so a step back never takes them from under the pointer; an app's name leaves before its icon. With
  the title bar hidden the panel has its room and its second line says the day ("Today, usually 4h 44m"), or, where the phrase has no room, a line of its own. Tests `ScreenTimeArrangementTests.S21145_`, `ScreenTimeShownTests.S21145_`.
- **[S-21146]** **The panel**: the time at 28, what is usual in Body under it. Under 200 high the days stand beside them from 148, at least 140 wide where the text leaves that (where a time at its longest leaves them under 40, it stands at 20; where it still does, the days stand under the text, unnamed), and the
  seven days' sum under them where it fits beside the days; higher, the sum and the week before stand at the right end of the time's lines and the days under them all, and from 280 high
  the first apps under the days, as many as leave the days the height of their times.
- **[S-21147]** **From 560 wide and under 260 high it runs sideways**: the text in a column of 196, the days, and from 700 wide the apps in a column of 236,
  where the days keep the room of every whole time over their bars ([S-21143]); so do both forms: a narrower card has those times.
- **[S-21148]** **From 560 x 260, where the days keep that room beside the apps (630 wide), it has two columns** (the longest languages, whose times would leave an app's name under 96 there, stay in one with the apps under the days): the time and the days at the left, from 380 high the last 30 days under them in a third of the room ("Last 30 days" and their
  average a day); at the right every app in a column of 236, without a heading, which would cost an app a lower card names; the last line "6 more apps" and their time when they do not all fit ([S-3351]), from the inset, without an icon's place. Tests
  `ScreenTimeArrangementTests.S21148_`.
- **[S-21149]** **An app's line** is 30 high: its icon at 16, its name, its share from 220 wide, its time.
  The share leaves before a name is cut for it.
- **[S-21153]** **Pictures lead a list only where there are any**: with no app that has one, the names start on the inset; with one or more, the others take
  the program glyph, so all names start alike. Holds for `screenTimeApps` too. Tests `ScreenTimeArrangementTests.S21153_`, `ScreenTimeAppsTests.S21153_`.
- **[S-21154]** **A chart takes the room that is left**, to the card's foot or to the apps that stand there; never taller than three times its own width (`ScreenTimeBars.Tallest`),
  past which its bars read as stripes. Tests `ScreenTimeArrangementTests.S21154_`.
- **[S-21155]** **A window's level line ([S-21143]) never runs through a time**, in a long language neither: it is open where a day's time stands, the first and last day's too, which are moved inside the chart.
  Tests `ScreenTimeArrangementTests.S21155_`.
- On a transparent card ([S-20056]) the content reaches the card's sides; nothing else changes. Tests `ScreenTimeArrangementTests.S21144_`.

*(Retired 2026-12-23 with the styles: [S-3331], [S-3333], [S-15774], [S-17410], [S-19240], [S-19241], [S-19242]. Retired before:
[S-3332], [S-3334], [S-3335], [S-3336], [S-3340]..[S-3345], [S-11505], [S-11515], [S-14282], [S-14284], [S-15772], [S-15773], [S-15788],
[S-15799], [S-17411]: the calendar, the donut, their own bars and the kinds folded into this one; the app is unreleased, no migration, [S-1050].)*

Needs a manual pass: the card on a live desktop (a real day's total and days, an app lit from Screen time apps, the keys
through the lease), never in a render or a test, which track nothing.
