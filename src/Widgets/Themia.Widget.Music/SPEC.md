# Music (Now playing)

The module `music` ([S-6911]): what Windows is playing, through its own media session, as **one widget** (owner,
2026-11-22: "i would rather have a few high quality versions of the now playing widget ... i would like to keep a
reasonable custmizability though, for the now playing widget for example i would like to be able to hide almost every
element separately, e. g. the pause play, next previous, artist, cover, etc. so the layouting engine underneath needs a
certain flexibility on this still."; later that day, of every widget: they "should ... keep their individuality", no
shared base; 2026-11-23: "now playing is still split into multiple widgets"). Its tags are this file's alone; the root
`SPEC.md` holds the host's sections and the session's and the rules' root tags: hide when idle [S-1464], the seek bar's
mapping [S-1465], the keys [S-1468] and the album line [S-1469] are the SDK's `MusicRules`; the WinRT session manager is
the host's (`MediaSession`, behind `IWidgetHost.Media`), the widget's one connection to it the SDK's `NowPlayingFeed`; a
folded part keeping what it showed is the load's ([S-16511]).

Owning files: everything in this folder: `MusicModule.cs` (descriptor, view factory, menu lines, the parts it folds back,
JSON context), `MusicConfig.cs` (its styles, its parts (`MusicPart`, `MusicParts`) and their repair, when it hides), `MusicWords.cs`
(what the face says), `MusicFace.cs` (every style as the bases' records, pure: the Side cover and the Strip the item bases'
item, [S-16518], Stacked, Full art and a cover alone the picture base's, [S-16522]), `MusicView.cs` (the item on its base or
the picture base, the session, the light, the art, the keys), `MusicMenu.cs` (its page's lines), `Samples/` (the add
page's picture), `Preview/` (Debug renders: `--state sample|playing|noArt|long|idle|noSession`), `Localization/Locales/`
(its own `MusicStr`, forty languages, its styles' and elements' names included). The bases and the
session's connection (`NowPlayingFeed`) are the SDK's. Tests: `Tests/MusicFaceTests.cs`, `Tests/MusicConfigTests.cs`,
`Tests/MusicMenuTests.cs`, `Tests/MusicOpenTests.cs` (run by `tests/Themia.Modules.Tests`); its config under the root's
rules is the module host's `MusicHostTests`, the owner's desktop folding back `ResetFoldTests`.

- **[S-16500]** **One widget, a few styles** (`MusicConfig.Style`, `MusicStyle`, `"style": "side"`; [S-6000]): **Side
  cover** ([S-16503], a new card's), **Stacked** ([S-16504]), **Full art** ([S-16505]) and **Strip** ([S-16506]), each a
  layout of its own of the same track and controls, scaling with its card without changing its arrangement. It reads the
  session through one `NowPlayingFeed` for the whole widget: one media session, one snapshot, the cover, the texts, the
  times and the transport at the same moment. It starts without a header. Tests `MusicConfigTests.S16500_`.
- **[S-16501]** **Every part hidden on its own**, on the parts' one contract (SPEC PARTS, [S-19000]..[S-19006]): `MusicPart`
  (the cover, the title, the artist, the album, the elapsed time, the progress bar, the length, previous, play/pause and
  next) and its table `MusicParts`; the config holds the parts left out, `"hiddenParts": ["album", "next"]`; a new card shows
  every one. On its page under the Style picker the parts' builder's cards of switches (`PartLines`, [S-19003]): Content (the
  cover, where the style draws one: never in Strip, `Offers`; the title, the artist, the album), Progress (the elapsed time,
  the progress bar, the length) and Controls (previous, play or pause, next); then Hide when idle ([S-1479]). Its face is
  its parts (`KeepsOne`): the last part shown cannot be switched off; a stored list with an unknown or repeated part drops
  it, loudly, and one that hides every part the style draws shows every one again ([S-19006]).
  Tests `MusicConfigTests.S16501_`, `MusicMenuTests.S16501_`.
- **[S-16518]** **The Side cover and the Strip are the item bases'** (owner, 2026-12-16, WR-101: "well you should basically
  move all to a similar design"; shown both beside their own layouts on 2026-12-17: "Take the rows"; `MusicFace`, pure,
  drawn by the SDK's `ItemFace`): the Strip is the thin row (30), the Side
  cover the row item (60), each one item that its card holds (`ItemBases.Face`: its height its item's, its width 220..520
  and never under its least, WR-17, WR-19). The track maps to the item: the cover is the row's lead (36, the picture in the
  lead's slot, the music glyph on the control fill without one; the strip draws none), the title (BodyStrong) and the artist
  and album (secondary) its lines (no title shown: the artist and album in its place, secondary; none: no name), the seek
  bar its slider part ([S-16519]; on the row item under the title and the artist on one line, `ItemSlider.KeepsSubtitle`;
  on the thin row between the name and the value, the name first, `ItemSlider.NameWhole`), the elapsed time and the length
  its value ("1:14 / 3:42", or the one shown; the quiet part, [S-16520]; held to the track's template, [S-16510]), previous, play/pause (the primary, in the accent) and next its controls at
  the row's end on its right inset ([S-16517]). Every part is an option (WR-81): one left out is none of the item's and its
  room closes. The card's least is what is left when its parts have given way ([S-16521]). Stacked and Full art draw
  this item on the picture base ([S-16522]), a cover alone the picture base bare ([S-16507]). Its light is the base's: the card lights as the one item while a click
  opens the player ([S-16509]). Tests `MusicFaceTests.S16518_`, `.S16501_`, `.S16517_`, `.S16508_`, `.S16510_`, `.S16520_`.
- **[S-16520]** **The natural holds an ordinary track whole, the times are the quiet part** (lead, 2026-12-16: "At its
  natural size the widget cuts its own sample"; "The times are louder than the title"): the card's natural width is its
  least and the room its middle needs past that to hold the line of an ordinary track whole (`MusicFace.Line`: 16
  characters, `OrdinaryName`, for each of the title, the artist and the album it shows, in Body by the family's
  `FamilyType.EstimateWidth`, the title's gap; on the row over the slider, on the thin row the name first beside the
  slider's least); a longer name still cuts with its ellipsis. The times are the base's text end
  (Body, regular) in the secondary role (disabled with no track), never the row's value type, held to the template as a
  reading is (`ItemEnd.Holds`). Tests `MusicFaceTests.S16520_`.
- **[S-16521]** **As the row narrows its parts give way, in order** (lead, 2026-12-16: the least came down to no more than the
  old Side's 226 and Strip's 327, so a card standing at 300 today still fits; owner, 2026-11-23: "move the action buttons on
  the right side of the text and right align them", "hide almost every element separately"): under the base's least for
  every part shown (`MusicFace.Need`: the line's start, the slider's least, the widest times, the transport) the times go
  first; under the least for what is left, previous and next (the transport's `Keep` 1); play/pause and the title stay last
  (`MusicFace.GiveWay`, `Fit`, the view drawing the parts its width holds). Between the steps the base gives way on its own:
  the artist and album cut by the line's ellipsis, the slider down to its least. A step that would leave the item nothing
  to draw is never taken. The item's least is what is left after every step, the line down to the slider's least travel
  (`MusicFace.Least`); Side and Strip hold the row's floor of 220 over it, the picture base takes it as the item's own
  ([S-16523], [S-18719]). Tests `MusicFaceTests.S16521_`.
- **[S-16522]** **Stacked and Full art are the picture base** (owner, 2026-12-17: "Take the rows", of the picture base:
  "Looks good"; SPEC PICTURE, [S-18710]..[S-18719]): the cover is the picture, cropped to fill, edge to edge with the card's
  corners (the music glyph on the control fill without one, [S-16508]); the item is the Side's row item ([S-16518]) without
  its lead, one mapping with one parameter (no lead where the cover is the picture): **Stacked** stands it under the
  cover, **Full art** over the cover's foot on the base's scrim, where it reads as on its card. Its parts give way by
  [S-20874]; a part hidden closes its room; with the cover hidden there is no picture and the item is the card
  ([S-20881]). `MusicFace.Picture`, `MusicView` (`PictureView`). Tests `MusicFaceTests.S16522_`.
- **[S-20874]** **Stacked and Full art at every size** (WR-157, 2026-12-23; `MusicForms`): the track wins. What shows is a set of
  [S-20879]; it stands on a line (the row, or the thin row for a set without buttons) or under each other (title, progress,
  buttons, its texts on as many lines as they need: the lone row's own stack, root [S-20609]), where the cover leaves room: **under** the cover (Stacked) or **over** its foot (Full art), at most half the card's
  height either way, or **beside** it, the cover then a square of the strip's height as far as the item leaves it that.
  Full art lies over its cover wherever it can; Stacked takes the place that leaves the cover the better shape
  (`CoverShare`), then the larger text. A track's names may be cut at the artist only; over the natural size the text grows
  once ordinary names are whole. Forms are chosen on ordinary names and the widest times, so a new track or a second moves
  nothing (WR-15). This replaces [S-16521]'s steps for the two styles. Tests `MusicFormsTests.S20874_`.
- **[S-20879]** **One order, and growing never takes a part away** (`MusicForms.GiveWay`, `Sets`): in both styles the times leave
  first, then previous and next, then play, then the progress, then the artist and album, then the title; the cover stays.
  A set shows in every box that holds it with its text at 9 and its glyphs at 12 (`ScaleFloor`) and an ordinary title (16
  characters, [S-16520]) whole, on one line or its two words under each other; what holds it in one box holds it in every wider or higher one, and both styles show the same
  parts in the same box. A title that would not be whole is left out: the cover alone, never a stub. The times show from
  the row's own size up. Tests `MusicFormsTests.S20879_` (every box from 20 to 800, every setting of the parts).
- **[S-20880]** **The item is drawn as the form says** (root [S-20884], `PictureSpec.ItemFit`): its box at scale 1 and one scale,
  so nothing playing, a long name or no artist stands like any other track; an empty second line keeps its room. A line is
  drawn as a list draws it (`Listed`), every part of its set on it and a long name cut, so none is left out for a larger title;
  a stack is the lone row's, its box stated at the least scale it reads at, so a long name keeps the other parts as long as they read; a title alone is the lone row's own. Tests
  `MusicFormsTests.S20879_the_row_draws_the_title_whole_in_the_room_the_card_gives_it`.
- **[S-20881]** **Parts switched off** keep to the same forms with the card in place of the cover: no cover is drawn, and no
  button stands without a name the user shows. The smallest forms: a title (with or without buttons) its first two words'
  letters, then the title from about 100 x 20; buttons alone the music glyph, then play alone, centred, from 30 x 30,
  all three from 99 x 30; the progress alone the music glyph, then the slider from 68 x 20, its times beside it from there
  as the width allows. Tests `MusicFormsTests.S20879_`, `.S20881_`.
- **[S-20882]** **Nothing playing in Stacked and Full art** is said in the title's place, "Nothing playing" with a player or without
  one, no "--" before it ([S-16508]'s stays the Side's and the Strip's); the reason is the tooltip. Tests
  `MusicFormsTests.S20882_`.
- **[S-20875]** **A cover that is missing** is the music glyph, as large as its box asks (32 at the natural size), in the middle, or
  higher where Full art's foot would cover it (`MusicForms.GlyphLift`); where only the
  cover is drawn it is the first letters of the title's first two words, so the least card still says what plays. Tests
  `MusicFormsTests.S20875_`.
- **[S-16523]** **The picture cards' sizes** (WR-17, [S-18718]): the least is the item's own least
  ([S-16521]: Stacked and Full art 156 wide, were 190 and 169), its height the cover's whole ([S-16524]); the natural as
  wide as every part's least with an ordinary title whole (16 characters, [S-16520]: the artist and album may cut there),
  the cover square (Stacked 383 × 443, Full art 383 × 383; were 244 × 320 and 300 × 224, the old plan's column scaled
  down: the item's least alone is wider than that column); the height stops where the cover is square at the card's
  width, the item under it adding its 60 (`PictureLayout.Shaped`). The ready-made `nowPlayingLarge` is 244 × 304 and the
  gallery's Media tab draws Stacked 25 × 31 cells: a box taller than the square cover would leave an empty band. Tests
  `MusicFaceTests.S16523_`.
- **[S-16524]** **At its least the cover is whole** (lead, 2026-12-17: "at the least size the cover is a sliver ... A
  picture style whose picture is a strip is no picture style, and a cut glyph is a fault"): the card is never shorter
  than the cover square at the least width, the item under it adding its 60: Stacked's least 156 × 216 (was 190 × 247),
  Full art's 156 × 156 (was 169 × 97, taller: accepted by the lead). Wider, the card may be shorter than its shape down to
  that height, the cover cropped to fill; the no-art glyph stands whole in the picture's room at every size the card
  takes. Tests `MusicFaceTests.S16524_`.
- **[S-16525]** **One row tall whatever shows** (WR-11, WR-19; the audit of 2026-12-17: the play button, the title, the
  progress or the transport alone stood 50): on the row item the lines' room is two lines whatever parts are shown (the
  shape's subtitle room, `MusicFace.Shape`; a subtitle is drawn only where the artist or album shows), and the item holds
  that room with what it draws centred in it ([S-18650], `ItemDraw.HoldsLine`): Side's card and Stacked's and Full art's
  item are 60 with any set of parts, the Strip 30; the widths are unchanged. Tests `MusicFaceTests.S16525_`.
- **[S-16519]** **The seek slider** ([S-1465]): a drag holds the thumb, the elapsed time follows it and the track is sought
  where it is let go; a click on the track (on the release, [S-13060]) seeks there; while the thumb is held the position's
  tick never moves it. It acts where the session can seek, and never in a preview (greyed, never gone, WR-12); its step
  is a tenth of a percent. Shift+Left/Right still nudge ([S-1468]).
- **[S-16502]** *(Retired 2026-12-17: the plan went with the picture base, [S-16522]; `MusicPlan` is gone)*
- **[S-17103]** *(Retired 2026-12-17: the Side cover and the Strip are one item tall, [S-16518]; Stacked and Full art stop at their square cover, [S-16523])*
- **[S-16517]** **The transport stands right of the texts, right-aligned** (owner, 2026-11-23: "for the now playing
  widget move the action buttons on the right side of the text and right align them"): in every style the item's controls
  at the row's end on its right inset, previous, play/pause (the primary) and next, left to right in every language;
  hidden ones close up. Tests `MusicFaceTests.S16517_`.
- **[S-16516]** *(Retired 2026-12-17: no face of its own to measure: the bases lay it, [S-16518], [S-16522])*
- **[S-16503]** **Side cover**: the row item ([S-16518]): the cover its 36 lead, as tall as its texts' two lines, in the one
  radius. A new card one row (60) tall. Tests `MusicFaceTests.S16518_`.
- **[S-16504]** **Stacked**: the picture base, the cover a square edge to edge over the row item ([S-16522], [S-16523]).
  Tests `MusicFaceTests.S16522_`.
- **[S-16505]** **Full art**: the picture base, the cover filling the card edge to edge, the row item over its foot on the
  base's scrim ([S-16522], [S-16523]; [S-18716]: the card's ground at 0.85, so the item keeps its roles in either theme).
  Tests `MusicFaceTests.S16522_`.
- **[S-16506]** **Strip**: the thin row ([S-16518]), no cover: the title (semibold) and after it the artist and album
  (secondary) in the name's share, the seek slider, the times, the transport at the line's end on the inset ([S-16517]). A new
  card one thin row (30) tall. Tests `MusicFaceTests.S16518_`, `MusicMenuTests.S16506_`.
- **[S-19335]** *(Retired 2026-12-16: nothing is stretched, [S-19602]; the plan it laid is gone, [S-16522].)*
- **[S-16507]** **A cover alone** (nothing else shown, in any style): the picture is the card, edge to edge (the owner's
  exemption for a picture filling the card), a new card a square of 160, down to the grid's least widget (32); what
  a lone `musicCover` card becomes ([S-16513]); the picture base with no item (`PictureSpec.Bare`). Tests `MusicFaceTests.S16507_`.
- **[S-16508]** **Nothing playing keeps the face** (WR-10, owner 2026-11-19: "it should show the default values"; the
  audit of 2026-11-22: the idle card had swapped its face for "Nothing playing" filling the card): the title's place says
  "--" (disabled) and the line under it why, in its Body ("Nothing playing", "Nothing is playing on this PC", "Reading
  the media session"); without that line why stands in the title's place. Both times say "-:--", the bar is empty, every
  button is there, disabled; the cover is the placeholder (the music glyph on the control fill). A stream with no end shows
  "-:--" for its length. `MusicWords`. Tests `MusicConfigTests.S16508_`.
- **[S-16509]** **The hover lights what opens** (WR-13; the audit of 2026-11-22: the hover lit nothing): the face is one
  item, the card edge to edge (`ItemMark`), whose light (the item layer's row fill, over the art and under the texts)
  shows at rest, under the pointer and pressed while a click opens the player ([S-2030]); with nothing to open it is
  clear. A button or the seek bar under the pointer lights alone: the face's light goes back to rest there. The item
  background reaches the light, the item text nothing (`IDrawsItems.DrawsItemText` false). It is no item of a list to the
  layout dump ([S-16514]): the checks measure the face's parts, and the cover is a picture (`PictureMark`). Renders' `--hover` light the
  face or a button's own hover state (a preview's bar seeks nothing and takes no pointer: the face lights over it). **Full
  art** (the audit of 2026-12-17: its hover changed a 1-px column at the card's edge, the cover hiding the card's light):
  the item over the cover's foot lights instead, edge to edge over the scrim, its pressed fill pressed ([S-18721],
  `MusicFace.LightsFoot`, `PictureView.LightItem`); the card's own light stays at rest. Stacked's item stands on the card's
  ground and the card lights as before. Tests `ItemKindsHostTests.S6570_S16509_`, `MusicFaceTests.S16509_`.
- **[S-16510]** **The times never move and are never cut** (WR-15, owner 2026-11-20: "the clock right now changes its
  layout depending on the time that it shows"; the audit of 2026-11-22: the length had dropped out of the least card and
  lost the tail of its "2" at rest, and moved under the pointer): the elapsed time and the length each stand in a box of
  the track length's template (every figure an 8: "8:88", "88:88" past ten minutes or for a stream, "8:88:88" past the
  hour; `MusicFace.TimeTemplate`) with a slack of 2, held as the item's value ([S-16518], `ItemEnd.Holds`); the elapsed time ticks once a second while a track plays (from the session's
  anchor, and nothing at rest) and follows the pointer while scrubbing ([S-1465]); a new template (another track) lays
  the line again, a second never does. Tests `MusicFaceTests.S16510_`.
- **[S-16515]** **Every state in every style, and the element sets as states** (the audit of 2026-11-23: the other
  styles had been drawn in their sample alone, and only the whole set): the checks draw `music` in every state in every
  style (`EVERY_STATE_STYLES` in `scripts/renders.py`), and its Debug states hold the sets the folds and the page make,
  each the sample in that set and its card sized by it (`DrawnConfig`): `coverOnly`, `progressOnly`, `textsTransport`,
  `transportOnly`, `playOnly`, `titleOnly`. A sample's clock stands still (no tick while the feed is frozen), so a render of
  a playing track settles.
- **[S-16513]** **The cover and the progress fold back into it** (owner, 2026-11-23: "now playing is still split into
  multiple widgets"; [S-16230], [S-16511]): on load a placed `musicCover` or `musicProgress` (and a part of 21-22 Nov:
  `musicArtist`, `musicAlbum`, `musicPrevious`, `musicPlayPause`, `musicNext`, `musicElapsed`, `musicDuration`) that touches
  a `music` card, or another of them, becomes that card at the union of their boxes, showing every part its members
  showed and hiding the rest (`MergeParts`; a `music` card from before the set: the texts and the transport); a lone one becomes a `music` showing just its
  own (a cover alone, [S-16507]; the elapsed time, the bar and the length). Its settings (Hide when idle) and its look
  stay the first card's. Tests `MusicConfigTests.S16513_`, `ResetFoldTests.S16513_`.
- **[S-11321]** **The picture is read again when the session's media properties change** (owner, 2026-11-21: "album
  art does not show the current album when playing a youtube video in the brave browser"). A browser hands over a
  video's picture a moment after its title, and may still hold the last video's when the title changes; the cover read
  the picture once per track and so kept none, or the last one. A snapshot says which reading of the media properties it
  is (`NowPlaying.Media`, counted by the host's `MediaSession` on every "media properties changed" notice and every change
  of the current session), and the cover reads the picture once per track and reading (`MusicWords.ArtKey`), where the
  style and the set draw a cover: the old picture stays until the new one is decoded, a reading with none shows the
  placeholder. Position and play/pause notices read nothing again. A preview card (the add page's picture, a render) reads
  no picture of the machine's, and a picture read before its sample took the face never lands over it. Tests `MusicConfigTests.S11321_`.
- **[S-1479]** Its options are all on its page ([S-3719], user request 2026-10-19); it has no settings page. Appearance
  ([S-3723]) and the Style picker with what the face shows ([S-16501]), then **Hide when idle** (Never / When no player
  is open / When nothing is playing, [S-1464]; edit mode still shows it). Tests `MusicMenuTests`.
- **[S-2030]** A click on the card ([S-2000]) opens the app that is playing: the media session's own app
  (`NowPlaying.AppId`, `SourceAppUserModelId`), a packaged app by its Apps-folder item, a desktop player brought to the
  front when it runs ([S-2003]); nothing with no session. The transport buttons and the seek bar keep their clicks
  ([S-2004]); the keys are [S-1468]'s. `MusicModule.Opens`.

Retired:

- **[S-650]** *(Retired by [S-1475], G5 2026-10-29: the transport is always the Controls row at the foot, so it never
  stands beside the lines.)*
- **[S-1475]** *(Retired with the split of 2026-11-12: the ladder of the art, the lines, the progress and the transport by
  the card's size; nothing gives way now, [S-16502].)*
- **[S-2155]** *(Retired with the split: the side cover is the Side cover style again, [S-16503].)*
- **[S-6406]** *(Retired with the split: the styles Artwork and text, Full artwork and Text only; the styles are
  [S-16500]'s.)*
- **[S-6407]** *(Retired with [S-6406]; Full art is [S-16505].)*
- **[S-11311]** *(Retired 2026-11-23, the owner: "now playing is still split into multiple widgets": the track atom, the
  title over the artist and album over the transport, one height; it is the one widget's column now, [S-16500],
  [S-16502].)*
- **[S-11320]** *(Retired 2026-11-23, the owner: "now playing is still split into multiple widgets": the cover alone as
  the widget `musicCover`, a square of 160 edge to edge; the cover is an element of the one widget, alone a picture filling
  the card ([S-16507]), and a placed one folds into it ([S-16513]).)*
- **[S-11330]** *(Retired 2026-11-23, the owner: "now playing is still split into multiple widgets": the progress alone as
  the widget `musicProgress`, the seek bar between the elapsed time and the length, one row; the progress line is the one
  widget's ([S-16502], [S-16510]), and a placed one folds into it ([S-16513]).)*
- **[S-11331]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single
  metric widgets stay")* Its scrub said on the view's links for a separate elapsed time.
- **[S-14920]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* A widget a part (the song title, the artist, the album, the three transport buttons, the
  elapsed time and the track's length as kinds of their own in a family Now playing); a placed part folds into the one
  widget on load ([S-16513]).
- **[S-14921]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The texts as text kinds.
- **[S-14922]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The buttons as icon kinds.
- **[S-15106]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The times as text kinds.
- **[S-15108]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* Every part an atom on the universal spacing.
- **[S-15109]** *(Retired 2026-11-22: the owner reset the widget to its pre-19-Nov form: "before 19th. but the single metric widgets stay")* The elapsed time following a scrub through the view's links; the elapsed time
  follows its own scrub ([S-16510], [S-1465]).

Needs a manual pass: the widget on a live desktop (a player started, paused, skipped and sought, a stream with nothing to
seek, art and no art, each style, hide when idle, the hover over the face and over a button), and the owner's folded card.
