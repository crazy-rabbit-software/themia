using Themia.Core.Widgets;

namespace Themia.Widget.RecycleBin;

/// <summary>[S-21697] The bin of the sample day: 37 items, 1.2 GB of the 5 GB it may hold. Never this PC's.</summary>
internal static class BinSample
{
    public const long Allowed = 5L << 30;

    public static RecycleBinState State { get; } = new(37, 1_288_490_189, Allowed);
}
