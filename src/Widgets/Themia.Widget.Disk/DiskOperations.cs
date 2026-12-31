using Themia.App.Services;
using Themia.App.Services.SystemData;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Facts;

namespace Themia.Widget.Disk;

/// <summary>[S-24833] A drive's operations per second (IOPS) as facts: how many reads and writes it answers, whatever their size. Pure.</summary>
internal static class DiskOperations
{
    public const string Both = "iops", Reads = "readIops", Writes = "writeIops";

    /// <summary>The widest it is written: a fast drive answers some hundred thousands.</summary>
    private const long Widest = 888_888;

    /// <param name="root">The drive, where the card is about one.</param>
    /// <returns>Null: not read yet, or this machine does not count them.</returns>
    public static FactCard? Of(Locale locale, string key, DiskActivity? activity, DiskScope scope, string root)
    {
        if (activity?.Operations is not { } counted || DiskRules.RatesOf(scope, root, counted) is not { } now)
        {
            return null;
        }

        var (name, value) = key switch
        {
            Both => (DiskStr.Disk_Iops, now.Total),
            Reads => (DiskStr.Disk_Iops_Read, now.Read),
            Writes => (DiskStr.Disk_Iops_Write, now.Write),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "no count of a disk's operations"),
        };
        return new FactCard([name.Text(locale)], [FactFigure.Of(LocaleFormat.Integer(locale, (long)Math.Round(value))) with { Held = [FactFigure.Of(LocaleFormat.Integer(locale, Widest))] }]);
    }
}
