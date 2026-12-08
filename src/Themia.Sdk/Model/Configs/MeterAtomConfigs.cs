using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Core.Model;

/// <summary>[S-1121] A config whose face draws a history and says how much of it the chart spans.</summary>
public interface ISpansHistory
{
    /// <summary>How much history the chart spans, in seconds: one of <see cref="MeterTiming.SpanChoices"/>.</summary>
    int GraphSpanSeconds { get; set; }
}

/// <summary>
/// [S-11001] What every reading atom of a system subject shares (CPU, memory, GPU, disk, network, ping,
/// battery): the reading alone in one of its drawings. It draws no history (that is the history atom's,
/// [S-11002]), so it has no span. It reads on the hub's one cadence ([S-2503]).
/// </summary>
public abstract class ReadingConfig : WidgetConfig, IDrawsItems
{
    /// <summary>[S-6573] Whether the current drawing paints items (a gauge's or a ring's track, a bar row): every style but the first, the number, by default.</summary>
    bool IDrawsItems.DrawsItems => StyleDrawsItems;

    /// <summary>[S-6574] Every item a reading paints is a track: no item text reaches one.</summary>
    bool IDrawsItems.DrawsItemText => false;

    [System.Text.Json.Serialization.JsonIgnore]
    protected virtual bool StyleDrawsItems => WidgetStyles.Current(this) is not (null or 0);

    public override IReadOnlyList<string> Repair() => [];
}
