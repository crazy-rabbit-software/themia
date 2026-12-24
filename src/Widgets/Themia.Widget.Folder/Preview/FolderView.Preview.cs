using Themia.App.Shell.Gallery;
using Themia.Core.Widgets;
using Themia.Sdk.Samples;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-4122], [S-2056]): point the widget at the sample day's folders, written
/// under the temp folder (<see cref="SampleFiles"/>), so a render shows ordinary names, the shell's
/// stock icons and thumbnails, and never a name, path or picture of this PC. "sample" is the
/// folder's sample (<see cref="ShowSampleAsync"/>), "pictures" the sample pictures (the sample day's illustrations),
/// "selected" the documents with two items selected, a third under the pointer and the focus moved
/// on by Ctrl+Right ([S-6627]), "inactive" the same selection after the widget lost the keyboard
/// ([S-6626]), and "fullname" a tile whose long name is selected and shown in full ([S-6629]). [S-15779] "empty" an empty
/// folder and "missing" a folder that is not there: the face kept, why in the state row where the first item would be.
/// </summary>
internal partial class FolderView : IWidgetPreviewState, IWidgetPreviewMenus
{
    /// <summary>
    /// [S-1747] For <c>--render menu</c>: the real item menus of the first file in the pictures and of
    /// the first folder in the documents, the background menu, and the file's Open with submenu,
    /// built by the same code a right-click runs.
    /// </summary>
    public async Task<IReadOnlyList<(string Name, IReadOnlyList<ItemMenuEntry> Entries)>> PreviewMenusAsync()
    {
        if (_place is null)
        {
            await ShowSampleAsync().ConfigureAwait(true);
            var listed = MenuFor(_shown.FirstOrDefault());
            _selection.Clear();
            return [("file", listed), ("background", BackgroundEntries())];
        }

        await ShowPreviewStateAsync("pictures").ConfigureAwait(true);
        var file = MenuFor(_shown.FirstOrDefault(e => !e.IsDirectory));
        var openWith = _shown.FirstOrDefault(e => !e.IsDirectory) is { FullPath: { } path } ? OpenWithEntries(path) : [];

        await ShowPreviewStateAsync("sample").ConfigureAwait(true);
        var folder = MenuFor(_shown.FirstOrDefault(e => e.IsDirectory));
        _selection.Clear();
        return [("file", file), ("openwith", openWith), ("folder", folder), ("background", BackgroundEntries())];
    }

    private List<ItemMenuEntry> MenuFor(FolderEntry entry)
    {
        if (entry.FullPath is null)
        {
            return [];
        }

        _selection.SelectOnly(entry.FullPath);
        return ItemEntries();
    }

    public IReadOnlyList<string> PreviewStates => _place is null ? _source.PreviewStates : FolderStates;

    private static readonly string[] FolderStates = ["sample", "pictures", "selected", "inactive", "fullname", "renaming", "search", "searching", "searchClosed", "empty", "missing"];

    public async Task ShowPreviewStateAsync(string state)
    {
        if (_place is null)
        {
            // A picture of a list that is being read is of one that has been for a second.
            _waited = state == "loading";
            _source.ShowPreviewState(state);
            return;
        }

        if (state == "sample")
        {
            await ShowSampleAsync().ConfigureAwait(true);
            return;
        }

        // [S-13950] The inline boxes over the sample: an item's name renamed in place, the head's search
        // open (empty, then with words typed, then closed again).
        if (state is "renaming" or "search" or "searching" or "searchClosed")
        {
            await ShowSampleAsync().ConfigureAwait(true);
            if (state == "renaming" && _visuals.Count > 0)
            {
                // Without the keys: every card of a render shows its box, where one taking the focus closed the others'.
                // The first name drawn whole: a cut one shows other letters in its box, so the check has no ink to compare ([S-15793]).
                UpdateLayout();
                BeginRename(_visuals.FirstOrDefault(v => v.Name is { ActualWidth: > 0, IsTextTrimmed: false }) ?? _visuals[0], takeKeys: false);
            }
            else if (state != "renaming")
            {
                // Without the keys, as the rename: a render's cards each show their box.
                Head.OpenSearch(state == "search" ? string.Empty : "re", takeKeys: false);

                if (state == "searchClosed")
                {
                    CloseSearch();
                }
            }

            return;
        }

        var path = state switch
        {
            "selected" or "inactive" or "fullname" => SampleFiles.Write("Documents", SampleFiles.Documents),
            "pictures" => await SamplePictureFiles.WriteAsync("Pictures", SamplePictures.Names).ConfigureAwait(true),
            "empty" => SampleFiles.Write("Empty", []),
            "missing" => SampleFiles.Write("Empty", []) is { } beside ? System.IO.Path.Combine(System.IO.Path.GetDirectoryName(beside)!, "Archive") : null,
            _ => null,
        };

        if (path is null)
        {
            return;
        }

        await ShowFolderAsync(path).ConfigureAwait(true);

        // [S-6627] The four items the state acts on built first: a card of one row builds only the rows in sight and one
        // viewport more, and the state was skipped there, the least card drawn as the sample (the audit of 2026-12-09).
        if (state is "selected" or "inactive")
        {
            RealizeThrough(3);
        }

        if (state is "selected" or "inactive" && _visuals.Count >= 4)
        {
            // The calls a click, a Ctrl+click, a pointer over a third and Ctrl+Right make.
            _active = true;
            _selection.Click(0, ctrl: false, shift: false);
            _selection.Click(1, ctrl: true, shift: false);
            HandleKey(WidgetKey.FocusRight);
            HandleKey(WidgetKey.FocusDown);
            _visuals[3].Hovered = true;

            if (state == "inactive")
            {
                HandleKey(WidgetKey.Deactivate);
            }

            RefreshSelectionVisuals();

            // The focus in view as the keys left it, at once: the keys' scroll is animated, and a shot
            // taken while it runs would catch the list half way.
            // (the least scroll that shows the focused row whole, as BringIntoView would end up).
            if (_selection.FocusIndex is var focus && focus >= 0)
            {
                var (extent, columns) = ItemExtent();
                _scroll.UpdateLayout();
                var bottom = ((focus / columns) + 1) * extent;
                _scroll.ChangeView(null, Math.Max(0, bottom - _scroll.ViewportHeight), null, disableAnimation: true);
            }
        }

        if (state == "fullname" && _shown.Count > 0)
        {
            // The longest name, selected by type-ahead as a keyboard user would.
            var longest = _shown.Select((e, i) => (e.Name.Length, i)).Max().i;
            _active = true;
            _selection.Type(longest);
            RealizeThrough(longest);
            RefreshSelectionVisuals();
            BringIntoView(longest);
        }
    }
}
