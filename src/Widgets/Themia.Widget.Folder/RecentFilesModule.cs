using Themia.Sdk.WinUI.Items;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Folder;

/// <summary>[S-4840] [S-20252] The files opened last, as Windows lists them in Recent Items: the file list over that source. SPEC.md beside this file.</summary>
public sealed class RecentFilesModule : IWidgetModule
{
    /// <summary>[S-2033] What a click on the card opens ([S-2000]).</summary>
    internal static CardOpen? Opens => CardOpen.Place("shell:Recent");

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("recentFiles"),
        ConfigType = typeof(RecentFilesConfig),
        CreateDefault = () => new RecentFilesConfig(),
        Json = FolderJsonContext.Default,
        Keywords = ["recent", "recently opened", "history", "documents", "files", "quick access", "last opened"],
        Label = FolderStr.RecentFiles_Label.Local(),
        Description = FolderStr.RecentFiles_Desc.Local(),
        Glyph = Glyphs.History,
        Sizing = c => FolderLayout.Sizing((RecentFilesConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.FileIcons | WidgetTraits.TitleButtons,
        Links = LinkUse.Of([LinkTopicId.HoveredFile], [LinkTopicId.HoveredFile]),
        Add = new(AddFolderId.Files, 0, 2),
    };

    public FrameworkElement CreateView(IWidgetHost host) => FolderView.Of(host, new RecentSource(host), new RecentFilesConfig());

    /// <summary>[S-20252] Every file list's Layout tab; on Content whose list it is, and how a file opens. No count: its size decides how many are seen (WR-124).</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var recent = (RecentFilesConfig)config;
        FileListMenu.StyleLines(menu, recent);
        menu.Lines.Add(WidgetMenuLines.Note(FolderStr.RecentFiles_Source.Text()));

        // [S-20218] The order, on Content as in every list that sorts.
        menu.Lines.AddRange(FileListMenu.Sort(menu, recent));

        menu.Lines.Add(ItemMenuLines.OpenWith(menu, recent.ClickMode, mode => recent.ClickMode = mode));
    }
}
