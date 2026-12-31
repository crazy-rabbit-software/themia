using System.Text.Json.Serialization;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Readings;
using Themia.Widget.Ping;

namespace Themia.Core.Model;

/// <summary>[S-1170] Round-trip time to a host, its last hour and its facts, in the one design it has ([S-21400]).</summary>
public sealed class PingConfig : MeterConfig, IReadsSystem, IPingHost
{
    /// <summary>A public resolver: reachable without configuration, and not a service this app talks to.</summary>
    public const string DefaultHost = HostAddress.DefaultPingHost;

    /// <summary>Host or address to probe. Empty falls back to <see cref="DefaultHost"/>.</summary>
    public string Host { get; set; } = DefaultHost;

    /// <summary>The host actually probed. Never empty, so the widget always has something to show.</summary>
    [JsonIgnore]
    public string EffectiveHost => PingHosts.Effective(this);

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Readings { get; } = [new("ping", PingStr.Widget_Ping_Label.Local())];

    /// <inheritdoc />
    [JsonIgnore]
    public override IReadOnlyList<MeterMetric> Offered { get; } = MeterMetric.Of(PingKinds.All);

    /// <summary>[S-2513] Probes of its host and their history (the history atom's and the facts' too).</summary>
    public SystemInterests SystemWants(string systemRoot) => PingHosts.Wants(this);

    public override WidgetConfig Clone() => With(new PingConfig { Host = Host });

    /// <summary>A hand-edited null host is the default one. [S-1173] The header names the host; a name for it is the card's own title.</summary>
    public override IReadOnlyList<string> Repair()
    {
        Host ??= DefaultHost;
        return base.Repair();
    }
}
