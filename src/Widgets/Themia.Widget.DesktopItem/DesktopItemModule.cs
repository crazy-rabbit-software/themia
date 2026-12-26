using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Widget.DesktopItem;

[assembly: ThemiaWidget("desktopItem", typeof(DesktopItemModule))]

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-5600] [S-9500] The desktop icon, the one kind for everything drawn and used as Explorer's desktop
/// draws an icon. A widget of it is one of two sources (<see cref="DesktopItemConfig"/>): a desktop item
/// (a file, folder, link or shell item of the desktop, which the host creates, rewrites and removes as
/// the desktop changes, [S-5520]) or an own icon (a file, folder, app, web address, Windows location,
/// Settings page or app layout the user points it at). Add widget's tile makes an own icon; four more
/// make the icon of a drive, a device, a Wi-Fi network and a network adapter ([S-21766], [S-23223]); the desktop's
/// items a view lacks are listed beside it ([S-5523]). Its behaviour is SPEC.md beside this file.
/// </summary>
public sealed class DesktopItemModule : IWidgetModule
{
    /// <summary>Its glyph (Segoe Fluent Icons U+E71B, a link), the module's own.</summary>
    internal static readonly string Glyph = Glyphs.Link;

    /// <summary>[S-6902] What the host knows of the widget without its UI.</summary>
    public WidgetDescriptor Descriptor { get; } = new()
    {
        Id = new("desktopItem"),
        ConfigType = typeof(DesktopItemConfig),
        CreateDefault = () => new DesktopItemConfig(),
        Json = DesktopItemJsonContext.Default,
        Keywords = ["link", "launcher", "bookmark", "url", "open", "pin", "icon", "app", "settings", "layout", "desktop", "file"],
        // [S-5611] The kind is a desktop icon, of either source; only its tile on the add page, which makes
        // an own icon, is called Shortcut.
        Label = DesktopItemStr.DesktopItem_Label.Local(),
        AddLabel = DesktopItemStr.Shortcut_Label.Local(),
        Description = DesktopItemStr.Shortcut_Desc.Local(),
        Glyph = Glyph,

        // [S-11204] [S-5593] One fixed cell per its name lines, the desktop's own at the icon size in force,
        // [S-19951] its fence's own while one holds it.
        // [S-12411] A desktop icon's box is the desktop's cell, never the content's to stretch.
        Sizing = c => Sizing((DesktopItemConfig)c),

        // [S-5600] The name is under the icon: no header, no item layer, and a new one on no card.
        // [S-11880] An icon is no card: it never joins the icons it touches on the grid.
        Traits = WidgetTraits.StartsTransparent | WidgetTraits.NeverJoins,
        Links = LinkUse.Of([LinkTopicId.HoveredApp, LinkTopicId.HoveredFile], [LinkTopicId.HoveredApp, LinkTopicId.SelectedApp, LinkTopicId.HoveredFile]),

        // [S-23463] Add icon offers it, never the widget gallery: no place among Popular.
        Add = new(AddFolderId.Files, 0, 1),
        Presets =
        [
            new WidgetPreset
            {
                Key = "shortcut",
                Label = DesktopItemStr.Shortcut_Label.Local(),
                Description = DesktopItemStr.Shortcut_Desc.Local(),
                Glyph = Glyph,
                Add = new(AddFolderId.Files, 0, 1),
                Apply = _ => { }, // ignore: a new desktop icon is a shortcut already
                Holds = config => config is DesktopItemConfig { IsDesktopItem: false, Thing: null },
            },

            // [S-21766] A drive's and a device's icon: placed, it asks which one on its page.
            Thing("drive", DeskThingKind.Drive, DesktopItemStr.DriveIcon_Label, DesktopItemStr.DriveIcon_Desc, Glyphs.Disk, 2, 6, ["disk", "usb", "stick", "network", "space", "storage"]),
            Thing("device", DeskThingKind.Bluetooth, DesktopItemStr.DeviceIcon_Label, DesktopItemStr.DeviceIcon_Desc, Glyphs.Devices, 1, 4, ["bluetooth", "headphones", "mouse", "keyboard", "controller", "battery"]),

            // [S-23223] A saved Wi-Fi network's and a network adapter's.
            Thing("wifi", DeskThingKind.Wifi, DesktopItemStr.WifiIcon_Label, DesktopItemStr.WifiIcon_Desc, Glyphs.Wifi, 1, 5, ["wifi", "wireless", "wlan", "network", "ssid", "internet", "hotspot"]),
            Thing("adapter", DeskThingKind.Adapter, DesktopItemStr.AdapterIcon_Label, DesktopItemStr.AdapterIcon_Desc, Glyphs.Ethernet, 1, 6, ["ethernet", "lan", "vpn", "cable", "adapter", "internet"]),

            // [S-24065] A reading of this PC.
            Thing("reading", DeskThingKind.Reading, DesktopItemStr.ReadingIcon_Label, DesktopItemStr.ReadingIcon_Desc, Glyphs.Gauge, 1, 7, ["cpu", "memory", "gpu", "network", "battery", "temperature", "ping", "processor", "ram"]),

            // [S-24069] [S-24071] A quick setting's and a power action's.
            Thing("toggle", DeskThingKind.Toggle, DesktopItemStr.ToggleIcon_Label, DesktopItemStr.ToggleIcon_Desc, Glyphs.Settings, 1, 8, ["switch", "quick settings", "airplane", "mute", "night light", "do not disturb", "energy saver"]),
            Thing("power", DeskThingKind.Power, DesktopItemStr.PowerIcon_Label, DesktopItemStr.PowerIcon_Desc, Glyphs.Power, 1, 9, ["shut down", "restart", "sleep", "hibernate", "lock", "sign out"]),

            // [S-24074] [S-24075] The weather of a place, a stock's or a coin's day, an exchange rate.
            Thing("weather", DeskThingKind.Weather, DesktopItemStr.WeatherIcon_Label, DesktopItemStr.WeatherIcon_Desc, Glyphs.Weather, 1, 10, ["temperature", "forecast", "sky"]),
            Thing("stock", DeskThingKind.Stock, DesktopItemStr.StockIcon_Label, DesktopItemStr.StockIcon_Desc, Glyphs.Stocks, 1, 11, ["share", "price", "crypto", "bitcoin", "market"]),
            Thing("rate", DeskThingKind.Rate, DesktopItemStr.RateIcon_Label, DesktopItemStr.RateIcon_Desc, Glyphs.CurrencyExchange, 1, 12, ["currency", "euro", "dollar", "franc"]),

            // [S-24079] Today and the next event.
            Thing("calendar", DeskThingKind.Calendar, DesktopItemStr.CalendarIcon_Label, DesktopItemStr.CalendarIcon_Desc, Glyphs.Calendar, 1, 13, ["date", "today", "event", "meeting", "agenda"]),

            // [S-24086] The unread emails.
            Thing("mail", DeskThingKind.Mail, DesktopItemStr.MailIcon_Label, DesktopItemStr.MailIcon_Desc, Glyphs.Mail, 1, 15, ["email", "inbox", "unread", "outlook", "gmail"]),

            // [S-24161] A person of the address books.
            Thing("contact", DeskThingKind.Contact, DesktopItemStr.ContactIcon_Label, DesktopItemStr.ContactIcon_Desc, Glyphs.Contact, 1, 16, ["person", "people", "address book", "friend", "phone", "photo"]),

            // [S-24084] What is playing.
            Thing("playing", DeskThingKind.Playing, DesktopItemStr.PlayingIcon_Label, DesktopItemStr.PlayingIcon_Desc, Glyphs.Music, 1, 14, ["music", "song", "player", "cover", "spotify"]),
        ],
    };

