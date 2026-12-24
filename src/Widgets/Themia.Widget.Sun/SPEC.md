# Sun (SKY-SPLIT)

The module `sun` ([S-6911]): the sun's day where the observer is, as a sentence over the sun's own path. Its single times are the
`sunTimes` atom's; its id stays `sun`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections, the weather
group's frame ([S-21180]..) and the pair's shared rules (Sun and moon: the astronomy [S-160]..[S-169], a body's track [S-21270],
the two kinds and their shared place [S-3100], [S-3101]).

Owning files: everything in this folder: `SunModule.cs` (descriptor, view factory, menu lines, JSON context), `SunConfig.cs`,
`SunLayout.cs` (its size), `SunSky.cs` (what is so at a moment), `SunWords.cs` (what the card says of it), `SunCard.cs` (which
words the frame gets), `SunView.cs` (the path), `SunMenu.cs` (the shared place line, `SkyPlaceRows`), `Preview/` (Debug renders),
`Localization/Locales/` (its own `SunStr`). Tests: `Tests/SunWordsTests.cs`, `Tests/SunTests.cs`, `Tests/SunMenuTests.cs`.

- **[S-21250]** **What it shows** (WR-170..174): how long it stays light, and once the sun has set how long until it is up, as the
  weather group's answer; under it the day's length and how it changes; at the right end the event's own time over the other one;
  then the facts ([S-21253]) and the path at the foot ([S-21252]). All of it is computed on the PC from the place and the clock
  (`SunSky.Of`, pure), again every minute; nothing is fetched. The box alone chooses the form (the frame's, `AnswerPlan`). Tests
  `SunTests.S21250_` walk every box from 20 to 800.
- **[S-21251]** **Its words** (`SunWords`, pure, every sentence a whole translatable pattern): "Sunset in 5h 56m", from the sunset
  itself on "Sunrise in 9h 14m"; a span is rounded down and its last minute is "<1m", never "0m". Under it "8h 27m of daylight
  today", with "2m more than yesterday" where the day differs by a minute or more. A card with no room for the figure says the time
  in its line. The smallest forms each keep the reading of the one before: "5h", "5h left" (at night "9h dark"), "Sunset in 5h",
  then the time joins it. Where nothing rises or sets the least one says the day's light, "24h" or "0h", the others the state. A box that
  contains another says all that one says (`SunTests.S21250_`). A form and a wording are chosen by the widest time and length
  (`SunWords.Widest`, [S-22444]: no span is longer than the day or the night it stands in), so nothing moves as the minutes run down
  (`SunTests.S21251_`). A row too narrow for a time drops its AM or PM, never cuts it. Spans, times and dates are the app's one
  formatter's (`Formatting.Duration`, `LocaleFormat`). The line over a small box's reading has wordings down to one word ("Sunrise 8:11 AM",
  "Sunrise 8:11", "Rise 8:11", "Rise"; "Sunrise in", "Sunrise", "Rise"; "Light all day", "Light"), as the frame draws it whole or not at
  all. The sentence stands at one size by day and by night, in every season (M5 of the review of 2026-12-24): "Sunrise in 9h 12m" has "Rise 9h 12m"
  as its shorter wording, so that it has one the figure leaves room at that size, and every wording holds its room for either event a day away. Tests
  `SunWordsTests.S21251_`, `SunTests.S21251_`.
- **[S-21252]** **The path** is the sun's real one between its rise at the card's left edge and its set at the right
  (`SkyTrack.Points`), its top the day's own noon: what has passed the accent over its wash, a dot at now, the rest quiet. After
  sunset it is the coming day's, quiet and with no dot. Its axis says Sunrise, Sunset, and from 260 wide the noon with its time. A
  tile has the path alone, 26 high on its foot. It is never higher than half the card's width ([S-21270]).
- **[S-21253]** **The facts**: last light and first light (the civil dusk and dawn), the sunset in one month, how high the sun
  stands at noon, and in a higher card the sunsets in two and three months; at night the coming first light stands first. Beside each other today's facts are the first column and the coming
  sunsets (one, two and three months on) the second, never mixed. A date a
  month on that the month does not have is its last day. Tests `SunWordsTests.S21253_`.
- **[S-21254]** **Where nothing rises or sets** the answer is "Light all day" or "Dark all day", its line the date of the next sunset
  or sunrise; no figure and no path. Tests `SunWordsTests.S21254_`, `SunTests.S21254_`.
- **[S-21255]** **One look.** The day bar and the base styles (thin row, row, tile) went on 2026-12-23: a small or flat card has its
  own form of the one design. A saved widget naming one opens as the one look: the config has no
  style, so the name is not read, and the properties menu has no Style choice ([S-6002]). Tests `SunTests.S21255_`.
- **[S-21256]** **The title bar** is the lists' own (`IHeaded`, root [S-20160]..), over a card of at least 160 by 130; its settings
  are the lists' lines.
- **[S-21257]** **Size**: a new one 300 by 160 with its bar, 300 by 130 without (`SunLayout.Sizing`); any other box is the card's.
  Tests `SunTests.S21257_`.
- **[S-15809]** **A cleared place keeps the face** ([S-2848], [S-1881]): the Debug state `noPlace` draws the sun with its place
  cleared; the card says what to do about it ([S-15814]).
- **[S-15814]** **The Set up is the card's message** ([S-1862], [S-18670]): not set up, the card shows the message in the set-up tone
  in place of the face, laid in the whole card (owner, 2026-12-10, WR-44).
- **[S-3107]** Every option is on the properties menu ([S-3719]); there is no settings page: Appearance ([S-3723]) and the title
  bar's lines; then behind a divider **Location**, the sky's shared search ([S-3101]): the place's city (or its coordinates) at the
  line's end; under the answers Clear location ([S-2848]), Latitude and Longitude while there is a place, each a number in its range
  (root [S-20394], [S-171]).

Needs a manual pass: the card at sunset on the live desktop (showcase views, [S-1810]).
