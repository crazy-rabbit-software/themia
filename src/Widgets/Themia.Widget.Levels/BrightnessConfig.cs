using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>[S-4440] The display brightness, one look at every size ([S-21010]).</summary>
public sealed class BrightnessConfig : WidgetConfig, IHeaded, ILightsAlone
{
    /// <summary>[S-22840] What its title bar remembers: shown, at the foot or hidden, as every widget's.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-4442] Every display at once (the default), or the one the widget is on.</summary>
    public BrightnessScreens Screens { get; set; } = BrightnessScreens.All;

    public override WidgetConfig Clone() => new BrightnessConfig { Head = Head.Clone(), Screens = Screens };

    /// <summary>An unknown number in a hand-edited file means the default.</summary>
    public override IReadOnlyList<string> Repair()
    {
        var notes = new List<string>();
        if (!Enum.IsDefined(Screens))
        {
            notes.Add($"brightness screens '{(int)Screens}' is unknown; setting every display");
            Screens = BrightnessScreens.All;
        }

        notes.AddRange(RollUps.Repair(this, "brightness"));
        return notes;
    }
}
