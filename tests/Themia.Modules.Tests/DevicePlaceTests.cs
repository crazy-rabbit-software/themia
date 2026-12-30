using System.Text.Json;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Storage;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-2850]..[S-2855] Use my location over the real place widgets: the menu's lines in each state,
/// what the sync is asked for, whether Windows is asked at all, and the switch in the state file.
/// </summary>
public sealed class DevicePlaceTests
{
    public static TheoryData<string> Places() => ["weatherNow", "weatherForecast", "airQuality", "rainNextHour", "sun", "moon"];

    private static readonly DeviceLocation Zurich = DeviceLocation.At(47.3769, 8.5417);

    private static WidgetInstance Widget(string kind, bool device)
    {
        var widget = WidgetInstance.Create(new WidgetId(kind), new FracRect(0, 0, 0.2, 0.2));
        ((IPlaced)widget.Config).UseDeviceLocation = device;
        return widget;
    }

    private static List<SettingsLine> Lines(WidgetInstance widget, DeviceLocation device, Action? settings = null)
    {
        var menu = new WidgetMenuLines(() => { }) { Device = device, OpenLocationSettings = settings };
        ModuleRegistry.Widgets.Single(m => m.Descriptor.Id == widget.Kind).MenuLines(menu, widget.Config);
        return menu.Lines;
    }

    private static AppState State(params WidgetInstance[] widgets)
    {
        var view = ViewState.Create("Places");
        view.AddRange(widgets);
        var state = new AppState();
        state.Views.Clear();
        state.Views.Add(view);
        return state;
    }

    [Fact]
    public void S24100_a_weather_icon_asks_for_the_devices_location_and_its_weather()
    {
        var icon = WidgetInstance.Create(new WidgetId("desktopItem"), new FracRect(0, 0, 0.1, 0.1));
        ((IDesktopItemConfig)icon.Config).Thing = DeskThings.WeatherHere(Locale.En);
        Assert.Equal([icon.Id], DeviceLocationInterest.Of(State(icon)));
        Assert.Equal(Zurich.Latitude, Assert.Single(SyncInterests.From(State(icon), Zurich).Weather).Latitude);
        Assert.Empty(SyncInterests.From(State(icon), DeviceLocation.Locating).Weather);

        ((IDesktopItemConfig)icon.Config).Thing = DeskThings.Weather("Bern", 46.95, 7.45);
        Assert.Empty(DeviceLocationInterest.Of(State(icon)));
    }

