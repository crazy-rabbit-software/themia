using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.Items;
using Themia.Core.Settings;
using Themia.Widget.Notifications;

[assembly: ThemiaWidget("notifications", typeof(NotificationsModule))]

namespace Themia.Widget.Notifications;

/// <summary>[S-4400] Windows' notification list, grouped by app as its notification center: open a sender, dismiss one, an app's or all. SPEC.md beside this file.</summary>
public sealed class NotificationsModule : IWidgetModule
{
    /// <summary>Its glyph, the module's own (U+EA8F).</summary>
    internal static readonly string Glyph = Glyphs.Bell;

    /// <summary>[S-22064] A new card on the item base: five notifications in the item size it holds under the title bar, a Dense list 300 by 230 as every list of five.</summary>
    internal static WidgetSizing Sizing(NotificationsConfig config, WidgetGround ground = WidgetGround.Card)
        => HeadLayout.Over(ItemLayout.Sizing(config, NotificationsSpec.Parts, ground: ground), config.Head);

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("notifications"),
        ConfigType = typeof(NotificationsConfig),
        CreateDefault = () => new NotificationsConfig(),
        Json = NotificationsJsonContext.Default,
        // [S-4400] [S-4440] Windows' own notification list and display brightness.
        Keywords = ["notification center", "action center", "toasts", "alerts", "messages", "clear all"],
        Label = NotificationsStr.Panels_Notifications_Label.Local(),
        Description = NotificationsStr.Panels_Notifications_Desc.Local(),
        Glyph = Glyph,
        Sizing = c => Sizing((NotificationsConfig)c),
        TransparentSizing = c => Sizing((NotificationsConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Of([LinkTopicId.HoveredApp], [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp]),
        Add = new(AddFolderId.CalendarMail, 2, 0),
    };

    /// <summary>[S-16970] Grouped by app; [S-19997] on the Layout tab every list's lines.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var notifications = (NotificationsConfig)config;
        var locale = Strings.Current;
        menu.Lines.Add(menu.Toggle(Glyphs.Sort, NotificationsStr.Notifications_ByApp.Text(), notifications.ByApp, on => notifications.ByApp = on));

        // [S-19997] The Layout tab: every list's (root [S-19927]).
        ListLayoutLines.Add(menu, notifications, NotificationsSpec.Parts, part => NotificationsSpec.PartName(part, locale));
    }

    public FrameworkElement CreateView(IWidgetHost host) => new NotificationsView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(NotificationsConfig))]
internal sealed partial class NotificationsJsonContext : JsonSerializerContext;
