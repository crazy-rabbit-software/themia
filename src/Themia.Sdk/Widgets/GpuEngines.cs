namespace Themia.Core.Widgets;

/// <summary>
/// [S-434] [S-6322] [S-24301] One reading of the GPU engine counters after another, added up per engine for every adapter at once.
/// <para>
/// The counters are per process <i>and</i> per engine, so an engine's load is the sum across processes, and there are a thousand
/// and more of them, the same names second after second. A name is taken apart once, when it first turns up, and from then on
/// stands for its engine: taken apart at every reading, for every adapter, the names cost more than the rest of the desktop.
/// </para>
/// Not thread-safe: the sampler reads it on its one flight.
/// </summary>
public sealed class GpuEngines
{
    /// <summary>One engine of one adapter, and what this reading adds up to for it.</summary>
    private sealed class Engine(string luid, GpuEngineKind? kind)
    {
        public string Luid { get; } = luid;

        public GpuEngineKind? Kind { get; } = kind;

        public double Sum { get; set; }

        /// <summary>Whether this reading listed it: an engine at 0 % is there, one no longer listed is not.</summary>
        public bool Listed { get; set; }
    }

    private readonly Dictionary<string, Engine> _engines = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The engine of every instance name read so far; null for a name of no adapter.</summary>
    private readonly Dictionary<string, Engine?> _names = new(StringComparer.Ordinal);

    /// <summary>[S-24693] The names of the last reading and their engines, in its order: the next lists the same ones in the same places.</summary>
    private readonly List<(string Name, Engine? Engine)> _last = [];

    /// <summary>How many instance names are known: for the bound's test.</summary>
    public int KnownNames => _names.Count;

    /// <summary>Take in one reading, in place of the last. A value that is negative or not a number counts as nothing.</summary>
    public void Read(IReadOnlyCollection<(string Instance, double Percent)> counters)
    {
        ArgumentNullException.ThrowIfNull(counters);

        if (_names.Count > Math.Max(256, counters.Count * 4))
        {
            // Mostly names of processes that ended.
            _names.Clear();
            _engines.Clear();
            _last.Clear();
        }

        foreach (var engine in _engines.Values)
        {
            engine.Sum = 0;
            engine.Listed = false;
        }

        var place = 0;
        foreach (var (instance, percent) in counters)
        {
            Engine? engine;
            if (place < _last.Count && ReferenceEquals(_last[place].Name, instance))
            {
                engine = _last[place].Engine;
            }
            else
            {
                if (!_names.TryGetValue(instance, out engine))
                {
                    _names[instance] = engine = EngineFor(instance);
                }

                if (place < _last.Count)
                {
                    _last[place] = (instance, engine);
                }
                else
                {
                    _last.Add((instance, engine));
                }
            }

            place++;

            if (engine is null)
            {
                continue;
            }

            engine.Listed = true;
            if (double.IsFinite(percent) && percent > 0)
            {
                engine.Sum += percent;
            }
        }
    }

    private Engine? EngineFor(string instance)
    {
        if (GpuRules.LuidOf(instance) is not { } luid)
        {
            return null;
        }

        var kind = GpuRules.EngineKindOf(instance);

        // A name that numbers no engine stands for the one of its type.
        var key = $"{luid} {GpuRules.EngineOf(instance) ?? kind?.ToString()}";
        if (!_engines.TryGetValue(key, out var engine))
        {
            _engines[key] = engine = new Engine(luid, kind);
        }

        return engine;
    }

    /// <summary>
    /// [S-434] One load figure for the adapter <paramref name="luid"/>: its busiest engine, the figure Task Manager shows; 0..100.
    /// The original summed only the 3D engine, which reads near zero while the card decodes video or runs compute.
    /// </summary>
    public double Utilization(string luid)
    {
        var busiest = 0.0;
        foreach (var engine in _engines.Values)
        {
            if (string.Equals(engine.Luid, luid, StringComparison.OrdinalIgnoreCase))
            {
                busiest = Math.Max(busiest, engine.Sum);
            }
        }

        return Math.Clamp(busiest, 0, 100);
    }

    /// <summary>
    /// [S-6322] Each engine type's load on the adapter <paramref name="luid"/>, in <see cref="GpuEngineKind"/> order, for the types
    /// this reading listed (one never listed is not drawn). A type's load is its busiest engine, as the adapter's own is; 0..100.
    /// </summary>
    public IReadOnlyList<GpuEngineLoad> Loads(string luid)
    {
        var busiest = new SortedDictionary<GpuEngineKind, double>();
        foreach (var engine in _engines.Values)
        {
            if (engine is { Listed: true, Kind: { } kind } && string.Equals(engine.Luid, luid, StringComparison.OrdinalIgnoreCase))
            {
                busiest[kind] = Math.Max(busiest.GetValueOrDefault(kind), Math.Clamp(engine.Sum, 0, 100));
            }
        }

        return [.. busiest.Select(pair => new GpuEngineLoad(pair.Key, pair.Value))];
    }
}
