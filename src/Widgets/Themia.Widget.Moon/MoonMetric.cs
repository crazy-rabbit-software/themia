using Themia.Core.Links;
using System.Text.Json.Serialization;
using Microsoft.UI.Xaml;
using Themia.App.Services;
using Themia.App.Shell.Config;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Moon;

/// <summary>
/// [S-14695] One kind of the moon times family: one of the moon's times where the observer is, a single metric
/// (<see cref="MetricModule"/>), at home in its family under Weather (<see cref="AddFolderId.MoonTimes"/>). SPEC.md beside this file.
/// </summary>
public abstract class MoonMetricModule(string key)
    : MetricModule(MoonKinds.Of(key), MoonTimesJsonContext.Default, AddFolderId.MoonTimes, MoonKinds.Rank(key), LinkUse.Of([LinkTopicId.HoveredPlace], [LinkTopicId.HoveredPlace, LinkTopicId.HoveredDate]))
{
    /// <summary>[S-11127] The sky's shared place ([S-3101]).</summary>
    protected override void SourceLines(WidgetMenuLines menu, WidgetConfig config)
        => menu.Lines.AddRange(SkyPlaceRows.Lines(menu, (MoonMetricConfig)config));

    public override FrameworkElement CreateView(IWidgetHost host) => new MoonMetricView(host, Enum.Parse<MoonTimeKind>(Kind.Key));
}

/// <summary>[S-14695] What one moon time card remembers: its place (the sky's, [S-3101]); its time is its kind's.</summary>
public abstract class MoonMetricConfig(string key) : SkyPlaceConfig, IMetric, IShowsFormats
{
    /// <summary>[S-24370] Its time.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    /// <summary>The time its kind shows.</summary>
    [JsonIgnore]
    public MoonTimeKind Time { get; } = Enum.Parse<MoonTimeKind>(key);

    MetricKind IMetric.Kind => MoonKinds.Of(Time.ToString());

    public override WidgetConfig Clone()
    {
        var copy = (MoonMetricConfig)MoonKinds.Of(Time.ToString()).Create();
        return CopyPlaceTo(copy);
    }
}

/// <summary>
/// [S-14695] [S-22450] One of the moon's times on the one card, from the SDK's astronomy (the moon reading's own): the
/// next moonrise or moonset ([S-3104]) or the date of the next full or new moon ([S-1491]), worked out again each minute on
/// this PC's clock. What it says is <see cref="MoonTimeRules"/>'s.
/// </summary>
internal sealed partial class MoonMetricView : MetricView
{
    private readonly MoonTimeKind _time;
    private MoonMetricConfig _config;
    private IDisposable? _subscription;
    private DateTimeOffset _now = DateTimeOffset.Now;

    public MoonMetricView(IWidgetHost host, MoonTimeKind time)
        : base(host, MoonKinds.Of(time.ToString()))
    {
        _time = time;
        _config = (MoonMetricConfig)MoonKinds.Of(time.ToString()).Create();
        Linked = new CardLinks(
            this,
            () => [LinkTie.It(LinkTopics.HoveredPlace, LinkKeys.Place(_config.EffectiveLatitude, _config.EffectiveLongitude)), LinkTie.With(LinkTopics.HoveredDate, LinkKeys.Day(_now))],
            LinkTopics.HoveredPlace, LinkTopics.HoveredDate);
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config)
    {
        _subscription?.Dispose();
        _subscription = ticker.Subscribe(_config.TickInterval, () =>
        {
            _now = DateTimeOffset.Now;
            Render();
        });
        OnApply(config);
    }

    protected override void OnApply(WidgetConfig config)
    {
        if (config is MoonMetricConfig own && own.Time == _time)
        {
            _config = own;
        }

        Render();
    }

    protected override void OnDetach()
    {
        _subscription?.Dispose();
        _subscription = null;
    }

    private void Render()
    {
        Present(MoonTimeRules.Card(_time, _now, _config.EffectiveLatitude, _config.EffectiveLongitude, TimeZoneInfo.Local) with { Where = _config.Place });
    }
}

/// <summary>[S-6903] The family's own JSON metadata, with the host's options (camelCase, indented, nulls left out).</summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MoonriseConfig))]
[JsonSerializable(typeof(MoonsetConfig))]
[JsonSerializable(typeof(NextFullMoonConfig))]
[JsonSerializable(typeof(NextNewMoonConfig))]
internal sealed partial class MoonTimesJsonContext : JsonSerializerContext;
