using Themia.Core.Model;

namespace Themia.Core.Settings;

/// <summary>[S-24352] Which styles the Appearance page shows, and in which order: eight, the one that holds always among them, or all.</summary>
public static class StyleTiles
{
    /// <summary>How many stand there before all are asked for.</summary>
    public const int Few = 8;

    private static readonly DesignPresetId[] First =
    [
        DesignPresetId.Default, DesignPresetId.LiquidGlass, DesignPresetId.Graphite, DesignPresetId.Midnight,
        DesignPresetId.Paper, DesignPresetId.Bloom, DesignPresetId.Moss, DesignPresetId.Harbor,
    ];

    /// <summary>Every style: the eight that differ most first, then the rest in the presets' own order.</summary>
    public static IReadOnlyList<DesignPresetId> Order { get; } = [.. First, .. DesignPresets.All.Select(p => p.Id).Except(First)];

    /// <summary>The style an option of the page's choice is, by its key ("appearance/style/Paper"); null for one that is none.</summary>
    public static DesignPresetId? IdOf(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return Enum.TryParse<DesignPresetId>(key[(key.LastIndexOf('/') + 1)..], out var id) && Enum.IsDefined(id) ? id : null;
    }

    /// <summary>
    /// The places of <paramref name="count"/> tiles to show: all of them, or the first eight, where the one that holds
    /// (<paramref name="held"/>, its place; -1 for none) takes the eighth place if it stands further down.
    /// </summary>
    public static IReadOnlyList<int> Shown(int count, int held, bool all)
    {
        if (all || count <= Few)
        {
            return [.. Enumerable.Range(0, count)];
        }

        return held >= Few ? [.. Enumerable.Range(0, Few - 1), held] : [.. Enumerable.Range(0, Few)];
    }
}
