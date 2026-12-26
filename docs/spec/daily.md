# Time, notes and media

What the time, notes, habit and media widgets share with the host. How the tags work: [SPEC.md](../../SPEC.md).

## Countdown and pomodoro

- [S-140], [S-141], [S-142], [S-143], [S-144], [S-6030], [S-6031], [S-6032], [S-6036], [S-6037]: moved with the Countdown widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Countdown/`).
- [S-150], [S-151], [S-152], [S-155], [S-6035]: moved with the Pomodoro widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Pomodoro/`).
- **[S-153]** The cue is synthesised in Core and played through `winmm!PlaySound` from memory, not
  through `MediaPlayer` or `AudioGraph`: those are whole media pipelines the AOT compiler roots in
  full in order to play two seconds of oscillators. `CuePlayer` copies the wave to native memory and
  plays it asynchronously, single-flight: the next cue stops the previous one (`PlaySound(NULL)`)
  before its buffer is freed, so at most one buffer is ever outstanding and nothing is GC-pinned.
  A widget (the pomodoro, a menu line's preview) reaches it through the SDK's `SoundCue`, the
  seam the host installs at start; the host's own alarm service calls `CuePlayer` itself.
  (The twelve ringtones and the volume: [S-1460]..[S-1463].)

## Sun and moon

- **[S-160]** The astronomy is pure functions in `Themia.Core.Astronomy` taking an explicit instant,
  working in UTC throughout. `InvariantGlobalization` means IANA ids do not resolve, so display
  converts with the machine's local zone alone and no time-zone dependency exists.
- **[S-161]** Sunrise and sunset come from the standard sunrise equation, good to a minute or two,
  with no network. Polar day and polar night return null times plus a marker, and the tile shows an
  em dash with 24h or 0h of daylight.
- **[S-162]** The day reported is the **solar** day at the configured longitude, not the UTC day, so
  sunrise and sunset belong to the local day at every longitude and in both hemispheres.
- **[S-163]** The next event is the earliest one strictly after now, scanning the solar day before,
  of and after it; null inside the polar circles. The countdown therefore never sticks at `0m`.
- **[S-164]** Moon phase and illumination come from the synodic month off a known new moon, in eight
  buckets — a linear model, within 0.02 of a cycle of the real syzygies.
- **[S-165]** The sub-solar and sub-lunar points come from instantaneous right ascension and
  declination against GMST, never the rounded day index the sunrise equation uses, which would freeze
  them for a whole day.
- **[S-166]** Sky position gives which side of the horizon a body is on plus a progress running 0 at
  rise, 0.5 at the meridian and 1 at setting, normalised by that body's own semi-diurnal arc so the
  ends land exactly on rise and set.
- **[S-167]** A body's altitude is its real one (`SkyPath.PositionOf`), never a semicircle's: it peaks at the true noon altitude,
  crosses zero exactly at the ends of the semi-diurnal arc, flattens in winter and towers in summer. What a widget draws of it is
  [S-21270].
- **[S-21270]** **A stretch of time under one sky** (`SkySpan`, pure): a body's pass from its rise to its set, a night
  from dusk to dawn, and where a moment stands in it, 0 at its start and 1 at its end.
- **[S-169]** One lit-limb outline (`SkyMoonDisc`) draws the moon wherever a widget shows it, so no two disagree. Its lit side is
  the light one in both themes: bright over a faint disc on a dark card, white over a shaded one on a light card. It is mirrored for a
  southern observer and keeps a hairline rim, so a thin crescent still reads as a moon.
- [S-170]: retired with the sun's rows ([S-21250], `src/Widgets/Themia.Widget.Sun/SPEC.md`).
- **[S-171]** (Reason superseded by [S-1494]: the place is now picked by city search; the validation
  below still governs the exact-coordinate fields.) There is no geocoding service here and widgets make no network calls, so the settings
  take latitude, longitude and place name directly. Input that is not a number in range is
  **not kept** — the last good value stands, and a number past the range is its end ([S-20394]) — never coerced to 0, which would
  silently move the user to the Gulf of Guinea.

### Two widgets: Sun and Moon (SKY-SPLIT)

Sun & moon is split in two (user rule: one widget, one thing). Each is a module of its own
(`src/Widgets/Themia.Widget.Sun`, `src/Widgets/Themia.Widget.Moon`, their SPEC.md files). The SDK: `SkyPlaceConfig`,
the astronomy (`MoonPhase.NextRiseSet`), `SkyParts` (the moon's drawing) and `SkyPlaceRows` (the shared place line on
their properties menus); tests `SkyWidgetsTests` (`S310x_`, the astronomy), the pair's in the module host's
`SkyWidgetsHostTests`.

- **[S-3100]** The sky is two atoms and two families ([S-14604]): **Sun** (`sun`, the sun's day: how long it stays
  light over the sun's path, [S-21250]), **Sun times** (a widget a time: sunrise, sunset, daylight, solar noon, dawn,
  dusk, [S-11115], [S-14690]), **Moon** (`moon`, its phase, when it is full and whether it is up tonight, [S-21260];
  the month's phases retired 2026-12-09) and **Moon times** (moonrise, moonset, the next full and new moon, [S-11125],
  [S-14695]); the ready-made groups "Sun" and "Moon" are the old cards ([S-11172]). All sit in the add menu's Weather &
  sky subject ([S-3511]), name their place in the header's label where they show a header ([S-2260]), start at Zürich
  ([S-11801]), so they need setting up only once their place is cleared ([S-2848]), and have no keys ([S-1996]). There
  is no combined kind: a state file holding one drops that widget at load like any unknown kind ([S-1900], [S-1050]).
- **[S-3101]** Both carry the observer's place (`SkyPlaceConfig`: latitude, longitude, place name)
  and share one line on their properties menus ([S-3719], user request 2026-10-19; no settings
  page): **Use my location** ([S-2850]) and, while it is off, **Location** (`SkyPlaceRows.Lines`), the city search ([S-1494], [S-2840], [S-3722])
  with, under its answers, Clear location ([S-2848]) and, while there is a place, Latitude and Longitude, each a number
  in its range ([S-20394], [S-171]). The place's name is what the search found (cut at 80): it
  is the header's title unless one is typed, and the Header row's Title is the one way to change it
  ([S-3590]; the Place name line that set it a second time is gone). Sun and Moon have nothing else ([S-3107], [S-3108]; the times atoms add their pick, [S-11117], [S-11127];
  each has one look, [S-21255], [S-21260]). `Repair` at load: a latitude or longitude that is not a number
  in range sends both, and the name, back to Zurich (a `null` one is a cleared place, [S-2848], and
  is left alone); a place name over 80 characters is cut; each
  repair is logged.
- [S-3102], [S-6045], [S-6046]: retired with the sun's rows and its styles ([S-21255], `src/Widgets/Themia.Widget.Sun/SPEC.md`).
- **[S-3104]** Moonrise and moonset: the next of each strictly after now, from the moon's altitude
  (the [S-165] sublunar point) stepped every 10 minutes over the next 50 hours and each horizon
  crossing bisected; a crossing is the centre at +0.125° geocentric (parallax less refraction and
  semi-diameter). Null when the moon does not cross in the window (it stays up or down near the
  poles) and the row then shows an em dash. Good to a few minutes (truncated lunar series).
- [S-3105], [S-6050], [S-6051]: retired with the moon's rows and its styles ([S-21260], `src/Widgets/Themia.Widget.Moon/SPEC.md`).
- **[S-3106]** A rise or set reads as the time alone when it falls today in the machine's zone, else
  with the short weekday before it ("Mon 9:55 AM"): the next one is often tomorrow.

## Gallery

Pictures from a folder, one picture file, or Bing's photo of the day (S-760..S-779; the earlier
[S-300]..[S-303] still hold for folders). Ported from the original's `widgets/others/gallery` SPEC.

