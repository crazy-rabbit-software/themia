using Themia.App.Services.Accounts;
using Themia.App.Shell;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;

namespace Themia.Widget.DesktopItem;

/// <summary>[S-21766] [S-23223] The page of an icon that stands for a thing: which one, its name and a device's picture.</summary>
internal static class ThingMenu
{
    /// <summary>One thing the choice offers: a paired device, one whose battery Windows reports, a network.</summary>
    internal sealed record Device(DeskThing Thing, string Text)
    {
        /// <summary>The option's value: the feed and the id in it.</summary>
        public string Value => ValueOf(Thing);
    }

    public static void Lines(WidgetMenuLines menu, DesktopItemConfig config) => Lines(menu, config, ThingLists.Now());

    /// <summary>What a thing's page holds: which it is (its kind's own lines, <see cref="ThingKind.Pick"/>), then its name.</summary>
    internal static void Lines(WidgetMenuLines menu, DesktopItemConfig config, ThingLists lists)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(lists);
        var thing = config.Thing ?? throw new ArgumentException("the icon stands for no thing", nameof(config));

        ThingKind.Of(thing.Kind).Pick(menu, config, thing, lists);
        menu.Lines.Add(OwnIconMenu.Name(menu, config));
        if (DeskThingRules.Of(thing.Kind).Acts)
        {
            // [S-24070] What it does may be wanted at one click, as on its widget.
            menu.Lines.Add(ItemMenuLines.OpenWith(menu, config.ClickMode, mode => config.ClickMode = mode));
        }

