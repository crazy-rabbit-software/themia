# Recycle Bin (RECYCLE-BIN)

The module `recycleBin` ([S-6911]): the Recycle Bin's size and item count, with Empty. Its tags are
this file's alone; the root `SPEC.md` holds the host's sections: the host's one answer and its
Empty (the Recycle Bin section, [S-4863], [S-4864]; a shortcut pointing at the bin, [S-9510]), the host's
services on `IWidgetHost` ([S-6913]), the ladder rules [S-660]..[S-666].

Owning files: everything in this folder: `RecycleBinModule.cs` (descriptor, view factory, JSON
context), `RecycleBinConfig.cs`, `RecycleBinRules.cs` (`RecycleBinLayout`: the item, its texts, its sizing), `RecycleBinView.cs`,
`Preview/` (Debug renders), `Localization/Locales/` (its own `RecycleBinStr`, 30 languages). Tests:
`Tests/RecycleBinTests.cs` (run by `tests/Themia.Modules.Tests`).

- **[S-4860]** `RecycleBin` (127): the Recycle Bin's size and item count, with Empty. No settings.
- **[S-4861]** The answer is the host's one answer (`IWidgetHost.RecycleBin`, the shared `RecycleBinStatus` a shortcut pointing at the bin reads too, [S-9510]):
  `SHQueryRecycleBinW` over every drive on the thread pool, single-flight, asked when the shell says
  the bin changed while a widget shows it. The size line is the bytes ("–" before the first answer);
  the count "37 items", "No items" when empty.
- **[S-4862]** One item of the item base ([S-16957], `ItemFace`; owner, 2026-12-08, of the single readings: "Same anatomy as
  the device widgets: icon, name + detail line, big value right ... Fixed sizes, no giant icons"; the Recycle Bin is one of
  the single readings he listed): the bin's glyph, "Recycle Bin", how many items as its line ("37 items", "No items",
  "Loading…" before the first answer) and how much it holds as the reading at its end ("1.2 GB", "0 B" empty, "--" before
  the first answer; `RecycleBinLayout.Size`). No bar: the bin is no share of anything. The item's end holds one thing, so
  Empty is the card menu's alone (beside Open Recycle Bin), offered while there is something to empty and no empty is out
  ([S-4863]); before 2026-12-09 it was the item's button at its end and the size stood in the line.
  `RecycleBinLayout.Item`, its shape `RecycleBinLayout.Shape`.
- **[S-11201]** Its sizing is the item base's one face (`ItemLayout.Face`): one item tall at every width, from its least (the
  glyph, the widest line's start, the widest size "1023 MB") to a relaxed most; extra width is room between the texts and
  the value, as the battery's. It no longer scales as one.
- **[S-2034]** A click on the card ([S-2000]) opens the Recycle Bin in File Explorer
  (`shell:RecycleBinFolder`); the module decides it (`RecycleBinModule.Opens`).

Needs a live pass: Empty with Windows' dialog (Yes and No), deleting a file from Explorer (the count
following within 15 s).