- [S-760], [S-764], [S-765], [S-6402], [S-766], [S-767], [S-768], [S-769], [S-770], [S-771], [S-773], [S-2760], [S-776], [S-777]: moved with the Gallery widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Gallery/`).
  [S-2760], no words on a picture, has one exception outside the gallery: the video stream's card says the camera's state, and its name where no title bar does, on a
  plate at the picture's foot ([S-21345], the coordinator's ruling, 2026-12-24), for a stopped camera's last picture must not pass for a live one.
- **[S-761]** File: one picture full-bleed. An empty box is the Set up button ([S-1862]), as is a folder source with no folder; a name that is not
  a picture is refused in settings and reported by the widget, and a missing file says so. The
  picker offers only the extensions the widget can draw.
- **[S-762]** Bing: the `HPImageArchive` JSON (today, en-US) through the shared HTTP client and a
  source-generated contract. Only a path on `www.bing.com` is accepted (protocol-relative, absolute,
  backslashed and non-rooted paths are refused). Offline and "could not load" are separate states;
  the reply goes through a shared web cache (one request for every widget showing it, fresh for half
  the refresh interval), and a failed ask with an earlier photo in hand keeps showing it ([S-3410]).
  The picture is decoded at the size shown and cached by the system's HTTP cache; a failed load is
  dropped from the decoder cache so the next refresh asks again.
- **[S-1992]** Slideshow keys (`ControlKeys.Slideshow`) beyond [S-811]: Home / End jump to the first
  and last picture, Enter opens the shown one (local files only, as a double-click does). The other
  layouts take no keys, and a click on them no longer takes the keyboard (`WantsKeys`).
- Left / Right / Space keys ([S-29] of the original) are ported through the keyboard lease
  ([S-811]). Not ported: a file or folder caption
  of date taken. The slide minimum is 1 s, as in the original ([S-1620]).
- **[S-3112]** The photo of the day credits its picture: Bing's pictures are copyrighted and Bing
  shows a credit with each, so the picture's hover tooltip is that credit (e.g. "© Photographer/
  Agency"), with "Open on Bing" under it (the module's [S-24240]). Only a tooltip: nothing is drawn on the tile, no title, no setting, and the
  screen-reader name is unchanged ([S-2760]). `BingCredit` reads the reply's `copyright` field at
  the trust boundary: control and format characters stripped, white space collapsed and trimmed,
  only the "© …" part kept when there is one (Bing's field leads with the place), capped at 200
  characters without splitting a surrogate pair. A missing, blank or bare "©" field is no tooltip;
  the photo still shows. Local pictures (folder, file) have no tooltip. (Tests `S3112_`.)
- **[S-3410]** One shared source per folder (with or without its subfolders), picture file or photo
  of the day (`GallerySourceKey`: the path compared as Windows compares paths), owned by the app for
  its lifetime (`GalleryService`); the view is a thin subscriber that holds its source in Attach and
  lets go in Detach. A source is read once when its first widget joins, again when its folder's
  watcher sees a picture arrive, go or be renamed (names only: a file being written wakes nothing),
  hourly ([S-3792]), and at once on "Refresh images";
  **never because a widget was built again**, so a view switch, edit mode or a display change
  re-reads nothing. One read is out at a time; asks while it is out are one more read after it. A
  read hands back every picture found in a stable order; each widget takes its own selection
  (shuffle, count) from it, so changing the shuffle or the count reads nothing. A read that found
  what was there already redraws nothing. (Tests `S3410_`.)
- **[S-3411]** Decoded pictures are shared by every gallery widget (`PictureCache`): decoded at the
  size drawn (physical pixels, widths rounded up to 64 and capped at 3840, `DecodeWidth`; a larger
  decode already held serves a smaller ask), two decodes at a time across all widgets. A frame on
  screen pins its picture and a pinned picture is never evicted; besides them the cache keeps, least
  recently used out, half as many bytes again as are on screen, at least 32 MB and at most 96 MB ([S-6605])
  (`PictureBudget`, four bytes a pixel). So a widget built again finds its pictures decoded and draws
  them in the same pass, with no blank or loading state. Suspending the desktop ([S-928]) drops
  every picture nobody shows. (Tests `S3411_`.)
- **[S-3412]** Each widget keeps its place by widget id for the session, never persisted
  (`GalleryPositions`, at most 256 widgets): the picture on show, its position, the seed its
  selection and scatter / mosaic are dealt from, and whether it was paused. Built again, it comes back
  on that picture (found by path wherever it is now, else the same position kept inside the list)
  and the slideshow continues from it. The seed is dealt again only by "Refresh images" and, for a
  shuffled folder larger than the widget shows, by the refresh interval (so in time it shows all of
  it, [S-304]); a folder change, a first read and a widget built again never deal
  (`GalleryDeal`). The shuffle ranks each path by a hash mixed with the seed (`ImageFiles.Choose`), so
  a picture arriving or going moves no other one, and the order does not depend on how the disk
  listed the files. (Tests `S3412_`.)
- **[S-3413]** A source nobody shows lingers 2 minutes (the
  shared `LingerTable`), with its list and its watcher but no ticker subscription, so a view switch
  and back within it finds everything in hand; then it is released: watcher closed, read cancelled,
  and the decoded pictures only it showed dropped. A widget coming back later reads its source again
  but still returns to its picture ([S-3412]). (Tests `S3413_`.)
- **[S-774]** A sticker (issue #158): a `File` source turned (`Rotation`, any whole degree, read in
  (−180, 180]) or outlined is drawn **whole** (the fit setting is hidden, never a crop) and turned
  about its centre by `RotatedBox`, the video stream's panel ([S-468]) generalised to any angle: the
  picture is laid out at the largest box of its own shape that still fits the frame once turned
  (`StickerRules.FitRotated`; a quarter turn is the old axis swap), so nothing is clipped at any
  angle. Folders and the photo of the day are not stickers. Settings: Rotation (−180°..180° slider)
  and Outline, shown for one picture only. (Tests `S774_`.)
- **[S-775]** The outline follows the picture's own transparent shape: every pixel at least 50 % opaque is the shape,
  and the band is the exact Euclidean distance from it (`StickerRules.Outline`, round at corners, half a pixel of edge
  softening), `OutlineWidth` 1–24 DIPs wide (default 6) in `OutlineColor` (default white; one that does not parse is
  white). The pad is settled in the picture's pixels so the band shows that many DIPs once fitted and turned
  (`StickerRules.OutlinePad`). A picture with no opaque pixel has no outline. (Tests `S775_`.)

## Habits

Code: the host's `Services/Habits/HabitPool.cs` (behind `IWidgetHost.Habits` and `SettingsHost.Habits`),
Core's `Habits/HabitListStore.cs`, the SDK's `Habits/HabitLists.cs`, `Widgets/HabitPeriods.cs`,
`Widgets/HabitRules.cs`. Tests: `HabitRulesTests`, `HabitListsTests`, `LocalStoreFixtureTests`, the
module host's `HabitHostTests` (S1420/S1422). The widget is a module of its own
(`src/Widgets/Themia.Widget.HabitTracker`, its SPEC.md).
Ports the original `widgets/others/habit-tracker/SPEC.md`.

- **[S-1420]** Habits are device-wide **lists** (original S-18), not per-widget data. The pool lives
  in `habits.json` beside the state file: `schemaVersion` envelope, every list/habit/key validated
  (malformed entries dropped and counted, duplicate ids keep the first), a corrupt or newer file set
  aside and never overwritten, an unreadable one leaves the pool read-only. Saves are atomic (temp +
  move), single-writer (one gate) and coalesced (one more write of the latest snapshot); the UI
  thread is the only mutator and every change goes through `HabitPool.Update` (`IHabitLists.Update`). A habit owns its
  log, so deleting it takes its history (original S-05/S-20 by construction). The widget config
  holds only `ListId` plus its own settings; with none chosen it takes the first list, creating
  one only when there is none; a deleted list is not replaced ("pick a list"). Two widgets on one
  list see each other's ticks at once (`HabitPool.Changed`).
- **[S-1421]** Only the check ticks a habit (original S-02); name and run never do. The check is
  the habit's Row block lead ([S-6711]), drawn as the kit's check look draws its own (not a stock
  `CheckBox`, whose template clipped its glyph to a dash in both states): a 16 ring of stroke 2 in
  the secondary role when not done, the accent's filled circle with the 16 tick when done. A tap
  reads the clock once and toggles that period; un-ticking removes every copy of the key.
- **[S-1422]** Reset period per widget (original S-07/S-08): hourly, daily, weekly (ISO), monthly,
  custom 1–1440 min in epoch-anchored windows. Keys: `YYYY-MM-DD`, `YYYY-MM-DD-Hhh`, `YYYY-Www`,
  `YYYY-MM`, `C{n}m-{window}`. Steps back are calendar steps for day/week/month; an hour steps from
  its own first instant, so a skipped spring hour is never visited and a repeated autumn hour is
  one period. The widget wakes every 15 s (hourly/custom) or 60 s and redraws only on a new period.
  The custom interval is typed and refused (not coerced) when out of range; the config is repaired
  to its ranges on load.
- **[S-1423]** Streak = consecutive done periods ending now; the current period not yet done does
  not break it; a gap does. Future, malformed and other-cadence keys are never counted.
- **[S-1424]** Best run = longest consecutive run anywhere in the log under the cadence, using the
  same step as the streak.
- [S-1425], [S-1427], [S-1428], [S-1982], [S-1429], [S-6408], [S-6409], [S-6410], [S-1430]: moved with the Habit tracker widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.HabitTracker/`); its styles are retired there (WR-85), the heatmap is the Habit history's (`src/Widgets/Themia.Widget.HabitHistory/`, [S-19220]..[S-19227]).
- **[S-1426]** History dots: oldest left, the current period right, from the same step as the streak; each dot's tooltip names its period in
  the cadence's units ("Week of Monday 28 Sep 2026", "14:00, …", "September 2026"). How they look is the widget's ([S-22681], [S-21173]).
