using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Facts;
using Themia.Sdk.WinUI;

namespace Themia.App.Widgets.Details;

/// <summary>[S-14604] What a system metric's part hands its reads to: the shared <see cref="SystemMetricView"/>.</summary>
public interface ISystemMetricHost
{
    /// <summary>[S-21971] What the card's box may show at most: a part holds the feeds of that and no other.</summary>
    FactReach Reach { get; }

    /// <summary>Put one read on the card. Called from the part's hub callbacks, on the UI thread.</summary>
    void Present(FactCard card);
}

/// <summary>
/// [S-14604] One system family's half of its single-metric widgets: which hub feeds (and series) the figures come from
/// and the record they make (<see cref="FactCard"/>). <see cref="SystemMetricView"/> owns the card. A part reads nothing itself: it watches
/// the hub's feeds in <see cref="Watch"/> and lets go of them in <see cref="Detach"/> ([S-1881]).
/// </summary>
public abstract class SystemMetricPart
{
    /// <summary>
    /// Take a config (already the kind's) and hold the feeds the card needs now, letting go of the others: on Attach, on every config change
    /// and in another language. A feed held already is kept; what the feeds hold is presented at once.
    /// </summary>
    public abstract void Watch(ISystemFeeds hub, WidgetConfig config, ISystemMetricHost host);

    /// <summary>Let go of every feed. Safe twice.</summary>
    public abstract void Detach();

    /// <summary>[S-24068] What a desktop icon of the kind's reading stands for; null: no icon has it.</summary>
    public virtual DeskThing? Icon => null;

    /// <summary>[S-2510] Read now: a Refresh line on the card menu where the part offers one.</summary>
    public virtual Action? Refresh => null;

#if DEBUG
    /// <summary>
    /// [S-14605] Debug renders: the kind's own states and the read each shows, in the order <c>--render states</c> lists them; a family writes
    /// them in its own <c>Preview/</c> file. "unavailable" is a thing not on this machine ([S-1942]).
    /// </summary>
    public virtual IReadOnlyList<PreviewRead> PreviewReads => [];
#endif
}

/// <summary>
/// [S-14604] The face of every system single-metric widget (the processor's, the graphics', the memory's, the network's,
/// the ping's, the battery's): the one card (<see cref="MetricView"/>) over the hub, through its family's part.
/// Nothing is watched until Attach, and everything is let go in Detach ([S-1881]).
/// </summary>
public sealed partial class SystemMetricView : MetricView, ISystemMetricHost
{
    private const string LogScope = "metrics";

    private readonly IWidgetHost _host;
    private readonly SystemMetricPart _part;
    private bool _attached;

    /// <param name="host">The card's host: its hub.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="part">The family's part for the kind.</param>
    public SystemMetricView(IWidgetHost host, MetricKind kind, SystemMetricPart part)
        : base(host, kind)
    {
        _host = host;
        _part = part ?? throw new ArgumentNullException(nameof(part));
    }

    /// <inheritdoc />
    public override IReadOnlyList<WidgetAction> ContextActions
        =>
        [
            .. _part.Refresh is { } refresh ? [new WidgetAction(Glyphs.Refresh, Str.Common_Refresh.Text(), refresh)] : Array.Empty<WidgetAction>(),
            .. _part.Icon is { } icon ? [DeskThingLines.Action(_host, icon)] : Array.Empty<WidgetAction>(),
        ];

    /// <inheritdoc />
    FactReach ISystemMetricHost.Reach => Reach;

    /// <inheritdoc />
    void ISystemMetricHost.Present(FactCard card)
    {
        if (_attached)
        {
            Present(card);
        }
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _attached = true;
        Watch(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        if (_attached)
        {
            Watch(config);
        }
    }

    protected override void OnDetach()
    {
        _attached = false;

        // [S-2513] The feeds stay in the hub while the state wants them.
        _part.Detach();
    }

    private void Watch(WidgetConfig config)
    {
        if (_host.System is not { } hub)
        {
            // Only before the host has started: there is nothing to read from yet.
            Log.Warn(LogScope, $"no system hub for {config.Kind}");
            Present(MetricRules.Unread(Kind, Str.WidgetsB_Meters_Unavailable.Text()));
            return;
        }

        _part.Watch(hub, config, this);
    }
}
