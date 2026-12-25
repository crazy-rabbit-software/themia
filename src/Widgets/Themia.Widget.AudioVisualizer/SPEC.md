# Audio visualizer

The module `audioVisualizer` ([S-6911]): what the speakers play, drawn as a spectrum in three styles, and what it is called.
Its tags are this file's alone; the root `SPEC.md` holds the host's sections and the capture's root
tags: the analyser [S-3201], the bands' fall [S-3202], the one shared capture worker [S-3203] and its
self-healing [S-3204] (the host's `AudioLoopback` behind `IWidgetHost.Loopback`, the SDK's `Spectrum`).

Owning files: everything in this folder: `AudioVisualizerModule.cs` (descriptor, view factory, its one menu line, JSON
context), `AudioVisualizerConfig.cs` (its three styles and the names that went), `VisualizerArrangement.cs` (where the graph
stands in any box, pure), `VisualizerBands.cs` (bands to bars, curve and spokes, pure), `VisualizerSound.cs` (what is
playing and when it is silent, pure), `AudioVisualizerView.cs` (the feeds, the words, the silence), `SpectrumCanvas.cs` (the
drawing per style), `Samples/`, `Preview/` (Debug renders: `--state sample|longname|notrack|graph|sunk|quiet|unavailable`),
`Localization/Locales/` (its own `AudioVisualizerStr`). Tests: `Tests/AudioVisualizerTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-3200]** `AudioVisualizer` (`AudioVisualizerConfig`, `audioVisualizer`): the spectrum of whatever the PC plays. Listed
  under Media beside Music; glyph `Glyphs.Visualizer`. It is the family's chart ([S-6717]): the
  accent alone, never a typed colour.
- **[S-21331]** **Three styles** (`AudioVisualizerStyle`, stored as `"style"`): **Wave** (the default), **Bars**, **Ring**; one
  view, one capture. A new Wave or Bars is 300 × 130, a new Ring 200 × 200, the title bar with it; any size after that ([S-20600]).
- **[S-21332]** **The styles that went load as their successor** ([S-21330]): Mirrored and LED as Bars, Radial as Ring, Waveform as
  Wave, each said once in the log at load. Their names still find the widget in search ([S-943]).
- **[S-21333]** **The graph is the body, alone** (WR-195; `VisualizerArrangement.Fit`): the title bar says the song and at its end the artist, only beside the
  whole song and else not at all; the graph has all of the body within the system widgets' margins (`MeterLayout.Edge`; to the sides on a Transparent ground), nothing written on
  it. A larger card is the same graph larger. With the title bar hidden, or in a card too small for it, the graph alone. Rolled up nothing is captured. Tests
  `AudioVisualizerTests.S21333_`.
- **[S-21334]** **Wave and Bars**, in the accent, filled, with no fields behind them. The wave: a curve through the bands clamped into its box, mirrored round the middle. Bars: from the
  bottom, a sixth of their step apart. One every 10 wide, 2 to the analyser's 24. A bar or point is the loudest band of its group; a bad level is silence.
- **[S-21335]** **Ring**: as large as the body lets it, in its middle; round spokes from half its radius outwards, as thick as their number leaves them room, the bass at the top, the left half
  the right's mirror; 12 under 30 across, 24 under 100, 48 from there.
- **[S-21336]** **What is playing** (the part `VisualizerPart.Playing`, shown on a new card, [S-19000]; the right-click menu's "What is playing"): the title and the artist of
  Windows' media session (`IWidgetHost.Media`) in the title bar, only while it says something plays. Off, or where no title bar stands, the session is not
  read.
- **[S-21337]** **Sound without a track** says "Playing" and the output it is heard on; with no output name the title bar says the widget's name.
- **[S-21338]** **Silence**: 5 seconds after the last sound (1 after it is first shown) the message base says "Nothing playing",
  or "Quiet" where that has no room, in place of the face (root [S-18670]), under the widget's name, never an old song's, quiet and without an action; on a Transparent ground nothing. Until then the track that stopped keeps its name, so a gap between two tracks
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