- **[S-21930]** **The log read once** (`HabitRecord`): which habit was done how many periods ago, back to 53 weeks of seven; since when anything was logged;
  each habit's run and best run; the share done of the last thirty periods of every habit. Periods before the first tick are no data: a list twelve days old has its share over
  twelve. Tests `HabitRecordTests.S21930_`.
- **[S-21931]**, **[S-21932]**, **[S-21933]** *(Retired 2026-12-25, WR-210: no widget says the least done, a year's share or a figure in its body.)*
- Not ported: original S-10 compact header default (no compact header mode here), S-12 equal-slice
  rows (Fluent fixed rows, S-213), S-13 drag reorder (above), S-21 legacy migration (no backwards
  compatibility).

## Clipboard and Countdown: the whole tile

Code: the SDK's `ItemMenu.cs` (submenus), `ClipboardHistory.cs` and `ItemCursor.cs`, Core's
`ClipboardInterest.cs`, the host's `ClipboardHistoryService.cs`. Tests: `TrackersLayoutTests` (S1457),
`ClipboardHistoryTests`, the module host's `ClipboardHostTests` (S1458). The clipboard and the countdown
are modules of their own (`src/Widgets/Themia.Widget.Clipboard`, `.Countdown`, their SPEC.md).

- [S-1440], [S-1441], [S-1442], [S-1443], [S-1444]: moved with the Clipboard widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Clipboard/`).
- **[S-1458]** The clipboard history is the app's, not the widget's (user requirement): one
  `ClipboardHistoryService` (`AppServices.Clipboard`, a widget's `IWidgetHost.ClipboardHistory`)
  listens while any view on any display holds a widget whose config asks for it
  (`IKeepsClipboardHistory`, read by `ClipboardInterest`), on screen or not, so a view switched to shows what was
  copied while it was away. It keeps the longest capacity any of them asks for; each widget shows
  its newest entries up to its own. Remove and Clear history act on the one history, for every
  Clipboard widget. With no Clipboard widget left in the state the listener stops and the history
  is forgotten; still text only, in memory, never written. A detached state (a debug render) has
  none.
- [S-1445], [S-1446], [S-1447], [S-1448], [S-1986]: moved with the Countdown widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Countdown/`).
- **[S-1456]** `ItemMenuEntry.Children` makes an entry a submenu (`MenuFlyoutSubItem`), separators
  collapse inside it as at the top level.
