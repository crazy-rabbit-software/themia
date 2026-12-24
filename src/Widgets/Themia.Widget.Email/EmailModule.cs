using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Accounts;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Widget.Email;

[assembly: ThemiaWidget("email", typeof(EmailModule))]

namespace Themia.Widget.Email;

/// <summary>Email: recent mail of the signed-in accounts on the item base, in any of its arrangements. SPEC.md beside this file.</summary>
public sealed class EmailModule : IWidgetModule
{
    /// <summary>
    /// [S-22046] [S-18840] A new card: 300 by 250 with the head's band (root [S-18801]), five messages and the half of a sixth, which says
    /// that there are more; on a transparent card, whose items stand apart, the item base's own five.
    /// </summary>
    internal static WidgetSizing Sizing(EmailConfig config, WidgetGround ground = WidgetGround.Card)
        => Themia.Sdk.Bases.Head.HeadLayout.Over(
            ground == WidgetGround.Transparent ? ItemLayout.Sizing(config, MailSpec.Parts, ground: ground) : WidgetSizing.Of(ItemLayout.NaturalWidth, NaturalBody),
            config.Head);

    /// <summary>[S-22046] The messages' room on a new card: five and a half in Dense, a new list's size.</summary>
    private const double NaturalBody = 220;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("email"),
        ConfigType = typeof(EmailConfig),
        CreateDefault = () => new EmailConfig(),
        Json = EmailJsonContext.Default,
        Keywords = ["email", "inbox", "outlook", "gmail", "imap", "messages", "unread"],
        Providers = [HostProviders.Microsoft, HostProviders.Google, HostProviders.Imap],
        Label = EmailStr.WidgetsA_Catalog_Mail_Label.Local(),
        Description = EmailStr.WidgetsA_Catalog_Mail_Description.Local(),
        Glyph = Glyphs.Mail,
        Sizing = c => Sizing((EmailConfig)c),
        TransparentSizing = c => Sizing((EmailConfig)c, WidgetGround.Transparent),
        Traits = WidgetTraits.HasItems,
        Links = LinkUse.Both(LinkTopicId.HoveredMessage),
        Add = new(AddFolderId.CalendarMail, 1, 0, Popular: 4),
    };

    /// <summary>[S-3719] [S-7512] Every option is on the selection's page: the widget has no settings page.</summary>
    public void MenuLines(WidgetMenuLines menu, WidgetConfig config)
        => EmailMenu.Lines(menu, (EmailConfig)config, SettingsHost.AccountsWith(HostFeatures.Mail));

    public FrameworkElement CreateView(IWidgetHost host) => new EmailView(host);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(EmailConfig))]
internal sealed partial class EmailJsonContext : JsonSerializerContext;
