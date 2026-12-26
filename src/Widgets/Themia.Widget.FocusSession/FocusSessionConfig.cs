using Themia.Sdk.Bases.Head;
using Themia.Core.Widgets;

namespace Themia.Core.Model;

/// <summary>[S-4420] A focus session: a length, and whether it holds Windows' do not disturb while it runs.</summary>
public sealed class FocusSessionConfig : WidgetConfig, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] When the session ends.</summary>
    WidgetFormats IShowsFormats.Formats => WidgetFormats.Clock;

    /// <summary>[S-20160] [S-20290] What its title bar remembers: where it stands, whether and how it rolls up, its name as the user typed it.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-4421] How long a session started here runs, in minutes (Windows' own default is 30).</summary>
    public int Minutes { get; set; } = FocusSessionRules.DefaultMinutes;

    /// <summary>[S-4423] Turn on Windows' do not disturb while the session runs, as Windows' Focus does.</summary>
    public bool DoNotDisturb { get; set; } = true;

    public override WidgetConfig Clone() => new FocusSessionConfig { Head = Head.Clone(), Minutes = Minutes, DoNotDisturb = DoNotDisturb };

    /// <summary>A hand-edited length outside the range is pulled back into it, and said so.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>(RollUps.Repair(this, "focusSession"));
        var clamped = FocusSessionRules.ClampMinutes(Minutes);
        if (clamped != Minutes)
        {
            repairs.Add($"focus session length {Minutes} min was outside {FocusSessionRules.MinMinutes}..{FocusSessionRules.MaxMinutes}; now {clamped}");
            Minutes = clamped;
        }

        return repairs;
    }
}