    /// <summary>[S-24809] Placed by the user, a weather widget starts where the PC is; one with a place of its own (the sky's Zurich) and a header stay.</summary>
    [Theory]
    [InlineData("weatherNow", true)]
    [InlineData("weatherForecast", true)]
    [InlineData("airQuality", true)]
    [InlineData("rainNextHour", true)]
    [InlineData("sun", false)]
    [InlineData("header", false)]
    public void S24809_a_new_weather_widget_starts_at_the_devices_place(string kind, bool here)
    {
        var plan = PlacementPayload.ForNew(new WidgetId(kind), 300, 200).Plan(0.5, 0.5, new ScreenMetrics(1920, 1080));
        Assert.Equal(here, ((IPlaced)Assert.Single(plan.Added).Config).UseDeviceLocation);
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void S2850_every_place_widget_offers_the_switch_before_its_location(string kind)
    {
        var lines = Lines(Widget(kind, device: false), DeviceLocation.Off);
        var use = lines.FindIndex(l => l.Text == Str.Shell_Place_UseDevice.Text());
        var search = lines.FindIndex(l => l.Text == Str.Shell_Place_Location.Text());

        Assert.True(use >= 0 && search == use + 1, "Use my location stands right before the Location search");
        Assert.False(lines[use].Checked);
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void S2850_while_on_the_search_is_not_there_and_a_click_turns_it_off(string kind)
    {
        var widget = Widget(kind, device: true);
        var lines = Lines(widget, Zurich);

        Assert.DoesNotContain(lines, l => l.Text == Str.Shell_Place_Location.Text());
        var use = Assert.Single(lines, l => l.Text == Str.Shell_Place_UseDevice.Text());
        Assert.True(use.Checked);
        Assert.DoesNotContain(lines, l => l.Note && Enum.GetValues<DeviceLocationState>().Any(s => l.Text == Themia.App.Shell.Config.DevicePlaceRows.Sentence(s)));

        use.Action!();
        Assert.False(((IPlaced)widget.Config).UseDeviceLocation);
    }

    [Theory]
    [InlineData(DeviceLocationState.Locating)]
    [InlineData(DeviceLocationState.Unavailable)]
    public void S2851_while_windows_gives_no_position_the_menu_says_why(DeviceLocationState state)
    {
        var lines = Lines(Widget("weatherNow", device: true), new DeviceLocation(state));

        Assert.Single(lines, l => l.Note && l.Text == Themia.App.Shell.Config.DevicePlaceRows.Sentence(state));
        Assert.DoesNotContain(lines, l => l.Text == Str.Shell_Place_DeviceSettings.Text());

        // [S-2856] A ring turns while it looks, and only then.
        Assert.Equal(state == DeviceLocationState.Locating, Assert.Single(lines.OfType<SettingsNote>(), l => l.Text == Themia.App.Shell.Config.DevicePlaceRows.Sentence(state)).Busy);
    }

    [Fact]
    public void S2851_turned_off_in_windows_the_menu_opens_its_settings()
    {
        var opened = 0;
        var lines = Lines(Widget("sun", device: true), DeviceLocation.Denied, () => opened++);

        Assert.Single(lines, l => l.Note && l.Text == Str.Shell_Place_DeviceDenied.Text());
        Assert.Single(lines, l => l.Text == Str.Shell_Place_DeviceSettings.Text()).Action!();
        Assert.Equal(1, opened);

        // Where the host has no settings page to open (a render), the line is greyed.
        Assert.True(Assert.Single(Lines(Widget("sun", device: true), DeviceLocation.Denied), l => l.Text == Str.Shell_Place_DeviceSettings.Text()).Disabled);
    }

    [Fact]
    public void S2853_the_sync_asks_for_the_weather_at_the_device_only_while_it_has_a_position()
    {
        var state = State(Widget("weatherNow", device: true), Widget("rainNextHour", device: true));

        Assert.Empty(SyncInterests.From(state, DeviceLocation.Locating).Weather);
        Assert.Empty(SyncInterests.From(state, DeviceLocation.Denied).Rain);

        var located = SyncInterests.From(state, Zurich);
        var weather = Assert.Single(located.Weather);
        Assert.Equal((47.38, 8.54), (weather.Latitude, weather.Longitude));
        Assert.Equal((47.38, 8.54), (Assert.Single(located.Rain).Latitude, Assert.Single(located.Rain).Longitude));
    }

    [Fact]
    public void S2851_windows_is_asked_only_while_a_widget_uses_its_location()
    {
        Assert.Empty(DeviceLocationInterest.Of(State(Widget("weatherNow", device: false), Widget("sun", device: false))));
        var moon = Widget("moon", device: true);
        Assert.Equal([moon.Id], DeviceLocationInterest.Of(State(Widget("weatherNow", device: false), moon)));
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void S2850_the_state_file_holds_the_switch_and_never_the_devices_coordinates(string kind)
    {
        var widget = Widget(kind, device: true);
        var json = JsonSerializer.Serialize(widget.Config, StateJson.WidgetConfig);

        Assert.Contains("\"useDeviceLocation\":true", json.Replace(" ", "", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.DoesNotContain("47.38", json, StringComparison.Ordinal);
        Assert.True(((IPlaced)JsonSerializer.Deserialize(json, StateJson.WidgetConfig)!).UseDeviceLocation);
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void S2850_with_the_switch_on_a_widget_without_a_place_is_set_up(string kind)
    {
        var widget = Widget(kind, device: true);
        var placed = (IPlaced)widget.Config;
        var use = placed.UseDeviceLocation;
        placed.ClearLocation();
        placed.UseDeviceLocation = use;

        Assert.False(WidgetSetup.Needed(widget.Config, FeatureSet.None));
    }
}
