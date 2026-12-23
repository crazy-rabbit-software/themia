#if DEBUG
using Themia.App.Shell.Gallery;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>Debug renders only: the states a render cannot click its way into ([S-1917]).</summary>
public sealed partial class PowerButtonView : IWidgetPreviewState
{
    /// <summary>
    /// [S-15743] The states this action has: "armed" only for one that arms ([S-1913]), "unavailable" only for one a PC can
    /// lack (hibernate, [S-1914]); restart and the display are always there, and their "unavailable" drew the idle face.
    /// </summary>
    public IReadOnlyList<string> PreviewStates =>
    [
        "sample", "hover", "pressed",
        .. PowerActionRules.NeedsArming(_action) ? ["armed"] : Array.Empty<string>(),
        "running", "failed",
        .. PowerActionRules.Available(_action, canHibernate: false) ? Array.Empty<string>() : ["unavailable"],
    ];

    public async Task ShowPreviewStateAsync(string state)
    {
        var now = DateTimeOffset.UtcNow;

        // Every state over the sample's facts, the apps that are heard among them.
        await ShowSampleAsync().ConfigureAwait(true);
        switch (state)
        {
            case "sample":
                return;

            case "hover":
                _hover = true;
                break;

            case "pressed":
                _pressed = true;
                break;

            case "armed":
                // The inert backend: arming runs nothing, and an action that never arms does not show it.
                // Armed two seconds ago, so the render shows the line part run out (three fifths left).
                if (_button is { } button && PowerActionRules.NeedsArming(_action))
                {
                    await button.PressAsync(now - TimeSpan.FromSeconds(2)).ConfigureAwait(true);
                    ScheduleExpiry(button);
                }

                break;

            case "running":
                // On its way: the inert backend takes longer than a render does.
                _button = new PowerButton(_action, new PreviewBackend(canHibernate: true, PowerOutcome.Ok, TimeSpan.FromSeconds(30)));
                if (PowerActionRules.NeedsArming(_action))
                {
                    await _button.PressAsync(now).ConfigureAwait(true);
                }

                _ = _button.PressAsync(now + TimeSpan.FromSeconds(1));
                break;

            case "failed":
                // [S-15756] A failure this action can have: a suspend refused for sleep and hibernate, the privilege denied
                // by policy for the session's ends, access denied for the rest (restart's had read "Windows refused to sleep").
                _button = new PowerButton(_action, new PreviewBackend(canHibernate: true, _action switch
                {
                    PowerAction.Sleep or PowerAction.Hibernate => PowerActionRules.SuspendOutcome(false, hibernate: _action == PowerAction.Hibernate),
                    PowerAction.Shutdown or PowerAction.Restart or PowerAction.SignOut => new PowerOutcome(PowerFailure.NotAllowed, 0),
                    _ => PowerOutcome.Error(5),
                }));
                if (PowerActionRules.NeedsArming(_action))
                {
                    await _button.PressAsync(now).ConfigureAwait(true);
                }

                await _button.PressAsync(now + TimeSpan.FromSeconds(1)).ConfigureAwait(true);
                break;

            case "unavailable":
                _button = new PowerButton(_action, new PreviewBackend(canHibernate: false, PowerOutcome.Ok));
                break;

            default:
                return;
        }

        Paint();
    }

    /// <summary>A backend that answers what the preview asks for and touches nothing.</summary>
    private sealed class PreviewBackend(bool canHibernate, PowerOutcome outcome, TimeSpan takes = default) : IPowerBackend
    {
        public bool CanHibernate => canHibernate;

        public PowerOutcome Run(PowerAction action)
        {
            Thread.Sleep(takes);
            return outcome;
        }
    }
}
#endif
