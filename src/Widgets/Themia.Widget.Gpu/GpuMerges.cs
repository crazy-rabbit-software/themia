using Themia.Sdk;

namespace Themia.Widget.Gpu;

/// <summary>
/// [S-17471] The removed GPU engines widget (owner, 2026-12-08: "cpu cores view and gpu engines should also go away."): a placed
/// one becomes the GPU reading in its own box, alone, on the same adapter.
/// </summary>
internal static class GpuMerges
{
    public static IReadOnlyList<MergeFrom> All { get; } = [new MergeFrom("gpuEngines") { Fold = MergeFold.Alone }];
}
