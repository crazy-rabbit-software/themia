# Releases

The Store package, licence and version notes. How the tags work: [SPEC.md](../../SPEC.md).

## Microsoft Store package and licensing

Themia is sold and updated through the Microsoft Store only (no Lemon Squeezy, no updater of its own, no other
installer). Release steps and the manual sideload test: `docs/STORE.md`.

- **[S-1060]** One code base, two shapes. Every build is unpackaged (F5, `dotnet build`,
  `scripts/publish.ps1`) except the Store package, which `scripts/package.ps1` builds as a
  single-project MSIX (`-p:ThemiaPackage=true` switches `WindowsPackageType` to MSIX for that build)
  with Native AOT and the Windows App SDK self-contained, **unsigned** (the Store signs it), into
  `artifacts\store\Themia_<version>_x64.msixupload` (+ `.msix`). The version lives only in
  `Package.appxmanifest` `Identity/@Version` (`Major.Minor.Build.0`) and is stamped into the exe.
  Identity name and publisher are marked placeholders until Partner Center reserves them; the script
  warns while they remain. The script checks the package holds `Themia.exe`, `resources.pri` and
  compiled XAML, no managed Themia assembly and no signature. No certificate is made, imported or
  trusted by any script. Logos are drawn at every requested size from the Themia mark by
  `scripts/package-logos.py` into `Assets/Package/`.
- **[S-24850]** **The upload carries the symbols of the native `Themia.exe`** (`Themia.pdb` in an `.appxsym` in the `.msixupload`), so Partner Center's
  Health report can name a crash or a hang; until 2026-12-31 it had none and said "Uncategorized". `package.ps1` packs them itself: the MSIX
  tooling takes the managed `Themia.pdb`, which names nothing in a native build. It checks that they are of the packed exe, and that the
  package people get holds none.
- **[S-25045]** **Native on ARM** (owner, 2027-01-02, number 11 of the Fences list; issue 61). One code base for x64 and arm64, both Native AOT:
  `publish.ps1 -Architecture arm64`, `package.ps1 -Architecture x64,arm64`. The one upload then holds a package and the symbols of each, same
  version, and the Store gives every PC its own. Two packages, no `.msixbundle`: a product that shipped a bundle can never go back to plain
  packages. The x64 package is built as if it were alone.
- **[S-25046]** A package holds files of its own processor alone: `package.ps1` reads the machine type of every executable file in it and refuses
  another's (an ARM64 process loads no x64 file). Test `scripts/tests/test_native_tools.py`.
- **[S-25047]** `package-check.ps1` refuses to judge an arm64 package on an x64 PC, where it neither starts nor registers, instead of passing it.
- **[S-25048]** What depends on other makers' files says nothing more on ARM than on a PC that lacks them: no NVIDIA library of this processor
  ([S-435]) leaves the counters, no temperature tool ([S-2434]) leaves the thermal zone or no temperature. The Windows menu of a file holds the
  entries whose extension is there for ARM64, as Explorer's own does. About's runtime line ([S-3580]) ends in "ARM64" in the ARM build.
- **[S-1061]** Capabilities: `runFullTrust`, plus `radios` and `bluetooth` for the Bluetooth widget,
  and `location` for a place widget's Use my location ([S-2851]; the Wi-Fi name is still never read,
  [S-1762]). Not declared: `internetClient` (not enforced for full trust), and every broad capability.
- **[S-1062]** The manifest declares the `windows.startupTask` `ThemiaStartup` (on by default, [S-933])
  that the packaged autostart ([S-937]) asks for. No event-log source is declared: MSIX can only
  register one with a message file, and Themia ships none; `EventLogSink` already writes under the
  unregistered source (Application log, "description cannot be found" preamble) and is best-effort.
- **[S-1063]** `LicenseService` (one, owned by the host) asks `StoreContext.GetAppLicenseAsync` at
  start for the durable **Pro** add-on (`StoreIds.ProAddOn`), single-flight; re-asks on `OfflineLicensesChanged`, after a purchase
  that was not done ([S-24704]), while limited ([S-24706]) and on
  "Restore purchases". Purchases use `RequestPurchaseAsync`, with the window of the display whose ⚙
  asked handed to the Store through `IInitializeWithWindow` ([S-3572]). `Changed` fires on the UI thread. Without package identity
  the Store is never touched.
- **[S-1064]** Tier: no package identity: **Unrestricted** ("Developer build"); the Store's "owned":
  Pro; "not owned": Free; no answer: Pro only inside the offline grace, else Free. An unknown or
  corrupt state never unlocks Pro.
