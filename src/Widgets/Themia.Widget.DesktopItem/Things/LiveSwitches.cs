using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.WinUI;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-24069] [S-24070] A quick setting: the host's one source of it, the one its widget has. Opened alone it is switched. A picture of an icon
/// (Add icon's page) shows a usual PC's and asks Windows for nothing.
/// </summary>
internal sealed class LiveToggle(IWidgetHost host) : LiveThing(host)
{
    private IToggleSource? _source;

    private ToggleReading Reading => Host.IsPreview ? DeskThings.SampleToggle(Thing.Id) : _source?.Reading ?? ToggleReading.Pending;

    protected override void Begin(Ticker ticker)
    {
        if (!Host.IsPreview && QuickToggleRules.OfKey(Thing.Id) is { } toggle)
        {
            Hold(_source = Host.Toggles.Acquire(toggle, Changed));
        }
    }

    public override DeskThingFace Face(Locale locale) => DeskThings.Toggle(locale, Thing, Reading, _source?.Refused == true);

    public override (string Glyph, string Text)? Act
    {
        get
        {
            // What Windows announces nowhere (a dock, a policy) shows with the next menu.
            _source?.Refresh();
            return _source is not null && QuickToggleRules.OfKey(Thing.Id) is { } toggle && DeskThings.ToggleDoes(Strings.Current, Reading) is { } does ? (QuickToggleRules.Glyph(toggle), does) : null;
        }
    }

    public override IReadOnlyList<FileCommand> Commands => [FileCommand.OpenSettings];

    public override void Run(FileCommand command)
    {
        if (command != FileCommand.OpenSettings)
        {
            base.Run(command);
            return;
        }

        var outcome = Host.Launcher.Open(DeskThings.Target(Thing));
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn("desktop-icon", $"the page of a quick setting did not open ({outcome})");
        }
    }

    /// <summary>One opening, one switch; where Windows does not let it be switched, its page of Windows, which says why.</summary>
    public override bool Open()
    {
        if (_source is not { } source)
        {
            return true;
        }

        if (source.Reading.TakesClicks)
        {
            source.Press();
        }
        else
        {
            Run(FileCommand.OpenSettings);
        }

        return true;
    }
}

/// <summary>
/// [S-24071] A power action, by the button its widget has (<see cref="PowerButton"/>): a grave one arms at the first opening and runs at a
/// second within its time. The machine is reached only through the host's backend, which does nothing on a preview ([S-1251]).
/// </summary>
/// <param name="time">The clock of the arming; a test hands its own.</param>
internal sealed class LivePower(IWidgetHost host, TimeProvider? time = null) : LiveThing(host)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    private PowerButton? _button;

    /// <summary>[S-1913] Draws the icon disarmed as the time runs out; whether an opening runs it is the button's own to say.</summary>
    private HeldTimer? _expiry;

    protected override void Begin(Ticker ticker)
    {
        if (!Host.IsPreview && PowerActionRules.OfKey(Thing.Id) is { } action)
        {
            _button = new PowerButton(action, Host.Power);
        }
    }

    public override DeskThingFace Face(Locale locale)
        => _button is { } button ? DeskThings.Power(locale, Thing, PowerButtonFacts.Look(button, _time.GetUtcNow()), button.Outcome)
            : DeskThings.Power(locale, Thing, PowerLook.Rest, PowerOutcome.Ok);

    public override (string Glyph, string Text)? Act
    {
        get
        {
            _button?.Refresh();
            return _button is { Available: true, Running: false } button ? (PowerActionRules.Glyph(button.Action), PowerActionRules.Label(button.Action)) : null;
        }
    }

    public override bool Open()
    {
        _ = PressAsync();
        return true;
    }

    private async Task PressAsync()
    {
        if (_button is not { } button)
        {
            return;
        }

        try
        {
            button.Refresh();
            var pending = button.PressAsync(_time.GetUtcNow());

            // Decided at once, armed or on its way: drawn before the machine is waited for.
            WaitOut(button);
            Changed();
            if (await pending.ConfigureAwait(true) == PowerPress.Ran && button.Failure is { } failure)
            {
                Log.Warn("power", failure);
            }

            Changed();
        }
        catch (Exception ex)
        {
            // Nobody waits for it: said here or nowhere.
            Log.Error("power", $"{button.Action} could not be started from its icon", ex);
        }
    }

    private void WaitOut(PowerButton button)
    {
        var left = button.ArmLeft(_time.GetUtcNow());
        if (left <= TimeSpan.Zero)
        {
            _expiry?.Stop();
            return;
        }

        if (_expiry is null && Host.Dispatcher is { } thread)
        {
            _expiry = new HeldTimer(thread, Expired);
        }

        _expiry?.Start(left);
    }

    private void Expired()
    {
        // A timer may fire a hair early: still armed, it waits out the rest.
        if (_button is { } button && button.IsArmed(_time.GetUtcNow()))
        {
            WaitOut(button);
            return;
        }

        _button?.Disarm();
        Changed();
    }

    public override void Dispose()
    {
        _expiry?.Stop();
        _button?.Disarm();
        _button = null;
        base.Dispose();
    }
}
