using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>[S-20965] A widget that draws its readings over a span of time the user sets (<see cref="MeterTiming.SpanChoices"/>).</summary>
public interface ITimeSpan
{
    /// <summary>The span in seconds.</summary>
    int SpanSeconds { get; set; }
}

/// <summary>
/// [S-20965] What the system meters' configs share: the lists' title bar and the span their graph, peak and average are of. No style: the
/// card's size decides its form.
/// </summary>
public abstract class MeterConfig : WidgetConfig, IHeaded, ITimeSpan
{
    /// <summary>[S-20290] What its title bar remembers.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-20965] An hour, all the hub keeps.</summary>
    public int SpanSeconds { get; set; } = MeterTiming.MaxSpanSeconds;

    /// <summary>What this class holds, for a kind's <see cref="WidgetConfig.Clone"/>.</summary>
    protected T With<T>(T copy)
        where T : MeterConfig
    {
        ArgumentNullException.ThrowIfNull(copy);
        (copy.Head, copy.SpanSeconds) = (Head.Clone(), SpanSeconds);
        return copy;
    }

    public override IReadOnlyList<string> Repair()
    {
        List<string> said = [.. RollUps.Repair(this, Kind.ToString())];
        if (!MeterTiming.SpanChoices.Contains(SpanSeconds))
        {
            var nearest = MeterTiming.NearestSpan(SpanSeconds);
            said.Add($"{Kind}: a time span of {SpanSeconds} s is none offered; it is {nearest} s");
            SpanSeconds = nearest;
        }

        return said;
    }
}
