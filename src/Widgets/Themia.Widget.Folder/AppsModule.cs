using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.Folder;

/// <summary>[S-24891] The apps this PC has, as Start lists them: the file list over that source. SPEC.md beside this file.</summary>
public sealed class AppsModule : IWidgetModule
{
    /// <summary>[S-2033] What a click on the card opens ([S-2000]): Windows' own folder of every app.</summary>
    internal static CardOpen? Opens => CardOpen.Place(LaunchTargets.ShellPrefix + LaunchTargets.AppsFolderName);

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("apps"),
        ConfigType = typeof(AppsConfig),
        CreateDefault = () => new AppsConfig(),
        Json = FolderJsonContext.Default,
        Keywords = ["apps", "applications", "programs", "software", "start menu", "all apps", "launcher", "installed"],
        Label = FolderStr.Apps_Label.Local(),
        Description = FolderStr.Apps_Desc.Local(),
        Glyph = Glyphs.Apps,
        Sizing = c => FolderLayout.Sizing((AppsConfig)c),
        Traits = WidgetTraits.HasItems | WidgetTraits.FileIcons | WidgetTraits.TitleButtons,
        Add = new(AddFolderId.Files, 0, 7),
    };

    public FrameworkElement CreateView(IWidgetHost host) => FolderView.Of(host, new AppsSource(host), new AppsConfig());

    /// <summary>[S-24891] Every file list's Layout tab; on Content how an app opens and [S-24892] the hidden ones, each to bring back. No order: it is by name.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var apps = (AppsConfig)config;
        FileListMenu.StyleLines(menu, apps);
        menu.Lines.Add(ItemMenuLines.OpenWith(menu, apps.ClickMode, mode => apps.ClickMode = mode));
        if (apps.Hidden.Count > 0)
        {
            menu.Lines.Add(WidgetMenuLines.Submenu(Glyphs.Hide, FolderStr.Apps_Hidden.Text(),
                [
                    .. apps.Hidden.OrderBy(static a => a.Name, StringComparer.CurrentCultureIgnoreCase).Select(app => new SettingsItem(app.Target, app.Name, null,
                        [new SettingsTool("show", Glyphs.View, Str.Items_Show.Text(), SettingsToolKey.None) { Run = menu.Command(null, app.Name, () => apps.Hidden.Remove(app)).Run }])),
                ],
                LocaleFormat.Integer(apps.Hidden.Count)));
        }
    }
}