        if (thing.IsDevice)
        {
            // [S-21764] What it is, where its list does not know it: the picture alone, never the thing.
            (DeviceKind, string)[] pictures = [(DeviceKind.Unknown, DesktopItemStr.DeviceIcon_Picture_Automatic.Text()), .. DeskThings.Kinds.Select(k => (k, PictureName(k).Text()))];
            menu.Lines.Add(menu.Choice(Glyphs.Photo, DesktopItemStr.DeviceIcon_Picture.Text(), pictures, thing.Picture ?? DeviceKind.Unknown, kind => thing.Picture = kind == DeviceKind.Unknown ? null : kind));
        }
    }

    /// <summary>[S-1862] Which drive is what the icon waits for: the Set up button opens the page here.</summary>
    internal static void PickDrive(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => menu.Lines.Add(WidgetMenuLines.SetsUp(Drive(menu, config, thing, lists.Drives)));

    internal static void PickNetwork(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        IReadOnlyList<Device> Offered() => Networks(thing.Kind, lists.Networks());
        var offered = Offered();
        MenuFollow.Follow(menu, lists.OnNetworks, [.. offered.Select(d => (d.Value, d.Text))], () => [.. Offered().Select(d => (d.Value, d.Text))]);
        menu.Lines.Add(WidgetMenuLines.SetsUp(thing.Kind == DeskThingKind.Wifi
            ? Pick(menu, config, thing, offered, Glyphs.Wifi, DesktopItemStr.WifiIcon_Network)
            : Pick(menu, config, thing, offered, Glyphs.Ethernet, DesktopItemStr.AdapterIcon_Adapter)));
    }

    /// <summary>[S-24067] Which reading, then of what: the host the ping asks, the adapter whose load, heat or traffic it is.</summary>
    internal static void PickReading(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        var locale = Strings.Current;
        PickOne(menu, config, thing, Glyphs.Gauge, DesktopItemStr.ReadingIcon_Reading, Enum.GetValues<DeskReading>().Select(r => DeskThings.Of(locale, r)));

        if (DeskThings.ReadingOf(thing.Id) is not { } reading)
        {
            return;
        }

        void Set(string? which) => config.Thing = DeskThings.Of(Strings.Current, reading, which);
        switch (reading)
        {
            case DeskReading.Ping:
                menu.Lines.Add(PingHostLine.Line(menu, thing.Which ?? string.Empty, Set));
                break;
            case DeskReading.Gpu or DeskReading.GpuTemperature:
                if (GpuAdapterLine.Line(menu, DeskThings.Adapter(thing.Which), index => Set(index.ToString(System.Globalization.CultureInfo.InvariantCulture)), lists.Gpus()) is { } line)
                {
                    menu.Lines.Add(line);
                }

                break;
            case DeskReading.Network:
                var (options, current) = NetworkAdapterRules.Options(locale, lists.Networks().Adapters, thing.Which, null);
                menu.Lines.Add(menu.Choice(Glyphs.Network, Str.NetworkAdapter_Label.Text(), options, current, Set, found: true));
                break;
        }
    }

    /// <summary>[S-24069] Which quick setting.</summary>
    internal static void PickToggle(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => PickOne(menu, config, thing, Glyphs.Settings, DesktopItemStr.ToggleIcon_Switches, QuickToggleRules.All.Select(t => DeskThings.Of(Strings.Current, t)));

    /// <summary>[S-24071] Which power action.</summary>
    internal static void PickPower(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => PickOne(menu, config, thing, Glyphs.Power, DesktopItemStr.PowerIcon_Action, PowerActionRules.All.Select(a => DeskThings.Of(Strings.Current, a)));

    /// <summary>[S-24074] [S-24100] Which place, as every widget about one asks: Use my location, and while it is off the search.</summary>
    internal static void PickPlace(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        var here = DeskThings.IsHere(thing);
        menu.Lines.AddRange(DevicePlaceRows.Lines(menu, here, on => config.Thing = on ? DeskThings.WeatherHere(Strings.Current) : new DeskThing { Kind = DeskThingKind.Weather }));
        if (here)
        {
            return;
        }

        var at = DeskThings.PlaceOf(thing.Id);
        menu.Lines.Add(WidgetMenuLines.SetsUp(WidgetMenuLines.Search(Glyphs.Place, Str.Shell_Place_Location.Text(), thing.Chosen ? thing.Name : null, Str.Shell_Place_SearchPlaceholder.Text(),
            (typed, cancel) => PlaceSearch.MenuAnswerAsync(typed, place => at is not null && DeskThings.PlaceId(place.Latitude, place.Longitude) == thing.Id, place =>
            {
                config.Thing = DeskThings.Weather(place.Label, place.Latitude, place.Longitude);
                menu.Save();
            }, cancel),
            [], PlaceQuery.Debounce)));
    }

    /// <summary>[S-24075] Which stock or coin: the stock widget's own search.</summary>
    internal static void PickStock(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => menu.Lines.Add(WidgetMenuLines.SetsUp(StockQuoteLines.SymbolOf(menu, new Quoted(config), SymbolLookup.FindAsync)));

    /// <summary>[S-24075] Which two currencies, each among the published ones.</summary>
    internal static void PickRate(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        var lines = ExchangePairLines.Of(menu, new Paired(config), Glyphs.CurrencyExchange);
        menu.Lines.Add(WidgetMenuLines.SetsUp(lines[0]));
        menu.Lines.Add(lines[1]);
    }

    /// <summary>The icon's pair as a pair's lines hold it: the icon keeps the two currencies by their codes, never "the region's".</summary>
    private sealed class Paired : IExchangePair
    {
        private readonly DesktopItemConfig _config;
        private string _base;
        private string _quote;

        public Paired(DesktopItemConfig config)
        {
            _config = config;
            (_base, _quote) = DeskThings.PairOf(config.Thing?.Id ?? string.Empty) ?? (string.Empty, string.Empty);
        }

        public string BaseCurrency
        {
            get => _base;
            set
            {
                _base = value;
                Keep();
            }
        }

        public string QuoteCurrency
        {
            get => _quote;
            set
            {
                _quote = value;
                Keep();
            }
        }

        private void Keep() => _config.Thing = DeskThings.Pair(ExchangePairs.EffectiveBase(this), ExchangePairs.EffectiveQuote(this));
    }

    /// <summary>[S-24084] What is playing is the one there is.</summary>
    internal static void PickNothing(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        // ignore: its page has its name alone
    }

    /// <summary>[S-24079] Which account's calendars: every one's, or one of several.</summary>
    internal static void PickCalendars(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => PickAccount(menu, config, thing, lists.Accounts(HostFeatures.Calendar), Str.Shell_Accounts_Stats_Calendar);

    /// <summary>[S-24086] Which account's inbox: every one's, or one of several.</summary>
    internal static void PickInboxes(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => PickAccount(menu, config, thing, lists.Accounts(HostFeatures.Mail), Str.Shell_Accounts_Stats_Mail);

    /// <summary>[S-24161] Who: one search over the people of all accounts; without an account that brings any, the way to the Accounts page.</summary>
    internal static void PickPerson(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
        => menu.Lines.Add(WidgetMenuLines.SetsUp(lists.Accounts(HostFeatures.Contacts).Count == 0 ? NoAccount(menu, Str.Shell_Accounts_Stats_Contacts)
            : PersonLine.Of(thing.Chosen ? thing.Name : null, lists.People, person => DeskThings.Same(DeskThings.Contact(person), thing), person =>
            {
                config.Thing = DeskThings.Contact(person);
                menu.Save();
            })));

    private static SettingsLine NoAccount(WidgetMenuLines menu, Str category)
        => menu.AccountsLine(Glyphs.Contact, Str.WidgetUi_AccountsLabel.Text()) with { Caption = Str.AccountsBlock_NoneFor.Format(("category", category.Text())) };

    /// <summary>All accounts or one. With one signed in there is nothing to pick, with none the way to the Accounts page.</summary>
    private static void PickAccount(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, IReadOnlyList<AccountInfo> accounts, Str category)
    {
        if (accounts.Count == 0)
        {
            menu.Lines.Add(NoAccount(menu, category));
            return;
        }

        var gone = thing.Which is { } held && !accounts.Any(a => a.Id == held);
        if (accounts.Count == 1 && !gone)
        {
            return;
        }

        List<(string Value, string Text)> options = [(string.Empty, Str.AccountsBlock_All.Text()), .. accounts.Select(a => (a.Id, a.Label))];
        if (gone)
        {
            options.Add((thing.Which!, Str.AccountsBlock_SignedOut.Text()));
        }

        menu.Lines.Add(menu.Choice(Glyphs.Contact, Str.WidgetUi_AccountsLabel.Text(), options, thing.Which ?? string.Empty, id =>
        {
            var chosen = thing.Clone();
            chosen.Which = DeskThings.AccountOf(id);
            config.Thing = chosen;
        }, found: true));
    }

    /// <summary>The icon's instrument as the symbol's search holds it.</summary>
    private sealed class Quoted(DesktopItemConfig config) : IQuotedSymbol
    {
        private DeskThing? Thing => config.Thing is { Kind: DeskThingKind.Stock } thing ? thing : null;

        public string Symbol => Thing?.Id ?? string.Empty;

        public QuoteMarket Market => Thing is { } thing ? DeskThings.MarketOf(thing) : QuoteMarket.Listed;

        public string EffectiveSymbol => Symbol;

        public void Choose(SymbolHit hit) => config.Thing = DeskThings.Stock(hit.Symbol, hit.Market, hit.Name);

        public void ChooseTyped(string symbol) => config.Thing = DeskThings.Stock(symbol, QuoteMarket.Listed, string.Empty);
    }

    /// <summary>One of a set that is the same on every PC, by name.</summary>
    private static void PickOne(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, string glyph, DesktopItemStr label, IEnumerable<DeskThing> offered)
    {
        List<DeskThing> things = [.. offered];
        List<(string Value, string Text)> options = [.. things.Select(t => (t.Id, t.Name))];
        if (!thing.Chosen)
        {
            options.Insert(0, (string.Empty, ThingKind.Of(thing.Kind).Setup.Text()));
        }

        menu.Lines.Add(WidgetMenuLines.SetsUp(menu.Choice(glyph, label.Text(), options, thing.Id, id =>
        {
            if (things.Find(t => t.Id == id) is { } chosen)
            {
                config.Thing = chosen;
            }
        })));
    }

    internal static void PickDevice(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, ThingLists lists)
    {
        IReadOnlyList<Device> Offered() => Devices(Strings.Current, lists.Paired(), lists.Batteries());
        var devices = Offered();
        IReadOnlyList<(string, string)> Shown() => [.. Offered().Select(d => (d.Value, d.Text))];
        IReadOnlyList<(string, string)> shown = [.. devices.Select(d => (d.Value, d.Text))];
        MenuFollow.Follow(menu, lists.OnPaired, shown, Shown);
        MenuFollow.Follow(menu, lists.OnBatteries, shown, Shown);
        menu.Lines.Add(WidgetMenuLines.SetsUp(Pick(menu, config, thing, devices, Glyphs.Devices, DesktopItemStr.DeviceIcon_Device)));
    }

    private static DesktopItemStr PictureName(DeviceKind kind) => kind switch
    {
        DeviceKind.Audio => DesktopItemStr.DeviceIcon_Picture_Headphones,
        DeviceKind.Mouse => DesktopItemStr.DeviceIcon_Picture_Mouse,
        DeviceKind.Keyboard => DesktopItemStr.DeviceIcon_Picture_Keyboard,
        DeviceKind.Pen => DesktopItemStr.DeviceIcon_Picture_Pen,
        DeviceKind.Gamepad => DesktopItemStr.DeviceIcon_Picture_Controller,
        DeviceKind.Phone => DesktopItemStr.DeviceIcon_Picture_Phone,
        DeviceKind.Watch => DesktopItemStr.DeviceIcon_Picture_Watch,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "no picture"),
    };

    /// <summary>The drives, a chosen one not there staying offered ([S-4674]).</summary>
    private static SettingsLine Drive(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, IReadOnlyList<DriveEntry> drives)
    {
        var locale = Strings.Current;
        List<(string Value, string Text)> options = [.. drives.Select(d => (d.Root, DriveRules.Title(locale, d)))];
        if (!options.Exists(o => string.Equals(o.Value, thing.Id, StringComparison.OrdinalIgnoreCase)))
        {
            options.Insert(0, (thing.Id, thing.Chosen ? Str.WidgetsB_Settings_Disk_NotConnectedDrive.Format(("drive", DiskRules.Instance(thing.Id))) : DesktopItemStr.DriveIcon_Setup.Text()));
        }

        var held = options.First(o => string.Equals(o.Value, thing.Id, StringComparison.OrdinalIgnoreCase)).Value;
        return menu.Choice(Glyphs.Disk, Str.Details_Disk_Drive.Text(), options, held, value =>
        {
            if (drives.FirstOrDefault(d => d.Root == value) is { } drive)
            {
                config.Thing = DeskThings.Of(Strings.Current, drive);
            }
        }, found: true);
    }

    /// <summary>The devices or networks, a chosen one listed no more staying offered.</summary>
    private static SettingsLine Pick(WidgetMenuLines menu, DesktopItemConfig config, DeskThing thing, IReadOnlyList<Device> devices, string glyph, DesktopItemStr label)
    {
        List<(string Value, string Text)> options = [.. devices.Select(d => (d.Value, d.Text))];
        var current = ValueOf(thing);
        if (!options.Exists(o => string.Equals(o.Value, current, StringComparison.OrdinalIgnoreCase)))
        {
            options.Insert(0, (current, !thing.Chosen ? ThingKind.Of(thing.Kind).Setup.Text() : thing.Name.Length > 0 ? thing.Name : Str.Details_Disk_NotConnected.Text()));
        }

        var held = options.First(o => string.Equals(o.Value, current, StringComparison.OrdinalIgnoreCase)).Value;
        return menu.Choice(glyph, label.Text(), options, held, value =>
        {
            if (devices.FirstOrDefault(d => d.Value == value) is { } device)
            {
                config.Thing = device.Thing.Clone();
            }
        }, found: true);
    }

    /// <summary>[S-21766] The devices the choice offers (<see cref="DeskThings.Devices"/>).</summary>
    internal static IReadOnlyList<Device> Devices(Locale locale, BluetoothSnapshot paired, DeviceBatterySnapshot batteries)
        => [.. DeskThings.Devices(locale, paired, batteries).Select(t => new Device(t, DeskThings.Called(locale, t)))];

    /// <summary>[S-23223] The networks of <paramref name="kind"/> the choice offers (<see cref="DeskThings.Networks"/>).</summary>
    internal static IReadOnlyList<Device> Networks(DeskThingKind kind, NetworkLinksSnapshot read) => [.. DeskThings.Networks(kind, read).Select(t => new Device(t, t.Name))];

    private static string ValueOf(DeskThing thing) => thing.Chosen ? $"{thing.Kind}|{thing.Id}" : string.Empty;
}
