using Themia.Core.Widgets;

namespace Themia.App.Widgets.Meters;

/// <summary>Debug renders only ([S-1917]): memory that agrees with a made-up share.</summary>
internal sealed partial class MemoryMeter
{
    private MemorySnapshot? _made;

    /// <summary>A PC of 32 GB with so much of it in use.</summary>
    public override void MakeUp(double share) => _made = new MemorySnapshot(32UL << 30, (ulong)((1 - share) * (32UL << 30)));

    partial void PreviewRead(ref MemorySnapshot? read) => read = _made ?? read;
}
