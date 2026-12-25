using Themia.Core.Localization;

namespace Themia.Core.Widgets;

/// <summary>[S-1389] What <c>SHQueryRecycleBin</c> said: how many items, and how many bytes. [S-21690] And how many Windows allows it.</summary>
/// <param name="Allowed">The bytes it may hold before Windows drops the oldest item; null: not known.</param>
public readonly record struct RecycleBinState(long Items, long Bytes, long? Allowed = null)
{
    /// <summary>[S-21690] How much of what it may hold it holds, 0 to 1; null where that is not known.</summary>
    public double? Share => Allowed is > 0 and { } allowed ? Math.Clamp((double)Bytes / allowed, 0, 1) : null;

    public bool IsEmpty => Items <= 0;

    /// <summary>
    /// [S-4863] Whether Empty is offered: only with something in the bin (an unknown answer is not
    /// "something"), and not while an empty is already out. The widget's button and a shortcut's
    /// menu both ask this.
    /// </summary>
    public static bool CanEmpty(RecycleBinState? state, bool emptying) => state is { IsEmpty: false } && !emptying;

    /// <summary>The Recycle Bin's shell target: what the widget opens, and the one shortcut target that shows the bin's state.</summary>
    public static readonly string Target = LaunchTargets.ShellTarget("RecycleBinFolder");

    /// <summary>[S-1389] The Recycle Bin's tooltip: "name — N items (size)", "name — empty", or the name when unknown.</summary>
    public static string Tooltip(string name, RecycleBinState? state) => Tooltip(Strings.Current, name, state);

    /// <inheritdoc cref="Tooltip(string, RecycleBinState?)"/>
    public static string Tooltip(Locale locale, string name, RecycleBinState? state)
    {
        if (state is not { } bin)
        {
            return name;
        }

        if (bin.IsEmpty)
        {
            return Strings.Format(locale, Str.WidgetsC_Shortcuts_Bin_Empty, ("name", name));
        }

        return Strings.Plural(locale, Str.WidgetsC_Shortcuts_Bin_Items, bin.Items,
            ("name", name), ("size", Formatting.Bytes(locale, bin.Bytes)));
    }
}

/// <summary>[S-21690] One drive's bin as Explorer's settings have it.</summary>
/// <param name="Megabytes">The most it may hold; null: the setting is missing.</param>
/// <param name="Off">Deleting on the drive skips the bin.</param>
/// <param name="Present">The drive is there now.</param>
public readonly record struct BinAllowance(int? Megabytes, bool Off, bool Present)
{
    /// <summary>What the bin may hold on all drives that are there and use it; null where one of them says none (the sum would be too small) or there is none.</summary>
    public static long? Sum(IEnumerable<BinAllowance> bins)
    {
        ArgumentNullException.ThrowIfNull(bins);
        long sum = 0;
        foreach (var bin in bins.Where(b => b is { Present: true, Off: false }))
        {
            if (bin.Megabytes is not > 0)
            {
                return null;
            }

            sum += (long)bin.Megabytes.Value << 20;
        }

        return sum > 0 ? sum : null;
    }
}