- **[S-1457]** `ItemCursor.Move`: the shared list cursor (Up/Left back, Down/Right forward, clamped;
  Home/End; Escape clears; no cursor + forward = first, + back = last).
- **[S-1985]** `ItemCursor.Move` also pages: Page Up / Page Down jump ten items (`ListKeys.PageStep`),
  clamped; with no cursor they land on the first. RSS and Screen time move with it.

Not ported, deliberately: clipboard pin (an optional extra the audit listed, not in the original);
Countdown C-61 keep-open (above).

## Notes: note store and markdown editor

Code: Core `Notes/NoteStore.cs`, the SDK's `Notes/NoteMeta.cs` (`NoteMeta`, `NoteRead`), App
`Services/Notes/NotePool.cs` (behind `IWidgetHost.Notes` and `SettingsHost.Notes`). Tests:
`NoteStoreTests`, `LocalStoreFixtureTests`. The widget, its editor and the markdown rules are a module
of their own (`src/Widgets/Themia.Widget.Notes`, its SPEC.md).
Ports the original `widgets/others/notes` (SPEC S-01..S-38, `src/lib.rs`, `markdown.ts`, `editing.ts`,
`history.ts` and their tests). Replaces the old one-string-in-config note directly (no migration).

- **[S-1340]** A note is a document the app owns: `notes\<id>.md` (the markdown, byte for byte) plus
  `notes\index.json` (`schemaVersion` + `{id, title, updatedAt}` rows) beside the state file
  (original data layer). The widget config holds only `NoteId`, so a note outlives its widget, view
  and layout, and two widgets can show one note.
