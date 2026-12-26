using Themia.App.Shell;
using Themia.Core.Desktop;
using Themia.Core.Localization;
using Themia.Core.Mail;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.SystemData;
using Themia.Core.Widgets;

namespace Themia.Sdk.Devices;

/// <summary>[S-24060] What this PC has that a desktop icon can stand for, as its feeds last read it: Add icon offers from it.</summary>
public sealed record DeskThingPc(IReadOnlyList<DriveEntry> Drives, BluetoothSnapshot Bluetooth, DeviceBatterySnapshot Batteries, NetworkLinksSnapshot Networks, DeskReadingFacts Readings, bool Hibernates);

/// <summary>
/// [S-24060] One kind of thing a desktop icon stands for, the half that needs no feed: how its id is made whole, what opening it
/// opens, its picture while nothing watches it, its name's wordings, what the hub and the sync keep reading for it while its view is not
/// shown, and which of them Add icon offers. The other half (its watch, its face, its commands, its page) is the icon module's. Everything
/// that used to ask "which kind is it?" asks this instead, so another kind is a row in each table and nothing else.
/// </summary>
public abstract class DeskThingRules
{
    public abstract DeskThingKind Kind { get; }

    /// <summary>The group Add icon offers it in.</summary>
    public abstract IconGroup Group { get; }

    /// <summary>Whether it is a device, whose picture the user can choose ([S-21764]).</summary>
    public virtual bool IsDevice => false;

    /// <summary>
    /// [S-24061] Whether opening it carries something out (a switch, a power action) rather than opening a place: only ever for the one icon
    /// opened alone, never for one of several.
    /// </summary>
    public virtual bool Acts => false;

    /// <summary>Whether its Properties are Windows' own (a drive's); else they are its icon's page.</summary>
    public virtual bool ShellProperties => false;

    /// <summary>Whether it runs over a network whose medium is remembered ([S-23224]).</summary>
    public virtual bool HasMedium => false;

    /// <summary><paramref name="id"/> as its kind is known by; empty where it names nothing of the kind.</summary>
    public virtual string Usable(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Length <= DeskThing.MaxId && !id.Any(char.IsControl) ? id : string.Empty;
    }

    /// <summary>[S-24064] The part of <paramref name="thing"/> it names (<see cref="DeskThing.Which"/>) where its kind has parts and it can be one; null: the thing's own choice.</summary>
    public virtual string? UsableWhich(DeskThing thing) => null;

    /// <summary>[S-21763] What opening a chosen <paramref name="thing"/> opens, through the launcher; empty: nothing is opened by it.</summary>
    public abstract string Target(DeskThing thing);

    /// <summary>[S-21763] Why opening it found nothing there; null where what it opens is always there.</summary>
    public virtual string? NotThere(Locale locale, DeskThing thing) => null;

    /// <summary>[S-21777] Its picture by what is remembered of it, claiming nothing of whether it is there.</summary>
    public abstract DeskThingPicture Remembered(DeskThing thing);

    /// <summary>[S-21765] The wordings of its own name, the longest first.</summary>
    public virtual IReadOnlyList<string> Names(DeskThing thing, string name) => [name];

    /// <summary>[S-24074] What an offer that has to be chosen first is called ("Weather"); none for a kind whose offers are all chosen.</summary>
    public virtual string Unchosen(Locale locale) => Strings.Get(locale, Str.Desktop_Thing_UnknownDevice);

    /// <summary>[S-24062] What the system hub keeps reading for it on every view, shown or not: the feed and series its picture draws a history of.</summary>
    public virtual SystemInterests Wants(DeskThing thing, string systemRoot) => SystemInterests.None;

    /// <summary>[S-24062] What the background sync keeps fresh for it on every view.</summary>
    public virtual void AddInterests(DeskThing thing, InterestsBuilder interests)
    {
        // ignore: most things are read from this PC, not synced
    }

    /// <summary>[S-24062] The shared cadence its data is synced at; null for a thing read from this PC.</summary>
    public virtual CadenceUse? Cadence => null;

    /// <summary>[S-24370] The formats its icon writes.</summary>
    public virtual WidgetFormats Formats => WidgetFormats.None;

