# Video stream

The module `videoStream` ([S-6911]): a live camera picture, an MJPEG stream, a snapshot polled on an
interval, or a video Windows plays itself. Its tags are this file's alone; the root `SPEC.md` holds
what it shares and reads of the host, with their root tags: the title ([S-460], the SDK's
`VideoStreamRules`), the reconnect backoff ([S-464]), rotation ([S-468], the SDK's `RotatedBox`), the
refresh interval ([S-470]), the transports and MJPEG ([S-471], [S-472], the host's `StreamSession`
behind `IWidgetHost.Streams`), Space to pause ([S-1991], the SDK's `ControlKeys`) and the HLS cap
([S-6602], the SDK's `HlsVariants`).

Owning files: everything in this folder: `VideoStreamModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `VideoStreamConfig.cs` (the address gate, fit, rotation, paused, refresh,
the chrome's two switches), `VideoStreamView.cs` (the session through `IWidgetHost.Streams`, the frames,
Windows' player for a video) on the picture base (`PictureView`, root [S-18710]) with `.Overlay.cs` (the chip and the hover
item it hands the base),
`ShownWatch.cs` (whether the card can be seen), `StreamChromeRules.cs` (the chrome ladder, its words,
the frame-rate meter, the Status row's look, the tick's lease), `Preview/` (Debug stills, [S-1314]), `VideoStreamMenu.cs` (its properties-menu lines), `Localization/Locales/` (its own
`VideoStreamStr`, 30 languages). Tests: `Tests/StreamChromeTests.cs`, `Tests/VideoStreamConfigTests.cs`, `Tests/VideoStreamMenuTests.cs`
(run by `tests/Themia.Modules.Tests`); its config under the root's rules is the module host's
`VideoStreamHostTests`.

The widget runs only while it can be seen. A paused camera, or one whose card is not in the tree or is
collapsed (`ShownWatch` follows the card's ancestors), holds no socket and no decoder; `Detach`
releases everything.

- **[S-465]** The camera's right-click menu has **Pause/Resume** and **Refresh** (was [S-11] and the
  original's `contextActions`); rotation is a setting (and an overlay button), not a menu entry ([S-1746]). Refresh reconnects at once with the backoff reset.
  Context actions are a card-level hook: a view implements `IWidgetContextActions` and the card lists
  them in the list under the icon row ([S-1743]), read fresh each time the menu opens.
- **[S-20878]** **The stream fills its card** (WR-156, WR-157, 2026-12-23): a new stream's Fit is fill and crop, so a card of any
  shape is picture edge to edge; at a new card's own size (16:9) that is the whole picture as before. A stored Fit stands.
  The strip's controls and the chip leave as the card narrows ([S-20887]). Tests `StreamChromeTests.S20878_`.
- **[S-20887]** **The foot says less as the card narrows, never part of a word** (`StreamChromeRules.Foot`): the camera, the state with
  the frame's age, the details and three buttons; without the details; with Pause alone; without the age; without the
  camera; the state alone. The form is chosen on a frame just come, so an age that ticks moves no button. It is a list's thin row on a new card and larger on a larger one (root [S-20884]); in a strip
  lower than the row the strip itself, its words at the strip's scale and no button. Tests `StreamChromeTests.S20887_`.
- **[S-466]** Fit: whole picture (letterbox), fill and crop (the default, [S-20878]), stretch (was [S-16]). One
  `Stretch` mapping drives both the decoded-frame `Image` and the video player.
- **[S-467]** The stream address is checked by `WebInput.Url` on every read — http/https only, no
  credentials, no UNC, refused rather than repaired — and the menu's address box explains a refusal as it is typed (was
  [S-09]). A refused address shows its reason in the Status row ([S-1314]) in place of the picture; an
  empty one is the Set up button, its sentence "Add a stream" ([S-1862], was [S-02]).
- **[S-469]** Paused is persisted, so a parked camera stays parked across restarts and uses no network;
  it shows "Paused" (was [S-07]).
- **[S-20397]** **Refresh is a slider with its steps**, as every other widget's (WR-129, WR-130): Live, 1, 2, 5, 10 and 30
  seconds, 1, 2 and 5 minutes (`VideoStreamMenu.Intervals`). A stored interval between two is kept and stands at the last it
  reaches. It is offered for every address: whether one plays as a video, which has no interval, is known only from the
  server's answer, not from the address. Test `VideoStreamMenuTests.S20397_`.
- **[S-473]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. First its parts' cards ([S-19003]: Details holding **Status chip**, Controls holding **Controls
  on hover**, [S-1312]); Appearance ([S-3723]), then **Address** (the address box, root [S-20126],
  starting from what is there; its host at the line's end; checked as typed, [S-467]: "Only http and
  https addresses" for another scheme, `WebInput`'s reason otherwise; stored trimmed; empty clears it
  and the widget waits for setup) and how it is read, **Refresh** (0 to 300 s, a slider
  with its steps, [S-20397]; 0 reads "Live" and keeps the stream open); after a divider the picture,
  **Fit** ([S-466]) and **Rotation** (0° / 90° / 180° / 270°, a slider with its steps, [S-468]); and a note: pause, rotate and reconnect are on the
  right-click menu, cameras that need a password are not supported.
  (Tests `VideoStreamMenuTests`.)
- **[S-1312]** Video stream chrome (`StreamChromeRules.Chrome`), the same at every size
  ([S-11208]), drawn by the picture base (root [S-18710], `StreamChromeRules.Spec`; owner, 2026-12-16, WR-101): with the
  pointer on the picture (or the keyboard focus), the base's foot item in the thin row over the picture's foot on the scrim
  (its lead the stream's glyph in the dot's role, its title the state and the frame's age, its subtitle the camera's
  resolution and measured frame rate, its controls Pause/Resume (the primary), Rotate and Refresh, the old strip's order,
  `StreamChromeRules.ItemControls`, tests `StreamChromeTests.S1312_the_items_controls_`: the same handlers as the
  context menu's); the base's chip at the picture's top start with the state and transport, its dot in the dot's role. Its two parts ([S-473]; SPEC PARTS, [S-19000]: `VideoStreamPart`, table
  `VideoStreamParts`, the page's Controls and Details cards) and nothing else decide them: `Controls` (shown on a new card:
  invisible until hovered) gates every hover part; `Status` (left out on a new card, because the original had no chrome)
  gates the chip. Only the decode size follows the card's area. Debug: `--state sample` (the item shown) and `plain` (the
  pointer away: the chip alone). Tests `StreamChromeTests.S1312_the_chrome_is_the_picture_bases_`.
- **[S-11208]** Converted to the sizing ([S-2438]): the picture keeps its
  **Shape** (a menu line: 16:9, the default, 4:3, 1:1 or Free; a quarter turn of Rotation stands it
  up): with a shape a new card and its least take the stream's shape (a new one 320 wide, `VideoStreamSizing`);
  the card then takes every grid cell ([S-14500]: the width no longer steps by 32 and the height no longer follows it;
  the stored `Span` is gone, [S-14502]) and the picture is fitted in it by its Fit; Free keeps a free range from
  160 × 120 (a new one 320 × 240). The stream's own frame size is not read for it (the sizing is the config's alone): the
  user picks the shape that matches the camera. Its least is the picture base's for the parts the chrome draws
  (root [S-18715]: the item's 220 wide, the chip, a band of picture and the item's 30), widened to that in its shape (16:9:
  220 × 124). Tests `StreamChromeTests.S11208_with_the_chip_`. No tier shows or hides the strip, the controls or the chip.
- **[S-1313]** What the chrome says (`StreamChromeRules`): "LIVE" for an open stream, "every 10 s"
  in interval mode, "connecting" before the first frame, "reconnecting n" after the n-th failure in
  a row (reset by a frame), "paused"; frame age "now" / "4 s ago" / "2 min ago" / "3 h ago";
  resolution "1280×720" from the frame's own size before the decode scaled it (`FrameFacts`
  through `IStreamSink.OnFrame`; for MP4/HLS the player's natural video size); frame rate over the
  last 5 s of arrivals (`FrameRateMeter`, monotonic timestamps, "12 fps" / "2.5 fps"), shown only
  for an open MJPEG stream; transport MJPEG / Snapshot / Video / HLS. The age ticks through the
  shared ticker at 1 s only while the strip is on screen and the stream is live, never on a still (the
  sample: `StreamChromeRules.AgeTicks`), held once
  (`TickLease`): the ticker fires a new subscription at once, inside Subscribe, and that first tick
  asked again and subscribed again until the stack overflowed whenever the strip first showed on a
  live stream (2026-10-29). (Tests `TickLeaseTests`.)

- **[S-1314]** On the family's blocks (G6, 2026-10-29). A stream with no picture to draw says why in
  the message in place of the picture ([S-18670]), never a centred panel
  (`StreamChromeRules.Look`): a refused address or a reply this widget cannot show is a problem (the
  caution warning) with no action, only the menu mends it; a dropped stream is a problem with Retry
  (reconnect now, the backoff reset; why the last attempt failed is in the sentence's tooltip); a paused
  one is plain, the pause glyph tertiary, with **Resume** (2026-12-16: the message stands in place of the picture and its
  hover item, so the item's one-click play is the message's action; the least, 220, holds it); connecting is plain. The
  message is the picture base's (root [S-18714]): the chip and the item never stand over it. The state dot a round 8 in the
  accent while live, caution while it waits, tertiary while paused (no critical red for a working stream,
  `StreamChromeRules.DotRole`). The strip of its own and its pill (the solid role, `ControlsBlock.IconButton`s) are gone.
  Debug renders draw stills only, never a camera: `--state sample|paused|connecting|dropped|refused`
  (a made-up frame, no address reached). (Tests `StreamStatusTests`.)

Needs a live pass: a real MJPEG camera, a snapshot endpoint on an interval, an MP4 and an HLS stream
(the cap at a small tile), a camera that drops off the network and comes back, and Pause surviving a
restart.
