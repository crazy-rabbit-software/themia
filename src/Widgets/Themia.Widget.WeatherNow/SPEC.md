# Weather summary (WEATHER)

The module `weatherNow` ([S-6911]), named **Weather summary** ([S-13904]): the weather's **reading** where the user
says they are, from open-meteo: the sky, the temperature, the condition. An atom ([S-11170]..[S-11172]: the old card's
readings are the weather facts, a widget a fact ([S-13900]), the old card the ready-made group "Weather"); its id stays
`weatherNow`. Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what
the weather widgets share (the request [S-720], the place [S-728], [S-2260], the stored
answers [S-729], Refresh [S-730], the place row [S-2840]..[S-2853], the glyphs [S-733]; the background
web sync [S-2663]; the family's blocks [S-6702] and the online widgets' state row [S-6734]).

Owning files: everything in this folder: `WeatherNowModule.cs` (descriptor, view factory, JSON
context), `WeatherNowConfig.cs` (with its styles), `WeatherNowView.cs` (it reads the reading through
`IWidgetHost.Weather`, the SDK's `SkyFeed`), `WeatherNowStyles.cs` (each style's sizes, Standard's item shape),
`WeatherNowItems.cs` (Standard's item),
`WeatherNowMenu.cs` (its properties-menu lines), `Preview/` (Debug renders: `--state
sample|stale|failed`, the SDK's `SampleWeather` at `SamplePlace`), `Localization/Locales/` (its own
`WeatherNowStr`). Tests: `Tests/WeatherNowTests.cs`, `Tests/WeatherNowMenuTests.cs`,
`Tests/WeatherNowOpenTests.cs` (run by `tests/Themia.Modules.Tests`).

- [S-722]: moved with the readings into the weather facts family's `SPEC.md` (`Themia.Widget.WeatherFacts`).
- **[S-13904]** Its name is **Weather summary** in the catalogue, the add page and the selection's page, in every
  language (owner, 2026-11-19: "the weather widget should be called weather summary or similar", when the weather facts
  became a widget a fact, [S-13900]); its id stays `weatherNow`. Test `WeatherNowTests.S13904_`.
- **[S-723]** **Standard is one item of the item base** ([S-16957], `ItemFace`, `WeatherNowItems`; owner, 2026-12-08, of the
  single readings: "Same anatomy as the device widgets: icon, name + detail line, big value right ... Fixed sizes, no giant
  icons"; a single reading's title is "the kind's own name ... over one detail line"): the sky's glyph, the kind's own name as
  its title ("Weather summary", `WeatherNowItems.Title`), the condition leading its line with how it feels and today's high
  and low ("Overcast · Feels 8° · 13° / 6°", a part the reply has none of left out), the temperature with its unit as the
  reading at its end. No bar: a temperature is no share. The place is never named ([S-12801]). No reading (WR-10, WR-11):
  the same two-line item, the weather glyph, the kind's name over why as its line and "--" at its end with the unit a
  reading has ("°C", [S-12813]); never the glyph and a status line alone; a reading kept through a failed refresh: the status's problem glyph
  over the top end, the item's parts ending before it. (Before 2026-12-08: the sky leading the temperature on 28, the
  condition under it, scaled as one; that was retired with the ladder, [S-11100].)
- **[S-11100]** **What it shows** is the reading and nothing else, the same at every size in its range: in Standard the
  item of [S-723]; in Large icon and Minimal the temperature as the Readout on the family's 28 ([S-2449], [S-6702]) with
  its unit, the condition the Caption under it (Large icon), the sky's glyph per [S-6160]'s style. The readings are the weather facts'
  ([S-11105]), the days the forecast's: never drawn here. A reading kept through a failed refresh
  stays and the status's problem glyph over its top end says so ([S-7042], [S-12481], [S-16433]); with none, the
  face stays and why is its compact line ([S-16455]). The condition stands alone on its line ("Overcast"): the place
  is the group's Header widget's to name, once ([S-12801], [S-9604]). The reading keeps the inset at its
  sides and foot, so it is centred in what the sizing counted ([S-12800]); in a group it stands against a
  side a mate joins, its foot's inset gone there ([S-12483]).
- **[S-11101]** **Sizes** (`WeatherNowStyles.Sizing`): Standard one item tall (the item base's one face,
  `ItemLayout.Face`: 60), from the least that holds the sky, the start of its line and "-18°F" to a relaxed most, a new one
  300; extra width is room between the texts and the temperature; it does not scale as one. Large icon and Minimal one
  height each (the inset 12, its content, the inset 12, up to whole cells, [S-17840]): Large icon 80 (the 48 glyph beside a 52 block), Minimal 60 (the 28
  alone); a new one 200 (Minimal 140), scaled as one down to where its smallest text is 9 with every part drawn and the mark beside it ([S-17842]: Large icon 170 × 70, Minimal 120 × 40); past 320 the
  card is only empty. A condition longer than the card ends in its ellipsis.
- **[S-6160]** The reading's styles ([S-6000]), `WeatherNowConfig.Style` (`WeatherNowStyle`):
  **Standard** (the item, [S-723]),
  **Large icon**
  ([S-6161]) and **Minimal** ([S-6162]), in that order. Nothing is offered under Style.
- **[S-6161]** **Large icon**: the sky's glyph at 48 beside the temperature, the condition under the
  temperature, the pair in the content's middle ([S-12401]), centred unless the widget is aligned elsewhere ([S-6582]).
- **[S-6162]** **Minimal**: the temperature and its unit alone on 28, in the content's middle ([S-12401]), centred
  unless aligned elsewhere; no glyph, no condition.
- **[S-6174]** Its options are all on the properties menu ([S-3719]); it has no settings page. Style
  and Appearance ([S-3723]), then behind a divider **Location**, the weather family's search ([S-3722],
  `WeatherPlaceRows`, Clear location under it, [S-2848]). What it follows and does not set, the
  temperature unit (⚙ › Language & region) and the update interval (⚙ › Online updates › Weather), has no
  line, no link row either ([S-3590], [S-3749]). (Tests `WeatherNowMenuTests`.)
- **[S-2035]** A click on the card ([S-2000]) opens MSN Weather's forecast for the widget's place,
  in the UI language's market and the unit shown ([S-2006], `WeatherNowModule.Opens`); nothing while
  it has no place (it shows Set up then).
- **[S-16432]** *(Replaced by [S-16447]: why as a Caption line at the foot at its own size kept the block from filling its
  card, T36/B39 at 300 × 164, the line a 122 × 16 box under a 270 DIP cloud at 900 × 300.)* A released hold forgets its
  mark (`HoldMark.Forget`), so a readout held once is judged by what it draws again.
- **[S-16447]** **No reading keeps the face, drawn as a reading's** (WR-10: "the widget keeps its face ... and says why
  in a compact line"; WR-1, WR-5: the face as large as the sample's): the style's face stays (`WeatherNowStyles.Unread`):
  the sky unknown (beside it at 48 in Large icon), the reading "--" with its degree, disabled; Standard keeps its item
  ([S-723]). Not set up says nothing more (the card's Set up row). Test `WeatherNowTests.S16447_`. (How large
  it is drawn and where its why stands: [S-16455], [S-16456].)
- **[S-16453]** *(Replaced by [S-16455]: why laid in the place of the face's empty, scaled line under stood on that line's
  baseline at the foot, 139 DIP under the reading at 900 × 300, 165 at 520 × 600.)*
- **[S-16455]** **No reading: the face and its why one block, centred** (WR-7: "Keep them together"; WR-5, WR-10: "says why
  in a compact line"; the fourth audit of 2026-11-23): why ("Can't reach the service") is one Caption line at its own size
  (never scaled with the face, never widening it) in its band right under the face (`WhyLine.Band`, the gap and the line),
  the face standing on it; the height the face leaves is shared alike over the face and under the line
  (`WhyLine.Spare`, the text kinds' rule, [S-16445]), never between them. The face fills the card over the
  line as a reading's does (WR-1, WR-4; at least as large as the sample's): it stands on its sky's ink, and Minimal's "--"
  is held to a reading's figures (`WeatherNowStyles.UnreadHold`, "00" and the degree), never blown up by the dashes' thin
  ink. The line stands where the card's content room holds the face at its own size over the band and a sentence across
  (`WeatherNowStyles.WhyUnder`, `UnreadInk`, `WhyLine.Fits`: the why never makes the face smaller than a reading's at its
  step); else [S-16456]. Why is always the face's tooltip too. Tests `WeatherNowTests.S16455_`.
- **[S-16456]** **The least card keeps the mark beside the face** (WR-10: "says why"; WR-14; the fourth audit: at 39 × 32
  no reading drew "--" and said nothing, a stale reading dropped its glyph): each style's least (`WeatherNowStyles.Least`,
  its sizing `Scaled`) is its main reading at the legibility floor ([S-12833]) and the status mark's room beside it, kept at
  its start too so the centred reading stays centred ([S-16454]; `WeatherNowStyles.MarkRoom`), so the mark never gives way in a card of the kind's range: a stale reading keeps it, and
  where a card cannot hold the why's line (`WhyUnder`) no reading says why by the same mark beside "--", its tooltip the
  why; in a content shorter than the mark it stands centred on it. The reading's unit still gives way at the floor (WR-7's
  "9" alone at 39 × 32): drawn there it would be 4.5 DIP, under the legibility floor ([S-12833]: no
  text drawn under 9). Test `WeatherNowTests.S16456_`.
