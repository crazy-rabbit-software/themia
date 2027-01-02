# Clock

The module `clock` ([S-6911]): the time in four styles (Digital, Analog, Flip, Words), in a zone of its own with that zone's city; the
date is the Date widget's (`src/Widgets/Themia.Widget.Date`, root [S-12805]). Its tags are this file's alone; the root `SPEC.md` holds
the host's sections (styles [S-6000]; the flip card [S-6740], `FlipCard` in the SDK; a face's lines [S-21472]; alignment [S-6580];
the family's steps [S-6700]; the regional clock [S-3770]).

Owning files: everything in this folder: `ClockModule.cs` (descriptor, natural sizes, JSON context), `ClockConfig.cs`,
`ClockFormatter.cs` (the reading, the city's line, what the plan is given), `WordClock.cs`
(the zone table and picker), `ClockView.cs`, `ClockMenu.cs` (its page's lines), `Preview/` (Debug renders),
`Localization/Locales/` (its own `ClockStr`, the word clock's rules among them); in the SDK `Faces/ClockPlan.cs` (what a card
holds of each face) and `Faces/DialPlan.cs`. Tests: `Tests/`, and `ClockPlanTests` and `ClockBoxTests` (every rule over the boxes, a class a face and ground) in `tests/Themia.Core.Tests`.

- **[S-50]** 24-hour time is zero-padded; 12-hour time is not, and carries AM/PM. Midnight and noon
  read as **12**, not 0.
- **[S-51]** Hands sweep rather than step: the hour hand advances with the minutes, the minute hand
  with the seconds while the second hand is shown. A face without its second hand stands its minute
  hand on the whole minute, so the face drawn on the minute is right until the next one.
- **[S-52]** A clock asks for a **1-second** cadence only while it draws seconds ([S-6015]): the
  digits' or the analog face's second hand. Every other clock, an analog face with seconds off
  included (it woke every second for a hand it did not draw, CPU audit 2026-10-26), asks for a
  **1-minute** cadence, aligned to the minute by the shared ticker. The word and minimal styles
  never draw seconds, so they never wake for them.
- **[S-53]** An unknown or malformed time-zone id degrades to the local zone rather than throwing —
  this runs on every tick.
- **[S-54]** Formatting is done explicitly, not with culture patterns: the app builds with
  `InvariantGlobalization`, so culture format strings would not honour the config.
- **[S-6011]** The clock's styles ([S-6000]), `ClockConfig.Style` (`ClockStyle`, stored as `"style": "digital"`): **Digital**,
  **Analog**, **Flip** and **Words**, in that order (owner, 2026-11-17: "the clock widget should not have a date style as this
  should be moved into its own widget": the date is the Date widget's, root [S-12805]). Each is a face of its own over the whole card, without a
  title bar ([S-21473]). A new card (`ClockModule.Natural`): Digital 260 x 80, Analog 170 x 170, Words 300 x 130, Flip 300 x 120;
  no Size (owner, 2026-11-20: "the size should not be settable, it is set by the size of the widget", [S-2449] retired).
  The settings (seconds, zone, offset, alignment) are the same for every style.
- **[S-6012]** **Flip**: a split-flap card per part of the time (hours, minutes, and seconds when
  shown; `FlipCard`, root [S-6740]). A card whose digits change on a tick turns over (folds away, 110 ms, and the new
  digits fold in, 170 ms); a config, language or size change redraws without a turn, and nothing turns while Windows'
  animation effects are off ([S-1010]).
- **[S-6013]** **Words**: the time as a sentence in five-minute steps, in the current language
  ("It's twenty to eleven", "Es ist zwanzig vor elf"), in the clock's own zone
  (`ClockFormatter.Words`), with the line under it ([S-21474]). Composed by `WordClock`
  ([S-6020]..[S-6024]).
- **[S-6015]** `ClockConfig.DrawsSeconds`: seconds are drawn (and asked for, [S-52]) only when they
  are on, the style is not Words and the card holds them (`ClockPlan.Seconds`). They are the clock's one part (SPEC PARTS, [S-19000]:
  `ClockPart.Seconds`, table `ClockParts`, left out on a new clock, `"hiddenParts": ["seconds"]`); their switch stands on
  the Layout tab itself, in no card of its own ([S-19003]).
- **[S-6016]** Any style may follow any other, in any order, with seconds on or off: the view lets go of what the last style built (the flip cards and the AM/PM caption they
  carry included) before the next one is laid, and never shows its error card for a style
  change. Covered by the Debug run `Themia.exe --check clock-style <outDir>`, which hands one live
  card every style after every other, both ways and to and from Flip, the seconds toggled on Flip
  at four sizes, and exits 1 on a fault (it did on Flip, another style, Flip again, before the fix).
- **[S-20058]** **A transparent clock has no padding, in every style** (owner, 2026-12-22, WR-127: *"the clock widget does not respect
  the no padding rule when showing with transparent background yet"*; root [S-20051], [S-20055]): its face is given the card's whole
  box on both grounds and its plan keeps the room, 12 a side (less in a small card, `FaceRules.SideOf`), none on a Transparent ground.
- **[S-6020]** `WordClock.Compose`: each language writes its own rules into its locale strings
  (its own `Localization/Locales/<code>.json`), never code. `wordClock.hours` is one or more hour forms (`;`
  between forms, `|` between entries), each 12 entries (index 0 is twelve, then one to eleven;
  indexed by the hour mod 12) or 24 (0 is midnight; so a language can say noon, midnight or a part
  of the day: 午前/午後, Thai's six-hour periods, Swahili's hours from 7 am). `wordClock.m00` ..
  `wordClock.m55` are one sentence per five minutes; in them `[h]` is the hour in form 1, `[n]` the
  next hour in form 1, `[h2]`/`[n2]` form 2, and so on. Grammar a word cannot carry alone (case,
  gender, article and verb agreement: "Es la una" / "Son las dos", the Turkish accusative and
  dative, the Russian genitive ordinal, Hindi's डेढ़/ढाई) lives in the form entries. The markers
  are not `{placeholders}`, so a language may name any form in any sentence ([S-1105]).
- **[S-6021]** A time reads as the **nearest** five minutes (10:13 is "quarter past ten", 10:58
  "eleven o'clock", 23:58 midnight's "twelve").
- **[S-6022]** The sentence starts with a capital (Turkish `i` becomes `İ`); scripts without case
  are left as written.
- **[S-6023]** A malformed language (a form not 12 or 24 non-empty entries, a marker naming a form
  that does not exist) is never shown half-filled: that sentence is English, logged. Every
  language's strings are whole and fill all 288 steps of a day with no marker left (tested over all
  thirty).
- **[S-6024]** The type: a sentence is set on a step chosen by **every** sentence of the language's day (`WordClock.Day`), so it does
  not change size every five minutes, and on as few lines as it takes, evenly broken. The words every sentence of the language begins with
  ("It's", "Es ist") are drawn quieter: read off the whole sentences (`WordClock.Lead`), never a pattern of their own.
- **[S-665]** Clock: the face and, for a city, its one line ([S-21474]); the date is the Date widget's ([S-12805]). No week, day of
  the year or time zone line at any size (retired, [S-666]).
- **[S-1480]** Time zones are IANA ids (`Asia/Tokyo`) resolved through `ZoneCatalog`: an explicit
  IANA → Windows table frozen from Windows' own `timezoneMapping.xml` (CLDR), because under
  `InvariantGlobalization` .NET cannot convert IANA ids (no ICU) while Windows ids always resolve.
  Unknown or missing zones resolve to null and the clock falls back to local [S-53]. A test checks
  every Windows id in the table resolves on the machine.
- **[S-24320]** Cities of Alberta, British Columbia and Manitoba run on the zones Windows gave these provinces in 2026
  (`Alberta Standard Time`, ...); on a Windows without them on the zone each was split from (`ZoneCatalog.Before`), as its own
  clock does.
- **[S-1481]** The zone picker is a search over every listed city (one per place: old names such as
  `Asia/Calcutta` resolve but are not offered; the plain offsets by [S-24325]), cities starting with the query
  first, with "Current: <places>" (unset = local) always first. Enter takes the best match.
- **[S-24325]** A search for UTC or GMT finds the plain whole-hour offsets, UTC first, then from UTC-12 to UTC+14 ("GMT -12" is "UTC-12"),
  for a place without a city in the list (Baker Island) and for who thinks in offsets. An empty search does not list them. A clock on one is
  labelled as it reads ("UTC-12"; the id's own sign, `Etc/GMT+12`, is the other way round).
- **[S-1482]** The label (original S-07/S-18/S-19): the city of a chosen zone, else none (a clock on
  the machine's own zone has no label), the first part of the line under the time ([S-21474]).
  A name of the user's own stands in its place ([S-25141]). Deliberate difference: choosing any city labels the clock, even one in the machine's own Windows
  zone (a Windows zone covers many cities).
  *(Retired, user request 2026-10-19: a label of the user's own over the time, `customLabel`, its
  menu line and its 40-character cap. Back as the clock's name on his word of 2027-01-02, [S-25140]: on the line that is there, not as a
  line of its own over the time. A stored `customLabel` is an unknown property and is not read: no release of this app wrote one, and who had
  one saw it go; a file of Themia 1 brings its own, [S-25144].)*
- **[S-1483]** The AM/PM marker counts towards the readout's width by its own glyphs (`ClockFormatter.WidestMeridiem`): Tamil's
  "பிற்பகல்" is about four times as wide as "PM".
- **[S-1484]** Alignment Left / Centre / Right for the whole face and its line (original S-25/S-26),
  centred by default; set on the properties panel as every widget's alignment is ([S-6580]), not on
  the clock's page. Beside a dial or a day on a strip the words read from it outwards, left-aligned.
- **[S-1485]** Offset None / From UTC ("UTC+2", "UTC+5:30", "UTC−3", minus as U+2212) / From local ("8h ahead"), what a city's line
  says after its name ([S-21474]); offered while a city is chosen ([S-20386]).
- **[S-1486]** `ClockConfig.Repair`: unknown enum values and unknown zone ids are repaired to
  defaults on load, each logged.
- **[S-1478]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under Style, what the style draws ([S-6074]): its parts' card, Details, holding Seconds
  ([S-19003], no Size, [S-2449] retired); then
  Appearance ([S-3723]), a divider, and **Timezone**, a search
  ([S-3722]), after the clock's **Name** ([S-25140]): the machine's own zone first as "Current: …", the cities that match after it (40 at
  most, each with its offset now), the chosen one with the dot, a pick stores the IANA id; after it
  on the same level Offset (None / From UTC / From local; user request 2026-10-19: what is shown is
  chosen on the first level, never inside a search). The 12- or 24-hour clock every widget tells time
  on is the **Time format** on the page of a style with figures (Digital, Flip), one value for all widgets ([S-24372]). (Tests `ClockMenuTests`.)
- **[S-5300]**..**[S-5304]** *(Retired by [S-12805]: the clock's Date style went to its own widget again,
  `date`, [S-10800]; a stored `"style": "date"` is repaired to Digital like any unknown style, [S-6004], and a
  stored `showDate` is an unknown property, not read, [S-1050].)*
- **[S-23300]** **A click on the clock does nothing** (owner, 2026-12-25: "you should not be able to click the clock to open the windows
  clock"): it opens nothing and does not light under the pointer. Test `ClockOpenTests.S23300_`.
- **[S-15802]** **A zone this Windows lacks keeps the face and says why** (WR-10): a clock whose chosen zone does not
  resolve (`ClockConfig.ZoneMissing`: unknown, or missing on this Windows) tells local time ([S-53]) and says so in the city's
  place, "Zone not found, local time" (`ClockFormatter.City`, `clock.zoneMissing`), with nothing after it. The Debug state `noZone` draws it.
- **[S-20386]** **An offset only beside a city** (WR-136): this PC's own time has no line to say it in, so Offset is offered while a zone is
  chosen (`ClockConfig.ShownSettings`), and going back to this PC's zone sets it to None (`ShowZone`). Test `ClockMenuTests.S20386_`.
- **[S-21473]** **The clock's plan** (`ClockFace`, in the SDK, pure): each style's face for a card's width and height, every place a whole DIP. The
  time stands on the largest step (20, 28, 40, 68, 96, 136) whose block fits, never on a size between and never scaled (on a Transparent ground it is fitted, [S-21481]): on one line, or the
  hours over the minutes where that is a larger step, so Digital stacks by itself in a tall card. AM or PM keeps the step's own unit, the
  seconds the step at the regular weight; where the card does not hold them the seconds go first, then what the city says, then AM and PM, and the time stays whole
  ([S-21472]). The seconds join from figures of 28 on (in a strip where the card it grows into has those), in a card that draws the time no smaller for them, and stay in every larger one. The time is `LocaleFormat.Time`'s own, its separator too. It stands in the card's middle. A larger card never draws the time smaller. Under 40 wide every style is two hands; Flip and Words are the figures
  in a card too low or narrow for them. **Analog** ([S-24411]): the dial alone, in every card.
  **Words**: up to four lines, on the largest step that holds every sentence of the day whole; no sentence is cut. **Flip**: leaves of 1.4 by 1.3 of their figures,
  side by side or one over the other, by the card alone: a city's name has leaves of 20 where it leaves no room for those of 28; the seconds of the figures in a card too low for leaves stand only where the leaves of a higher card hold them, so they never leave as it grows. Tests `ClockBoxTests.S21473_` walk 20 to 800 on both axes, in 12 and 24 hours, with seconds and a city, on both grounds.
- **[S-24411]** **The analog clock never writes the time** (owner, 2026-12-26: "for the analog clock it should not show the time as text"): its hands
  tell it, at every size, in the lowest strip too; no figures and no AM or PM. The dial fills its card. A city of its own stands under it or
  beside it, whichever leaves the larger dial: first all that the card's width has room for (the name, the day there, how far ahead), so a higher
  card never says less, then the larger dial (`ClockFace.Analog`, `FaceGrowth.Hold`). Tests `ClockAnalogBoxTests.S24411_` over every box to 800.
- **[S-21474]** **A city's line**: the zone's city, then how far it is from this PC's time and, where its date is another, "tomorrow" or "yesterday" first:
  "Tokyo · tomorrow, 8h ahead", half hours and quarters whole ("4h 45m ahead"), the offset left out before the day, the day before the
  city. The day is one comparison of the two dates (`ClockFormatter.Relations`). In a low card the city stands at the left inset and the time ends at the right one.
  A name too long for 14 is 12 before it is cut, and in the least row (from 80 by 20) it is cut to what the time leaves before it is left out. A zone this Windows does not know is said in the longest wording that stands whole ("Zone not found, local time",
  "Zone not found", "No zone"), or not at all; a larger card never has a shorter wording, and beside a dial a sentence may stand on two lines. A clock on
  this PC's own zone has no such line unless it has a name ([S-25141]). Tests `ClockCityTests.S21474_`.
- **[S-25140]** **A clock may have a name** (owner, 2027-01-02: "you should also have the option go give a clock a name that is shown somewhere,
  optionally"): `ClockConfig.Name`, typed on the Content tab before the zone, empty on a new clock, and then everything is as without it. The
  empty box says what stands there instead, the city or None. Kept on one line (a break is a space), trimmed, at most 40 UTF-16 characters, cut
  between letters, never inside an emoji or a letter with its marks (`CleanName`); one with nothing to see in it is none. Tests `ClockNameTests.S25140_`.
- **[S-25141]** **It stands where the city does**, in every style and at every size by that line's own rules ([S-21474], [S-21473]): what the line says
  after it stays ("Mum · tomorrow, 8h ahead"), a long one is cut, a card too small for a city has none. A clock on this PC's own zone has the name alone.
  A zone that is not found is said in its place ([S-15802]). Like an alarm's name it is the widget's own words, on no list and no page's head. Tests `ClockNameTests.S25141_`.
- **[S-25142]** **The city is not lost under a name**: it is the line's tip, and a screen reader says it after the line; a name that is cut is whole in the tip,
  the city under it. None where the name is the city's. Tests `ClockNameTests.S25142_`.
- **[S-25143]** **A name has a direction of its own** (Unicode's isolate round it), so the figures of "8h ahead" stay with their words beside it. A line that begins with a
  right-to-left name is read from the right as a whole, the name first. Test `ClockNameTests.S25143_`.
- **[S-25144]** **The label of a Themia 1 clock comes over as its name** ([S-24713]), unless it only said the city. Test `ThemiaOneImportTests.S25144_`.
- **[S-21481]** **A Transparent clock is fitted to its box** (owner: "the clock widget does not respect the no padding rule when showing with transparent
  background"): with no card drawn, the room a step leaves reads as padding. The steps still decide what is said there, as on a card; the time then stands on the
  largest whole size at which it is whole with its AM or PM and its seconds, on one line, over two, or beside its city, whichever is the largest
  (`FamilyType.Fitted`, the family's one size that is no step), so the figures stand no more than 4 from the nearer pair of the box's edges, a pixel or two kept for
  what round figures reach over their line, and the room its first digit and its last letter keep at their own sides let over the box's ends. Flip's leaves are fitted the same way; Words takes the largest size at which every sentence of the day stands whole, so a
  short sentence, or one that breaks between two sizes, stands further in. A city's line stays on the steps, by the box's height. Where a fact joins, the
  time gives way to it; between boxes that say the same a larger one never draws it smaller. On a card the steps stay. Tests `ClockBoxTests.S21481_`, `ClockPlanTests.S21481_`.
- **[S-21475]** **Cut styles**: a clock saved as Stacked, Minimal, Thin row, Row or Tile is Digital, the default an unknown style is repaired to, logged ([S-6004]):
  it stacks by itself in a tall card and names its city in a low one.
- **[S-21478]** **The dial** (`DialPlan`, pure; `DialView`): the quarters from a side of 28, the hours from 60, the minutes from 120 and the numerals from 170, its
  hands thicker in steps, the minute hand short of the numerals, the second hand in the accent; at most 300. A dial alone stands in the card's middle.
- **[S-24903]** The clock's sample is the sample day's time on this PC: a clock of another city shows the time it is there at that
  moment, so several cities side by side differ as they do on the desktop.

Needs a manual pass: every style at every tier on the live desktop (showcase views, [S-1810]); a
flip turning over on the minute; the zone picker with a live search.