- **[S-24565]** **The scratchpad's drawings are kept by the same rules** (owner, 2026-12-26: "same should be implemented for scratchpad"):
  `drawings\<id>.json` (the strokes, their pad's shape and width) plus `drawings\index.json` beside the state file, a second
  `NoteStore` (`NoteStore.Drawings`) behind a second `NotePool` (`IWidgetHost.Drawings`, `SettingsHost.Drawings`), and never among the
  notes. The widget's config holds only `drawingId`, so a drawing outlives its widget, a copy of a widget shows the same one, and
  what is drawn in one widget stands in the others as the stroke ends (`PadPage`). A settings export holds no drawing, as it holds no note.
  Tests `NoteStoreTests.S24565_`, `PadPageTests`.
- **[S-1341]** Atomic and single-writer: every file is written to a unique temp sibling and moved
  over the target; every index read-modify-write runs under one lock; the index is read once and kept
  in memory (one process, one writer). A body is written before the index stamp, so a failed index
  write never advertises a save that did not land (original S-30).
- **[S-1342]** Ids are exactly 32 lowercase hex digits (`Guid "n"`), checked by shape before any path
  is built, so a hand-edited config can never name a file outside the folder. A write, rename or
  delete of a note not in the index does nothing (`NotFound`): no resurrection (original S-31).
- **[S-1343]** Index trust boundary (`NoteStore.ParseIndex`): absent → bodies adopted silently (first
  run); not JSON / no or another `schemaVersion` → set aside as `index.json.corrupt-<stamp>` and every
  `<id>.md` adopted with title "Untitled", ids (so every widget's link) and text kept; malformed rows
  dropped and counted; rows whose body is gone pruned (original S-33).
- **[S-1344]** Titles are one line (control characters → spaces), trimmed, at most 200 characters,
  blank → "Untitled". List order is title (case-insensitive) then id, never date. A new note is named
  uniquely ("Note", "Note 2", …).
- **[S-1345]** Reading tells "missing" from "empty" (`NoteReadStatus`), so emptiness is never saved
  over a note that is gone.
- [S-1346], [S-1347], [S-1349], [S-1350], [S-1351], [S-1352], [S-1353], [S-1354], [S-1355], [S-1356], [S-1357], [S-1358], [S-1359], [S-1360], [S-1361], [S-1362], [S-1363], [S-1364], [S-1365], [S-1366], [S-1367], [S-1368], [S-3963]: moved with the Notes widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Notes/`).
- **[S-1348]** One `NotePool` per process: a change lands in memory at once and raises `Changed(id)`
  for a body, `Changed(null)` for the list; widgets re-read only for their id or null. Disk work runs
  off the UI thread, one operation at a time, in order; a queued body write is coalesced, never
  stacked. An unflushed local edit outranks an incoming body (original S-09/S-34). The pool is flushed
  on exit after the surfaces close.

Not ported, deliberately: the pop-out window (original S-11..S-13, user decision); the original's choice
of where the bar goes (S-29: there is no bar, [S-14770]). The selection bubble (S-26) came back as the selection's
menu at the pointer ([S-14772], owner, 2026-11-20); the "On this
device" source row (S-35: there is no other source); a comfortable-measure cap at L (a 560-wide card
is about 80 characters already, and a cap would leave the empty band the ladder exists to avoid).

## Music and Pomodoro: parity and the whole tile (PF)

- [S-1460], [S-1466], [S-1467], [S-1987]: moved with the Pomodoro widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Pomodoro/`).
- **[S-1461]** `PomodoroSounds` ports `alarmSound.ts` note for note: one note sequence plus a
  timbre per sound; the focus cue is the sequence (it rises), the break cue the same notes
  reversed. Off is the empty plan and plays nothing.
- **[S-1462]** Sounds are synthesised, not bundled: the original shipped no audio files (Web Audio
  oscillators and band-passed noise). `SoundPlan` renders the same score — sine/square/sawtooth/
  triangle (PolyBLEP-band-limited) and seeded noise through an RBJ band-pass (Q 0.8), piecewise-
  linear pitch and gain envelopes, 250 ms tail — to a 16-bit mono 44.1 kHz WAVE at volume/100.
  Deterministic; starts and ends silent. Played by `CuePlayer` ([S-153], single-flight).
- **[S-1463]** Every sound is levelled to one peak bound (0.9, the largest sum of concurrent voice
  gains, exact at envelope breakpoints); no sound clips at volume 100.
- **[S-1464]** Music `HideWhenIdle` {Never (default), NoSession, NotPlaying} (lenient → Never).
  NoSession hides while Windows reports no session (and before the first snapshot); NotPlaying
  hides any state but Playing. The view calls `IWidgetSurface.SetHidden` ([S-873]); edit mode
  always shows the card; a preview never hides. While hidden, no position ticker.
- **[S-1465]** The progress line is a seek bar (the item's seek slider since 2026-12-17, [S-16519]): click jumps, drag scrubs (the
  elapsed label follows), release commits through `TryChangePlaybackPositionAsync` in the
  session's own frame (StartTime + position). Only when the session reports
  `IsPlaybackPositionEnabled` and a duration (`CanSeek`); otherwise a plain line with no input.
  Capture lost mid-drag cancels. A refused seek re-reads the session.
- **[S-1468]** Music keys via the keyboard lease (`IWidgetKeys`; taken only with a track shown):
  Space/Enter play/pause, Left/Right previous/next, Shift+Left/Right seek ∓5 s (new
  `WidgetKey.ShiftLeft/ShiftRight`; Shift+arrows no longer arrive as plain arrows in other views).
- **[S-1469]** The large tiles split the subtitle into artist and album (album dropped when it
  repeats the artist). No "Playing · <app>" line (retired, [S-666]).
- [S-1475], [S-6406], [S-6407]: moved with the Music widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Music/`).
- Not ported: the compact-header default of the original's [S-21] (WinUI header modes differ);
  `pollInterval` (legacy, unused).
  Not live-verified: actual sound output of the cues and the preview, single-flight stop, seeking
  against real players (Spotify, browsers), the hidden card's hit-region on the desktop, and keys
  through the lease.

## Audio visualizer (VISUALIZER)

- [S-3200], [S-3207], [S-3211], [S-3217]: moved with the Audio visualizer widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.AudioVisualizer/`).
- **[S-3201]** The analyser (was [S-1470]): WASAPI loopback of the default render endpoint
  (console role), mixed to mono, Hann-windowed 1024-point FFT, 24 log bands from bin 1 to Nyquist,
  sqrt compression ×3.5, clamped 0..1 — the original's. Float32/Int16/Int32 mix formats; anything
  else and silent packets count as zeros.
