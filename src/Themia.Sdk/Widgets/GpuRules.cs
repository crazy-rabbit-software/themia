using System.Globalization;

namespace Themia.Core.Widgets;

/// <summary>One adapter's load for one sample.</summary>
/// <param name="Name">What the driver calls the adapter.</param>
/// <param name="Utilization">0..100: the busiest engine.</param>
public sealed record GpuReading(string Name, double Utilization)
{
    /// <summary>
    /// False while the load is not yet a real figure: the counters are a rate and need a second
    /// reading. The driver's own figure is real at once.
    /// </summary>
    public bool HasLoad { get; init; } = true;

    /// <summary>[S-6322] The engine types' loads, for the Engines style; empty while there is no load yet.</summary>
    public IReadOnlyList<GpuEngineLoad> Engines { get; init; } = [];
}

/// <summary>[S-6322] The engine types the GPU's Engines style draws, in the order it draws them.</summary>
public enum GpuEngineKind
{
    ThreeD = 0,
    Copy = 1,
    VideoEncode = 2,
    VideoDecode = 3,
}

/// <summary>[S-6322] One engine type's load: its busiest engine, 0..100.</summary>
public readonly record struct GpuEngineLoad(GpuEngineKind Kind, double Percent);

/// <summary>
/// The decisions behind the GPU meter that do not need a GPU to test: how a performance-counter instance name maps onto an adapter, how one load figure is
/// made out of a few hundred engine counters.
/// </summary>
public static class GpuRules
{
    /// <summary>The token an adapter's counters are filed under: <c>luid_0x{high}_0x{low}</c>, lower case.</summary>
    public static string LuidKey(uint high, uint low)
        => string.Create(CultureInfo.InvariantCulture, $"luid_0x{high:x8}_0x{low:x8}");

    /// <summary>
    /// [S-434] The adapter a counter instance belongs to.
    /// <para>
    /// Engine instances read <c>pid_1234_luid_0x0_0xabcd_phys_0_eng_3_engtype_3D</c> and memory
    /// instances <c>luid_0x0_0xabcd_phys_0</c>. The original matched with "starts with the LUID",
    /// which is never true of the <c>pid_</c>-prefixed engine names, so load collapsed to zero the
    /// moment an adapter was chosen. The token is found wherever it sits instead.
    /// </para>
    /// </summary>
    /// <returns>The lower-case LUID token, or null when the name carries none.</returns>
    public static string? LuidOf(string instance)
        => Token(instance, "luid_", "_phys_") is { Length: > 0 } token ? token.ToString().ToLowerInvariant() : null;

    /// <summary>[S-434] [S-23905] Whether a counter instance is one of the adapter <paramref name="luid"/>'s: asked of a thousand names a second, so nothing is allocated for it.</summary>
    public static bool IsOf(string instance, string luid)
        => Token(instance, "luid_", "_phys_") is { Length: > 0 } token && token.Equals(luid, StringComparison.OrdinalIgnoreCase);

    /// <summary>The part of an instance name from <paramref name="start"/> to before <paramref name="end"/> (to its end without one); empty where it has none.</summary>
    private static ReadOnlySpan<char> Token(string instance, string start, string end)
    {
        var from = instance?.IndexOf(start, StringComparison.OrdinalIgnoreCase) ?? -1;
        if (from < 0)
        {
            return [];
        }

        var rest = instance.AsSpan(from);
        var to = rest.IndexOf(end, StringComparison.OrdinalIgnoreCase);
        return to < 0 ? rest : rest[..to];
    }

    /// <summary>
    /// The engine a counter instance measures, within its adapter — <c>phys_0_eng_3</c> — so the
    /// per-process instances of one engine can be added up. Null when the name has no engine part.
    /// </summary>
    public static string? EngineOf(string instance)
    {
        var token = EngineToken(instance);
        return token.Length > 0 ? token.ToString().ToLowerInvariant() : null;
    }

    private static ReadOnlySpan<char> EngineToken(string instance)
        => Token(instance, "phys_", "_engtype_") is { Length: > 0 } token && token.Contains("_eng_", StringComparison.OrdinalIgnoreCase) ? token : [];

    /// <summary>
    /// [S-434] One load figure for an adapter, from its engine counters.
    /// <para>
    /// The counters are per process <i>and</i> per engine, so each engine's share is the sum across
    /// processes, and the adapter's load is its busiest engine — the figure Task Manager shows. The
    /// original summed only the 3D engine, which reads near zero while the card decodes video or
    /// runs compute. Junk readings (negative, not finite) count as nothing; the result is 0..100.
    /// </para>
    /// </summary>
    public static double Utilization(IEnumerable<(string Instance, double Percent)> engines, string luid)
    {
        ArgumentNullException.ThrowIfNull(engines);

        var perEngine = new Dictionary<string, double>(StringComparer.Ordinal);

        foreach (var (instance, percent) in engines)
        {
            if (!double.IsFinite(percent) || percent <= 0)
            {
                continue;
            }

            if (!IsOf(instance, luid))
            {
                continue;
            }

            var engine = EngineOf(instance) ?? string.Empty;
            perEngine[engine] = perEngine.GetValueOrDefault(engine) + percent;
        }

        var busiest = 0.0;
        foreach (var value in perEngine.Values)
        {
            busiest = Math.Max(busiest, value);
        }

        return Math.Clamp(busiest, 0, 100);
    }