    /// <summary>[S-24079] The one thing of a kind that has one alone (today's calendar), so nothing is asked first; null: which one is chosen.</summary>
    public virtual DeskThing? Only(Locale locale) => null;

    /// <summary>[S-23460] Those of the kind Add icon offers, in the order they stand.</summary>
    public virtual IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => Only(locale) is { } only ? [only] : [];

    private static readonly DeskThingRules[] Rows =
        [new DriveRulesOf(), new BluetoothRulesOf(), new BatteryRulesOf(), new WifiRulesOf(), new AdapterRulesOf(), new ReadingRulesOf(), new ToggleRulesOf(), new PowerRulesOf(),
            new WeatherRulesOf(), new StockRulesOf(), new RateRulesOf(), new CalendarRulesOf(), new MailRulesOf(), new ContactRulesOf(), new PlayingRulesOf()];

    /// <summary>Every kind, in the order Add icon offers them.</summary>
    public static IReadOnlyList<DeskThingRules> All => Rows;

    /// <summary>The rules of <paramref name="kind"/>.</summary>
    public static DeskThingRules Of(DeskThingKind kind)
        => Array.Find(Rows, r => r.Kind == kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "no such kind of thing");

    /// <summary>The rules of the kind of <paramref name="thing"/>.</summary>
    public static DeskThingRules Of(DeskThing thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return Of(thing.Kind);
    }

    private sealed class DriveRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Drive;

        public override IconGroup Group => IconGroup.Drives;

        public override bool ShellProperties => true;

        public override string Usable(string id) => DiskRules.Root(id) ?? string.Empty;

        public override string Target(DeskThing thing) => thing.Id;

        public override string? NotThere(Locale locale, DeskThing thing) => DeskThings.Drive(locale, thing, [], read: true).Tip[0];

        public override DeskThingPicture Remembered(DeskThing thing)
        {
            var drive = new DriveEntry(thing.Id, thing.Volume ?? VolumeKind.Fixed, DriveState.Pending);
            return thing.Chosen ? new(DriveRules.Glyph(drive), drive) : new(Glyphs.Disk);
        }

