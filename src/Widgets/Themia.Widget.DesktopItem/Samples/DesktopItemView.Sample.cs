using Themia.Sdk.WinUI;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.App.Services.Web;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Office;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Samples;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-11850] [S-9513] The desktop icon's sample, the add page's picture of its tile: an own icon on
/// Windows' own Documents location, which every PC has, so the shell draws the same icon on every
/// machine and nothing is fetched. Applied to this view alone, never saved; never an item of the
/// user's desktop.
/// </summary>
internal sealed partial class DesktopItemView : IWidgetSample
{
    /// <summary>[S-5605] A document named on no disk, so the shell draws its type's icon: the desktop item a preview draws.</summary>
    internal static Themia.Sdk.DesktopItem SampleDocument => new(@"C:\Users\Public\Desktop\Report.docx", "Report.docx", DesktopItemKind.File);

    public async Task ShowSampleAsync()
    {
        // [S-23223] Each tile draws what it makes: an icon that stands for a thing a made-up one of its kind, never this PC's.
        switch (_config.Thing?.Kind)
        {
            case DeskThingKind.Drive:
                ShowDrive(new DriveEntry(@"Z:\", VolumeKind.Network, DriveState.Ready, Total: 8_000_000_000_000, Free: 3_100_000_000_000, Share: @"\\nas\media"));
                break;
            case DeskThingKind.Bluetooth or DeskThingKind.Battery:
                ShowDevice("Headphones", BluetoothDeviceKind.Audio, connected: true, 80);
                break;
            case DeskThingKind.Wifi:
                ShowWifi(WifiRadio.On, new WifiNetwork("Home", Connected: true, Bars: 4));
                break;
            case DeskThingKind.Adapter:
                ShowAdapter("Ethernet", AdapterMedium.Ethernet, connected: true);
                break;
            case DeskThingKind.Reading:
                ShowReading(DeskThings.ReadingOf(_config.Thing.Id) ?? DeskReading.Cpu);
                break;
            case DeskThingKind.Toggle:
                ShowToggle(QuickToggleRules.OfKey(_config.Thing.Id) ?? QuickToggle.Bluetooth, ToggleReading.Of(true));
                break;
            case DeskThingKind.Power:
                ShowPower(PowerActionRules.OfKey(_config.Thing.Id) ?? PowerAction.Shutdown);
                break;
            case DeskThingKind.Weather or DeskThingKind.Stock or DeskThingKind.Rate:
                ShowThing(_config.Thing, thing => DeskThings.SampleWeb(Strings.Current, thing));
                break;
            case DeskThingKind.Mail:
                ShowThing(DeskThings.Mail(Strings.Current), thing => DeskThings.SampleMail(Strings.Current, thing));
                break;
            case DeskThingKind.Contact:
                await ShowPersonAsync().ConfigureAwait(true);
                break;
            case DeskThingKind.Playing:
                await ShowPlayingAsync(NowPlayingFeed.SampleTrack(SampleDay.Now) with { State = MusicState.Playing }).ConfigureAwait(true);
                break;
            case DeskThingKind.Calendar:
                ShowThing(DeskThings.Calendar(Strings.Current), thing => DeskThings.SampleCalendar(Strings.Current, thing));
                break;
            default:
                ShowOwn(config => config.Target = LaunchTargets.ShellTarget("Personal"));
                break;
        }

        // A picture is taken at once: the location's icon (the shell's, cached once fetched) is in it.
        await _iconLoad.ConfigureAwait(true);
    }

    /// <summary>Draw an own icon: a copy of the card's config (its name lines, its click) changed by <paramref name="set"/>; nothing is stored.</summary>
    private void ShowOwn(Action<DesktopItemConfig> set)
    {
        var shown = new DesktopItemConfig { LabelLines = _config.LabelLines, ClickMode = _config.ClickMode, HeldLook = _config.HeldLook, ViewLook = _config.ViewLook };
        _heldFace = null;
        set(shown);
        _config = shown;
        _fixture.Rest(null);
        Changed();
    }

    /// <summary>[S-21760] Draw the icon of a made-up drive, never one of this PC's.</summary>
    private void ShowDrive(DriveEntry drive) => ShowThing(DeskThings.Of(Strings.Current, drive), thing => DeskThings.Drive(Strings.Current, thing, [drive], read: true));

    /// <summary>[S-21760] Draw the icon of a made-up device.</summary>
    private void ShowDevice(string name, BluetoothDeviceKind kind, bool connected, int? battery)
    {
        var device = new BluetoothDeviceEntry(name, "sample-device", connected, kind, battery);
        ShowThing(DeskThings.Of(device), thing => DeskThings.Bluetooth(Strings.Current, thing, new BluetoothSnapshot(BluetoothStatus.Ok, [device])));
    }

    /// <summary>[S-23220] Draw the icon of a made-up Wi-Fi network.</summary>
    private void ShowWifi(WifiRadio radio, WifiNetwork network)
        => ShowThing(DeskThings.Of(network), thing => DeskThings.Moving(Strings.Current, DeskThings.Wifi(Strings.Current, thing, new NetworkLinksSnapshot(NetworkLinksStatus.Ok, radio, [network], [])), LiveNetwork.SampleRate));

    /// <summary>[S-23220] Draw the icon of a made-up network adapter.</summary>
    private void ShowAdapter(string name, AdapterMedium medium, bool connected)
    {
        var adapter = new NetworkAdapterEntry("sample-adapter", name, medium, connected);
        ShowThing(DeskThings.Of(adapter), thing => Coursed(DeskThings.Moving(Strings.Current, DeskThings.Adapter(Strings.Current, thing, new NetworkLinksSnapshot(NetworkLinksStatus.Ok, WifiRadio.On, [], [adapter])), LiveNetwork.SampleRate)));

        static DeskThingFace Coursed(DeskThingFace face) => face.Shows is GraphTile graph ? face with { Shows = graph with { Course = LiveNetwork.SampleCourse } } : face;
    }

    /// <summary>[S-24065] Draw the icon of a made-up PC's reading.</summary>
    private void ShowReading(DeskReading reading, DeskReadingRead? read = null, string? which = null)
        => ShowThing(DeskThings.Of(Strings.Current, reading, which), thing => DeskThings.Reading(Strings.Current, thing, read ?? DeskThings.SampleRead(reading)));

    /// <summary>[S-24069] Draw the icon of a made-up PC's quick setting.</summary>
    private void ShowToggle(QuickToggle toggle, ToggleReading reading, bool refused = false)
        => ShowThing(DeskThings.Of(Strings.Current, toggle), thing => DeskThings.Toggle(Strings.Current, thing, reading, refused));

    /// <summary>[S-24071] Draw the icon of a power action, which nothing runs.</summary>
    private void ShowPower(PowerAction action, PowerLook look = PowerLook.Rest, PowerOutcome? outcome = null)
        => ShowThing(DeskThings.Of(Strings.Current, action), thing => DeskThings.Power(Strings.Current, thing, look, outcome ?? PowerOutcome.Ok));

    /// <summary>[S-24074] Draw the icon of the sample place's weather; <paramref name="reading"/> null: none is held and <paramref name="status"/> says why.</summary>
    private void ShowWeather(CurrentWeather? reading, FetchStatus status = FetchStatus.Ok, int hour = 11)
    {
        var now = new DateTimeOffset(SampleDay.Today.ToDateTime(new TimeOnly(hour, 0)), TimeSpan.FromHours(1));
        ShowThing(DeskThings.Weather(SamplePlace.LocationName, SamplePlace.Latitude, SamplePlace.Longitude),
            thing => DeskThings.Weather(Strings.Current, thing, reading is null ? null : new Fetched<CurrentWeather>(status, reading, null, now.AddHours(-3)), status, now));
    }

    /// <summary>[S-24075] Draw the icon of the sample stock, called <paramref name="symbol"/>.</summary>
    private void ShowStock(bool rising, string symbol = "MSFT", QuoteMarket market = QuoteMarket.Listed, string name = "")
        => ShowThing(DeskThings.Stock(symbol, market, name), thing => DeskThings.Stock(Strings.Current, thing, SampleQuote.Quote(rising), FetchStatus.Ok, SampleDay.Now));

    /// <summary>[S-24084] Draw the icon of a made-up song, with its made-up cover.</summary>
    private async Task ShowPlayingAsync(NowPlaying now)
    {
        _heldCover = await NowPlayingFeed.DecodeAsync(await SamplePictureFiles.CoverPngAsync(192).ConfigureAwait(true), CancellationToken.None).ConfigureAwait(true);
        ShowPlaying(now);
    }

    /// <summary>[S-24084] Draw the icon of a made-up song without its cover, or of none.</summary>
    private void ShowPlaying(NowPlaying now) => ShowThing(DeskThings.Playing(Strings.Current), thing => DeskThings.Playing(Strings.Current, thing, now));

    /// <summary>[S-24162] Draw the icon of a made-up person, with their made-up photo.</summary>
    private async Task ShowPersonAsync()
    {
        _heldCover = await NowPlayingFeed.DecodeAsync(await SamplePictureFiles.PortraitPngAsync(192).ConfigureAwait(true), CancellationToken.None).ConfigureAwait(true);
        ShowPerson(signedIn: true, [DeskThings.PersonSampled]);
    }

    /// <summary>[S-24162] Draw the icon of a made-up person without a photo, <paramref name="book"/> their address book as it was read.</summary>
    private void ShowPerson(bool signedIn, IReadOnlyList<Contact>? book, FetchStatus status = FetchStatus.Ok)
        => ShowThing(DeskThings.Contact(DeskThings.PersonSampled), thing => DeskThings.Contact(Strings.Current, thing, signedIn, new(book, status, null, SampleDay.Now), SampleDay.Now));

    private void ShowThing(DeskThing thing, Func<DeskThing, DeskThingFace> face) => ShowOwn(config =>
    {
        config.Thing = thing;
        _heldFace = face(thing);
    });
}
