# Audio visualizer

The module `audioVisualizer` ([S-6911]): what the speakers play, drawn as a spectrum in three styles, and what it is called.
Its tags are this file's alone; the root `SPEC.md` holds the host's sections and the capture's root
tags: the analyser [S-3201], the bands' fall [S-3202], the one shared capture worker [S-3203] and its
self-healing [S-3204] (the host's `AudioLoopback` behind `IWidgetHost.Loopback`, the SDK's `Spectrum`).

Owning files: everything in this folder: `AudioVisualizerModule.cs` (descriptor, view factory, its one menu line, JSON
context), `AudioVisualizerConfig.cs` (its three styles and the names that went), `VisualizerArrangement.cs` (where words and
graph stand in any box, pure), `VisualizerBands.cs` (bands to bars, curve and spokes, pure), `VisualizerSound.cs` (what is
playing and when it is silent, pure), `AudioVisualizerView.cs` (the feeds, the words, the silence), `SpectrumCanvas.cs` (the
drawing per style), `Samples/`, `Preview/` (Debug renders: `--state sample|longname|notrack|graph|sunk|quiet|unavailable`),
`Localization/Locales/` (its own `AudioVisualizerStr`). Tests: `Tests/AudioVisualizerTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-3200]** `AudioVisualizer` (`AudioVisualizerConfig`, `audioVisualizer`): the spectrum of whatever the PC plays. Listed
  under Media beside Music; glyph `Glyphs.Visualizer`. Never a title bar ([S-3711]). It is the family's chart ([S-6717]): the
  accent and its wash, never a typed colour.
- **[S-21331]** **Three styles** (`AudioVisualizerStyle`, stored as `"style"`): **Wave** (the default), **Bars**, **Ring**; one
  view, one capture. A new Wave or Bars is 300 × 130, a new Ring 200 × 200; any size after that ([S-20600]).
- **[S-21332]** **The styles that went load as their successor** ([S-21330]): Mirrored and LED as Bars, Radial as Ring, Waveform as
  Wave, each said once in the log at load. Their names still find the widget in search ([S-943]).
- **[S-21333]** **The arrangement is one pure rule** (`VisualizerArrangement.For`): from 100 wide and 60 high (a ring: 150 high) the
  track's name stands over the graph (Strong; Caption under 140 wide), the artist after it on its line from 300 wide in a card under
  100 high where all of it or eight of its letters stand in the room the name leaves, under it from 100 high; from 400 × 200 (a ring: 400 × 300) Title and Body.
  A larger step is taken only where the name stands whole on it, held for a title of 32 letters as Music's: a longer one keeps Strong until
  Title holds it whole, and Caption until Strong does or holds 32 letters.
  A lower card has the name beside the graph from 220 × 20, in every style; any other the graph alone. The album follows the artist
  from 300 wide, the two one text that may end in an ellipsis. A larger card never says less nor smaller nor in less room. Where a large text size leaves the graph
  under 16 the words go. Words keep 12 from both sides on every ground; the wave runs to the card's edges.
- **[S-21334]** **Wave and Bars.** The wave: one point every 8 wide, 5 to the analyser's 24, a curve through them clamped into its
  box, its 2 line over the 16 % wash to the card's foot. Bars: one every 12, 3 to 24, 4 apart (closer in a small
  card, never fewer than a smaller one has), each the wash with a 2 line at its level. A point or bar is the loudest band of its group; a bad level is silence.
- **[S-21335]** **Ring**: spokes from half its radius outwards, the bass at the top, the left half the right's mirror; 12 under 30
  across, 24 under 120, 48 from there. Under its words it stands one gap below them, as large as the card leaves, the bare room at
  the foot. **In a card more than twice as wide as high its words stand beside it**, 24 from it in the card's middle, the ring at the left as large as
  the height leaves: Strong and Caption, Title and Body from 600 × 200, wherever a name of 32 letters, and this one, stands whole there; else they stay over it. From 300 high
  the large words alone stand beside it. Beside them (under 150 high) it stands at the left at the card's height, at most 80; the words' room comes from the
  width alone, one line under 60 high. Alone in the middle: also in a card 100 to 219 wide and under 150 high, which has no name
  on purpose. Over the ring the name would make it smaller than in a smaller card, beside it there is no room, and the name is the
  lesser fact here. A larger card never has a smaller ring.
- **[S-21336]** **What is playing** (the part `VisualizerPart.Playing`, shown on a new card, [S-19000]; the right-click menu's "What is playing"): the title, artist and album of
  Windows' media session (`IWidgetHost.Media`), only while it says something plays. Off, the graph alone, and the session is not
  read.
- **[S-21337]** **Sound without a track** says "Playing" and the output it is heard on; with no output name nothing, and the graph
  has the card.
- **[S-21338]** **Silence**: 5 seconds after the last sound (1 after it is first shown) the message base says "Nothing playing",
  or "Quiet" where that has no room, in place of the face (root [S-18670]), quiet and without an action; on a Transparent ground nothing. Until then the track that stopped keeps its name, so a gap between two tracks
  does not flicker. The next sound brings all of it back at once.
- **[S-14265]** **Unavailable is the message** (owner, 2026-12-10, WR-44): a device the capture cannot reach ([S-3204]) is the
  message in the problem tone in place of the face ([S-18670]: the visualizer's glyph, "Audio output unavailable"), taking no
  pointer.
- **[S-3207]** A Debug render cannot capture sound and holds no feed: `--state sample` draws a still made-up spectrum and track.
- **[S-3211]** A frame writes numbers only and allocates nothing: a scale and an offset per bar, the curve's and the spokes'
  points. Shapes are placed once per layout.
- **[S-3217]** A style change ([S-6005]) replaces the drawing with one of the new style, laid out for the card at once and drawn from
  the newest frame; the capture lease is held throughout, so nothing restarts.

Needs a manual pass: the widget on a live desktop with music playing and stopping (each style), the
output device switched and unplugged while it draws (the capture healing), never in a render: a render
cannot capture sound.