        /// <summary>
        /// A drive loses its brackets, then its letter leads, so the letter is never what is cut; one with brackets of its own (a share's
        /// host) loses those, then all but its letter.
        /// </summary>
        public override IReadOnlyList<string> Names(DeskThing thing, string name)
        {
            var letter = thing.Chosen ? DiskRules.Instance(thing.Id) : string.Empty;
            var brackets = $" ({letter})";
            var at = letter.Length > 0 ? name.LastIndexOf(brackets, StringComparison.OrdinalIgnoreCase) : -1;
            var plain = at > 0 ? name.Remove(at, brackets.Length) : string.Empty;
            if (plain.Length == 0)
            {
                return [name];
            }

            // A share's host stands in brackets of its own: without them, never cut inside them.
            var bracket = plain.IndexOf('(', StringComparison.Ordinal);
            return bracket < 0 ? [name, $"{plain} {letter}", $"{letter} {plain}"]
                : bracket > 0 ? [name, plain[..bracket].TrimEnd() + brackets, letter] : [name, letter];
        }

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.Drives(locale, pc.Drives);
    }

    /// <summary>[S-24065] A reading of this PC.</summary>
    private sealed class ReadingRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Reading;

        public override IconGroup Group => IconGroup.System;

        public override string Usable(string id) => DeskThings.ReadingOf(id) is null ? string.Empty : id;

        public override string? UsableWhich(DeskThing thing) => DeskThings.ReadingOf(thing.Id) is { } reading ? DeskThings.UsableTarget(reading, thing.Which) : null;

        public override string Target(DeskThing thing) => DeskThings.ReadingPlace(thing);

        public override DeskThingPicture Remembered(DeskThing thing) => new(DeskThings.ReadingOf(thing.Id) is { } reading ? DeskThings.ReadingGlyph(reading) : Glyphs.Cpu);

        /// <summary>"CPU temperature", then "CPU temp" where that has no room.</summary>
        public override IReadOnlyList<string> Names(DeskThing thing, string name)
        {
            var brief = DeskThings.ReadingOf(thing.Id) switch
            {
                DeskReading.CpuTemperature => Str.Desktop_Reading_CpuTemperatureShort.Text(),
                DeskReading.GpuTemperature => Str.Desktop_Reading_GpuTemperatureShort.Text(),
                _ => name,
            };
            return brief != name && name == DeskThings.ReadingName(Strings.Current, thing) ? [name, brief] : [name];
        }

        public override SystemInterests Wants(DeskThing thing, string systemRoot) => DeskThings.ReadingWants(thing);

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.Readings(locale, pc.Readings);
    }

    /// <summary>[S-24069] A quick setting: opened, it is switched.</summary>
    private sealed class ToggleRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Toggle;

        public override IconGroup Group => IconGroup.QuickSettings;

        public override bool Acts => true;

        public override string Usable(string id) => QuickToggleRules.OfKey(id) is null ? string.Empty : id;

        public override string Target(DeskThing thing) => QuickToggleRules.OfKey(thing.Id) is { } toggle ? DeskThings.TogglePage(toggle) : string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(QuickToggleRules.OfKey(thing.Id) is { } toggle ? QuickToggleRules.Glyph(toggle) : Glyphs.Settings);

        public override IReadOnlyList<string> Names(DeskThing thing, string name)
            => QuickToggleRules.OfKey(thing.Id) is { } toggle && name == QuickToggleRules.Name(toggle) && QuickToggleFacts.ShortName(Strings.Current, toggle) is { } brief ? [name, brief] : [name];

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => [.. QuickToggleRules.All.Select(t => DeskThings.Of(locale, t))];
    }

    /// <summary>[S-24071] A power action: opened, it runs, the grave ones at the second opening.</summary>
    private sealed class PowerRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Power;

        public override IconGroup Group => IconGroup.Power;

        public override bool Acts => true;

        public override string Usable(string id) => PowerActionRules.OfKey(id) is null ? string.Empty : id;

        /// <summary>Nothing: it is no place.</summary>
        public override string Target(DeskThing thing) => string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(PowerActionRules.OfKey(thing.Id) is { } action ? PowerActionRules.Glyph(action) : Glyphs.Power);

        public override IReadOnlyList<string> Names(DeskThing thing, string name)
            => PowerActionRules.OfKey(thing.Id) is PowerAction.ScreenOff && name == PowerActionRules.Label(PowerAction.ScreenOff) && StringCatalog.Raw(Strings.Current, Str.WidgetsC_Power_Tile_ScreenOff) is { } brief ? [name, brief] : [name];

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.PowerActions(locale, pc.Hibernates);
    }

    /// <summary>[S-24074] The weather at a place. Add icon has one tile of it, which asks for the place once it is placed.</summary>
    private sealed class WeatherRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Weather;

        public override IconGroup Group => IconGroup.Weather;

        public override string Usable(string id) => id == DeskThings.Here ? id : DeskThings.PlaceOf(id) is { } place ? DeskThings.PlaceId(place.Latitude, place.Longitude) : string.Empty;

        public override string Unchosen(Locale locale) => Strings.Get(locale, Str.Desktop_Thing_Weather);

        /// <summary>The place's forecast; of the one where the device is, its live half knows where ([S-24100]).</summary>
        public override string Target(DeskThing thing)
            => DeskThings.PlaceOf(thing.Id) is { } place ? WeatherPages.Forecast(thing.Name, place.Latitude, place.Longitude, RegionFormat.Current.Temperature, Strings.Current)?.Value ?? string.Empty : string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Weather);

        public override CadenceUse? Cadence => new(HostCadences.Weather);

        public override WidgetFormats Formats => WidgetFormats.Temperature;

        public override void AddInterests(DeskThing thing, InterestsBuilder interests)
        {
            if (DeskThings.WeatherWant(DeskThings.At(thing, interests.Device), interests.Unit, UpdateCadence.Interval(interests.Refresh, HostCadences.Weather)) is { } want)
            {
                interests.Of<WeatherInterest>().Add(want);
            }
        }

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => [new() { Kind = Kind }];
    }

    /// <summary>[S-24075] A stock or a coin, which Add icon's tile asks for once it is placed.</summary>
    private sealed class StockRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Stock;

        public override IconGroup Group => IconGroup.Markets;

        public override string Usable(string id) => WebInput.IsPlausibleSymbol(id) ? id.Trim() : string.Empty;

        public override string? UsableWhich(DeskThing thing) => thing.Which == DeskThings.Coin ? DeskThings.Coin : null;

        public override string Unchosen(Locale locale) => Strings.Get(locale, Str.Desktop_Thing_Stock);

        public override string Target(DeskThing thing) => StockQuoteConfig.Page(thing.Id, DeskThings.MarketOf(thing))?.Value ?? string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Stocks);

        public override CadenceUse? Cadence => new(HostCadences.Markets);

        public override void AddInterests(DeskThing thing, InterestsBuilder interests)
        {
            if (DeskThings.QuoteWant(thing, UpdateCadence.Interval(interests.Refresh, HostCadences.Markets)) is { } want)
            {
                interests.Of<QuoteInterest>().Add(want);
            }
        }

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => [new() { Kind = Kind }];
    }

    /// <summary>[S-24075] An exchange rate: Add icon's is the region's currency in the usual other one, and its page has any two.</summary>
    private sealed class RateRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Rate;

        public override IconGroup Group => IconGroup.Markets;

        public override string Usable(string id) => DeskThings.PairOf(id) is { } pair ? DeskThings.PairId(pair.Base, pair.Quote) : string.Empty;

        public override string Unchosen(Locale locale) => Strings.Get(locale, Str.Desktop_Thing_Rate);

        /// <summary>The pair's course of the day; the figure on the icon is the ECB's of its last working day.</summary>
        public override string Target(DeskThing thing) => DeskThings.PairOf(thing.Id) is { } pair ? StockQuoteConfig.Page($"{pair.Base}{pair.Quote}=X", QuoteMarket.Listed)?.Value ?? string.Empty : string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.CurrencyExchange);

        public override void AddInterests(DeskThing thing, InterestsBuilder interests) => interests.Of<RatesInterest>().Add(new RatesInterest(OnlineCadence.Rates));

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc)
            => [DeskThings.Pair(RegionCurrency.Current, ExchangeRules.DefaultQuote(RegionCurrency.Current))];
    }

    /// <summary>[S-24079] Today and the next event. It opens them itself, by the account they are of.</summary>
    private sealed class CalendarRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Calendar;

        public override IconGroup Group => IconGroup.CalendarMail;

        public override string Usable(string id) => DeskThings.CalendarId;

        public override string? UsableWhich(DeskThing thing) => DeskThings.AccountOf(thing.Which);

        public override string Target(DeskThing thing) => string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Calendar);

        public override CadenceUse? Cadence => new(HostCadences.Accounts);

        public override WidgetFormats Formats => WidgetFormats.Clock;

        public override void AddInterests(DeskThing thing, InterestsBuilder interests)
            => interests.Of<CalendarInterest>().Add(new CalendarInterest(DeskThings.Accounts(thing), new Dictionary<string, List<string>>(), Birthdays: false));

        public override DeskThing? Only(Locale locale) => DeskThings.Calendar(locale);
    }

    /// <summary>[S-24086] The unread emails. It opens the mailbox itself, by the account it is of.</summary>
    private sealed class MailRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Mail;

        public override IconGroup Group => IconGroup.CalendarMail;

        public override string Usable(string id) => DeskThings.MailId;

        public override string? UsableWhich(DeskThing thing) => DeskThings.AccountOf(thing.Which);

        public override string Target(DeskThing thing) => string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Mail);

        public override CadenceUse? Cadence => new(HostCadences.Accounts);

        public override void AddInterests(DeskThing thing, InterestsBuilder interests)
            => interests.Of<MailInterest>().Add(new MailInterest(DeskThings.Accounts(thing), MailFolder.Inbox, MailLimits.PerFolder));

        public override DeskThing? Only(Locale locale) => DeskThings.Mail(locale);
    }

    /// <summary>[S-24161] A person. Add icon has one tile of them, which asks who once it is placed; opened, it writes to them or calls them itself.</summary>
    private sealed class ContactRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Contact;

        public override IconGroup Group => IconGroup.CalendarMail;

        public override string? UsableWhich(DeskThing thing) => DeskThings.AccountOf(thing.Which);

        public override string Unchosen(Locale locale) => Strings.Get(locale, Str.Desktop_Thing_Contact);

        public override string Target(DeskThing thing) => string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Contact);

        /// <summary>Their account's address book, as a contacts widget of it wants it. Without an account none: no account named means every one.</summary>
        public override void AddInterests(DeskThing thing, InterestsBuilder interests)
        {
            if (thing is { Chosen: true, Which: { } account })
            {
                interests.Of<ContactsInterest>().Add(new ContactsInterest([account]));
            }
        }

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => [new() { Kind = Kind }];
    }

    /// <summary>[S-24084] What is playing. It opens its player itself.</summary>
    private sealed class PlayingRulesOf : DeskThingRules
    {
        public override DeskThingKind Kind => DeskThingKind.Playing;

        public override IconGroup Group => IconGroup.Music;

        public override string Usable(string id) => DeskThings.PlayingId;

        public override string Target(DeskThing thing) => string.Empty;

        public override DeskThingPicture Remembered(DeskThing thing) => new(Glyphs.Music);

        public override DeskThing? Only(Locale locale) => DeskThings.Playing(locale);
    }

    /// <summary>A device: opened on Windows' page of them, by the maker's name shortened, by what it is drawn.</summary>
    private abstract class DeviceRulesOf : DeskThingRules
    {
        /// <summary>
        /// Makers a device's name may lose from its front where it does not fit ([S-21765]). Xbox is none: "Wireless C…" says less
        /// than "Xbox Wirel…".
        /// </summary>
        private static readonly string[] Makers = ["Surface", "Microsoft", "Logitech", "Sony", "Bose", "Apple", "Samsung", "Google", "Jabra", "Razer", "Corsair", "SteelSeries", "Sennheiser", "Lenovo", "Dell", "HP", "JBL", "Beats"];

        public override IconGroup Group => IconGroup.Devices;

        public override bool IsDevice => true;

        public override string Target(DeskThing thing) => DeskThings.DevicesPage;

        public override DeskThingPicture Remembered(DeskThing thing) => thing.Chosen ? DeskThings.PictureOf(thing, thing.Device) : new(Glyphs.Devices);

        public override IReadOnlyList<string> Names(DeskThing thing, string name)
        {
            var maker = Array.Find(Makers, m => name.Length > m.Length + 1 && name.StartsWith(m + " ", StringComparison.OrdinalIgnoreCase));
            return maker is null ? [name] : [name, name[(maker.Length + 1)..]];
        }
    }

    private sealed class BluetoothRulesOf : DeviceRulesOf
    {
        public override DeskThingKind Kind => DeskThingKind.Bluetooth;

        /// <summary>Every device, of either feed: a battery's device is among them.</summary>
        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.Devices(locale, pc.Bluetooth, pc.Batteries);
    }

    private sealed class BatteryRulesOf : DeviceRulesOf
    {
        public override DeskThingKind Kind => DeskThingKind.Battery;
    }

    /// <summary>A network: its name is the user's or the router's, so no part of it is a maker's.</summary>
    private abstract class NetworkRulesOf : DeskThingRules
    {
        public override bool HasMedium => true;
    }

    private sealed class WifiRulesOf : NetworkRulesOf
    {
        public override DeskThingKind Kind => DeskThingKind.Wifi;

        public override IconGroup Group => IconGroup.Wifi;

        public override string Target(DeskThing thing) => DeskThings.WifiPage;

        public override DeskThingPicture Remembered(DeskThing thing) => DeskThings.NetworkPicture(AdapterMedium.Wireless);

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.Networks(Kind, pc.Networks);
    }

    private sealed class AdapterRulesOf : NetworkRulesOf
    {
        public override DeskThingKind Kind => DeskThingKind.Adapter;

        public override IconGroup Group => IconGroup.Adapters;

        public override string Target(DeskThing thing) => DeskThings.NetworkPage;

        public override DeskThingPicture Remembered(DeskThing thing) => DeskThings.NetworkPicture(thing.Medium ?? AdapterMedium.Other);

        /// <summary>[S-24062] Its last minute goes on being kept while its view is not shown, as the adapters' list's.</summary>
        public override SystemInterests Wants(DeskThing thing, string systemRoot)
            => thing.Chosen ? SystemInterests.Chart(SystemSource.Network, thing.Id) : SystemInterests.None;

        public override IReadOnlyList<DeskThing> Offers(Locale locale, DeskThingPc pc) => DeskThings.Networks(Kind, pc.Networks);
    }
}