- **[S-3202]** Bars rise at once and fall 0.06 per frame (was [S-1471]). The worker drains every
  33 ms while sound arrives or a bar is up, and every 150 ms once all are down and nothing came
  (inside the 200 ms capture buffer); in silence it sends frames only until the bars are down,
  then nothing. A packet the capture flags silent is silence, not sound ([S-6332]). Display cadence, not a correctness path: event-driven loopback capture is
  unreliable across drivers.
- **[S-3203]** One shared capture worker (`AudioLoopback`, `CaptureLease`; was [S-1472]): the first
  subscriber starts it, the last stops it (signalled, never joined on the UI thread); a remount that
  overlaps old and new never stops it; a worker that ended is restarted by the next subscriber. A
  tile subscribes only while it is attached, loaded and not a preview, so game mode (which detaches
  every widget, [S-920]) and a hidden view cost nothing. Frames are coalesced to one queued draw per
  tile.
- **[S-3204]** Self-healing (was [S-1473]): an `IMMNotificationClient` (immortal native object) flags
  a change of the default render device and the worker re-acquires at once; any capture error
  retries after 500 ms (logged once per distinct HRESULT). COM is MTA on the worker; every interface
  pointer and the mix format are released on every path; no exception leaves the thread or a
  callback. The worker reports whether it reached the device (`CaptureLease.Report`: unknown on a
  new worker, told to subscribers once per change, and at once to one joining a failed worker).
- [S-3214], [S-3215]: retired 2026-12-23: the feed carried the sound's own trace for the Waveform style, which is gone.
- Not live-verified: loopback capture against real output and device-switch healing, the
  unavailable sentence on a machine with no output device, the idle cadence's CPU cost, and the
  capture stopping under game mode.

## Clock, Sun & moon, Quote and Scratchpad: parity and the whole tile (PJ)

