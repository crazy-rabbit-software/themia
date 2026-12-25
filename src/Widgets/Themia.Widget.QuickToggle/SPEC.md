# The quick setting (QUICK-TOGGLE)

The module project `Themia.Widget.QuickToggle`: one kind, `quickToggle` ("Quick setting"), whose config targets one of the
thirteen quick settings (owner, 2026-11-23: *"the toggle buttons should be possible to be even smaller, you should be able
to select what they toggle, this means that they should actually be merged into one widget and not be multiple ones. in
the gallery and everywhere else they should still appear as if they were multiple widgets though. but in the backend it is
the same one."*; earlier, *"Toggles should stay apart"*: each stays its own card). What every target shares is the host's
and the SDK's (root `SPEC.md`, Quick-setting toggles: [S-3900]..[S-3921]; the view `QuickToggleView`, its face
`ToggleFace` and its pure plan `ToggleLayout` ([S-22800]..[S-22807]), the rules `QuickToggleFacts` and `QuickToggleRules` with each target's row (`QuickToggleTarget`), a click's rule `SwitchIntent` (root [S-23840]), the style
`QuickToggleStyle` and the config `QuickToggleConfig` in the SDK, its source behind `IWidgetHost.Toggles` in the host); the
presets it is offered as are the registry's ([S-16680]..[S-16687]).

Owning files: everything in this folder: `QuickToggleModule.cs` (the targets as data, `QuickToggleTargets`: each one's
key, add-page name, caption, search words and place; its presets and the folds of the old kinds; the module and its
Toggles line; the JSON context), `Localization/Locales/` (its own `QuickToggleStr`). Tests: `Tests/QuickToggleTests.cs`
(run by `tests/Themia.Modules.Tests`).

- **[S-16700]** **One kind, its target a setting.** `quickToggle`'s config holds `Target` (a `QuickToggle`, written by its
  camelCase name: `wifi`, `airplaneMode`; Wi-Fi at first; a name this build does not know is repaired to Wi-Fi and said) and
  `Style` (Button at first, [S-3916]), both kept by `Clone`. Its page's own line is **Toggles**, a choice of the thirteen by
  their names on the tile ("Wi-Fi", "Do not disturb"), wearing the target's glyph; a pick switches the card in place: the
  view lets go of the old setting's source and follows the new one ([S-3907]). It never needs setting up and never has a
  header ([S-3901]); its descriptor declares it a one-readout widget ([S-6737]).
- **[S-16701]** **Each target's facts are one row.** The SDK's `QuickToggleRules.Targets` holds each setting's name on the
  tile, its glyph on and off ([S-3902]: sound and microphone struck through while muted) and the reason it is most often
  unavailable for (a preview's true sentence); the module's `QuickToggleTargets` adds its add-page words and place. Nothing
  else switches on a target.
- **[S-16702]** **The checks draw every target.** Its preview states are the toggle's (on, off, unavailable, unknown, hover,
  pressed, refused, on Wi-Fi) and one per other target, named by its key (`bluetooth` … `gameMode`: that setting on), so the
  item and gap checks and the audit see every glyph and name; any target in any state is `--config {"target":"…"}`.
- **[S-16703]** **It is offered as thirteen widgets.** Each target is a preset ([S-16680]): the add page's Quick settings
  subject lists them run by run as the thirteen kinds stood (Wi-Fi, Bluetooth, Airplane mode | Sound, Microphone, Spatial
  sound, Mono audio | Night light, Color filters, Rotation lock | Energy saver, Do not disturb, Game mode), each named "<name>
  on/off" with its caption, glyph and search words, so it never reads as another widget ("Bluetooth on/off" beside the
  Bluetooth devices widget); the gallery's Quick settings tab shows each at its size and its least ([S-16562]); the search
  finds each on its own words; the ready-made Quick settings group places `quickToggle/wifi`, `/bluetooth`,
  `/doNotDisturb`, `/nightLight` and the first-run Home its six. The kind itself has no tile.
