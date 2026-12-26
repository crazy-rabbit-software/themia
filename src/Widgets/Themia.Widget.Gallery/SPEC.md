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
`PicturePart` with a `CropBox`, the decodes through `IWidgetHost.Gallery`, the sticker) and `.Commands.cs` (the slideshow's buttons, the menu, the keys,
opening through its launcher),
`GalleryPlan.cs` (where the pictures stand and the sizing, pure), `StickerOutline.cs`
(the outline from a second decode), `GalleryMenu.cs` (its properties-menu lines: the folder through the SDK's
`PickFolder`, the picture file through `SettingsHost.OwnPicker`), `Preview/` (Debug renders:
`--state sample|slideshow|grid|file|sticker|nofolder|empty|missing|failed`, Windows' own wallpapers),
`Localization/Locales/` (its own `GalleryStr`, 30 languages, its style names included). Tests:
`Tests/GalleryLayoutTests.cs` (run by `tests/Themia.Modules.Tests`); its config under the root's rules is
the module host's `GalleryHostTests` and `GalleryPersistenceTests`.

- **[S-760]** `Source` is a closed set: `Folder` (default), `File`, `Bing`. Folder uses `Path` +
  `Recursive`; File uses `FilePath`; Bing needs no setup. The properties menu shows only the lines the
  chosen source and style use ([S-778]).
- **[S-22842]** **A title bar, and nothing on a picture** (WR-195): the title bar says what the pictures are of (the folder's name, "Photo of the day", else "Gallery"; the person's own title
  first); a slideshow of more than one picture has "3 of 24" at its end and Previous, Pause or Resume, Next, Many pictures "24 pictures". Words and buttons
  leave before the name is cut. Under it the pictures stand framed (root [S-22843]). With the title bar hidden, or in a card under 100 either way, they have the card to its edges and
  nothing is ever drawn on them, under the pointer neither: the buttons' commands are the right-click menu's and the keys'. Tests `GalleryLayoutTests.S22842_`.
- **[S-21342]** **One picture** (`GalleryStyle.Slideshow`, the default): the picture on show fills its room (the card's under the title bar). A
  room over 2.4 times as wide as high (from 30 high) has it at the start at 16 : 9 of the height and the ones that follow in one row
  beside it; one over 1.7 times as high as wide (from 30 wide) has it on top as a square and the next ones under it. They share
  what is left evenly, as many as come nearest a square (in a column 16 : 9); a folder with too few shares the room alike. A turn moves
  all of them on by one. Every cell has a picture, none stands twice, 4 apart, inner corners 4. A new gallery of either style is 300 × 200.
- **[S-21343]** **Many pictures** (`GalleryStyle.Grid`): as many as the card holds up to **Pictures**, or all there are. The columns
  come from the width alone (2 from 98, 3 from 166, then one about every 100) and the rows from the height alone (2 from 86, 3 from
  146, then one about every 75), so a card larger either way never shows fewer; a cell grows only where the count stays. They
  stand in even cells between 1 : 1.4 and 2.4 : 1, the shape nearest 4 : 3; where no even grid of the count has that, in rows that
  differ by one, the shorter first. No cell is empty.
- **[S-21344]** Mosaic and Scatter went and load as Many pictures, each said once in the log ([S-21330]).
- **[S-6402]** The gallery's styles ([S-6000]) are `GalleryConfig.Style` (`"style": "slideshow"|"grid"`): **One picture** and **Many
  pictures**, a folder's choice: one picture file and the photo of the day are that one picture in either, whatever the card's shape
  ([S-762]). The slide time shows under Style for One picture only ([S-6074]).
- **[S-767]** The plan (`GalleryPlan.For`) is one pure rule from the card's size, the config and how many pictures there are. A picture that
  fills its cell is cropped with its kept band's middle at 40 % of its height (root [S-21340]).
- **[S-769]** The slideshow's buttons, with more than one picture: Previous, Pause or Resume, Next in the title bar ([S-22842]), always in sight there, never over a picture. Space
  pauses too ([S-811]). Pause is not persisted.
- **[S-20885]** **A sticker's outline is a share of the sticker** (`GalleryPlan.OutlineAt`): the width set is a new card's (200 on its
  shorter side), thinner in a smaller and wider in a larger one, at least 1; a picture smaller than its card is worked out
  at up to four times its pixels, so the outline is no staircase. Tests `GalleryLayoutTests.S20885_`.
- **[S-770]** The slideshow's own timer runs only while it is a folder slideshow with more than one
  picture and not paused.
- **[S-771]** Double-click a picture opens it; right-click a picture: the card's menu with that
  picture's Open and Open file location first (root [S-23693]; no layout switch, [S-1746]).
- **[S-24240]** **A click on the photo of the day opens its page** (owner, 2026-12-26: "when clicking on photo of the day it
  should open its webpage"): the page Bing gives the photo (the reply's `copyrightlink`), read at the trust boundary
  (`BingPhoto.PageOf`: https on www.bing.com, its own port, no user, at most 1024 characters); a photo without one opens
  Bing's first page, which shows it. It is the card's own click ([S-2000], `IWidgetOpens`), so edit mode selects and a
  drag never opens; no light, as the picture covers the card. The picture's tooltip says it under the credit and the card's menu
  has it ("Open on Bing"); Enter opens it. A picture of this PC still opens on a double-click ([S-771]).
- **[S-773]** The card's menu adds the slideshow's Previous, Pause / Resume and Next, and Refresh (re-reads now and deals a
  shuffled folder again); the layout is the style only ([S-1746]).
- **[S-2760]** No words on a picture (user rule, [S-666]): no title, credit or file name under or
  over any picture, at any size, in any layout or source (slideshow included), and no hover tooltip
  naming it (the photo of the day's credit tooltip, [S-3112], is the one exception); the freed height is the picture's. The title bar names the folder, never the picture ([S-22842]). The picture's name stays only as its screen-reader name. (`GalleryPlan`; tests
  `S2760_`.) Debug renders show real pictures with
  `--render widget Gallery … --state slideshow|grid|file` (Windows' own wallpapers).
- **[S-776]** The one main picture (slideshow, file, photo of the day) has **no backing fill**, so a
  PNG's transparent pixels and a letterbox show the card, or the desktop on a transparent surface
  ([S-32]): a cut-out picture on a transparent Gallery is a sticker on the wallpaper. Cells beside others keep their placeholder fill while they decode.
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
  that failed and Bing not answering, and "Choose a folder" or "Choose a picture" (its line in the settings) where what was chosen
  is gone or is not one (`GalleryFormatting.Look`, `Retries`, `Chooses`). A folder that is gone is said as the folder's own widget says it: "The folder
  Archive was not found", "Missing". The reason and its advice
  are one sentence, cut with an ellipsis, all of it in the tooltip. Nothing chosen yet is the card's Set
  up row, whose sentence is the source's: "Choose a folder of pictures", or "Choose a picture" for one
  picture file (`GalleryConfig`'s `SetupSentence`, [S-1862]). A tile still decoding has the subtle
  role as its placeholder. Debug:
  `--state empty|missing|failed`. (Tests `GalleryStatusTests`, `GalleryRulesTests.S779_`.)
- **[S-811]** Pictures (Gallery widget) slideshow: Left / Right step, Space pauses (the original's S-29). Other
  layouts take no keys.
- **[S-1620]** Pictures (Gallery widget): a slide can be held for as little as **1 s** (`GalleryConfig.MinSlideSeconds`;
  the menu's slide time starts there, up to an hour, typed), as the original's S-09/S-18. Stored values are clamped to
  1..3600 s.

Needs a manual pass: the widget on a live desktop ([S-769]..[S-773], [S-776], [S-777], [S-811]: a
folder of real photos in both styles, a picture added and removed while shown, Bing's photo of the day
online and offline, a sticker turned and outlined, the title bar's buttons, the keys through the lease, opening a
picture and its folder, the properties menu's folder and picture pickers), never in a render or a test.
