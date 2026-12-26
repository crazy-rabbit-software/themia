using System.Reflection;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;
using Xunit;

namespace Themia.Widget.DesktopItem.Tests;

/// <summary>[S-24073] What opening a quick setting's and a power action's icon does, over a made-up host: nothing real is switched or run.</summary>
public sealed class LiveSwitchTests
{
    [Fact]
    public void S24073_opening_a_setting_switches_it_once_and_a_blocked_one_opens_its_page()
    {
        var host = FakeHost.Create(out var fake);
        using var live = new LiveToggle(host);
        live.Of(DeskThings.Of(Locale.En, Themia.Core.Model.QuickToggle.NightLight));
        live.Watch(null!, () => { });

        fake.Source.Reading = ToggleReading.Of(false);
        Assert.Equal("Turn on", live.Act?.Text);
        Assert.True(live.Open());
        Assert.Equal(1, fake.Source.Presses);
        Assert.Empty(fake.Opened);

        fake.Source.Reading = ToggleReading.Blocked(ToggleBlock.NoSwitch);
        Assert.Null(live.Act);
        Assert.True(live.Open());
        Assert.Equal(1, fake.Source.Presses);
        Assert.Equal(["ms-settings:nightlight"], fake.Opened);
    }

    [Theory]
    [InlineData(PowerAction.Shutdown)]
    [InlineData(PowerAction.Restart)]
    [InlineData(PowerAction.SignOut)]
    [InlineData(PowerAction.Hibernate)]
    public async Task S24073_a_grave_action_runs_at_a_second_opening_within_its_time_only(PowerAction action)
    {
        var host = FakeHost.Create(out var fake);
        var clock = new Clock();
        using var live = new LivePower(host, clock);
        live.Of(DeskThings.Of(Locale.En, action));
        live.Watch(null!, () => { });

        Assert.True(live.Open());
        Assert.Empty(fake.Ran);
        Assert.True(live.Face(Locale.En).Alarm);
        Assert.StartsWith("Again to ", live.Face(Locale.En).Fact, StringComparison.Ordinal);

        // The tail of the first double-click, then one that comes too late.
        clock.Pass(TimeSpan.FromMilliseconds(200));
        live.Open();
        clock.Pass(PowerButton.ArmWindow);
        live.Open();
        Assert.Empty(fake.Ran);

        clock.Pass(TimeSpan.FromSeconds(1));
        live.Open();
        await fake.HasRun.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal([action], fake.Ran);
    }

    [Fact]
    public void S24073_an_icon_on_add_icons_page_asks_windows_for_nothing_and_does_nothing()
    {
        var host = FakeHost.Create(out var fake);
        fake.IsPreview = true;
        using var toggle = new LiveToggle(host);
        toggle.Of(DeskThings.Of(Locale.En, Themia.Core.Model.QuickToggle.Wifi));
        toggle.Watch(null!, () => { });
        using var power = new LivePower(host);
        power.Of(DeskThings.Of(Locale.En, PowerAction.Lock));
        power.Watch(null!, () => { });

        Assert.True(toggle.Open());
        Assert.True(power.Open());
        Assert.Equal((0, 0), (fake.Acquired, fake.Source.Presses));
        Assert.Empty(fake.Ran);
        Assert.Empty(fake.Opened);
        Assert.Equal(DeskThingState.Here, toggle.Face(Locale.En).State);
    }

    [Fact]
    public void S24103_opened_the_weather_where_the_device_is_opens_its_forecast_or_what_helps()
    {
        var host = FakeHost.Create(out var fake);
        using var here = new LiveWeather(host);
        here.Of(DeskThings.WeatherHere(Locale.En));

        fake.Now = DeviceLocation.At(47.3769, 8.5417);
        Assert.True(here.Open());
        Assert.Equal(DeskThings.Target(DeskThings.At(here.Thing, fake.Now)), Assert.Single(fake.Opened));
        Assert.NotEqual(string.Empty, fake.Opened[0]);

        fake.Now = DeviceLocation.Denied;
        Assert.True(here.Open());
        fake.Now = DeviceLocation.Unavailable;
        Assert.True(here.Open());
        Assert.Equal((1, 1), (fake.SettingsOpened, fake.Looked));
        Assert.Single(fake.Opened);

        // A place that was chosen opens as any icon's target does.
        here.Of(DeskThings.Weather("Bern", 46.95, 7.45));
        Assert.False(here.Open());
    }

    private sealed class Clock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);

        public void Pass(TimeSpan time) => _now += time;

        public override DateTimeOffset GetUtcNow() => _now;
    }

    internal sealed class FakeToggle : IToggleSource
    {
        public ToggleReading Reading { get; set; } = ToggleReading.Of(true);

        public bool Refused => false;

        public int Presses { get; private set; }

        public void Press() => Presses++;

        public void Refresh()
        {
            // ignore: a made-up setting reads the same.
        }

        public void Dispose()
        {
            // ignore: nothing is held.
        }
    }
}

/// <summary>A made-up host: only what a switch or a power action asks for; anything else fails the test.</summary>
public class FakeHost : DispatchProxy, IQuickToggles, IPowerBackend, IDevicePlace
{
    public DeviceLocation Now { get; set; }

    internal int Looked { get; private set; }

    internal int SettingsOpened { get; private set; }

    public event Action? Changed
    {
        add
        {
            // ignore: a made-up place does not move by itself.
        }

        remove
        {
            // ignore: nothing is held.
        }
    }

    public void LookAgain() => Looked++;

    public void OpenSettings() => SettingsOpened++;

    internal LiveSwitchTests.FakeToggle Source { get; } = new();

    internal int Acquired { get; private set; }

    internal bool IsPreview { get; set; }

    internal List<PowerAction> Ran { get; } = [];

    internal TaskCompletionSource HasRun { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal List<string?> Opened { get; } = [];

    bool IPowerBackend.CanHibernate => true;

    internal static IWidgetHost Create(out FakeHost fake)
    {
        var host = Create<IWidgetHost, FakeHost>();
        fake = (FakeHost)(object)host;
        return host;
    }

    IToggleSource IQuickToggles.Acquire(Themia.Core.Model.QuickToggle toggle, Action changed)
    {
        Acquired++;
        return Source;
    }

    PowerOutcome IPowerBackend.Run(PowerAction action)
    {
        Ran.Add(action);
        HasRun.SetResult();
        return PowerOutcome.Ok;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
    {
        "get_IsPreview" => IsPreview,
        "get_Toggles" => this,
        "get_Power" => this,
        "get_Place" => this,
        "get_Dispatcher" => null,
        "get_Launcher" => Launcher.Create(Opened),
        _ => throw new NotSupportedException($"the icon asked the host for {targetMethod?.Name}"),
    };

    /// <summary>Writes down what it is asked to open.</summary>
    public class Launcher : DispatchProxy
    {
        private List<string?> _opened = [];

        internal static IShellLauncher Create(List<string?> opened)
        {
            var launcher = Create<IShellLauncher, Launcher>();
            ((Launcher)(object)launcher)._opened = opened;
            return launcher;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name != nameof(IShellLauncher.Open))
            {
                throw new NotSupportedException($"the icon asked the launcher for {targetMethod?.Name}");
            }

            _opened.Add((string?)args![0]);
            return LaunchOutcome.Opened;
        }
    }
}
