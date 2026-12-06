# Character (character)

The module `character` ([S-6911]). Its tags are [S-10200]..[S-10299], this file's alone; the root
`SPEC.md` holds the host's sections.

Owning files: everything in this folder. Tests: `Tests/CharacterTests.cs` (run by
`tests/Themia.Modules.Tests`).

- **[S-10200]** An animated character on the desktop that plays with the mouse (owner, 2026-12-06: "add a widget that can
  show animated characters that also interact with your mouse as well that you can place on your desktop"). A square
  drawing scaled as one (80 to 480 DIPs, natural 140, `ScalesAsOne`), standing on the wallpaper with no card until a
  background is given it (`StartsTransparent`); in the gallery's Media tab under the audio visualizer. Its drawing is scaled
  to its ink's box (`CharacterDesign.Frame`), so it reaches the content's top and foot and stands centred across ([S-14301]).
- **[S-10201]** Which character it is, is its style (`CharacterStyle`, the page's Style picker): Mochi, Bolt. No other
  line.
- **[S-10202]** Its mood (`CharacterBrain`, pure): Idle; Curious with the pointer within 1.5 of its sizes of its middle;
  Happy with the pointer over it; Excited for 1.6 s on a click (a press and release within 4 DIPs) or a stroke; Sleepy after
  40 s with no pointer near, Asleep after 90 s; Startled for 0.9 s when the pointer comes near a sleepy or sleeping one.
  The view asks the brain when the mood changes by itself next and sets one timer for it, never a poll.
- **[S-10203]** A stroke is three turns back and forth over it within 1.5 s.
- **[S-10204]** Its eyes follow the pointer anywhere over the display (the surface's pointer moves, handled ones too):
  the pupils travel toward it, all the way from one character's size away, less when closer, ahead when on them. The face
  per mood: open eyes (wide when curious or startled, half shut when sleepy), shut arcs when happy, excited or asleep; a
  smile, a grin, a small round mouth or a flat line; the cheeks' blush stronger when happy or excited.
- **[S-10205]** Motion: Mochi breathes (a squash on its feet), Bolt hovers (a bob); both blink now and then; Bolt's antenna
  light pulses; asleep, a Z rises; excited, it hops and hearts rise; startled, a hop and a "!". None of it runs with
  Windows' animation effects off, nor on a preview card (the gallery, a render, `IWidgetHost.IsPreview`: a render settles
  on a still picture, [S-15900]): the face still follows the pointer and changes with the mood.
- **[S-10206]** A character is data (`CharacterDesign`: its shapes as path data in a 100 by 100 box, where its eyes, mouth
  and cheeks go and in which colours, whether it floats) over the one rig for every character; a new character is a
  design entry and a style value, nothing else. Path data is the subset `ArtPath` reads (M, L, C, Q, A, Z, absolute); a
  design that names anything else fails its tests.
- **[S-10207]** Mochi: a soft round rice cake with a sprout, bead eyes and pink cheeks.
- **[S-10208]** Bolt: a small blue robot with a screen for a face, glowing eyes and an antenna light.
- **[S-10209]** Its sample is the character awake; its previews are each mood, still (`--state idle|curious|happy|excited|sleepy|asleep|startled`).

Needs a manual pass: on the live desktop, the eyes following the pointer across the display, a click, a stroke, sleep and
waking, at its min, natural and max (showcase views, [S-1810]).
