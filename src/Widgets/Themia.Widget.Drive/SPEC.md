# Drive

The module `drive` ([S-6911]): what is free on one drive, on the meters' card (the root's [S-20950]..[S-20965]: `MeterFrame`,
`MeterLayout`, `MeterFacts`). Its facts one by one are `driveFacts`. Its tags are this file's alone; the root `SPEC.md`
holds the host's sections and what the drive widgets share (the walk and its rules, the SDK's
`DriveRules` and the host's `DriveCatalog`, with their root tags: [S-4650]..[S-4657], the pick of the
named or system drive [S-4670]), the drives coming from the host's one walk
(`IWidgetHost.Drives`, [S-4655]).

Owning files: everything in this folder: `DriveModule.cs` (what it shows as data, its presets and merges, descriptor,
view factory, menu lines, JSON context), `DriveConfig.cs` (its title bar, what it shows, its drive), `DriveKindRules.cs` (which drive that is), `DriveAnswer.cs` (what is free, and on the
other drives), `DriveFacts.cs` (it as the card's facts), `DriveView.cs` (the card, Open, Eject and Refresh through its host), `DriveMenu.cs`
(its page: what it shows, the drive), `Preview/` (Debug renders: `--state sample|alone|filling|full|least|usb|network|long|disconnected|pending|missing|waiting`),
`Localization/Locales/` (its own `DriveStr`, 30 languages). Tests:
`Tests/DriveTests.cs`, `Tests/DriveAnswerTests.cs`, `Tests/DriveCutTests.cs`, `Tests/DriveShowsTests.cs` (run by `tests/Themia.Modules.Tests`); its config under the root's drive rule is
the module host's `DriveHostTests`.

- Drawn on the system meters' card in its three styles ([S-22600]..[S-22612], owner 2026-12-25): name and figure, the graph, one line at most. Where a line
  below speaks of rows, programs, a peak or a second figure on the card, that is said on hover or not at all.
- **[S-4674]** Its options are on the properties menu ([S-3719], user request 2026-10-19), no settings
  page: Appearance, then behind a divider Drive — the system drive (by name), every drive the walk lists (shares
  included, never waited for), and a chosen drive that is gone as "not connected". The card menu has Eject
  for a removable drive, Show as desktop icon, and Refresh; a click opens the drive.
- **[S-16646]** **USB stick and Network drive** (owner, 2026-11-23: "there should be individual widgets for the drive,
  bluetooth device, usb stick, network drive"): one view, one config (`DriveConfig`: what it shows, the drive)
  and what it shows as data (`OneDriveKind`): the Drive any drive (the system drive by default), the USB stick a removable
  drive or external disk, the Network drive a mapped share. A widget of a kind shows the drive named while it is there
  (not there: "Not connected"), else the first of its kind there by letter, else why ("Nothing
  plugged in", "No network drive"; WR-10) (`DriveKindRules.Pick`). Its page: the drive (the first one there, or one of its
  kind by name). Its sample is a stick or a share. Open, Eject and Refresh as the Drive's.
- **[S-17420]** **One kind, what it shows a setting** (owner, 2026-12-08: "By subject, shape as style": one widget per
  thing, pick WHAT and SHAPE in settings): the three were one kind each (`drive`, `usbStick`, `networkDrive`); they are the
  one kind `drive` whose config says what it shows (`DriveConfig.Shows`: `any`, `usbStick`, `networkDrive`; an unknown one
  is any drive, loudly). Its page starts with **Shows** (each choice by its name; another choice starts on its default
  drive), then the drive. Tests `DriveShowsTests.S17420_`.
- **[S-17421]** Each choice is a widget of its own on the add page, search and the gallery (its preset, `drive/drive`,
  `drive/usbStick`, `drive/networkDrive`: the old kind's name, words, glyph and place on Devices). Tests
  `DriveShowsTests.S17421_`.
- **[S-17422]** A placed USB stick or Network drive widget becomes the drive showing it, alone, in its box with its drive
  (`MergeFrom`, `MergeFold.Alone`). Tests `DriveShowsTests.S17422_`.
- **[S-21450]** **What is free** (`DriveAnswer`): "419 GB free" "of 931 GB", "512 GB used", "45%"; from 1000 of a unit in the next ("1.0 TB"). The
  leading figure and the track take Caution from 70 % used and Critical from 90 % (`DriveRules.Pressure`, the one pressure rule); under that neither
  has a colour but the text's and the accent.
- **[S-21451]** **Free on other drives**: the PC's other fixed drives that can be read, from the host's one walk, the fullest first (alike: by
  letter), never the drive itself; one that fills up warns in its figure and its track; none on a PC with one drive. A stick, a card, a disc and a share are not among them.
- **[S-21452]** A drive without figures says why in the figure's place ([S-20967]) ("Disconnected network drive", "Connecting…", "No media", "Not connected", "Nothing plugged
  in"), no share, no track and no other drives. Until the host's first walk the same card says "Loading" under the drive's letter.
- **[S-21453]** **One design**: no choice of its parts. A placed drive that still names them (`hiddenParts`, `partOrder`, an older `style`) loads as the
  one design with its drive, the key dropped with one repair line ([S-1050]).
- **[S-21454]** **Its card** (`DriveFacts`): what is free leads in Big 28 ("419 GB free"), the free share at its end ("45%"), "of 931 GB" and "512 GB used" under it, then
  the track across the card: a drive has no history, so no graph and no time span. From 200 high "Free on other drives", a row each with its
  track; beyond that the card stays empty. In the forms with one figure (under 90 high, under 100 wide) the free share leads, with "419 GB free" or
  "free" where there is room. Every figure is the free side, never the used share; only the track fills with what is used. Under the short lead stands
  "45% free". Its name stands in the
  title bar and in the small forms, cut before its letter where it has no room ("photogra… (P:)"), the letter alone only where not three of the
  name's letters fit (`MeterNames`): what is free and its share have their room before the name. A wider card never says fewer of its letters: under 90 high the name stands over the
  figures, from 280 wide with the track beside them, until name, figures and track are whole in one row; neither the drive's picture nor its kind's glyph is on the card. 300 × 60 on a new card, the gauge 160 × 130 (root [S-24630]). Every live figure is held at its widest
  ("888 MB", "100%"), so the card's form never follows it.
- **[S-2032]** A click on the card ([S-2000]) opens the drive's root in File Explorer: its own
  drive, or the system drive when it shows that (`DriveModule.Opens`).
- View links: the card is its drive; the pointer on it publishes the drive pointed at, and the whole card takes the
  hover fill; while its drive is pointed at in another widget the card is marked ([S-11950], [S-11962], [S-24533]).

Retired: [S-4671]..[S-4673], [S-4675], [S-15749], [S-15750], [S-15759], [S-16645] (the device item, its status row, its bar and its picture), [S-6274] (the ring).

Needs a manual pass: the card on a live desktop (a USB drive chosen then removed, a mapped share
disconnected, a drive filling past 90 %).