    /// <summary>
    /// [S-435] The load the meter reports: the driver's own figure when the driver gives one, the
    /// counters otherwise, clamped to 0..100.
    /// <para>
    /// On NVIDIA cards the driver's figure wins because the counters under-report a game running in
    /// borderless full-screen — a pegged card read as 4%. Elsewhere there is only the counter.
    /// </para>
    /// </summary>
    public static double ChooseUtilization(double? driver, double counters)
    {
        var value = driver is { } d && double.IsFinite(d) ? d : counters;
        return double.IsFinite(value) ? Math.Clamp(value, 0, 100) : 0;
    }

    /// <summary>
    /// [S-6322] Which of the engines the Engines style draws a counter instance measures, from its
    /// <c>_engtype_</c> part (<c>engtype_3D</c>, <c>engtype_VideoDecode</c>); null for every other
    /// type (compute, video processing, security, a vendor's own names), which no row shows.
    /// </summary>
    public static GpuEngineKind? EngineKindOf(string instance)
    {
        if (string.IsNullOrEmpty(instance))
        {
            return null;
        }

        var start = instance.IndexOf("_engtype_", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return null;
        }

        var type = instance.AsSpan(start + "_engtype_".Length);
        return Names(type, "3D") ? GpuEngineKind.ThreeD
            : Names(type, "Copy") ? GpuEngineKind.Copy
            : Names(type, "VideoEncode") ? GpuEngineKind.VideoEncode
            : Names(type, "VideoDecode") ? GpuEngineKind.VideoDecode
            : null;
    }

    /// <summary>Whether <paramref name="type"/> is <paramref name="name"/>, its case and its spaces ("Video Decode") aside.</summary>
    private static bool Names(ReadOnlySpan<char> type, string name)
    {
        var at = 0;
        foreach (var letter in type)
        {
            if (letter == ' ')
            {
                continue;
            }

            if (at == name.Length || char.ToUpperInvariant(letter) != char.ToUpperInvariant(name[at]))
            {
                return false;
            }

            at++;
        }

        return at == name.Length;
    }

    /// <summary>
    /// [S-6322] Each engine type's load on one adapter, in <see cref="GpuEngineKind"/> order, for
    /// the types the adapter has (an engine counted at 0 % is still there; one never listed is not
    /// drawn). A type's load is its busiest engine: per-engine sums across processes, then the
    /// maximum, as the adapter's own load is ([S-434]); 0..100.
    /// </summary>
    public static IReadOnlyList<GpuEngineLoad> EngineLoads(IEnumerable<(string Instance, double Percent)> engines, string luid)
    {
        ArgumentNullException.ThrowIfNull(engines);

        var perEngine = new Dictionary<string, (GpuEngineKind Kind, double Sum)>(StringComparer.OrdinalIgnoreCase);
        var byToken = perEngine.GetAlternateLookup<ReadOnlySpan<char>>();

        foreach (var (instance, percent) in engines)
        {
            if (!IsOf(instance, luid) || EngineKindOf(instance) is not { } kind)
            {
                continue;
            }

            var engine = EngineToken(instance) is { Length: > 0 } token ? token : kind.ToString();
            var add = double.IsFinite(percent) && percent > 0 ? percent : 0;
            byToken[engine] = (kind, (byToken.TryGetValue(engine, out var known) ? known.Sum : 0) + add);
        }

        var busiest = new SortedDictionary<GpuEngineKind, double>();

        foreach (var (kind, sum) in perEngine.Values)
        {
            busiest[kind] = Math.Max(busiest.GetValueOrDefault(kind), Math.Clamp(sum, 0, 100));
        }

        return [.. busiest.Select(pair => new GpuEngineLoad(pair.Key, pair.Value))];
    }

    /// <summary>
    /// [S-430] The adapter's name as a card title: the model, without the vendor and trademark noise
    /// the driver reports — "NVIDIA GeForce RTX 4060 Ti" is "RTX 4060 Ti", "Intel(R) UHD Graphics
    /// 770" is "UHD Graphics 770". A name that would be left empty is kept whole.
    /// </summary>
    public static string ShortName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "GPU";
        }

        var cleaned = name
            .Replace("(R)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("(TM)", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("®", string.Empty, StringComparison.Ordinal)
            .Replace("™", string.Empty, StringComparison.Ordinal);

        string[] noise = ["NVIDIA", "GeForce", "AMD", "Intel", "Microsoft"];
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(word => !noise.Contains(word, StringComparer.OrdinalIgnoreCase))
            .ToArray();

        return words.Length == 0 ? name.Trim() : string.Join(' ', words);
    }
}