- **[S-16454]** **The summary centres until an alignment is chosen** (docs/WIDGET-RULES.md, owner 2026-11-20: "Centred
  is fine", the leftover on the other axis shared alike on both sides): every style's default alignment is Center
  (Standard, an item since 2026-12-08, takes none: its parts stand where the item base puts them); beside the status mark ([S-16433]) a
  centred block keeps the mark's room at its start too, so it stays in the middle. Left and Right stay the person's
  choice ([S-6580]). Tests `WeatherNowTests.S16454_`, `ContentAlignmentTests.S6582_`.
- **[S-16433]** **The problem glyph never stands over the reading** (WR-14: a face scaled down stays read): a reading kept
  through a failed refresh shows the status's problem glyph over the card's top end corner; where the block would stand
  under it the block's room ends the glyph's width sooner, and where the room left beside it cannot hold the block at its
  floor the glyph gives way and its lines are the face's tooltip (`WeatherNowStyles.Mark`: Clear, Beside, Yields;
  `MetricRules.UnderMark`); the kind's least holds the mark beside the face ([S-16456]), so it gives way only under it.
  Test `WeatherNowTests.S16433_`.
- **[S-16434]** **The card lights under the pointer** (WR-13, [S-15745]): it is one item that opens MSN Weather on a click
  ([S-2035]), so the item layer's hover fill lights it whole under the pointer and its pressed fill pressed (`OpensLight`),
  never in edit mode or while it has no place.
