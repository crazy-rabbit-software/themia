using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.WinUI.Lists;
using Themia.Widget.Folder;

namespace Themia.App.Widgets;

/// <summary>[S-22210] The card of a list too small for one: the lists' one small face (<see cref="ListFaceView"/>) over this list's words; the frame stands it in the list's place.</summary>
internal partial class FolderView
{
    private readonly BarHold _hold = new();
    private readonly ListFaceView _small = new();

    /// <summary>[S-20842] [S-20841] The form of the card's size: the whole list while the head is all of it, or opens again.</summary>
    private FolderForm FormNow()
        => _hold.Holds(_config.Head, room: IsList) ? FolderForm.Whole : FolderLayout.FormOf(_card, _config);

    /// <summary>Whether the card has the room of this list; its area begins one inset under the card's top edge.</summary>
    private bool IsList => !FolderForms.IsSmall(_config, _card.Width, _card.Height + FamilySpace.Inset, _card.Grid());

    /// <summary>Whether the small face stands in the list's place now.</summary>
    private bool IsAlone => _small.Visibility == Visibility.Visible;

    /// <summary>The small face says what the list holds now; of a list not read yet its glyph alone.</summary>
    private void ShowFace()
    {
        var glyph = ModuleCatalog.Of(_config.Kind).Glyph;
        if (_shown.Count == 0)
        {
            _small.Show(new ListFace { Glyph = glyph });
            return;
        }

        var first = _shown[0];
        var face = FileFaces.Of(_config, FileNamesDisplay(first), FactsOf(first, _source.Now), _place is null, IsStrong(0), [.. _shown.Skip(1).Take(MostNamed).Select(FileNamesDisplay)]);
        _small.Show(face with { Glyph = glyph }, side => OverviewIcon(first, side), (first.FullPath, first.Modified));
    }

    /// <summary>More names than the tallest tile holds.</summary>
    private const int MostNamed = 12;

    /// <summary>What the source holds and the config lists, whatever is searched for.</summary>
    private IReadOnlyList<FolderEntry> Listed() => [.. _source.Snapshot.Entries.Where(e => _config.ListsHidden || !e.Hidden)];
}
