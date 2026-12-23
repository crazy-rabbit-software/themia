using System.Text.Json.Serialization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-14604] What a single-metric kind without a place remembers besides its source (a drive, an adapter, a host): nothing, but
/// for the three that have a style ([S-21970], <see cref="IMetricStyle"/>). A kind about a place (the weather's, the air's) has its place's config.
/// </summary>
public abstract class MetricConfig : WidgetConfig, IMetric
{
    /// <summary>Its kind (a protected member: never a stored field).</summary>
    protected abstract MetricKind Metric { get; }

    MetricKind IMetric.Kind => Metric;
}
