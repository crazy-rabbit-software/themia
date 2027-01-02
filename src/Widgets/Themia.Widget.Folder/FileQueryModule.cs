using Themia.Sdk.WinUI.Items;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Files;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Folder;

/// <summary>[S-20265] The files whose names match, in the folders the user chose ("all pptx files"): the file list over that search. SPEC.md beside this file.</summary>
public sealed class FileQueryModule : IWidgetModule
{
    /// <summary>What the Files box shows while empty: the shape of a query.</summary>
    internal const string Example = "*.pptx; *.pdf";

    /// <summary>[S-2000] A click on the card opens the folder it looks in, in File Explorer; nothing where it looks in several, or none.</summary>
    internal static CardOpen? Opens(FileQuery? query) => query is { Roots: [var folder] } ? CardOpen.Place(folder) : null;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("fileQuery"),
        ConfigType = typeof(FileQueryConfig),
        CreateDefault = () => new FileQueryConfig(),
        Json = FolderJsonContext.Default,
        Keywords = ["files", "query", "search", "find", "pattern", "filter", "extension", "file type", "wildcard", "pptx", "pdf", "docx", "documents", "smart folder", "saved search"],
        Label = FolderStr.FileQuery_Label.Local(),
        Description = FolderStr.FileQuery_Desc.Local(),
        Glyph = Glyphs.Search,
        Sizing = c => FolderLayout.Sizing((FileQueryConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.Experimental | WidgetTraits.FileIcons | WidgetTraits.TitleButtons,
        Links = LinkUse.Of([LinkTopicId.HoveredFile], [LinkTopicId.HoveredFile]),
        Add = new(AddFolderId.Files, 0, 5),
    };

    public FrameworkElement CreateView(IWidgetHost host) => FolderView.Of(host, new FileQuerySource(host), new FileQueryConfig());

    /// <summary>[S-20267] Every file list's Layout tab; on Content where it looks, which files, and how one opens.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var query = (FileQueryConfig)config;
        FileListMenu.StyleLines(menu, query);

        // [S-20266] Set up opens the first of the two that is missing; [S-22211] with both there, a folder that is gone leads to the folders.
        var lookIn = LookIn(menu, query) is SettingsSubmenu folders
            ? folders with { Value = query.Folders.Count == 0 ? null : string.Join(", ", query.Folders.Select(f => WidgetMenuLines.FolderName(f) ?? f)) }
            : throw new InvalidOperationException("a list's line is a submenu");
        var files = menu.Text(Glyphs.Search, FolderStr.FileQuery_Files.Text(), query.Patterns, typed => query.Patterns = typed.Trim(), Example, Refusal);
        var lines = menu.Lines;
        lines.Add(query.HasFolder && !query.HasPattern ? lookIn : WidgetMenuLines.SetsUp(lookIn));
        lines.Add(menu.Toggle(Glyphs.FolderOpen, FolderStr.FileQuery_Subfolders.Text(), query.Subfolders, on => query.Subfolders = on));
        lines.Add(query.HasFolder && !query.HasPattern ? WidgetMenuLines.SetsUp(files) : files);
        lines.Add(menu.Toggle(Glyphs.Hidden, FolderStr.WidgetsB_Folder_ShowHiddenItems.Text(), query.ShowHidden, on => query.ShowHidden = on));

        // [S-20218] The order, on Content as in every list that sorts.
        lines.AddRange(FileListMenu.Sort(menu, query));

        lines.Add(SettingsLine.Separator);
        lines.Add(ItemMenuLines.OpenWith(menu, query.ClickMode, mode => query.ClickMode = mode));
    }

    /// <summary>The folders, each picked in Windows' folder picker as the Folder's own is; their order says nothing.</summary>
    private static SettingsLine LookIn(WidgetMenuLines menu, FileQueryConfig config)
        => menu.List(Glyphs.Folder, FolderStr.FileQuery_LookIn.Text(), config.Folders,
            new MenuList<string>(path => WidgetMenuLines.FolderName(path) ?? path, FolderStr.FileQuery_LookIn_Empty.Text())
            {
                Glyph = _ => Glyphs.Folder,
                Reorder = false,
                Max = FileQuery.MostRoots,
                Extra = folder =>
                [
                    FolderBrowse.Folder(menu, Glyphs.Edit, FolderStr.Folder_Label_Label.Text(), folder, picked => Take(config, folder, picked), allowEmpty: false),
                ],
                AddLines = [menu.PickFolder(Glyphs.Add, FolderStr.FileQuery_LookIn_Add.Text(), string.Empty, picked => Take(config, null, picked)) with { Value = null }],
            });

    /// <summary>A picked folder in the place of <paramref name="old"/> (null: after the others). It reaches filesystem calls, so the picker's answer is checked too; one already there is not taken twice.</summary>
    internal static void Take(FileQueryConfig config, string? old, string picked)
    {
        if (FolderPath.Validate(picked) is not { IsValid: true, Path: var path } || config.Folders.Exists(f => string.Equals(f, path, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var at = old is null ? -1 : config.Folders.IndexOf(old);
        if (at >= 0)
        {
            config.Folders[at] = path;
        }
        else if (config.Folders.Count < FileQuery.MostRoots)
        {
            config.Folders.Add(path);
        }
    }

    /// <summary>[S-20260] Why typed patterns cannot be searched for, or null when they can.</summary>
    internal static string? Refusal(string typed) => FilePatterns.Parse(typed).Problem switch
    {
        FilePatternProblem.None => null,
        FilePatternProblem.Empty => FolderStr.FileQuery_Files_Empty.Text(),
        FilePatternProblem.TooMany => FolderStr.FileQuery_Files_TooMany.Text(),
        FilePatternProblem.TooLong => FolderStr.FileQuery_Files_TooLong.Text(),
        _ => FolderStr.FileQuery_Files_Invalid.Text(),
    };
}