    private static WidgetPreset Thing(string key, DeskThingKind kind, DesktopItemStr label, DesktopItemStr description, string glyph, int group, int rank, IReadOnlyList<string> keywords) => new()
    {
        Key = key,
        Label = label.Local(),
        Description = description.Local(),
        Glyph = glyph,
        Keywords = keywords,
        Add = new(AddFolderId.Devices, group, rank),
        Apply = config => ((DesktopItemConfig)config).Thing = DeskThingRules.Of(kind).Only(Strings.Current) ?? new DeskThing { Kind = kind },
        Holds = config => config is DesktopItemConfig { IsDesktopItem: false, Thing: { } thing } && (thing.Kind == kind || (thing.IsDevice && kind == DeskThingKind.Bluetooth)),
    };

    /// <summary>[S-11204] [S-19951] The one cell of <paramref name="icon"/>'s look for its name lines.</summary>
    private static WidgetSizing Sizing(DesktopItemConfig icon)
    {
        return WidgetSizing.Fixed(DesktopLook.Of(icon).CellOf(icon.LabelLines));
    }

    public FrameworkElement CreateView(IWidgetHost host) => new DesktopItemView(host);

    /// <summary>
    /// [S-3719] [S-9509] [S-11204] A desktop item is what the desktop says it is: its one line is how many
    /// lines its name has. [S-21766] [S-23223] One that stands for a thing: which, and its name. An own icon has every option on the page: what it opens, its name, its icon,
    /// its name lines and how it opens.
    /// </summary>
    public void MenuLines(WidgetMenuLines menu, Themia.Core.Model.WidgetConfig config)
    {
        ArgumentNullException.ThrowIfNull(menu);
        var icon = (DesktopItemConfig)config;
        if (icon.IsThing)
        {
            ThingMenu.Lines(menu, icon);
            return;
        }

        if (!icon.IsDesktopItem)
        {
            OwnIconMenu.Lines(menu, icon, SettingsHost.AppLayouts);
            return;
        }

        menu.Lines.Add(NameLines(menu, icon));
    }

    /// <summary>[S-11204] The Name lines choice, the one line both sources share.</summary>
    internal static SettingsLine NameLines(WidgetMenuLines menu, DesktopItemConfig config) => menu.Choice(
        Glyphs.ListLayout,
        DesktopItemStr.DesktopItem_NameLines.Text(),
        [(1, Str.Kit_LinesOne.Text()), (2, Str.Kit_LinesTwo.Text())],
        DesktopCell.ClampLines(config.LabelLines),
        v => config.LabelLines = v);
}

/// <summary>[S-6903] The module's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DesktopItemConfig))]
internal sealed partial class DesktopItemJsonContext : JsonSerializerContext;