- **[S-12401]** **The reading fills the content** ([S-12400]): it is the content's one item, so a box
  taller than its style's height (whole grid cells) puts the room above and under it alike, never a band
  under it; across, it stands where its alignment says ([S-6583]).

- **[S-15020]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* A widget a part (`weatherSky`, `weatherCondition`, the facts' `weatherTemperature`).
- **[S-15021]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The sky as an icon kind (`weatherSky`).
- **[S-15023]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The condition as a text kind (`weatherCondition`).
- **[S-15024]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* The groups started with the three parts; they start with the summary again.
- **[S-15025]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay"; Weather summary is one widget again, [S-11100].)* A placed summary became its parts in place; the parts now fold back into it ([S-16200]).
- **[S-16200]** **The parts fold back into one summary** (owner, 2026-11-22: "before 19th. but the single metric widgets
  stay"): a state file's placed `weatherSky` and `weatherCondition` (the kinds are gone) become one Weather summary in
  place, once per group of touching parts (cells that meet along an edge, chained), its box the union of theirs, its id and
  place the first part's in the drawing order, at the first part's place in that order (`KindMerges`, `MergeFrom` of the
  removed kinds, [S-14713]). A `weatherTemperature` that touches such a group folds in with it (the temperature was the
  summary's own reading, so no second one stays beside it, `MergeFrom.Joins`); one that touches none stays the single
  metric it is. The card is then fitted to the summary's sizing as every loaded card is. One logged line a fold. Tests
  `KindMergesTests.S16200_`, `WeatherNowFoldTests`.

Needs a live pass: the widget against the real service, offline with a restored shelf, the first-run
desktop's bare large-icon reading.
