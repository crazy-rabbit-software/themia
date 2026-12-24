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
(what the card says), `MusicLayout.cs` (which parts stand in a box, where and on which type step, pure), `MusicView.cs` (puts them
there; the session, the light, the art, the keys), `MusicMenu.cs` (its page's lines), `Samples/` (the add
page's picture), `Preview/` (Debug renders: `--state sample|playing|noArt|long|idle|noSession`), `Localization/Locales/`
(its own `MusicStr`, forty languages, its styles' and elements' names included). The shared card parts (`PlacedPanel`,
`TextRuler`, the running line, the form table's steps, root [S-21000]..[S-21006]) and the session's connection
(`NowPlayingFeed`) are the SDK's; the player's name is the host's (`MediaPlayerNames`, [S-21091]). Tests:
`Tests/MusicLayoutTests.cs`, `Tests/MusicConfigTests.cs`, `Tests/MusicMenuTests.cs`, `Tests/MusicOpenTests.cs` (run by
`tests/Themia.Modules.Tests`); its config under the root's rules is the module host's `MusicHostTests`, the owner's desktop
folding back `ResetFoldTests`.

- **[S-16500]** **One widget, two styles** (`MusicConfig.Style`, `MusicStyle`, `"style": "side"`; [S-6000]): **Side**
  (a new card's, 300 x 60: the cover at the left, the names, the time and the buttons beside it) and **Cover** (300 x 380: the cover
  from edge to edge over a band with them, [S-21086]). It reads the session through one `NowPlayingFeed` for the whole widget: one
  media session, one snapshot, the cover, the texts, the times and the buttons at the same moment. Tests `MusicConfigTests.S16500_`.
- **[S-21080]** **The cut styles** (2026-12-23, WR-172): a saved **Stacked** or **Full art** loads as Cover, a **Strip** as Side
  without its cover, said in the log (`MusicStyleJson`, `MusicConfig.Repair`); the card keeps its box. An unknown name is Side.
  Tests `MusicConfigTests.S21080_`.
- **[S-21081]** **One rule arranges the card** (`MusicLayout.Fit`, WR-171: rules in place of a base): from the style, the parts shown,
  what the track says and the box it gives every part its box in whole DIPs, its type step and its role; the view draws that and decides
  nothing. A part it leaves out is not drawn; every "if it fits" measures the text as it is drawn. No part stands over another but the
  play button and the thin line on an edge-to-edge cover. Tests `MusicLayoutTests.S21081_` (every box from 20 to 800, every set of parts).
- **[S-21082]** **A larger card says more, never the same larger.** Under 60 high one line ([S-21092]). A small box as high as wide is its cover
  with the play button on the corner; the names stand under it from 90 wide, never a stub of one ([S-21092]). A box of 60 x 60 without a picture has the title over
  the play button. From 90 x 60 to 209 wide (without the cover to 159) two lines: the title, from 140 wide with a cover of 20 before it, the artist and the play button under them; from 100 high a tile (the cover 32 and the button on one line, the names under them; from 160 high the
  cover over the names and the time left beside the button). From 210 x 60 the 60 high line: the cover 36, the title over the artist, play at the end;
  it stays at the top as the card grows. From 100 high the buttons go under it, from 130 the slider with its times
  stands over them ([S-21084]), from 160 the cover takes the room ([S-21085]). A card under 270 wide with a cover is the tile's form from 160 to 293 high
  and seeks from 294. The title's second line has its room on every Side card from 224 high, and from 270 wide from 160 high, whatever the title: the
  player's name gives way to it. The title takes 20 where one of 32 letters stands whole at it: from 360 wide and 224 high, where its two lines stand with all the names, and from 300 wide under a cover of more than 132 (from 353 high). A side that grows
  never makes the step the smaller; the cover hidden changes nothing in it. From 300 wide no larger Side card with a slider shows less of a long title than the smaller one or 32 letters of it. Under 114 wide a title a card that wide has whole on one line takes two where they fit; else a Cover card has the title on one line
  at every size. The inset is 12 on both sides from 100 x 60, 6 in a smaller box. A name whole in a
  card is whole in every larger one (but for the step from a line of 20 to one of 30 high under 180 wide, where the button gets its ground). No wider and no higher card loses a fact or says its title
  smaller, in any state; the cover may leave only for the title it stood in place of ([S-21092]). Tests `MusicLayoutTests.S21082_` (every 10 from 20 to 800).
- **[S-21083]** **Fixed sizes** (WR-170): type on the family's steps (Caption, Body, Title), the glyphs 16, the play button 28 (24 on a
  picture, 22 in a line) in the accent, previous and next bare glyphs in a 28 box whose ink stands on the inset. The buttons stand at the right
  of the texts, right-aligned, on the 60 high line (owner, 2026-11-23); in a deck they stand in the middle. Alone on a card they stand at its right end too from 100 wide, in the middle of a narrower one. Previous, play and
  next run left to right in every language. A button is pressed in 32 by 32 round its ground wherever the card is 32 high
  (`MusicLayout.Reach`: a clear border, never into the next button's nor out of the card). Between 160 and about 190 wide a head, a tile
  and a Cover band have play alone beside the time left. Tests `MusicLayoutTests.S21083_`.
- **[S-21084]** **The progress is read on a small card and dragged on a larger one**: the running line at the foot (root [S-21002]), then the
  seek slider with the elapsed time and the time left ([S-16519]): Side from 130 high (under 270 wide with a cover: 294; from 160 wide and 260 high the slider alone stands in the running line's place and nothing over it moves), Cover from 200. Without a length the buttons stand at the left. A deck under 240 wide, or too
  narrow for the widest time beside its buttons, stands the times over them. A session that takes no position has the 4 high bar in the slider's place, no thumb (nothing greyed). A stream
  without a length has no line, no slider and no times. Tests `MusicLayoutTests.S21084_`.
- **[S-21085]** **The cover takes the room**: square, as large as the card lets it while the names keep their column beside it, or over
  the names where that lets it be larger; from 352 wide it has the card's whole height and the deck stands in the names' column, until the deck under both leaves it as large. The picture is cropped to fill, in the one
  radius. A track without one has the music note on the subtle fill, 16, and 32 from a cover of 96. A card under 210 wide has it over its names
  from the height that holds both. No wider Side card from 100 wide has a smaller cover, and no higher one, but for the step to the line's 20: up to 300 wide it is held at 118, what a
  300 wide card has beside its names, until the larger form has more (under 60 high, and in the two lines, it is the line's 20). The names' column beside it is a third of the card or more, and from 346 wide at least the 192 a title of 32 letters needs. From 270 wide the names go under the cover they stood beside as soon as one line of each fits there, so a card up to half higher than wide has no more than about a quarter of its height bare. Beside a large cover the album has its own line, then the player's name ([S-21091]). Tests `MusicLayoutTests.S21085_`.
- **[S-21086]** **Cover**: the picture from edge to edge down to a band on the card's own ground, nothing over it but the least card's
  play button; the band 44, 56 from 170 wide with a line along its seam, and from 200 high the slider, the times and the
  buttons; from 520 wide it has the large title and the player's name. Under 100 high, past 2.6 times as wide as high from 200 high, without a
  picture or with the cover switched off it is drawn as Side, too flat a one with its own large title from 200 high. Past that shape under 200 high the picture is a square at the left, the names and buttons
  beside it, the line at the foot: no more than the band of a higher card says. Tests
  `MusicLayoutTests.S21086_`.
- **[S-21087]** **A part switched off closes up**: a hidden title leaves its place to the artist, that to the album; without the cover the
  texts stand on the inset; the progress alone stands in the card's middle, buttons alone as in [S-21083]. Where the form has the album on the artist's line
  (the 60 high line from 330 wide, a head with a cover from 240, a low Cover card from 290) the two are one text, which may end in an ellipsis: a name follows another only where eight of its letters (or all of a shorter one) stand behind it, else it leaves with its separator and the artist stands. That fits the words alone, never the form: in no less room a line says no less. Under a cover the album joins the artist from 190 wide only; narrower it has its own line (a tile from 240 high) or is left out. A tile whose button leaves the time left no room says it under the running line from 260 high. Tests `MusicLayoutTests.S21087_`.
- **[S-21088]** **The words**: "1:14" and "2:28 left" (the length less the position, never under zero). Each time has the room of the
  widest the clock writes ("88:88:88"), so neither a second (WR-15) nor another track moves a part. Tests `MusicConfigTests.S21088_`.
- **[S-21089]** **Nothing playing is one quiet line**: "Nothing playing" over "Start a song in any player", "No music" where that does not fit,
  the note in the least box; no buttons, no bar, no grey square. A player without a track and no player say the same; before the first
  reading a card says "Loading…" at every size, never that there is no music. Fixed words are never cut: a box they do not fit has the shorter ones. The reason is the tooltip. Tests `MusicLayoutTests.S21089_`, `MusicConfigTests.S21089_`.
- **[S-21090]** **Transparent** (WR-127): the arrangement takes back the inset its form keeps at every size, so the parts reach the card's edges; form
  and parts are those of the card's own box, and an edge-to-edge cover stands as it does. Tests `MusicLayoutTests.S21090_`.
- **[S-21092]** **Which parts a card shows is the box's alone, never the song's**: neither the title's length nor the track's. Under 60 high one
  ladder by the width, the same at 20 and at 30: under 90 the cover and the play button, from 90 the title alone, from 130, where 12 letters at 14 stand beside it, the play button with it, from 190 the cover with them (a track without a
  picture has its title from 80, and the note in the cover's place from 210), from 280 the artist, from 560 the time left (from 40 high: from 490, where 32 letters of a title stand beside it; from 100 high: from 400), which from there stands at every height. From 300 wide a line 40 high has the 60 high one's cover, names and three buttons, without the running line. **The title outranks the cover**: a cover
  never cuts a title that stands whole without it nor sets it smaller; it joins only where a usual title fits beside it, as small as 20. In the least
  boxes, where no title fits, it stands in the title's place, the play button beside it, and a larger box that says the title instead has lost nothing. From 60 high the
  cover of 36 from 210 and the skip buttons from 270, where a usual title stays whole beside them; a longer one is cut with an ellipsis. In a Cover band the
  button stands on the picture under 170 wide. A name wraps at its words only; a word wider than its line is cut, never broken.
  The preview states `hour`, `short`, `stream`, `noSeek` and `loading` draw what a new song changes. Tests `MusicLayoutTests.S21092_`, `.S21087_`.
- **[S-21093]** **What follows, follows at the gap**: the slider and the buttons stand 16 under the names or the cover, whichever is lower, at every size, the
  running line 8 under what it belongs to and at the foot only where the content reaches it. The bare room is at the card's foot, as under a short
  list. A Cover card has none: its picture takes the room. Tests `MusicLayoutTests.S21093_`.
- **[S-21091]** **The player's name** (`NowPlaying.Player`): what the shell calls the session's app in its Apps folder, asked once
  an app by the host; an app it does not know has no name and its line is left out. It has its line from 200 high (narrower than 300: 330), after the title's second line has its room. The name is never logged. Tests `MusicLayoutTests.S21091_`.
- **[S-16501]** **Every part hidden on its own**, on the parts' one contract (SPEC PARTS, [S-19000]..[S-19006]): `MusicPart`
  (the cover, the title, the artist, the album, the elapsed time, the progress bar, the length, previous, play/pause and
  next) and its table `MusicParts`; the config holds the parts left out, `"hiddenParts": ["album", "next"]`; a new card shows
  every one. On its page under the Style picker the parts' builder's cards of switches (`PartLines`, [S-19003]): Content (the
  cover, the title, the artist, the album), Progress (the elapsed time,
  the progress bar, the time left (`length` in the file)) and Controls (previous, play or pause, next); then Hide when idle ([S-1479]). Its face is
  its parts (`KeepsOne`): the last part shown cannot be switched off; a stored list with an unknown or repeated part drops
  it, loudly, and one that hides every part the style draws shows every one again ([S-19006]).
  Tests `MusicConfigTests.S16501_`, `MusicMenuTests.S16501_`.
- **[S-16519]** **The seek slider** ([S-1465]): a drag holds the thumb, the elapsed time follows it and the track is sought
  where it is let go; a click on the track (on the release, [S-13060]) seeks there; while the thumb is held the position's
  tick never moves it. In a preview it looks as it does and takes no pointer; its step
  is a tenth of a percent. Shift+Left/Right still nudge ([S-1468]).
- **[S-16507]** **A cover alone** (nothing else shown, in either style): the picture is the card, edge to edge (the owner's
  exemption for a picture filling the card), a new card a square of 160; what a lone `musicCover` card becomes ([S-16513]).
  Tests `MusicConfigTests.S16518_`.
- **[S-16509]** **The hover lights what opens** (WR-13; the audit of 2026-11-22: the hover lit nothing): the face is one
  item, the card edge to edge (`ItemMark`), whose light (the item layer's row fill, over the art and under the texts)
  shows at rest, under the pointer and pressed while a click opens the player ([S-2030]); with nothing to open it is
  clear. A button or the seek bar under the pointer lights alone: the face's light goes back to rest there. The item
  background reaches the light, the item text nothing (`IDrawsItems.DrawsItemText` false). It is no item of a list to the
  layout dump ([S-16514]): the checks measure the face's parts, and the cover is a picture (`PictureMark`). Renders' `--hover` light the
  face or a button's own hover state (a preview's bar seeks nothing and takes no pointer: the face lights over it). Tests `ItemKindsHostTests.S6570_S16509_`.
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
- **[S-16502]**, **[S-17103]**, **[S-16516]**, **[S-19335]** *(Retired 2026-12-16 and 2026-12-17 with the plan of its own, [S-16500].)*
- **[S-16503]**, **[S-16504]**, **[S-16505]**, **[S-16506]** *(Retired 2026-12-23, WR-172: the four styles Side cover, Stacked, Full art and
  Strip; two are left, [S-16500], [S-21080].)*
- **[S-16518]**, **[S-16520]**, **[S-16521]**, **[S-16522]**, **[S-16523]**, **[S-16524]**, **[S-16525]**, **[S-16517]** *(Retired 2026-12-23, WR-171: the row item, the
  thin row and the picture base; the card's own arrangement is [S-21081], its buttons' place [S-21083].)*
- **[S-20874]**, **[S-20875]**, **[S-20879]**, **[S-20880]**, **[S-20881]**, **[S-20882]** *(Retired 2026-12-23, WR-170: the forms that scaled the item over
  the picture; [S-21082], [S-21085], [S-21087], [S-21089].)*
- **[S-16508]**, **[S-16510]** *(Retired 2026-12-23: the greyed idle face, [S-21089]; the times' template is [S-21088]'s.)*

Needs a manual pass: the widget on a live desktop (a player started, paused, skipped and sought, a stream with nothing to
seek, art and no art, each style, hide when idle, the hover over the face and over a button), and the owner's folded card.
