using Themia.Sdk;

namespace Themia.Widget.Cpu;

/// <summary>
/// [S-17470] The removed CPU cores widget (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a placed
/// one becomes the CPU reading in its own box, alone, in the reading's first style (its bars, rings or graphs have no
/// reading style of that name).
/// </summary>
internal static class CpuMerges
{
    public static IReadOnlyList<MergeFrom> All { get; } = [new MergeFrom("cpuCores") { Fold = MergeFold.Alone, Sets = ("style", "number") }];
}