- **[S-1065]** Free tier: every widget type, at most **20 widgets** (all views) and **3 views** (owner, 2026-12-25: "views should be raised to 3 for free users"; the
  original allowed 10 widgets; raised so the first-run seed, [S-893], leaves room to add). Gates at every create: placement start and landing, paste (net of a cut's original;
  a selection pastes whole or not at all), duplicate and new view. A newly seen display creates nothing ([S-1705]), so it needs no gate. A refusal creates nothing and says why in a notice ([S-881]) whose "See plans"
  opens ⚙ › Licence on that display, which says it once on top ([S-3573]). Nothing
  is ever deleted or hidden for being over the limit; moving, editing and deleting are never gated.
  Import is a replacement, not a create, and is not gated.
- **[S-22971]** **A new view may start filled** (owner, 2026-12-25: "when adding a view there should be a few views that you can choose from that are
  prefilled with ideas of how you could use themia. create a few nice premade layouts for this."): **Focus**, **My day**, **This PC**, **Weather**, **Music**, **News
  and stocks** and **Files** ([S-24450]). They are data (`ViewTemplates`), laid in whole grid cells at the display's grid and scale and the user's own look. A template whose
  kinds a build lacks is not offered. The view has the template's name and icon; a widget that needs an account, a feed or a place asks for it as when added by hand. The free
  limits count its view and its widgets ([S-1065]: refused whole, with the notice). Drawn whole by `--render view <id> <out.png>`. Tests `ViewTemplatesTests.S22971_`.
- **[S-24450]** **What they are** (owner, 2026-12-26, of three drawn directions: "i like a and b, i like that they have a spacing in between the widgets. i like c technically as
  well, if you add a spacing in between. you can mix and match between them"), one group in the middle of the desktop, no Header:
  - **Focus**: a large clock bare on the wallpaper; under it the tasks, the focus session and a note.
  - **My day**: the clock, the week and the weather; the day's events; the tasks over the mail.
  - **This PC**, a low band: the top processes as a table; the graphs of CPU, GPU, memory, network and disk; the drives.
  - **Weather**: the hours over the days ahead; beside them the rain of the next hour, the air quality, the sun and the moon.
  - **Music**, low: the player over the sound's bars; the volume over the mixer.
  - **News and stocks**: a feed; beside it four stocks and an exchange rate as candlesticks, and a quote, six tiles of one size.
  - **Files**, a low band: Downloads, the recent files as a table, the clipboard, the drives over the Recycle Bin.
- **[S-24451]** **One gap everywhere**: one cell between every two neighbours, at every size, so nothing joins; every group's outer edges are in line. Tests
  `ViewTemplatesTests.S24451_`.
- **[S-24452]** **No larger on a larger desktop**: at a display's own scale the widgets are the same size from a common laptop to 4K, and the wallpaper round them grows; only a
  desktop too small for the group shrinks it. Tests `ViewTemplatesTests.S24452_`.
- **[S-24453]** **The widgets' sizes come first, the layout follows** (owner, 2026-12-26: "the widgets are designed for smaller sizes, keep that in mind. dont try to scale the
  widgets just because there is the space"; "think about what is the optimal size for this widget, for what sizes is it really designed. what are the sizes that a user would
  display it himself"). Each has a size at which its text stands at its own size, a bar is slim, a graph calm, a list whole rows with nothing cut and no empty room, judged on
  renders at a series of sizes and on the sizes of the gallery's own layouts. The kinds' natural sizes were set the same way after it ([S-24630]..[S-24634]). The range
  each may have is the table in `ViewTemplatesTests.S24453_`; an edge that has to line up is found inside it, never beyond.
- **[S-24454]** The large clock is the one exception, and Focus alone has it. Nothing small stands bare: in Light its dark words are lost on a dark wallpaper.
- **[S-24455]** **Clear of the bar of views**: no widget stands on the lowest 16 cells of a desktop with the room (a common laptop's 137 by 72 has it), as the bar ([S-24391])
  is there while the view is chosen and what is shown is what is added ([S-24394]). A low band ends right over them. Tests `ViewTemplatesTests.S24455_`; `--check add-view`
  measures it on the real bar.
- **[S-24456]** **Every stock has a sample of its own**: a preview's stocks each draw their own made-up session (`SampleQuote.Of`), the same every time, and a rate its own pair;
  a stock with no symbol draws MSFT's. Tests `SampleDayTests.S24456_`.
- **[S-23465]** **Their pictures are real** (owner, 2026-12-25: "the Add a view previews should not only be schematical but real previews"). A picture is the view made for a
  1600 × 900 desktop, its widgets real cards on their samples ([S-11850]) in the user's own look, theme and language, joined as on the desktop, over the display's wallpaper
  (`ViewPictures`); the empty view's is the wallpaper alone. One view after another is built a card at a time at low priority in a clipped stage, drawn to a bitmap and let go:
  nothing of it ticks or reads this PC. The bitmaps are kept while the app runs and drawn again when the look, theme, language, width or wallpaper is another. They show the
  widgets, not the desktop's icons, which would be specks.
- **[S-1066]** Offline grace: 7 days from the last Store "owned" on this PC, when the Store cannot be
  asked (also before its first answer, so a Pro user never starts limited). A confirmation dated
  more than 10 minutes in the future gives none.
- **[S-24698]** **Each major version keeps its files in folders of its own** (owner, 2026-12-29: "the folders it installs into should be
  properly named / versioned so different versions install into different places"): `Themia 2` under `%APPDATA%` and `%LOCALAPPDATA%`
  (`DataFolders`). 1.0.1 and 2.0.0 used `Themia`, and `%LOCALAPPDATA%\Themia` is also where the 0.x installer puts its program for one user.
  Their files are moved once, by the copy that runs, before anything opens one: copied, compared, put in place by one rename, then taken out of the old folder file by
  file, under `%LOCALAPPDATA%` only `sync`, `logs` and `license.dat`, so the old program is never touched. A move that fails leaves
  everything in the old folder, which is used until a start succeeds. "Delete my data" covers what a move left. Tests `DataFoldersTests.S24698_`.
- **[S-24699]** Pro's price on the Upgrade button is asked for with lists Windows made (`WindowsStrings`): the native build throws on a managed one, so
  no released build up to 2.0.0 showed a price. Test `StoreCallTests.S24699_`.
- **[S-24710]** **An update goes in while Themia runs** (owner, 2026-12-29: "store says app was in use when it wanted to update", "because themia will
  basically be running all the time this needs to work very smoothly"). The Store puts nothing into a running app by itself. A Store copy asks for
  its update 5 minutes after it started and every 6 hours, has it downloaded, and puts it in once it ran 90 seconds, edit mode is off and nobody is at
  the desktop: the session locked or the displays off, or no input for 5 minutes and nothing full screen (`StoreUpdateRules`, `StoreUpdates`). All
  silent, and only where the user lets the Store update apps. Windows then closes Themia, which saves everything as on a quit (`WM_ENDSESSION` with
  `ENDSESSION_CLOSEAPP`), and starts the new version (`RegisterApplicationRestart`, `--updated`), as quietly as at sign-in. An update started in the
  Store app closes and starts it the same way. Tests `StoreUpdateRulesTests`.
- **[S-24851]** **Windows' word to go is heard from the first moment of a start** (`ClosingWatch`, `ClosingAsked`). To update or remove Themia, Windows
  asks the top-level windows it finds, once (`WM_ENDSESSION`, `ENDSESSION_CLOSEAPP`). Themia had none for the first second or two of a start: Windows
  asked nobody, waited 30 to 50 s, reported a hang (`MoAppHang`) and ended it (measured 2026-12-31 with a test package). A window of its own now stands before all
  else of the start; a question that comes before the host can answer is answered as soon as it can. Before 2.0.2 Themia never answered at all.
  Tests `ClosingAskedTests`.
- **[S-1067]** Add-on ownership: an active licence whose SKU id is `<productId>/<sku>`. A product id
  that is not 12 upper-case letters/digits (the placeholder) is never owned and is not offered.
- **[S-24703]** **Two of the Store's lists say whether Pro is owned** (owner, 2026-12-29: "i bought themia pro and it said themia pro is on in
  themia but it does not recognize it now"): the app's licence (`GetAppLicenseAsync`, [S-1067]) and, where that lacks it, the user's
  collection (`GetUserCollectionAsync`). Windows had no add-on licence for a purchase the collection held. Either with it is "owned"; only both
  without it is "not owned"; a collection that cannot be read is no answer ([S-1066]). Tests `LicensingTests.S24703_`.
- **[S-24704]** **A purchase that ended done is believed at once**: Pro is on, its grace record written, and no list that lags behind takes it
  back until the next start. So is "already purchased". Tests `LicensingTests.S24704_`.
- **[S-24705]** **Buying is thanked for** (owner, 2026-12-29: "as soon as i buy it and come back to the app it should show the animation and a thank
  you message and properly update"): after the Store's dialog the Licence tab stands open on that display, on Pro, with its thank-you
  ([S-23622]) and confetti ([S-23623]). Pro first confirmed on this PC any other way (bought in the Store app, a new PC) says it in a notice,
  once, whose button opens the tab; no later start does. Tests `LicensingTests.S24705_`.
- **[S-24706]** **A copy held to the free limits asks again** as edit mode or the settings open and as a widget or a view is refused.
- **[S-24774]** **An icon is no widget to the licence** (owner, 2026-12-29: "icons should not count as widgets, there should be a third gauge, the icons gauge, it should be unlimited even in free
  version"): the desktop's own icons and the user's (`IDesktopItemConfig`) are counted by themselves (`LicenseUsage.Icons`), in no gate and towards no limit. Test `LicensingTests.S24774_`.
- **[S-24775]** **The Microsoft Store app is looked for before a purchase** (`StoreAppState`: the user's packages, and the policy that turns the Store off). Without it the Store's interface shows nothing and
  answers "not purchased", which was said as "cancelled" (a user, 2026-12-29). Missing says how to get it back, turned off says who can change it; nothing is tried. Not known: the Store is asked.
- **[S-24776]** **How a purchase ended is judged, never guessed** (`PurchaseRules.Judge`), by the Store's status and Windows' error: bought, owned already, not finished, no one signed in, no connection, a
  problem of the Store's, its window not opened. "Not purchased" is said as both things it can be, the window closed by the user and an account that cannot buy, and only after the licence was asked again: owned
  after all is owned. The error stands in brackets after the words and in the log. Under anything but a purchase stand **Open Microsoft Store** (where there is one) and **Contact support**. Tests `PurchaseRulesTests`.
- **[S-24777]** **Restore purchases says what the Store said**: Pro is there; none was found for the account in the Store, which may be another than the one that bought it; or the Store could not be asked, never said as
  "Themia Free".
- **[S-24778]** **Who can buy stands under Upgrade** all the time (owner, 2026-12-29: "add proper guidance on which accounts are possible to purchase themia on"): a personal Microsoft account; work and school accounts
  usually cannot; the account that counts is the one signed in to the Store app, not Windows'.
- **[S-1069]** The grace record is `%LOCALAPPDATA%\Themia 2\license.dat`, `themia-license:v1:<unix
  seconds>` sealed with DPAPI (current user), written atomically on "owned", deleted on "not owned",
  untouched when the Store is unreachable. Absent, unreadable, plain text or malformed: no grace.
- **[S-1070]** Uninstall, packaged: the data cannot be kept (Windows deletes the package's
  redirected AppData with it), so the dialog offers no choice and says the data
  goes ([S-20681]); the
  folders are deleted in-process before the package is removed. Loose builds have the choice ([S-1553]).
- **[S-1071]** Uninstall steps (`UninstallPlan.Steps`), in order: the survey ([S-1554]), Themia closes and saves, autostart off
  (`Autostart.SetAsync(false)`), then packaged: delete data, `RemovePackageAsync` on the own package
  (fallback `ms-settings:appsfeatures-app`); loose: start the `--purge-data` helper (only when
  that was the answer and there are folders), open Installed apps. After Cancel there is no step.
- **[S-1072]** ⚙ › General › About, under Lometics, links what the Store listing gives too ([S-3580]): the privacy policy
  (`lometics.com/de/legal/privacy/` for a German interface, `/en/` otherwise: the two it is written
  in) and the support mailbox `support@lometics.com` (`AboutLinks`).
- **[S-24709]** **Rate Themia** (owner, 2026-12-29: "link rate app to microsoft store in both themia and karpo at the right location in the about
  page"): a card of ⚙ › General › About under Lometics, its button "Microsoft Store" opening Themia's rating in the Store app
  (`AboutLinks.Rate`, the launcher's one Store address). Test `SettingsMenuTests.S24709_`.
- **[S-1073]** The package declares every interface language ([S-1100]) as a manifest `Resource`
  with the Store's code for it (`zh` is `zh-Hans`, `pt` is `pt-BR`, as the translation is
  Brazilian), so the listing shows them; English (`en-US`) is first, the default. A language whose
  script Windows cannot tell from the bare tag carries it (`ha` is `ha-Latn`, `yo` is `yo-Latn`):
  Windows refuses to register a package that declares the bare tag (0x80073CF6, "the specified
  resource language 'HA' is not a valid language"), though Partner Center and certification accept
  it. `scripts/package.ps1` refuses to build with such a tag, and `scripts/package-check.ps1`
  registers a built package under a test identity (`<Name>.RegTest`) and removes it again, which
  is what the Store's install does last; it runs before every upload. It targets Windows 10 version
  2004 and later (`MinVersion` 10.0.19041.0, [S-24781]).
- **[S-24781]** **Themia runs on Windows 10** (owner, 2026-12-29: "then i want you to publish themia for win10 as well"), from version
  2004 on, as Karpo does. What Windows 11 alone has, and what stands there instead: Segoe UI Variable (XAML draws in Segoe UI; the ink
  meter and the boxes typed in measure that, `WindowsFonts`, `InkMeter.FaceOf`); Segoe Fluent Icons (Segoe MDL2 Assets: a glyph of
  `Glyphs` it lacks names the one like it, and the icon picker leaves out what no icon font of the PC draws, `SymbolGlyphs`); Mica (the
  app-layout editor stands on the plain ground of its theme); focus sessions and energy saver ([S-3902]'s tiles say so).
- **[S-24782]** The pipeline tries every package on Windows 10's line too (`windows10` in `release.yml`, on Windows Server 2022, build
  20348, the nearest a runner has): `scripts/windows-check.py` looks up every imported function on that Windows, the package registers,
  Themia starts as a person starts it and is still there with a surface up, and a few renders and checks pass; the pictures stay on
  the run. The desktop's file work is compared by hand on two Windows (`desk-files.yml`): a runner's shell refuses some of it on any. It is not Windows 10 itself: its taskbar, menus and shell are Windows 10's, its build is newer.
- **[S-1081]** A release is a tag `vMajor.Minor.Build` on a commit of `main` whose manifest
  version ([S-1060]) is that version; `.github/workflows/release.yml` does the rest. `test` runs
  both suites whole; `package` builds the Store package (`scripts/package.ps1`) and holds it to
  `scripts/package-check.ps1` (the packed `Themia.exe` answers `--render list`, and Windows
  registers the package, [S-1073]) and keeps the `.msixupload` on the run as an artifact for a
  week; only when all three (with `windows10`, [S-24782]) passed, `store` hands it to the Microsoft Store as an update of the
  product (`msstore publish`, Store ID `9NHLPKKJPCV4`), submitted for certification and published
  when it passes. `store` runs only with the repository variable `STORE_SUBMIT` = `true` and the
  four `STORE_` secrets of the Partner Center account's Entra application; without them the
  run's package is uploaded by hand. A tag that disagrees with the manifest, or a release tag
  on a commit `main` does not hold, fails before anything is built. A tag `vX.Y.Z-rc.N` (or
  "Run workflow") is a trial: `test` and `package` alone, nothing sent to the Store. Nothing is
  signed in the pipeline. No GitHub release is made, by the pipeline or by hand: Themia 2 is
  published in the Microsoft Store alone, and the repository's "latest" release must stay the
  last 0.x one, whose `latest.json` the installed 0.x Themias' updater reads.
- **[S-1074]** Debug: `--render scene <scenes.json> <scene> <out.png> [--lang <code>] [--scale <n>]` draws one
  scene of a store scenes file ([S-1075]), a whole stand-in desktop of real widget cards, off-screen, to one
  PNG of exactly the display's width and height times `--scale` pixels (default 2, from 0.5 to 4: a
  1920 × 1080 display is 3840 × 2160) whatever the machine's DPI: the display is laid out in DIPs at the
  window's scale with layout rounding off (so an edge at any whole or half DIP lands on output pixels)
  and magnified by scale / DPI, and drawn in tiles of at most 4096 pixels (a `RenderTargetBitmap` scales a
  larger element down), each a whole number of the window's DIPs, stitched; the display is drawn
  transparent under its cards (a bitmap covers only what is drawn), so without a wallpaper the PNG keeps
  the cards' alpha. A bitmap of another size fails the run. One scene per process; the scene's theme is the
  application theme, chosen before the resources load. Exit codes: 0 written; 2 refused before drawing
  (the command line, the file, an unknown scene, kind or style, a missing wallpaper or a sample wallpaper
  this build does not paint, [S-2210]), each named on the console; 1 the drawing failed (a preview state a view does not have, a submenu the properties menu does
  not have, a card showing its error card, a tile of the wrong size), nothing written. The system widgets
  read the sample machine ([S-1931]), never this PC, and a scene's wallpaper is its display's: the cards
  frost over it ([S-2119]).
- **[S-1075]** The scenes file (`store/scenes.json`) is read by Core's `SceneParser`, a trust boundary: the
  whole file or a refusal naming the JSON path and the problem. `screen` (whole DIPs, 320 to 8192, default
  1920 × 1080) and `scenes`, each `name` (unique, `[a-z0-9-]+`), `like` (another scene, before or after it;
  what it does not set comes from that one; `wallpaper` or `edit` null drops the one it would take; a circle
  or a missing name is refused), `theme` (`dark`|`light`, default dark), `design` (the `--design` text, read
  by the one `DesignText` parser, [S-6480]; every pair must read: a colour is `#RRGGBB` or empty, `gap` the
  card gap), `scale` ([S-1080]), `taskbar` (`true`|`false`, default false: Windows' taskbar stood in,
  [S-2200]), `wallpaper` (a picture's path relative to the file, filled UniformToFill, or `sample:<name>`,
  [S-2210]), `widgets` and `edit`; what a `like` scene does not set comes from the other, `taskbar` too.
  A widget: `kind`, `at` (`[x, y, w, h]` DIPs, wholly on the display), and optionally `state`, `style`,
  `header`, `background`/`items` (fills), `itemText`, `scale` (0.5 to 2), `align`, `label`, `bare`,
  `config` (an object) and `selected`. A property the reader does not know or one written twice is refused,
  numbers are finite, closed sets are their names; a selection needs `edit` and `edit.open` a selection.
  Tests `SceneParserTests.S1075_`.
- **[S-1079]** A scene's widget has a name, for what points at it (the store's pages, `store/panorama.mjs`):
  its `id` (letters, digits and `-`), its kind where it gives none. Two widgets of a scene with one name are
  refused, so two of a kind need ids. Tests `SceneParserTests.S1079_`.
- **[S-1080]** A scene's `scale` is its display's content scale (Display ▾, [S-6535]: 0.5 to 2, default 1; a
  `like` scene takes the other's): every card's content is drawn at it times the widget's own, as on a
  display set to it, so a desktop made for a picture reads like one at 125 %. Tests `SceneParserTests.S1080_`.
- **[S-2200]** A scene with `"taskbar": true` is drawn with a stand-in of Windows 11's taskbar along the
  bottom of its display, over the desktop layer (over the cards, as on a desktop), so a picture shows where
  Themia lives (`TaskbarStandIn`). It is a render fixture standing for Windows' own chrome, as the stand-in
  wallpaper is ([S-2119]): not Themia UI, compiled into Debug builds only, its colours and sizes Windows'
  rather than the family's tokens. Tests `SceneParserTests.S2200_`.
- **[S-2201]** Its height is Windows' 48 DIPs times the scene's display scale ([S-1080]: 60 at 1.25), and
  everything in it is laid out at 100 % and magnified by that scale with it.
- **[S-2202]** With a taskbar a scene's work area ends above it: a widget whose `at` reaches into the
  taskbar's strip is refused by the parser, naming the widget's path and the height it must stay above
  (`Scene.WorkBottom`); in edit mode the properties menu's room and placement area is the work area
  ([S-1077]). Tests `SceneParserTests.S2202_`.
- **[S-2203]** Its look, as Windows 11 draws it in the scene's theme: the frosted wallpaper under it (the
  cards' backdrop, [S-2119]), a translucent neutral over that (`#1C1C1C` at 85 % dark, `#F3F3F3` at 85 %
  light) and a one-pixel hairline along its top; in the centre the Start logo (four squares in Windows'
  blue), the Search pill (200 × 32, radius 16: the magnifier and the word, the host's `menu.filter`, in the
  language drawn), Task view and the pinned apps, each a 24 DIP icon in a 40 DIP button, 4 between, the
  first in front (a highlight and Windows' wide accent pill), two more running (small pills).
- **[S-2204]** The pinned apps are the sample PC's (`SamplePc.TaskbarApps`, [S-1931]): File Explorer, Edge,
  Terminal, Notepad, Settings, Calculator, the Microsoft Store, at the fixed paths every Windows 11 PC has
  them (a packaged app as its `shell:AppsFolder` name), drawn through the process list's icon loader
  (`AppIconSource`) at the output's pixel size; one missing on the PC drawing it is left out, never a failure.
- **[S-2205]** On the right the tray: the hidden-icons chevron, Wi-Fi, volume and the battery (the sample
  PC's 78 %), the clock in two lines right-aligned (the sample moment's short time and short date,
  `SampleDay`, through `LocaleFormat` in the language drawn) and the notification bell, 12 DIPs right of
  the clock.
- **[S-2206]** On the left Windows' weather button: the sample day's condition glyph, temperature and
  condition (`SampleWeather`, `WeatherReport`, the region's unit), so it agrees with the scene's weather
  widgets.
- **[S-2210]** A scene's `wallpaper` may be `sample:<name>`: one of the sample pictures ([S-2056]) by its
  stable name, defined once beside the pictures (`SamplePictures.Slugs`: the file name's words in lower case
  joined by `-`, `warm-mountains`, `beach-sunset`, …; the Store wallpapers' names). The parser checks the
  form (`sample:` and `[a-z0-9-]+`); the renderer, which knows the names, refuses one it does not have before
  drawing, listing those it has (exit 2). The picture fills the output's pixel size (the display's DIPs times
  `--scale`: 3840 × 2160 for a full-HD display at 2, scaled up from its 1600 × 900; the Store scenes name the
  4K files themselves), written as a PNG of the run's own under `%TEMP%\themia-sample\wallpapers` (named for the
  process, deleted when the run ends) and used exactly as a file wallpaper: filling the display, the cards
  and the taskbar frosting over it ([S-2119]). A file path keeps working. `SceneWidgetsTests.S1078_` checks a
  checked-in sample wallpaper's name as it checks a file wallpaper's existence. Tests
  `SceneParserTests.S2210_`, `SampleDayTests.S2210_`.
- **[S-1076]** A scene's widget (`SceneWidgets.Build`): the kind installed, its default config with the
  `config` fragment merged over it (`StateJson.Merged`; a property the kind's config does not have is
  refused rather than dropped, a value of the wrong type too), the style one of the kind's, then `bare`
  (transparent, no header, as the first-run desktop's) and over it what the widget names itself. Its card
  stands where the desktop puts it: the whole cell (`GridGeometry.PaintedCell` of its fractions),
  its own content scale, the language's flow. Each card has a preview
  host of its own, so its `state` (applied as `--render widget --state` does: a widget waiting for setup runs
  for the preview first) is its own; the hosts share one link
  board. A preview state's name lives in the view, so it is checked when drawn ([S-1074]). Tests
  `SceneWidgetsTests.S1076_`.
- **[S-24708]** A scene's box on whole cells (10 DIP) stands on the grid's lines on a display that is no whole number of
  cells too, so a widget and a ready-made group named at one `x` or `y` share that edge to the pixel. Test
  `SceneWidgetsTests.S24708_`.
- **[S-24707]** `--render library <out.json>` writes what the website's widget library lists: the add page's subjects and
  its widgets (key, kind, preset, natural size), their names and descriptions in every language. Only widgets a tab of the
  gallery shows are listed (`CuratedLayouts.Shown`; owner, 2026-12-29: *"should only be widgets accessible to users
  currently"*): the weather's own UV index, Sunrise and Sunset ([S-23985]) are not. Test `GallerySectionsTests.S24707_`.
- **[S-1077]** A scene with `edit` is drawn in edit mode as the edit bar's pictures compose it ([S-3713]):
  every card in edit mode with the marker layer, the real bar (`bar`, default true) at the top centre with
  the selection's entry on it, the add menu hung under Add widget (`add`), the snap grid (`grid`, the real
  `SnapGridOverlay`, its lines on whole output pixels), and with a selection its page hung from its entry
  ([S-2343]), `open` the key of a row opened in it (the card's own rows `style`, `header`, `align`,
  `background`, `items`, `itemText`, `image`, `scale`; a module's own lines `w/<their words>`).
- **[S-1078]** `store/capture.ps1 [-Lang en] [-Only a,b] [-NoBuild] [-Jobs 4]` builds the Debug app into
  `artifacts/store` (unless `-NoBuild`), draws every scene of `store/scenes.json` (or those named) one
  process per scene, a few at a time, to `store/out/shots/<lang>/<scene>.png` (git-ignored; the console
  beside it as `<scene>.log`), and fails naming each scene whose PNG did not appear or whose process did not
  exit 0. A test reads the checked-in `store/scenes.json`: every scene parses, every kind, style and config
  fragment is one this build has, every wallpaper exists (`SceneWidgetsTests.S1078_`).
- Not ported: Lemon Squeezy keys, activation counting, masked-key reveal, the newsletter row and the
  `THEMIA-DEV-PRO` bypass (Store only, by decision); per-device limits (the Store ties Pro to the
  Microsoft account). Not verified here: anything needing a published Store listing (purchase
  dialog, price, licence events, offline grace with a real Store), and the sideloaded package itself
  (no certificate may be made on this machine) — see `docs/STORE.md`.

### Add-view mode

Owner, 2026-12-26: "there should just be an add a view button, not the previews yet, then it should go into add view mode where the topmenu is hidden and on the bottom there
comes up a selector of the different premade views and also hte empy one. a horizontal selector, when you click it previews it on your screen, then there is also an add button to
add them." And: "the icons / desktop folder contents should also always be placed on the previews / final added view as well, all of them." Later that day: "the add view
previews should not show the desktop icons anyways. but after placement they should be there". Since 2027-01-02 an icon is on one view only
([S-24950]), so a new view starts with its widgets alone.

- **[S-24390]** **One button leads into a mode.** The Views page ends with **Add a view**, a button and nothing more; a way in from outside (`RequestSettings("views/add")`) does
  the same and turns edit mode on. The page closes, the edit bar slides away as it does while a widget is moved ([S-23581]) with the grid, the marks and the view bar, and the bar
  of views slides in at the foot of that display, inside its work area. It leaves as it came. The mode is on one display at a time, the one whose bar was used; the others stay as
  they are, and beginning it on another ends it on the first. Tests `EditChromeTests.S24390_`, `ViewsMenuTests.S24390_`; `--check add-view <outDir>` drives all of this section
  through a real host over a stand-in desktop folder.
- **[S-24391]** **The bar of views** (`AddViewBar`, in the edit bar's look): the prefilled views in their order, then **Empty view** last, each a picture ([S-23465]) over its name,
  what it is for in its tooltip; the one shown wears an accent ring. At its end, never scrolled away, **Add** in the accent and **Cancel** under it. The first view is shown as the
  mode begins, so the screen is never a puzzle. Which views, their order and the one chosen are Core's (`AddViewMode`).
- **[S-24392]** Where the views do not fit, the row scrolls sideways: by the wheel, a view a notch, by its scroll bar, and by itself so the view chosen is in sight.
- **[S-24393]** **Keys**: Left and Right to the next view and Home and End to the first and the last, each shown at once (mirrored in a language written from the right), Enter
  adds, Escape cancels, Tab goes on to Add and Cancel. Every other key does nothing: no edit key reaches the widgets behind.
- **[S-24394]** **The view shown is the view added**, made once and whole (`NewViews`): the widgets as [S-22971] lays them, and no desktop icon, for each has its one place on the view it is on
  ([S-24955]); icons are moved there as anywhere ([S-24951]). Its icons are drawn as those of the view the user is on ([S-24430]). Tests `NewViewsTests.S24394_` (every view, three
  displays and a small one, the taskbar at the foot and at a side).
- **[S-24398]** **Shown for real.** The view stands on the whole display over the user's own wallpaper and in their own look, their own widgets out of sight: real cards on their
  samples on a preview's host. Nothing of it is stored, synced, asked of a service or undoable, no file is touched, and a click on it does nothing. A
  click on a tile takes the last one down and builds this one a few cards a frame, in the user's own view-change animation from the click ([S-23502], [S-23510]; none where Windows'
  animations are off). First cards within 300 ms (`--check add-view --times`). What a preview built goes with it.
- **[S-24399]** **Add** puts the very view shown at the end of the views and shows it there, one undo step; edit mode goes on with its bar back. The real cards are built behind the
  preview and take its place when they stand. Past the free limit nothing happens but the notice that says why ([S-1065]), over the bar, and the mode stays. **Cancel**, Escape,
  leaving edit mode, opening a page or a gallery, a widget carried on any display, a full-screen app and a display that goes all end it: the view and the state from before, byte for
  byte. Another size, look, icon size or language meanwhile: the preview is made again in place.

## Version notes (VERSIONS)

The owner, 2026-12-22 (WR-131): "there should also be a versions tab which has all the version notes and changelog."
Then, 2026-12-29: "remove the changelog from both applications and just link to the web changelog, there is no value in
having the changelog at two locations." Owning files: `CHANGELOG.md`, `AboutLinks.Changelog`. Tests `ChangelogFileTests`
(its reader `ChangelogFile`), `SettingsMenuTests.S24768_`.

- **[S-24768]** **What's new is a link** (owner, 2026-12-29, above): a card of the About tab before Rate Themia, its button "themia.app",
  opens `https://themia.app/changelog/`. The app holds no version notes and asks nothing of the website.
- **[S-20200]** **One file, `CHANGELOG.md`** at the repo's root, is where the notes are written: a person edits it, GitHub
  shows it, the website's changelog is made from it, and the Store's "What's new in this version" is a version's notes
  pasted from it.
- **[S-20201]** An entry is a version's number, its date, an optional sentence, and its notes by kind (Added, Changed, Fixed,
  Removed, in that order), newest first. What is not released yet is the first entry, with neither number nor date.
- **[S-20202]** **One shape** (Keep a Changelog's): `# Changelog` and an introduction; `## [Unreleased]`, then
  `## [1.2.3] - 2026-12-31` for each version, numbers strictly falling and dates never rising down the file; one sentence
  at most; `### ` and a kind, each once and never empty; notes as `- ` lines (a long one may go on, indented), plain
  text without Markdown inside. Anything else is refused with its line (`FormatException`), so a mistake fails the test
  that reads the shipped file. An Unreleased heading with nothing under it is no entry.
- **[S-20205]** The 0.x versions are the Tauri app's, as it told them itself (`src/changelog.ts` at the tag `themia-1`; 0.15.0,
  0.15.1, 0.4.0 and 0.4.1 from their GitHub releases). They stand in the one list by their numbers.
- **[S-24697]** **The Store's names follow the major version** (owner, 2026-12-28: "i want them to be named Themia 1 and Themia 2, then we
  will continue the naming trend based on the versions"): this package, its Start menu entry and its listing are "Themia 2", the old Tauri
  app's listing "Themia 1". A next major version needs its name reserved first (docs/STORE.md). Inside the app it is "Themia".
- **[S-20206]** The version `Package.appxmanifest` names ([S-1060]) has an entry, or the tests fail.
- **[S-20207]** A release ([S-1081]) has nothing left under Unreleased: the pipeline's tests fail on its tag otherwise. A
  trial tag may.
