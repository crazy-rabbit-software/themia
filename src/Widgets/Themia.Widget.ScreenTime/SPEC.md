# Screen time (how long the day was)

The module `screenTime` ([S-6911]): the time of a day over the one tracker, in six styles. The root `SPEC.md` holds what the screen-time
widgets share ([S-450], [S-454], [S-458], [S-459], [S-3310], [S-3321]..[S-3325], [S-3355], [S-21140], [S-21142]) and the card every system widget
has ([S-22600]..[S-22613], [S-22690], [S-22691]). Its apps as a list are a widget of their own, `screenTimeApps`
(`src/Widgets/Themia.Widget.ScreenTimeApps/SPEC.md`, [S-7400]).

Owning files: `ScreenTimeModule.cs` (descriptor, size, the JSON context), `ScreenTimeConfig.cs` (the settings), `ScreenTimeMenu.cs` (the page),
`ScreenTimeFacts.cs` (what the title bar says and the graph draws, pure), `ScreenTimeView.cs` (the view, over `MeterFrame`), `Samples/`, `Preview/`
(Debug renders: `--state sample|hovered|selected|packaged|windows|12m|23h59m|168h|empty|off`), `Localization/Locales/`. Tests: `Tests/`.

- **[S-11500]** **The question is "how long was today, and is that usual?"** Its name is "Screen time", in a narrow title bar the short one.
- **[S-22650]** **Six styles** (`ScreenTimeStyle`; owner, 2026-12-25, WR-210): 7 days (a new card's), Bar, Gauge, 7 days with the usual line, 30 days, By app.
  A stored style of an older build or `period` is dropped loudly. Tests `ScreenTimeTests.S22650_`.
- **[S-22651]** **The title bar says the day's time at its right end**, in every style, held at "23h 59m" so nothing beside it moves; the body is the graph and
  says none of it. With the title bar hidden, or on a card too small for it, the graph is alone. What is usual is on hover. Tests `ScreenTimeTests.S22651_`.
- **[S-22652]** **A bar a day**, from nothing up, the longest as high as the field, the day shown in the whole accent and the others quiet. A day without use
  keeps a foot of 2 in the track's colour. A bar's whole column answers the pointer: its date and time on hover; a click shows that day (today's: back to today). Tests `ScreenTimeTests.S22652_`.
- **[S-22653]** **Against what is usual** ([S-21140]). Bar and Gauge are the system widgets' ([S-22612], [S-22606]): the usual time stands at 62 % of the length, past
  it the track and what is filled are Caution. With nothing usual yet the whole is twelve hours, without a region. 7 days with the usual line has one line, 2 high, across the
  bars at the usual time, which belongs to their scale. Tests `ScreenTimeTests.S22653_`.
- **[S-22654]** **30 days**: a bar a day; the last 14 in a field under 200 wide, or those that end with the day shown. Tests `ScreenTimeTests.S22654_`.
- **[S-22655]** **By app**: each day's bar in four parts over each other, the week's three busiest apps from the foot and all the others, each app in
  its icon's colour (root [S-22691]), the others grey. Tests `ScreenTimeTests.S22655_`.
- **[S-11501]** **Nothing recorded**: "--" and "Recorded while Themia runs"; no use in the days shown: that there is no activity yet. No graph. Tests `ScreenTimeTests.S11501_`.
- **[S-11502]** Its page: the shared hidden apps ([S-3323]) on the Content tab, the style on the Layout tab. No period: the style says the span. Tests `ScreenTimeTests.S11502_`.
- **[S-11503]** **Links** ([S-3310]): it follows the view's `HoveredApp`/`SelectedApp`: the app takes the total's place, its name the title, its own time, usual and
  days. A hidden app, or one without use there, does not. It shows the day selected ([S-11928]), and a column is its day on the links: pointed at it publishes it, and it stays while the others step back for a day pointed at in another widget ([S-11924]); Left / Right step the day. Tests `ScreenTimeTests.S11503_`.

*(Retired 2026-12-25 with the one design, WR-210: [S-21144]..[S-21155]. Retired before: [S-3331]..[S-3336], [S-3340]..[S-3345], [S-11505], [S-11515],
[S-14282], [S-14284], [S-15772]..[S-15774], [S-15788], [S-15799], [S-17410], [S-17411], [S-19240]..[S-19242].)*

Needs a manual pass: the card on a live desktop (a real day's total and days, a click on a day, an app lit from Screen time apps, the keys
through the lease), never in a render or a test, which track nothing.