Tests: `tests/Themia.Core.Tests/DeskParityTests.cs` (the astronomy); the clock, the sun, the moon,
the quote and the scratchpad are modules of their own, each with its SPEC.md and tests.

- [S-1480], [S-1481], [S-1482], [S-1483], [S-1484], [S-1485], [S-1486], [S-1487], [S-1488], [S-1476], [S-1477], [S-1489]: moved with the Clock widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Clock/`).
- **[S-1490]** The Sun widget adds civil dawn/dusk (sun's centre at −6°; none in white nights), solar noon with the
  sun's altitude, and the day's change against yesterday ("−3m 22s"; none inside the polar circles). Pure in
  `SolarPosition`.
- **[S-1491]** The next full or new moon, whichever comes first, from the same linear lunation as
  the phase, so the date agrees with the disc.
- **[S-1494]** The place is picked by city name through the shared `PlaceSearch` ([S-2840], Open-Meteo
  geocoder, resolved once at the pick); exact name/latitude/longitude stay editable (asked for as
  text under the search's answers, [S-3101]) and validated
  (S-171's refusal rule unchanged). This supersedes S-171's "no geocoding service" reason.
- [S-1495], [S-1990], [S-1496], [S-6404], [S-6405]: moved with the Quote widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Quote/`).
- [S-1497], [S-1498], [S-1499]: moved with the Scratchpad widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Scratchpad/`).
- **[S-1500]** Clear asks first, through the one confirmation of Themia, `ConfirmDialog` (Sdk.WinUI; also the folder's delete, [S-1330], the
  notes' delete, [S-1364], and the scratchpad's clear, [S-1501]): Windows' own dialog over the window that asks ([S-3727]), with the question,
  optionally a line of detail, the action and Cancel, the default. Escape, a closed dialog or Cancel are "no". The host installs what shows it as it starts
  (`ConfirmDialog.Shown`). No widget view and no part of the surface opens a `ContentDialog`, and every flyout or menu a widget opens (a rename box, a note,
  `ItemMenu`) is its own popup window, never clipped to the card. Tests read the source (`ConfirmDialogTests`); a dialog is no part of a render.

## Stopwatch, alarm and drives (KARPO-2)

Four widgets after Karpo (`karpo-app`, `docs/widgets.md` §84 and §92 the stopwatch, §106 the alarm,
§91 the removable devices, §75, §99 and §122 the drive). The stopwatch, the alarm and the drive
widgets are modules of their own (`src/Widgets/Themia.Widget.Stopwatch`, `.Alarm`, `.Drive`,
`.RemovableDrives`, each its SPEC.md). What they share stays here: the SDK's `AlarmRules.cs` (with
`IAlarm`, what an alarm config holds for the service) and `DriveRules.cs`, Core's `StateAlarmSlots.cs`,
tests `AlarmTests` (the module host) and `DriveRulesTests`; services `Services/AlarmService.cs` (+
`AppHost.Alarms.cs`, behind `IWidgetHost.Alarms`), `Services/Drives/DriveCatalog.cs` and
`DriveService.cs`.

## Stopwatch

Moved with the widget into its module: `src/Widgets/Themia.Widget.Stopwatch/SPEC.md` ([S-4600]..[S-4605]).

## Alarm

- [S-4620], [S-4628], [S-4629], [S-4630], [S-4631]: moved with the Alarm widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Alarm/`).
- **[S-4621]** Times parse strictly (hours 0–23, two-digit minutes); unknown day words are dropped and
  days are written once each, Monday first; a name is one line of at most 40 characters; a
  hand-edited file is repaired loudly.
- **[S-4622]** The next ring is the alarm's time on the first day after now it may ring on, reckoned on
  the wall clock of the zone in force and kept as a UTC instant. A time summer time skips rings at the
  first minute after the gap; a time winter time says twice rings once, at the first.
