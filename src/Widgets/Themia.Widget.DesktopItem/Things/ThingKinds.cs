using Themia.App.Services;
using Themia.App.Services.Accounts;
using Themia.App.Shell.Config;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>What of this PC a thing's page has to offer, and to be told when it is another: the host's last reads; a test hands its own.</summary>
internal sealed record ThingLists(
    IReadOnlyList<DriveEntry> Drives,
    Func<BluetoothSnapshot> Paired, Func<Action, IDisposable> OnPaired,
    Func<DeviceBatterySnapshot> Batteries, Func<Action, IDisposable> OnBatteries,
    Func<NetworkLinksSnapshot> Networks, Func<Action, IDisposable> OnNetworks,
    Func<IReadOnlyList<GpuAdapter>> Gpus,
    Func<FeatureId, IReadOnlyList<AccountInfo>> Accounts,
    Func<CancellationToken, Task<IReadOnlyList<Contact>>> People)
{
    public static ThingLists Now()
        => new(DriveList.Now(), BluetoothList.Now, BluetoothList.Watch, DeviceBatteryList.Now, DeviceBatteryList.Watch, NetworkLinkList.Now, NetworkLinkList.Watch, GpuAdapters.List, SettingsHost.AccountsWith, PersonLine.EveryoneAsync);
}

/// <summary>
/// [S-24060] One kind of thing a desktop icon stands for, the icon's side: what it is called before one is chosen, what the Set up row says,
/// its live half and the lines its page asks with. Another kind is another row here and in <see cref="DeskThingRules"/>.
/// </summary>
/// <param name="Label">The icon's name while no thing is chosen: its tile's.</param>
/// <param name="Setup">[S-1862] What the Set up row says while none is.</param>
/// <param name="Live">Its live half for one icon.</param>
/// <param name="Pick">Which one the icon stands for, and what else is its to set: the page's first lines.</param>
internal sealed record ThingKind(
    DeskThingKind Kind, DesktopItemStr Label, DesktopItemStr Setup,
    Func<IWidgetHost, LiveThing> Live, Action<WidgetMenuLines, DesktopItemConfig, DeskThing, ThingLists> Pick)
{
    private static readonly ThingKind[] Rows =
    [
        new(DeskThingKind.Drive, DesktopItemStr.DriveIcon_Label, DesktopItemStr.DriveIcon_Setup, host => new LiveDrive(host), ThingMenu.PickDrive),
        new(DeskThingKind.Bluetooth, DesktopItemStr.DeviceIcon_Label, DesktopItemStr.DeviceIcon_Setup, host => new LiveBluetooth(host), ThingMenu.PickDevice),
        new(DeskThingKind.Battery, DesktopItemStr.DeviceIcon_Label, DesktopItemStr.DeviceIcon_Setup, host => new LiveBattery(host), ThingMenu.PickDevice),
        new(DeskThingKind.Wifi, DesktopItemStr.WifiIcon_Label, DesktopItemStr.WifiIcon_Setup, host => new LiveWifi(host), ThingMenu.PickNetwork),
        new(DeskThingKind.Adapter, DesktopItemStr.AdapterIcon_Label, DesktopItemStr.AdapterIcon_Setup, host => new LiveAdapter(host), ThingMenu.PickNetwork),
        new(DeskThingKind.Reading, DesktopItemStr.ReadingIcon_Label, DesktopItemStr.ReadingIcon_Setup, host => new LiveReading(host), ThingMenu.PickReading),
        new(DeskThingKind.Toggle, DesktopItemStr.ToggleIcon_Label, DesktopItemStr.ToggleIcon_Setup, host => new LiveToggle(host), ThingMenu.PickToggle),
        new(DeskThingKind.Power, DesktopItemStr.PowerIcon_Label, DesktopItemStr.PowerIcon_Setup, host => new LivePower(host), ThingMenu.PickPower),
        new(DeskThingKind.Weather, DesktopItemStr.WeatherIcon_Label, DesktopItemStr.WeatherIcon_Setup, host => new LiveWeather(host), ThingMenu.PickPlace),
        new(DeskThingKind.Stock, DesktopItemStr.StockIcon_Label, DesktopItemStr.StockIcon_Setup, host => new LiveStock(host), ThingMenu.PickStock),
        new(DeskThingKind.Rate, DesktopItemStr.RateIcon_Label, DesktopItemStr.RateIcon_Setup, host => new LiveRate(host), ThingMenu.PickRate),
        new(DeskThingKind.Calendar, DesktopItemStr.CalendarIcon_Label, DesktopItemStr.CalendarIcon_Label, host => new LiveCalendar(host), ThingMenu.PickCalendars),
        new(DeskThingKind.Mail, DesktopItemStr.MailIcon_Label, DesktopItemStr.MailIcon_Label, host => new LiveMail(host), ThingMenu.PickInboxes),
        new(DeskThingKind.Contact, DesktopItemStr.ContactIcon_Label, DesktopItemStr.ContactIcon_Setup, host => new LiveContact(host), ThingMenu.PickPerson),
        new(DeskThingKind.Playing, DesktopItemStr.PlayingIcon_Label, DesktopItemStr.PlayingIcon_Label, host => new LivePlaying(host), ThingMenu.PickNothing),
    ];

    public static IReadOnlyList<ThingKind> All => Rows;

    public static ThingKind Of(DeskThingKind kind)
        => Array.Find(Rows, k => k.Kind == kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "no icon for this kind of thing");
}
