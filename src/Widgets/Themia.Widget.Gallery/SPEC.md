# Gallery

The module `gallery` ([S-6911]): pictures from a folder, one picture file or Bing's photo of the day.
Its tags are this file's alone; the root `SPEC.md` holds the host's sections and what the gallery
shares, with their root tags: a file source, its empty states and the set up button ([S-761],
[S-1862]), the photo of the day and its credit ([S-762], [S-3112], the SDK's `BingPhoto`), the one
shared source per folder, the decoded pictures and each widget's place ([S-3410]..[S-3413], the
host's `GalleryService` behind `IWidgetHost.Gallery`, the SDK's `GalleryMemory` and `GalleryStates`),
the hourly rescan ([S-3792], `GallerySourceKey.RescanInterval`), the picture files ([S-303], [S-304],
the SDK's `ImageFiles`), the persisted settings ([S-305]), the slideshow keys ([S-1992], the SDK's
`ControlKeys`) and the sticker's turn and outline rules ([S-774], [S-775], the SDK's `StickerRules`
and `RotatedBox`).

Owning files: everything in this folder: `GalleryModule.cs` (descriptor, glyph, view factory, menu
lines, JSON context), `GalleryConfig.cs` (with its styles, fit and settings), `GalleryView.cs` (the
source through its host, on the picture base: `PictureView`, root [S-18710]) with `.Layout.cs` (the frames, each a
`PicturePart`, the decodes through `IWidgetHost.Gallery`, the sticker) and `.Commands.cs` (the hover item, the menu, the keys,
opening through its launcher),
`GalleryArrangement.cs` (scatter, mosaic and grid), `GalleryPlan.cs` (the ladder), `StickerOutline.cs`
(the outline from a second decode), `GalleryMenu.cs` (its properties-menu lines: the folder through the SDK's
`PickFolder`, the picture file through `SettingsHost.OwnPicker`), `Preview/` (Debug renders:
`--state sample|slideshow|grid|scatter|mosaic|file|sticker|controls|empty|missing|failed`, Windows' own wallpapers),
`Localization/Locales/` (its own `GalleryStr`, 30 languages, its style names included). Tests:
`Tests/GalleryLayoutTests.cs` (run by `tests/Themia.Modules.Tests`); its config under the root's rules is
the module host's `GalleryHostTests` and `GalleryPersistenceTests`.

- **[S-760]** `Source` is a closed set: `Folder` (default), `File`, `Bing`. Folder uses `Path` +
  `Recursive`; File uses `FilePath`; Bing needs no setup. The properties menu shows only the lines the
  chosen source (and, for the slide time and picture size, the layout) uses ([S-778]).
- **[S-764]** Scatter: square prints, one per cell of the grid shape for the count (spare cells left
  empty at random), centre near the middle of its cell, side 1.1–1.35× the square as large as the cell
  (capped at 90% of the card's), tilt ±12° as in the original, stacking order shuffled. The
  original's "within 28% of the centre" heaped every print in the middle of a big card. As many
  prints as its card holds ([S-11207], [S-14410]).
- **[S-765]** Mosaic: the card cut recursively, the first half of the pictures getting a 35–65%
  share, across the longer side (the original alternated; same on a square, no slivers on a strip).
  Cells tile the card exactly with no gaps; always cropped to fill. As many cells as its card holds
  ([S-11207], [S-14410]).
- **[S-6402]** The gallery's styles ([S-6000]) are its layouts, `GalleryConfig.Style`
  (`GalleryStyle`, `"style": "slideshow"`): **Slideshow**, **Grid**, **Scatter** ([S-764]) and
  **Mosaic** ([S-765]), in that order; the Layout row is gone. A folder's choice: one picture file
  and the photo of the day are drawn whole in any style ([S-762]). The slide time shows under Style
  for Slideshow only and the fit for Slideshow and Grid ([S-6074]); another style builds the menu again.
- **[S-766]** Grid: the columns and rows of tiles its card holds (a new one 3 × 2, 24 tiles at most), 4 apart,
  full-bleed, filled row by row, every cell a picture ([S-20876]).
- **[S-20876]** **How a grid's tile gets its size** (`GalleryPlan.GridOf`, `CellSide`): as many tiles of 96 as the card holds,
  sharing it evenly, so a tile is between 96 and just under twice that and nothing is left over. Not tiles of one fixed size
  with a gap at the right: a photo wall is full-bleed, a picture has no size of its own to keep, and the gap would read as
  a missing picture. With fewer pictures than cells the grid is a smaller one whose every cell is filled, its tiles as near
  square as they come, leaving out as few pictures as it can. A card under one tile is one picture. Tests
  `GalleryLayoutTests.S20876_`.
- **[S-20877]** **A scatter's prints are whole on the card**: a turned print's centre stays far enough in for all its corners,
  its side no more than the card's short side holds. A card whose shorter side is under half a tile (48) is one picture
  (`GalleryPlan.Scatters`): prints there would be specks. Tests `GalleryLayoutTests.S20877_`, `.S764_`.
- **[S-767]** The plan (`GalleryPlan.For`, from the config and the pictures, never the size): a
  layout with one picture to show is that picture full-bleed with nothing on it. Slideshow: the
  hover bar, at every size (the "1/20" counter went with the card header, [S-12481]); the picture is the whole slot (no "up next" thumbnails, retired
  [S-666]; no file-name or "N of M" line, [S-2760]). Scatter and mosaic are dealt from the widget's
  own seed ([S-3412]), so a resize moves pictures rather than reshuffling them.
- **[S-11207]** Converted to the sizing ([S-2438]), headerless by default: **Grid** (a folder's) is its
  cells of 96 (no Cell size since 2026-11-20, owner: "the size should not be settable, it is set by the size of the
  widget", [S-2449] retired): as many columns and rows as the card holds at a cell's optimal, sharing it
  ([S-14500], `GalleryPlan.Cells`), the card's alone
  ([S-14410], root [S-20190]: no line; the stored `Columns` and `Rows` are gone); a new one 296 × 196. **Slideshow**, **Scatter**, **Mosaic** and a single
  picture (a file, the photo of the day) keep a free range, 160..800 × 120..600 (a new one 320 × 240);
  the picture fills it. Scatter and Mosaic show as many pictures as their card holds in 96 cells and their 4
  (`GalleryPlan.ShownIn`, 1..12, a new one six; owner, 2026-11-20: "Anything that's just 'how many of the same
  item' (days, hours, weeks, processes) follows the card's size", [S-14410]: the Pictures shown line is gone).
  Tests `GalleryLayoutTests.S11207_S14410_`. The tile-per-120-DIP grid, the prints per area and the counter and hover bar from
  Regular width are gone (`GridCapacity`, `ScatterCapacity`, `MosaicCapacity`). It stays in the app;
  the owner asked that it is not in the store pictures.
- **[S-768]** *(Retired: no "up next" thumbnails to tap, [S-767]. Home / End and the arrows still
  jump, [S-1992].)*
- **[S-769]** The hover bar shows only while the pointer is over the widget (or it has the keyboard focus), in the
  slideshow with more than one picture. Pause is not persisted. It is the picture base's foot item (root [S-18713]; owner,
  2026-12-16, WR-101): the thin row over the picture's foot on the scrim, no words ([S-2760]), its controls the item's icon
  buttons Previous, Pause/Resume, Next, the order every transport has and the bar had, Pause/Resume the primary in the
  accent where it stands ([S-19781], `GalleryControls.Slideshow`), at the row's end (`--state controls` draws it). Tests
  `GalleryLayoutTests.S769_`. Known gap: the item's controls row follows the card's direction, so in a right-to-left
  language it reads Next | Pause | Previous where the old bar was held left to right ([S-1113]); the base would need a
  controls option that keeps a transport left to right. Its own solid pill centred 8 above the foot is gone. The base's picture holds the gallery's canvas; every
  picture on it (the slide, the grid's tiles, the mosaic's cells, the scatter's prints) is a `PicturePart` (root [S-18711]):
  its box, corners, fit and placeholder; the arrangement stays the gallery's. The card's corners clip the pictures
  (`IWidgetCorners`).
  At every size (root [S-20884], `GalleryControls.BarAt`): on a new card a list's thin row, larger with a larger
  card; Pause or Resume alone, in the middle, in a card too narrow for three; none in one lower than the row (30), where no
  glyph would read.
- **[S-20885]** **A sticker's outline is a share of the sticker** (`GalleryPlan.OutlineAt`): the width set is a new card's (240 on its
  shorter side), thinner in a smaller and wider in a larger one, at least 1; a picture smaller than its card is worked out
  at up to four times its pixels, so the outline is no staircase. Tests `GalleryLayoutTests.S20885_`.
- **[S-20886]** The sample deals its scatter and mosaic from one fixed seed: its picture is the same every time.
- **[S-770]** The slideshow's own timer runs only while it is a folder slideshow with more than one
  picture and not paused.
- **[S-771]** Double-click a picture opens it; right-click a picture: Open, Show in Explorer,
  Pause / Resume, Refresh images (no layout switch, [S-1746]).
- **[S-773]** The card's menu adds Pause / Resume and Refresh images (re-reads now and deals a new
  scatter / mosaic); the layout is the style only ([S-1746]).
- **[S-2760]** No words on a picture (user rule, [S-666]): no title, credit or file name under or
  over any picture, at any size, in any layout or source (slideshow included), and no hover tooltip
  naming it (the photo of the day's credit tooltip, [S-3112], is the one exception); the freed height is the picture's. No card header names it ([S-12480]; a Header
  widget of the person's own does, [S-9600]). The picture's name stays only as its screen-reader name. (`GalleryPlan`; tests
  `S2760_`.) Debug renders show real pictures with
  `--render widget Gallery … --state slideshow|grid|scatter|mosaic|file` (Windows' own wallpapers).
- **[S-776]** The one main picture (slideshow, file, photo of the day) has **no backing fill**, so a
  PNG's transparent pixels and a letterbox show the card, or the desktop on a transparent surface
  ([S-32]): a cut-out picture on a transparent Gallery is a sticker on the wallpaper. Tiles (grid,
  scatter, mosaic) keep their placeholder fill while they decode.
- **[S-777]** The outline is worked out from a second decode of the file at the size shown (longest
  side rounded up to 64 px, at most 2048, never above the picture's own; files over 64 MB are shown
  without one), the distance pass on the thread pool, drawn as a bitmap under the picture. It is
  asked again only when the picture, colour, width, angle, scale or the frame's size (in 32-DIP
  steps) changes; a newer ask cancels the one in flight, and until it lands the picture is fitted by
  its own shape. Debug: `--render widget Gallery … --state sticker` (the app's logo, −15°, white).
- **[S-778]** Its options are all on the properties menu ([S-3719], user request 2026-10-19); it
  has no settings page. Under Style what the layout draws ([S-6074]): **Slide time** (1 s to an hour,
  a length with its unit, [S-20376]) and **Picture size** (Fill / Fit). Then Appearance ([S-3723])
  and, each group behind a divider, **Source** (A folder / One picture / Bing photo of the day, [S-760]) and the source's own lines: a
  folder's **Folder** (one row, root [S-20374]; "No folder chosen" while empty), then **Include subfolders**,
  **Pictures** (1..60) and **Shuffle**, then Open in File Explorer (greyed without a folder); a picture
  file's **Image**, then (Browse offers only the types it draws; a typed name is refused where it is not a
  picture, [S-761]), **Rotation** (−180..180°), **Outline**, and with it **Outline colour** (the
  colour submenu, [S-3724]) and **Outline width** (1..24 px). A typed path is checked by `FolderPath`
  as it is typed and refused with the reason, never repaired; empty means nothing chosen.
  (Tests `GalleryMenuTests`.)
- **[S-20376]** **Slide time** is a length with its unit (root [S-20125]); **Rotation** and **Outline width** are sliders ([S-20123]). Test
  `GalleryMenuTests.S778_S20376_`.
- **[S-779]** A gallery with nothing to draw says why in the picture base's message ([S-18670], [S-18714]) in place of its
  content ([S-6714], G6 2026-10-29), never a centred panel: still reading, a folder with no picture in
  it and no network for the photo of the day are plain (the gallery's glyph, tertiary); a path that
  cannot be, a folder or picture that is gone, refused or unreadable, a file that is not a picture and
  Bing not answering are problems (the caution warning), with Retry (reading again) only for a read
  that failed and Bing not answering (`GalleryFormatting.Look`, `Retries`). The reason and its advice
  are one sentence, cut with an ellipsis, all of it in the tooltip. Nothing chosen yet is the card's Set
  up row, whose sentence is the source's: "Choose a folder of pictures", or "Choose a picture" for one
  picture file (`GalleryConfig`'s `SetupSentence`, [S-1862]). A tile still decoding has the subtle
  role as its placeholder; a scattered print's edge is a hairline in the control stroke. Debug:
  `--state empty|missing|failed`. (Tests `GalleryStatusTests`.)
- **[S-811]** Pictures (Gallery widget) slideshow: Left / Right step, Space pauses (the original's S-29). Other
  layouts take no keys.
- **[S-1620]** Pictures (Gallery widget): a slide can be held for as little as **1 s** (`GalleryConfig.MinSlideSeconds`;
  the menu's slide time starts there, up to an hour, typed), as the original's S-09/S-18. Stored values are clamped to
  1..3600 s.
- **[S-19333]** *(Retired 2026-12-16: nothing is stretched, [S-19602]; `GalleryPlan.Cells` and `ShownIn` count square cells.)* **On stretched cells the grid, the scatter and the mosaic show the cells they showed where the view was made**
  (`GalleryPlan.Cells`, `ShownIn`): a cell is counted at its side that much longer on its axis ([S-19305]), so the
  same pictures stand in the same columns and rows, each cell stretched with the card. Tests `GalleryLayoutTests.S19333_`.

Needs a manual pass: the widget on a live desktop ([S-769]..[S-773], [S-776], [S-777], [S-811]: a
folder of real photos in every style, a picture added and removed while shown, Bing's photo of the day
online and offline, a sticker turned and outlined, the hover bar, the keys through the lease, opening a
picture and its folder, the properties menu's folder and picture pickers), never in a render or a test.
