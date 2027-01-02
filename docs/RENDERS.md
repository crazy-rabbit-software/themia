# Renders and checks

Every command that draws Themia off-screen or checks it, in Debug builds.

The renders and checks are one command surface ([S-69]): `Themia.exe --render <name> …` draws off-screen to PNGs (and
JSON) and exits; `Themia.exe --check <name> …` runs a check, prints and writes its `ok`/`FAIL` lines and its verdict
(`<name>: PASS`, `FAIL (n)`, `CRASHED`). Exit codes: 0 drawn or passed, 1 a failure, 2 it threw, 64 a wrong command line
(an unknown name, a missing argument: nothing ran). `Themia.exe --render list` prints every command of the build with its
usage, generated from the registry (`Shell/RenderCommands.cs`, the Debug ones in `Shell/Gallery/RenderCommands.Gallery.cs`:
a new render adds its line there); `--render states <Kind>` prints one kind's catalog entry. Look at the PNGs; they are how
UI work is verified. A Release build knows `--render list` alone ([S-11854] retired with the add page, [S-16728]).

```
Themia.exe --render widget <Kind> <out.png> [w h] [--theme light|dark] [--state name] [--style name] [--sizes WxH,..|range] [--keys k1,k2|text:abc]
           [--place-cleared]   # a widget about a place with its place cleared [S-2848]
           [--transparent]     # no page behind the cards: the PNG keeps their alpha, for compositing
           [--background-image <full path>]   # the cards' own background image [S-6590]
           [--machine sample]  # the system widgets read the sample laptop, not this PC [S-1931]; any render: SampleMachine.Install(ticker, dispatcher)
           [--config <json>]   # a config fragment merged over the kind's default ({"adapter":"{GUID}"}: a network card on one adapter, [S-14962])
           [--wallpaper <image path>]   # the page is a screen with that wallpaper; the cards frost over it [S-2119]
           # a kind at its range (min, natural, max), side by side (or w×h);
           # a wrong --state prints the kind's states (Stocks: sample|falling)
           [--design border=dashed,borderWidth=4,borderOpacity=0.5,borderColor=#FF0000,radius=4,preset=Midnight,...]
           # a colour is both modes'; light/dark gives a mode its own: accent=#0067C0/#60CDFF [S-24340]
           # and every look token by its key: vibrancy=1,frostSaturation=1.6,innerSurface=vibrant,rowDividers=inset,... [S-2142]
           # --style: any styled kind in one of its styles [S-6006] (Clock: digital|analog|stacked|flip|word|minimal; --state sample fixes 10:42)
           [--chart area|line|bars|candles] [--detail simple|detailed]   # a graph kind in a chart look [S-6752]
           [--span n]   # a single metric's graph over that many hours, a meter's over that many seconds (0: Automatic, [S-24221]); --style gauge on driveFree, driveUsed, batteryHealth [S-21970]
           [--layout-json <out.json>]   # every card's item boxes, grid pitch and the ink outside its items [S-12831]
           [--hover fx,fy] [--pressed fx,fy]   # the item or control at that point of every card (fractions) as under the pointer [S-12831]
           # scripts/item-check.py (repeated items, WR-1..WR-6) and scripts/gap-check.py (the bands to the card's edges) judge the kinds
           # against docs/WIDGET-RULES.md, scripts/size-check.py every size for blank, cut, tiny and lost content (exit 1 on a finding)
Themia.exe --render widget-batch <jobs.json> [--theme dark] [--timeout s]   # many --render widget renders in one process [S-14340]:
           # {"jobs": [{"id", "args": [<what follows --render widget>]}]}; the checks' renders go through it (scripts/renders.py)
Themia.exe --render catalog <out.json>   # every kind of the build: id, project, traits, styles, whether it resizes, naturals (each style's natural size), states [S-14342] [S-19322]
Themia.exe --render library <out.json>   # the add page's subjects and widgets, names and descriptions in every language, for themia.app's widget library [S-24707]
Themia.exe --render iconpicker <out.png> [--search t] [--initials]
Themia.exe --render viewbar|notices|menu|motion|grid <outDir>   # menu and editbar take --windows-theme light|dark: Windows in another mode than Themia [S-24779]; notices takes --theme: every notice shape [S-881a]
Themia.exe --render desktop <outDir> [--icon-size small|medium|large] [--icon-layout below|beside|icononly] [--tint #RRGGBB[@percent]]   # a stand-in desktop
           # of icons of both sources, their states, the band and the tips [S-5605]; the desktop's icon size [S-5593] and layout [S-13970]
Themia.exe --render tiles <outDir> [--wallpaper <picture>] [--raster 100]   # every picture a live icon's tile can be, three sizes, beside Windows' icons [S-24020]
Themia.exe --render drag <outDir>   # the locked desktop: an icon's move with its local grid, icons on the widget grid at each icon
           # size, a lasso selection of icons, several icons moved (drag-groupmove-*), both themes [S-11874]..[S-11879]; --icon-layout below|beside|icononly
           # instead: that layout's icons and fences at medium and large [S-13970]..[S-13976]
Themia.exe --check desk-select <out.txt> [--live] [--twice] [--glass] [--icon-layout below|beside|icononly] [--fence grid|list|horizontal]   # the locked
           # desktop's one selection through a real host and surface: --live drives it with real input (SendInput, over every
           # window), PASS or FAIL [S-12954]; host-level it also moves an icon into the fence and one on the free desktop, drawn
           # mid-move to <out>.move-fence.png / .move-free.png [S-13046], and two icons on the free desktop and into the fence,
           # nothing under the pointer (<out>.move-several-free.png / .move-several-fence.png, [S-13048], [S-16460]), two into
           # the fence with one icon's box entering first (.move-several-first*.png, [S-16461], [S-16463])
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check desk-files <out.txt> [--part rename|files|parity|drags|clicks|views|fences|tabs|grid] [--displays 1|2] [--theme light|dark]   # the desktop's
           # file work through a real host and the shell, on a folder and a clipboard of its own: every way into a rename and out
           # of it, select, new, delete, copy, cut, paste, undo, menus, views, a fence on every view, the tabs of a fence (tabs-*.png, [S-25050]), the icon grid (icon-grid-*.png, [S-25100]..[S-25109]); PASS or FAIL [S-23200]. own-desktop.py runs any
           # check on a Windows desktop nobody sees, so nothing takes the user's screen or focus
Themia.exe --check deselect <out.txt> [--kinds a,b]   # what is selected in a widget ends with a press on empty desktop, another
           # widget or another app, and stays with a right-click or Themia's own window: every kind with keys, PASS or FAIL [S-24250]
Themia.exe --check fade <out.txt>   # widgets fading while nobody uses them: when, what brings them back, that no timer runs after [S-25024]
Themia.exe --check titles <out.txt>   # title bars with a font and a colour of their own and buttons on hover: what is drawn, who shows them, that nothing moves [S-25029]
Themia.exe --check paint-style <out.txt>   # Copy style: a clock's look given to a meter, a fence, an icon and a list with a press each, one undo step
           # each, every way it ends, a picture of each before and after; PASS or FAIL [S-24998]
Themia.exe --check file-query <out.txt> --folder <own folder> [--folders n] [--files n]   # what the File query widget costs on a
           # made-up tree it writes into --folder: first file, whole list, the UI thread's longest hold, a file that comes [S-24244]
Themia.exe --check first-drag <out.txt> [--kinds a,b]   # a desktop icon moves, every other kind stays [S-12950]: a first press on a row, a button, a track,
           # a thumb, a text box, a chart, an empty spot, dragged through the card's own steps off-screen, PASS or FAIL [S-13060]
Themia.exe --check drag-bench <out.txt> [--frames n] [--events n]   # what each stage of a move's pointer step costs on a real
           # surface of 21 widgets, an icon on the locked desktop and widgets in edit mode, solid and Liquid glass [S-11890]
Themia.exe --check lasso-bench <out.txt> [--frames n] [--icons a,b,c]   # what a selection rectangle's moves cost over 10, 100 and 300 icons, one
           # display and two, a 125 Hz and a 1000 Hz mouse, and in edit mode; PASS or FAIL by what is repainted and allocated [S-25155]
Themia.exe --render editbar <outDir> [--theme light|dark] [--only bar|pages|general|appearance|display|views|select|marks|follow|indents]   # the edit bar (editbar-*: nothing,
           # one, several selected, problems, an entry open, Add widget lit (-gallery), narrow), placing; every page's flyout with
           # its pickers open (page-*-general*, -accounts*, -display*, -views*, -appearance*); the selection's page
           # beside real cards (select-*) [S-2328]; the edit marks (marks-*) and a block resized by the selection's frame
           # (marks-*-block*, [S-2460]); a flyout following its page as a card opens and closes (-follow-*, PASS or
           # FAIL, [S-2350]). There is no settings window [S-3585]
Themia.exe --check typing <out.txt>   # every kind of text input of a settings page (and a widget's own boxes) typed into while the
           # state changes and a search's answers come late and out of order: no letter lost, no box replaced, PASS or FAIL [S-23820]
Themia.exe --check refresh <out.txt>   # weather on the device's location over a stand-in network: no warning before a lasting failure;
           # Refresh in one widget's menu asks every source of two displays once [S-23824]
Themia.exe --check add-view <outDir> [--theme light|dark] [--size WxH] [--at-100] [--items n] [--add id] [--times]   # add-view mode through a real host over a
           # stand-in desktop folder: every view previewed and timed, cancelled, added, undone, PASS or FAIL [S-24390]
Themia.exe --check view-background <outDir> [--theme light|dark] [--at-100]   # a view's own background image through a real host on two stand-in
           # displays: drawn, shared, let go, away in add-view mode, its file gone and back, PASS or FAIL [S-24433]
Themia.exe --check editmode <outDir> [--theme light|dark]   # edit mode through a real host: coming and going step by step, what
           # a move, a resize and a placement leave on the screen, the clicks that open and close a widget's settings, and the
           # corners of what is dragged after a page, a pause, a display gone and back, measured, PASS or FAIL [S-23580] [S-24580]
Themia.exe --check corner-order <outDir> [--theme light|dark] [--raster 100]   # two widgets that overlap, in every style, in use and in edit mode: nothing
           # of the one behind is drawn over the one in front, a selected one behind shows its marks faintly; PASS or FAIL, a PNG of each [S-25120] [S-25121]
Themia.exe --check links <outDir>   # what is pointed at in one widget is marked in the others: a day, an event, a task, an app, a person and a drive
           # pointed at by hit test on two stand-in displays with a view each; who answers, nothing moved, all back when the pointer
           # leaves, a menu opens, edit mode begins, the view changes; what one change costs; PASS or FAIL, a PNG of each [S-24557]
Themia.exe --check displays <outDir>   # one view on two stand-in displays, the taskbar left on one and right on the other,
           # through a real host and surfaces: the layout begun at each display's visible corner, every card clear of both
           # taskbars, placement at the far edges, a widget dragged over each taskbar staying there (the visible minimum kept),
           # a view shown on the other display with nothing stored moved; then a view on a coarser and a finer display: scaled with
           # nothing stored, a widget dropped there where it was let go and no other stored box changed, one undo; a taskbar that comes on a display of the view's own grid; a calendar dragged steadily over a 4K one with a dock and a taskbar; PASS or FAIL [S-855] [S-24500] [S-24502] [S-19100] [S-19104] [S-20898]
Themia.exe --check display-changes <out.txt> [--seed n]   # the real display pass over displays that change: resolutions, unplugged and back, renumbered,
           # another connector, no path, none, with a widget held or selected or the gallery open, then a storm from the seed; PASS or FAIL [S-24760]
Themia.exe --render scaled <outDir> [--displays WxH[+bar],..] [--raster 100] [--machine sample]   # Home, Work and a sample desktop as displays of other
           # sizes show them (default 2560x1440 down to 640x480, in DIPs; +bar: its taskbar's height, 48): <view>-<w>x<h>.png the real cards with the grid over them,
           # <view>-sheet.png every display beside the design, each box with its cells, a kept seam green, a lost one or a box off its
           # cells, outside or over another red; FAIL where showing stored anything [S-20891] [S-20898]
Themia.exe --render layout-editor <out.png> [waitMs] [--empty] [--choose]   # --choose: the last pane chosen, its Opens open
Themia.exe --render showcase-views [<statePath>]   # one view per widget kind at its min, natural and max; quit Themia first
Themia.exe --render scene <scenes.json> <scene> <out.png> [--scale <n>]   # a store scene: a whole desktop of widgets
           # to one PNG of exactly screen × scale px (default 2) [S-1074]; store/capture.ps1 draws every scene of store/scenes.json
           # a scene widget may carry "selected": true; a "readyMade" entry too (all its widgets) [S-11860]
Themia.exe --render view <id> <out.png> [--screen WxH] [--theme light|dark] [--scale <n>]   # a prefilled view, on a whole desktop [S-22971]
Themia.exe --render recipe <id> <out.png> [--states kind=state,..] [--scale <n>] [--theme light|dark] [--edit]   # a ready-made
           # group placed, as a scene; --edit: edit mode, the placed widgets selected; no state: its "sample" preview [S-2475]
Themia.exe --check menus <out.json> [--kinds a,b] [--png <dir>]   # every kind's right-click menus (card in use and in edit mode, one and
           # several selected, its items'), read as data and held to the one structure, PASS or FAIL; --png draws each [S-23697]
Themia.exe --check menu-row <out.txt> [--lang <code>]   # the bar of every menu of the shell in every language, at the normal and the largest text size: five commands
           # at most, in one line, each word on one line; no line of a list or submenu cut; PASS or FAIL [S-25160] [S-25162] [S-25164]
Themia.exe --check menu-handles <out.txt> [--times n]   # a menu with a bar, one with a search box and one without opened and closed 200 times each: the windows and handles
           # left behind; PASS or FAIL [S-25166]
Themia.exe --check colours <out.txt> [--theme light|dark] [--kinds a,b]   # every kind in every style and state with each of its own colours changed: one nothing draws,
           # or a part that kept the theme's, is a finding, PASS or FAIL [S-24920]; on its card and Transparent, and after each change on its Layout tab [S-25137]
Themia.exe --check levels <out.txt> [--theme light|dark] [--kinds a,b]   # every kind in every style and state on Card and on Transparent, normal, caution and critical:
           # a background or an edge that changes with the level, or a part that moves or changes size, is a finding, PASS or FAIL [S-25147]
Themia.exe --check menu-ground <outDir> [--theme light|dark]   # every way a menu is built, opened three times: its ground is there and opaque as it opens [S-24260],
           # and nothing of it comes later than its first picture (the keyboard's focus ring apart); PASS or FAIL [S-24598]
Themia.exe --check text-selection <outDir> [--on-display]   # text selected in notes on a real surface, every style and theme: seen, also under its bar and its menu; both
           # clear of it and on the display, in the middle and each corner, at the PC's scale and at 100 %; PASS or FAIL [S-24590]..[S-24593]
Themia.exe --check still-parts <out.txt>   # Windows' own controls with the animations off, made before and after: nothing in them moves; PASS or FAIL [S-24265]
Themia.exe --check installed-apps <out.txt>   # this PC's apps are read as the apps widget reads them, the Store's too, and each may be started; counts alone [S-24893]
Themia.exe --check kept-types <out.txt>   # on a published build: WinUI's types Themia asks for and never makes come as what they are; PASS or FAIL [S-24690]
Themia.exe --check icon-picker <out.txt>   # the open icon picker makes the squares near those seen, not hundreds more; PASS or FAIL [S-24823]
Themia.exe --check type-tokens <out.txt> [--kinds a,b]   # a live card of every kind while the type settings change: nothing thrown, every text as the design has it, none cut in another font [S-24821], PASS or FAIL [S-24180]
Themia.exe --check settings <out.txt> [--kinds a,b,look] [--pictures dir]   # every setting of every kind in every style changed to each other value on a live card: one
           # that changes nothing is a finding, its Appearance tab on both grounds [S-25137] (look: the Appearance page and the formats); --pictures: before over after; PASS or FAIL [S-24285]
Themia.exe --check inline <out.txt> [--kinds a,b]   # every widget's inline box (add row, rename, title, search) open over its rest
           # state at min, natural and max: a finding per part that moved, grew or went; FAIL on any [S-13950]
Themia.exe --check full-view <outDir> --wallpaper <picture>   # a note and a scratchpad full screen: the ground against the card's, PNGs, the text there and back; PASS or FAIL [S-23717]
Themia.exe --check graph-moves <outDir> [--kinds a,b]   # every graph of a reading of this PC, widgets and icons, update by update: each one moves all of it; PASS or FAIL [S-24120]
Themia.exe --check spans <outDir> [--kinds a,b]   # every graph of a time the user sets, in every look and size: each time draws another graph; PASS or FAIL [S-24224]
Themia.exe --check head-fold <out.txt> [--kinds a,b]   # every kind's title bar, one grid cell of height at a time: a list keeps it and its style down to one whole item; PASS or FAIL [S-24471]
Themia.exe --check typed-text <out.txt> [--pictures dir]   # the Text widget read and typed over, at 100, 125, 150 and 200 % and each alignment: every line stands where it stood; PASS or FAIL [S-24473]
Themia.exe --check still-text <out.txt>   # a note's text at rest, with the keys in it, typed in and at rest again: no character moves; PASS or FAIL [S-23547]
Themia.exe --check fill-fit <out.txt> [--scale 1,1.25,1.5,2] [--only <name>]   # every bar, gauge and graph on the pixels at each scale, from 0.5 to 100 %: what
           # is filled inside its track's shape, begun with it and equal to it at 100 %, straight edges on whole pixels, a graph's ends and foot
           # on its plot's; a picture each beside the file; PASS or FAIL [S-24200]..[S-24204]
Themia.exe --check family <out.json> [--theme light|dark] [--kinds a,b]   # the family's render walk [S-6731]; run by
           # scripts/family-check.ps1 over both themes against its baseline
Themia.exe --check switch 1 <out.txt> --widget   # the View switcher on a real surface: in every style its keys show another view, it stands on every view as one, undone in one step [S-24620]
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check switch 1 <out.txt> --hold   # a widget and an icon held at a display's side edge go on to another view and land there; Escape goes back [S-25039]
Themia.exe --check switch <rounds> <out.txt> --times   # how long a view switch takes, press to first frame to rest, and what each stage costs [S-23500]
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check full-screen <out.txt>   # the pause during full-screen apps: a real host, two
           # stand-in displays, another process's windows going full screen over them, PASS or FAIL [S-23644]
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check stay-behind <out.txt>   # the widgets stay behind an app's window through
           # waking, a display lost and back, Explorer restarting and Show Desktop, with the real z-order controller; PASS or FAIL [S-24685]
python scripts/own-desktop.py <log> <timeout s> Themia.exe --check peek <out.txt> [--theme light|dark]   # the desktop called up over another program's windows and
           # put back every way there is, with the time to its first frame; no key is registered; PASS or FAIL [S-25085]
Themia.exe --check layout-cycle <out.txt> [--part known|kinds|mixed|gallery|switch|rescue] [--scale 1.5] [--seconds n] [--seed n] [--kinds a,b] [--shard i/n]
           # no layout goes round without end: cards at every size, state and scale, and the gallery in use; a finding names its seed [S-23861];
           # switch: from Add widget to Add icon and back, on a real surface too [S-23950]; rescue: one put
           # there on purpose stops its widget alone [S-23862], and one in the frame itself is noticed [S-23863]
Themia.exe --check resources <out.txt> [--part rest|edit|move|switch|gallery|cpu] [--covered|--away]   # memory by owner, processor time and
           # wake-ups of two full 4K desktops, against budgets on the published build (publish.ps1 first), about a minute a part [S-23900]
Themia.exe --check switch|startup|drop|ui-bench|clock-style|desktop-items|desktop-menu …   # the rest: --render list says each
Themia.exe --render gallery <outDir> [--theme light|dark] [--category Id] [--edit] [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100]
           # the widget gallery: every tab, searches, a widget clicked, several picked, a drag; the icon gallery (-icons*)
           # under way; --displays small monitors after it (three tabs, a search, a focus) [S-14917] [S-16410] [S-16564]
Themia.exe --check gallery <out.txt> [--width w --height h] [--displays WxH,..] [--wallpaper <picture>] [--raster 100] [--times]   # under the bar (its beak), the head,
           # column bentos (no hole, feet, titles), search (first 8, keystroke ms), a click (takes it, the next places it), the icon gallery, keys, quick
           # settings' two sizes, drag and drop (no jump, whole cells, settings open), each display of --displays; PASS or FAIL
           # --times instead: how long both galleries and every tab take to open, first and again, and what stays once closed [S-23864] [S-23865]
Any render: [--lang <code>]   # any of the forty (en, de, … zh-Hant, … my)
           [--icon-census]   # beside each PNG <png>.icons.json: every icon drawn and its box; then
           # python scripts/icon-clip-check.py <dir> names each icon cut by its box, measured on the PNG [S-2377]
--render editbar, --render iconpicker: [--raster 100]   # drawn at 100 % whatever the display's scale [S-2377]
```

Build output (`artifacts/`, `bin/`, `obj/`) cannot be read by agents; write render PNGs outside it.

Compare render sets with `python scripts/pngdiff.py <before> <after> [--noise <dir>]` (colour and
alpha; never diff with `getbbox()` on an RGBA difference, which sees alpha only and calls every opaque
render equal). Render the "before" set twice with the same build and pass the second run as
`--noise`: changes inside what moved between those runs (live readings, the clock, async loads,
animation frames) are reported as noise, anything else as `pixels`.

**Never start `Themia.exe` without `--render` or `--check` as the first argument.** A bare start hands off to
the copy that is already running and toggles its edit mode. Do not drive the user's running
windows, and do not touch `%APPDATA%\Themia 2` or `%LOCALAPPDATA%\Themia 2`: the renders use a detached
state store.