- **[S-4623]** The **alarm service** (app lifetime, started by the host, never by a render) keeps the
  alarm of every alarm widget of every view (`AlarmSlot.Of`: one per widget whose config is an
  `IAlarm`, keyed by the widget's id; `AlarmBook`, synced on every state change and every switch on a widget), so an alarm rings
  whether or not its widget is shown (another view, game mode). Deleting the widget deletes its
  alarm (a ring stops); an undo brings both back, set from then. One waitable timer is set to
  the next thing due (a ring, a snooze ending, a ring that has run five minutes) as an absolute UTC due
  time, which Windows keeps through a clock change and fires on waking when it passed during sleep. It is
  set again after every tick, on `WM_TIMECHANGE` (zone cache cleared) and on resume
  (`WM_POWERBROADCAST`). Nothing polls; with no alarm on, nothing is set. Set at a time already past it
  is tomorrow's: switching on or starting never rings for a moment before. Late by up to five minutes
  (asleep through it, the clock set forward) it rings once when seen; later it is missed. Each ring or
  miss is remembered, so the clock set back never rings it twice.
- **[S-4624]** The widget says, under the time in the language's clock, its name and: Off; Ringing (accent); "Snoozed
  until 7:10"; for an alarm that repeats, its days ("Every day", "Weekdays", "Weekends", else "Mon, Wed"
  in the language's week); for one that rings once, Today, Tomorrow or the day.
- **[S-4625]** A ring sounds until Snooze (the widget's snooze), Dismiss, or five minutes pass. An alarm
  that does not repeat turns itself off when its ring is over (dismissed, run out or missed), and that is
  written to the file.
- **[S-4626]** A ring plays the widget's ringtone looped (`CuePlayer.PlayLooping`: `PlaySound` with
  `SND_LOOP`; Off rings silently) and shows a Windows notification with the app's identity
  (`AppNotificationManager`: packaged, the package's; unpackaged, registered as "Themia" with its icon):
  the alarm scenario, the name and the time, Snooze and Dismiss, its own audio muted. A button's
  arguments cross a trust boundary: only those two actions, and only for an alarm the service holds. The
  notice goes when the ring stops, however it stops.
- **[S-4627]** **Alarms ring only while Themia runs**, and its menu says so (a note). One that came due
  while Themia was closed does not ring at the next start (it is set from then).

## Drives

- **[S-4650]** One walk of the drives (`DriveCatalog`, after Karpo's `DriveWatch`): every letter of
  `GetLogicalDrives`, its kind (`GetDriveTypeW`: fixed, removable, CD, network, RAM disk), label and
  file system (`GetVolumeInformationW`) and the space free to this user (`GetDiskFreeSpaceExW`), with the
  critical-error box off so an empty reader never asks for a disk. A reader with nothing in it is
  NoMedia. A fixed disk on USB, FireWire or SD (`IOCTL_STORAGE_QUERY_PROPERTY` bus type, asked with no
  access rights) is hot-plug: an external disk. Drive is one drive's card, the drive lists
  every drive of a kind ([S-16650]). They share one reader and one walker: the drive service ([S-4655]) is the only caller of
  this walk; the disk meter's volumes and the disk-space figures are its last walk's.
- **[S-4651]** A drive is named as This PC names it: its label, or "Local Disk", "USB Drive", "CD
  Drive", "Network Drive", "RAM Disk", then the letter; a mapped share without a label is
  "share (\\server) (Z:)".
- **[S-4652]** Its kind as Explorer's Type column says it, with the file system: "Local Disk · NTFS",
  "Removable Disk · exFAT", "Network Drive", "Disconnected network drive".
- **[S-4653]** The capacity bar is the used share as the Chart block's bar ([S-6717]: the 4 track, its
  fill in the load's role: the accent, Caution from 70 %, Critical from 90 %, `DriveRules.Role`; the
  figure itself keeps the primary role); with it "419 GB free of 931 GB", or why there are no figures:
  "No media", "Connecting…", "Disconnected", "Not connected".
- **[S-4654]** A network drive is never waited for. `WNetGetConnectionW` (the redirector's own record,
  no question to the network) speaks first: a connection Windows remembers but has not made
  (`ERROR_CONNECTION_UNAVAIL`) is disconnected and its share is not asked. Any other share is probed on
  the pool, one probe per letter at a time. Until its first answer it is "Connecting…" (never the red
  cross at start); after that the last answer stands while a new one is out, and an answer that changes
  whether it is there walks again.
- **[S-4655]** The drive service (`DriveService`) is the one delivery of the drives, for every drive
  widget: one walk on the pool, single-flight, when Windows says a volume came or went
  (`WM_DEVICECHANGE` arrival or removal, heard by the command window, also for a share mapped or
  dropped), when a share answers, and every 30 s while anything watches (free space). Drive and
  the drive lists watch it while live ([S-1880]); the system hub's disk activity source
  holds a watch while its feed lives, so the disk meter is read from app start like
  every hub source ([S-2513]). A settings
  page reads its last walk, or walks once when nothing watches.
- **[S-4656]** A walk that changes nothing shown tells nobody: two walks are the same when every drive
  is, free space compared to the megabyte.
- **[S-4657]** A drive's picture is the shell's icon for a local drive that is there (cached per drive and medium) on
  the family's icon sizes (16, 32, 48, [S-6704]); the kind's glyph (`DriveRules.Glyph`, secondary) until it is in,
  always for a share (never asked for a picture: that is a question to the server), and in a render, whose drives are
  not this PC's. A disconnected share says so in words ([S-21452]); its picture wears no badge.
- **[S-4660]** Which drives are removable (`DriveRules.IsRemovable`, Eject's rule): a stick or a card (removable), a disc
  (optical) and an external disk (hot-plug fixed) that is there; an empty reader is not. (Removable drives, the widget that
  listed them, is the USB sticks' list since 2026-11-23, [S-16656].)
- [S-4661], [S-4662], [S-4664]: moved with the Removable drives widget into its module's `SPEC.md`, now the drive lists'
  (`src/Widgets/Themia.Widget.Drives/`).
- **[S-4670]** Drive (add menu: Devices & power, [S-3511]): one drive (`drive`, a root; empty for the system drive; anything
  else is repaired to the system drive at load). A drive that is not there keeps its card, "Not
  connected".
- [S-4674]: moved with the Drive widget into its module's `SPEC.md` (`src/Widgets/Themia.Widget.Drive/`).
