# Recent files

The module `recentFiles` ([S-6911]): the files opened last, as Windows lists them in Recent Items.
Its tags are this file's alone; the root `SPEC.md` holds what it reads of the host, with their root
tags: the Recent Items source and its rules ([S-4841], the host's `RecentItems` behind
`IWidgetHost.RecentFiles`, the SDK's `RecentFileRules`) and the live list ([S-4843]).

Owning files: everything in this folder: `RecentFilesModule.cs` (descriptor, glyph, view factory, JSON
context), `RecentFilesConfig.cs` (an `IKitLocalConfig`), `RecentFilesSpec.cs` (its kit spec, a file as a kit item, its
actions), `RecentFilesView.cs` (a kit list, [S-7074]: the binding over Recent Items as its source, the icons through
`IWidgetHost.FileIcons` as the rich look's lead, opening through its launcher, Open file location through
`IWidgetHost.FileOps`), `Preview/` (Debug renders: `--state sample|empty`), `Localization/Locales/`
(its own `RecentFilesStr`, 30 languages). Tests: `Tests/RecentFilesSizingTests.cs` (run by
`tests/Themia.Modules.Tests`); its config beside Next meeting's is the module host's `DeskInfoHostTests`.

- **[S-4840]** `RecentFiles` (126): the files opened last, as Windows lists them. Its one
  setting is its density ([S-20011]).
- **[S-4842]** On the item row ([S-17330], [S-17332]): the file's icon as the lead (28 in a Regular row's 36, 16 in a
  Compact row), the name primary, when it was opened at the end, and its folder under the name (Regular, the default) or
  after it on its line (Compact).
  Nothing opened, or the folder unread, is the kit's state inside the first row ([S-7076], root [S-16959]). Its time is the kit's compact age ("2h",
  "3d").
- **[S-20011]** **One layout with every list, and no Rows** (owner, 2026-12-22, WR-122: "now go ahead and apply this to all the
  other list widgets as well."; WR-124: "the amount visible is always just dictated by the size of the container/widget."): an
  `IListLayout` of one kind, its rows, so its Layout tab has no "List type" (root [S-19926]) but **Density** alone
  (`ListLayoutLines`), and its page has no Content tab: it has no other setting. It stores no rows (`ICardRows`, root
  [S-19929]): a new card stands five files, the dense lists' one natural (WR-19), and its size decides how many are seen; the
  last it reaches is cut by its foot and the rest scroll in. Tests `RecentFilesSizingTests.S20011_`.
- **[S-11200]** Converted to the sizing ([S-2438]) on the kit's rows contract (`KitSizing`, [S-2440]): its files in their
  **Density** ([S-17330]: Dense on a new one, Regular or Compact), each at its one size (40, 60 or 30, no add footer), 220..520
  wide, a new one 300 × 200 ([S-20011]); a resize stores none ([S-14500], [S-14502], [S-14810]). The icon and the time are
  always shown.
  No ladder is left: nothing appears or disappears with its size.
- **[S-4844]** It is a kit list ([S-7074]): a click focuses the row (the kit's ring; the row under the pointer the item
  layer's hover, as every list's: it was the desktop's selection chrome, [S-6627]); a double-click or Enter opens the
  file (a gone one reads the list again; [S-7065]). The row menu is the kit's: Open, Open file location (Explorer with
  it selected), then Remove from list (the kit's Delete), which deletes its Recent Items shortcut as Explorer's "Remove
  from Recent" does; the file is never touched, and nothing outside the Recent Items folder is ever deleted. A row's
  id is its path's fingerprint (`KitItems.Fingerprint`).
- **[S-4845]** Keys through the lease, the kit's one key map ([S-7020]): Up/Down, Page Up/Down, Home/End move, Enter
  opens, Delete removes from the list, the Menu key opens the row's menu, Escape lets go.
- **[S-2033]** A click on the card ([S-2000]) opens File Explorer at Windows' Recent items
  (`shell:Recent`); a file's row keeps its click (it focuses; a double-click opens the file,
  [S-7065]); the module decides it (`RecentFilesModule.Opens`).
- View links: a row is its file; the pointer or the keyboard cursor on it publishes the file pointed at, and a row
  pointed at elsewhere on the view takes the item layer's hover fill ([S-11945], [S-11948]).

Needs a live pass: opening files from Explorer and Office (the list updating), Remove from list
(and Explorer's Home agreeing), a file on a disconnected share.
