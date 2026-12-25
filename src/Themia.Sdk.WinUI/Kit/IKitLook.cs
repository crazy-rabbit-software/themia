using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-7060] How a check list draws its items: one item as the family's Row block ([S-6711]). The list is the shell around
/// the rows and knows no look: it lays them, wraps each in the item that takes the pointer, the menu, the keys and the
/// focus ring, and says what is on screen. A list hands it the kit's <see cref="KitCheckLook"/>, or a look of its own for
/// rows that carry a part of theirs (a habit's days).
/// </summary>
public interface IKitLook
{
    /// <summary>One item's row, for its place in <paramref name="draw"/>.</summary>
    RowBlock Draw(KitItem item, KitDraw draw);

    /// <summary>[S-597] An item's check flipped on screen before its write (the check look's optimistic tick).</summary>
    void Toggled(FrameworkElement check, KitItem item, bool done)
    {
    }
}

/// <summary>[S-7060] What a look is handed to draw a row with: the spec and the plan of the draw, the row's place, and the check the list toggles.</summary>
public sealed class KitDraw
{
    private readonly Action<FrameworkElement, int> _check;

    internal KitDraw(IWidgetHost host, KitSpec spec, KitPlan plan, Action<FrameworkElement, int> check)
    {
        Host = host;
        Spec = spec;
        Plan = plan;
        _check = check;
    }

    /// <summary>[S-17332] The list's host: what an item row's lead asks for its picture.</summary>
    public IWidgetHost Host { get; }

    public KitSpec Spec { get; }

    public KitPlan Plan { get; }

    /// <summary>The item's place in the list.</summary>
    public int Index { get; internal set; }

    /// <summary>The item's title, or the spec's "Untitled" for one that has none.</summary>
    public string Title(KitItem item) => item.Title.Length > 0 ? item.Title : Spec.Untitled();

    /// <summary>[S-597] <paramref name="check"/> is the row's check: a click on it toggles the item, and it says what that does.</summary>
    public void Check(FrameworkElement check) => _check(check, Index);

    /// <summary>A text's colour for a tone: Caution and Critical say a state; every other tone is the plain role.</summary>
    public static ColourRole Tone(KitTone tone, ColourRole plain) => tone switch
    {
        KitTone.Caution => ColourRole.Caution,
        KitTone.Critical => ColourRole.Critical,
        _ => plain,
    };
}
