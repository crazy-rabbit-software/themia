using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Lists;

namespace Themia.Widget.Folder;

/// <summary>[S-22210] What a file list says in a card too small for a list: its words for the lists' one small face (<see cref="ListFace"/>). Pure.</summary>
public static class FileFaces
{
    /// <summary>
    /// The first file as the list draws it, and the names after it in the list's own order. A table's and a Grid's file says no more than its
    /// name and, in a table, its date: neither has a second line. A list of files has no count to say over them.
    /// </summary>
    public static ListFace Of(FileListConfig config, string first, FileFacts facts, bool scattered, bool strong, IReadOnlyList<string> others)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(facts);
        var density = config.Style == FolderStyle.List ? config.Drawn() : ItemDensity.Compact;
        return new ListFace
        {
            First = new ListFaceItem(first)
            {
                End = config.Style == FolderStyle.Grid ? null : ItemFact.Of(facts.Time) is { } time ? time with { Hold = facts.Hold } : null,
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                
                // A size is no fact here: beside the widest date the narrowest list has no room for one.
                Second = scattered && density != ItemDensity.Compact ? ItemFact.Of(facts.Folder) : null,
                Lead = ItemLeadKind.Picture,
                Strong = strong,
            },
            Others = others,
            Row = FolderLayout.ItemPitch(config, ItemGrid.Default()),
        };
    }
}