- **[S-16704]** **A placed old toggle becomes the quick setting of its target.** Each removed kind (`wifiToggle` …
  `gameModeToggle`, the target's key and "Toggle") is folded on load ([S-16690]): the card keeps its id, box, style and look
  and becomes `quickToggle` with that target, one logged line each.
- **[S-17150]** *(Replaced 2026-12-23 by [S-21055].)*
- **[S-17151]** **No On/Off line.** (Owner, 2026-11-23: *"actually from the toggles and the buttons remove the on/off text
  in general"*.) The accent says on or off, the tooltip in words ("Wi-Fi: On"); the card never writes either
  ([S-21042]).
- **[S-17152]** *(Replaced 2026-12-25 by [S-22800]: a quick toggle has four layouts of its own, a power button keeps [S-21050]'s.)*
- **[S-17153]** **One size and place of words at one size of card.** (Owner, 2026-11-23: *"at the same size the text and
  icon size for the toggle widgets and power widgets should be the same regardless of the amount of text."*) The box alone says
  the glyph's size, the name's step and where both stand, for every toggle alike ([S-21068]).
- **[S-16706]** *(Replaced 2026-12-23 by [S-21053], [S-21055].)*
- **[S-21042]** **What a toggle knows beside its name** (`QuickToggleFacts`, `CardFacts`), said in its tooltip ([S-22807]): a fact and rows, each toggle's own from what Themia
  already reads, empty where there is nothing to say: never "On", "Off" or "--". Tests `QuickToggleFactsTests`.
- **[S-21043]** A source's reading carries its detail (`ToggleDetail`): high savings, since when night light is on, which do not disturb
  profile, the output's level and name, the spatial format. A click on its way to the other state leaves it out.
- **[S-21044]** Wi-Fi, Bluetooth and energy saver say what one of the host's feeds reads (the network, the devices, the battery), followed only in the
  state that says it and while the pointer is over the card. Wi-Fi: "Connected" and its own adapter's link speed, rows Link speed, Download, Upload, never
  the PC's sum; "Not connected" with no wireless adapter up. The network's name is not said: Windows gives it only with the location permission.
- **[S-21045]** Bluetooth: how many are connected, each device once (**[S-21041]**, `BluetoothReadings.Connected`: a headset of both radios is enumerated twice), and the lowest battery; a line for each that reports one, the lowest first.
  Over those the first line says how many alone. Tests `QuickToggleFactsTests.S21045_`.
- **[S-21046]** Energy saver: the charge left, "High savings", the time left. Night light: "Since 07:30", from a day on the date. Do not disturb: priority or
  alarms only. Sound: "At 62%", "Speakers muted". Microphone: whether apps hear you. Spatial sound: its format. Airplane mode, rotation lock, mono audio, color
  filters, game mode: what it does while on. One that cannot be switched says why, short on a tile, and never in words that read as the off state:
  one Windows holds says who does ("Blocked by Windows", "Set by Windows").
- **[S-21047]** A name too long for its box is a short one of the language's own ("Quiet", "Airplane"); which size, and whether there is a label at all, the box says for every toggle alike ([S-21068]). A language's short names are no longer
  than "Bluetooth", which every language has; English and German have them, one without falls back to its long names. Test `QuickToggleFactsTests.S21047_`.
- **[S-21048]** *(Replaced 2026-12-25 by [S-22801]: the owner took the whole card in the accent back as one of four, WR-192.)* A name that is no style is the first one, and that is logged ([S-6004]).
- **[S-21049]** A refused click is said until the next press, the next reading, or for 10 seconds, whichever comes first (`SwitchIntent`).
- **[S-21053]** *(Replaced 2026-12-25 by [S-22806].)*
- **[S-21054]** Every target lands at 110×100 in every style, so a change of style never resizes a card.
- **[S-21055]** *(Replaced 2026-12-25 by [S-22803].)*
- **[S-22800]** **Four layouts, each a style** (owner, 2026-12-25, WR-192, shown five beside the old look: *"i like multiple of them, make them into
  different layouts then: 1, 2, 4, 5"*): **Button** (the first), **Filled**, **Switch** and **Light bar**, of the same parts: the glyph, the name and one
  lamp, which takes the accent while on. `ToggleLayout` (pure) plans the card's box, `ToggleFace` draws it. The box alone picks the form, never the name
  ([S-21068]) or the state: on and off differ in colour, and in a switch's knob. A larger card says no more: its lamp fills it, and it never loses the
  name or says it shorter. Tests `ToggleLayoutTests` walk every box from 20 to 800 in every style.
- **[S-22801]** **Filled**: the whole card is the lamp, in the card's own corners; the glyph over the name in the middle, beside it under 64 high.
- **[S-22802]** **Button**: from 100 × 80 the system widgets' title bar ([S-22601]) with the name, and one button with the glyph filling the rest. Lower,
  the name at the left inset and the button at the end, 44 long under 60 high; from 60 high the title bar again where that line would say a name shorter.
  Under 100 wide the button alone.
- **[S-22803]** **Switch**: the same, the button a track with a knob of half its length that carries the glyph: right is on, and up on one taller than wide.
  A track under 40 long is a button.
- **[S-22804]** **Light bar**: glyph and name as in Filled over a thick bar along the foot; under 44 high and from 100 wide one line with the bar, 48 long, at
  its end, where that says every name whole.
- **[S-22805]** One margin all round the lamp by the card's shorter side: 12 from 100, 8 from 44, 4 from 28, else 2; none on a Transparent card ([S-20055]).
  The glyph is 16, 32 only where the box it stands in is large on both sides, and smaller only in a box under its own size.
- **[S-22806]** **The states.** On: the lamp in the accent, lighter under the pointer and pressed. Off: the lamp a quiet track. Not read yet: off, the glyph
  tertiary. Refused: off, the glyph the caution sign, and "Windows did not switch it" in the caution colour, shorter where it must be. Not available: glyph
  and name dimmed, and why. Those words stand in the lamp's place, under the name in Filled and Light bar, and at the end of a low card's line instead of
  the lamp; where no wording has room the tooltip alone says it. On a Transparent card a refusal keeps its plate ([S-21059]).
- **[S-22807]** **What else is known stands under the pointer** (as the system widgets', [S-22607]): the tooltip says the state, then the fact ("2 connected",
  "Speakers at 62%") and a line per row. The card itself says none of it. Test `ToggleLayoutTests.S22807_`.

The thirteen kinds it replaced, each its own module and config until 2026-11-23 (owner, that day: *"they should actually be
merged into one widget and not be multiple ones … but in the backend it is the same one"*):

- **[S-8200]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `wifiToggle` is the quick setting targeting wifi, [S-16704].)*
- **[S-8300]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `bluetoothToggle` is the quick setting targeting bluetooth, [S-16704].)*
- **[S-8400]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `airplaneModeToggle` is the quick setting targeting airplaneMode, [S-16704].)*
- **[S-8900]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `soundToggle` is the quick setting targeting sound, [S-16704].)*
- **[S-9000]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `microphoneToggle` is the quick setting targeting microphone, [S-16704].)*
- **[S-9100]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `spatialSoundToggle` is the quick setting targeting spatialSound, [S-16704].)*
- **[S-9200]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `monoAudioToggle` is the quick setting targeting monoAudio, [S-16704].)*
- **[S-8600]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `nightLightToggle` is the quick setting targeting nightLight, [S-16704].)*
- **[S-9300]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `colorFiltersToggle` is the quick setting targeting colorFilters, [S-16704].)*
- **[S-8700]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `rotationLockToggle` is the quick setting targeting rotationLock, [S-16704].)*
- **[S-8500]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `energySaverToggle` is the quick setting targeting energySaver, [S-16704].)*
- **[S-8800]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `doNotDisturbToggle` is the quick setting targeting doNotDisturb, [S-16704].)*
- **[S-9400]** *(Retired 2026-11-23 by [S-16700]: "they should actually be merged into one widget and not be multiple ones"; `gameModeToggle` is the quick setting targeting gameMode, [S-16704].)*

Needs a manual pass: switching each setting itself on a real desktop (never in a render or a test, [S-1251]).
