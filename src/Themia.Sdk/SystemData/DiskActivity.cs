using Themia.Core.Widgets;

namespace Themia.App.Services;

/// <summary>[S-1162] One collection of the disk counters: rates per drive letter.</summary>
/// <param name="Rates">Read and write bytes per second, keyed by <c>\LogicalDisk</c> instance (<c>C:</c>).</param>
/// <param name="Operations">[S-24833] Read and write operations per second (IOPS), keyed alike; null: this machine does not count them.</param>
public readonly record struct DiskActivity(IReadOnlyDictionary<string, DiskRates> Rates, IReadOnlyDictionary<string, DiskRates>? Operations = null);
