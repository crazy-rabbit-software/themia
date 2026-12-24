using Themia.Core.Localization;

namespace Themia.Core.Widgets;

/// <summary>
/// The wording of the machine's processor figures: the process and thread totals (the process list's).
/// </summary>
public static class CpuRules
{
    /// <summary>A count with thousands grouped: "4,210".</summary>
    public static string Count(long value) => LocaleFormat.Integer(value);
}
