# Video stream

The module `videoStream` ([S-6911]): a live camera picture, an MJPEG stream, a snapshot polled on an
interval, or a video Windows plays itself. Its tags are this file's alone; the root `SPEC.md` holds
what it shares and reads of the host, with their root tags: the reconnect backoff ([S-464], the SDK's
`VideoStreamRules`), rotation ([S-468], the SDK's `RotatedBox`), the
refresh interval ([S-470]), the transports and MJPEG ([S-471], [S-472], the host's `StreamSession`
behind `IWidgetHost.Streams`), Space to pause ([S-1991], the SDK's `ControlKeys`) and the HLS cap
([S-6602], the SDK's `HlsVariants`).

Owning files: everything in this folder: `VideoStreamModule.cs` (descriptor, glyph, view factory,
menu lines, JSON context), `VideoStreamConfig.cs` (the address gate, fit, rotation, paused, refresh, its title bar),
`StreamArrangement.cs` (where everything stands in any box, and the sizing, pure), `StreamWords.cs` (the state, its mark,
button and words, pure), `StreamPanel.cs` (the picture and what stands beside it), `VideoStreamView.cs` (the session through
`IWidgetHost.Streams`, the frames, Windows' player for a video, the title bar's end), `ShownWatch.cs` (whether the card can be
seen), `VideoStreamMenu.cs` (its properties-menu lines), `Samples/`, `Preview/` (Debug stills, [S-1314]),
`Localization/Locales/` (its own `VideoStreamStr`). Tests: `Tests/StreamArrangementTests.cs`, `Tests/StreamWordsTests.cs`,
`Tests/VideoStreamConfigTests.cs`, `Tests/VideoStreamMenuTests.cs`
(run by `tests/Themia.Modules.Tests`); its config under the root's rules is the module host's
`VideoStreamHostTests`.

The widget runs only while it can be seen. A paused camera, or one whose card is not in the tree or is
collapsed (`ShownWatch` follows the card's ancestors), holds no socket and no decoder; `Detach`
releases everything.

- **[S-465]** The camera's right-click menu has the title bar's lines, **Pause/Resume**, **Rotate** and **Refresh**. Refresh
  reconnects at once with the backoff reset. The list is read fresh each time the menu opens ([S-1743]).
- **[S-21345]** **The picture fills the card under the title bar every list has** (`StreamArrangement`, `HeadFrame`, root [S-20290]): a
  new card is 300 × 200, its picture 16:9 under the bar and edge to edge; any size after that. From 100 wide and high the bar stands. The
  picture has all of the rest, cropped to fill it (or whole or stretched, by Fit), and nothing beside it: a larger card never has a smaller
  picture, but for the bar's own height where it arrives. What the bar does not say stands on a plate at the picture's foot, 8 from its left corner; **under 60 high the card is a line**
  of the same words, without a picture. What stands there comes from the width alone, each with its room in every state, in this order: the state's
  mark and its shortest words, **Retry or Resume in sight** at the end (from 24 high; not where the bar has it), in a card without a bar the name at 12 strong,
  the name at 14 strong, the state's longer words. So no state takes the name away, and the longest words wait until the name stands with them;
  with the bar hidden, or a bar over the plate, there is no name to wait for. Too narrow for
  any word, the mark alone in the middle; a live picture has none. Under the pointer Pause, Rotate and Refresh (root [S-21341]), without the one
  the bar or the plate has already; the plate gives way while they stand on it, but one with a button of its own keeps its place and they
  stay away. A picture under the bar
  parts itself from it; a message under it has the bar's hairline. Tests `StreamArrangementTests.S21345_`.
- **[S-21346]** **Every card says what the stream is doing** (`StreamWords`), in the longest words that fit:
  "Live" with the accent's dot, or with a refresh interval the picture's age; "Paused at 10:38", "Paused" with the pause; "No picture for
  4m", "No picture", "4m" with the caution's glyph; "Connecting" and a refusal over a picture that stayed end in its age. The bar says it only where the mark, the longest words (an age held at two figures) and the button all
  leave the name whole, else the plate does; so the name's type follows the card and never the state. The bar's button is Pause, Play while paused,
  Refresh over a last picture, from 200 wide beside the whole name. Rolled up the bar has the mark at every width, in one room for every state, and the words where they fit. **The stream's
  address is never drawn**: a stream without a name is "Video stream", and a reason that holds anything like an address gives way to a
  plain sentence. Tests `StreamWordsTests.S21346_`, `StreamArrangementTests.S21346_`.
- **[S-21347]** **The last picture stays when the stream is paused or drops**, dimmed to 45 % (20 % under the glyph of a card under 40)
  against a ground of its own, so no wallpaper shows through, with its age; another address drops it, and so does a restart. A video Windows plays (MP4, HLS) keeps none: its player takes
  its picture with it.
- **[S-21348]** **Without a picture the message base says why** (root [S-18670], `StreamWords.Why`), in its place from the smallest card
  up. A stream that is tried again: "Reconnecting", "No stream", with Retry. One that gave up: "Stream refused the connection", "Refused", or what the connection said, "Stream
  unavailable", "No stream", with Retry. An address that cannot be used: what is wrong with it, "Not set up", with Set up. Paused: "Paused",
  with Resume. "Connecting", without an action. A stream the user named says its name first in a card without a title bar (root [S-22530]). Tests
  `StreamWordsTests.S21348_`.
- [S-20878], [S-20887], [S-11208], [S-1312]: retired 2026-12-23 by [S-21345]: the chrome over the picture (the strip with frame rate and
  picture size, the status chip, their two switches) and the card's **Shape** are gone; a new stream's Fit stays fill and crop.
- **[S-466]** Fit: whole picture (letterbox), fill and crop (the default), stretch (was [S-16]). One
  `Stretch` mapping drives both the decoded-frame `Image` and the video player.
- **[S-467]** The stream address is checked by `WebInput.Url` on every read — http/https only, no
  credentials, no UNC, refused rather than repaired — and the menu's address box explains a refusal as it is typed (was
  [S-09]). A refused address shows its reason ([S-21346]) in place of the picture; an
  empty one is the Set up button, its sentence "Add a stream" ([S-1862], was [S-02]).
- **[S-469]** Paused is persisted, so a parked camera stays parked across restarts and uses no network
  (was [S-07]).
- **[S-20397]** **Refresh is a slider with its steps**, as every other widget's (WR-129, WR-130): Live, 1, 2, 5, 10 and 30
  seconds, 1, 2 and 5 minutes (`VideoStreamMenu.Intervals`). A stored interval between two is kept and stands at the last it
  reaches. It is offered for every address: whether one plays as a video, which has no interval, is known only from the
  server's answer, not from the address. Test `VideoStreamMenuTests.S20397_`.
- **[S-473]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. **Address** (the address box, root [S-20126], starting from what is there; checked as typed, [S-467]:
  "Only http and https addresses" for another scheme, `WebInput`'s reason otherwise; stored trimmed; empty clears it
  and the widget waits for setup) and how it is read, **Refresh** (0 to 300 s, a slider
  with its steps, [S-20397]; 0 reads "Live" and keeps the stream open); after a divider the picture,
  **Fit** ([S-466]) and **Rotation** (0° / 90° / 180° / 270°, a slider with its steps, [S-468]); and a note: pause, rotate and
  reconnect are on the right-click menu, cameras that need a password are not supported. The title bar's lines are the host's
  (root [S-20293]). (Tests `VideoStreamMenuTests`.)
- **[S-1313]** **A picture's age is said again only while it can change** (`StreamWords.Tick`): each second in its first minute, then
  four times a minute, through the shared ticker; never for a stream held open (it is "Live"), never on a still or a card
  that is not seen. An open stream's frames draw no words. Test `StreamWordsTests.S1313_`.
- **[S-1314]** Debug renders draw stills only, never a camera: `--state sample|hover|paused|dropped|connecting|unavailable|refused|named|namedrefused`
  (a made-up picture, no address reached).

Needs a live pass: a real MJPEG camera, a snapshot endpoint on an interval, an MP4 and an HLS stream
(the cap at a small tile), a camera that drops off the network and comes back, and Pause surviving a
restart.
