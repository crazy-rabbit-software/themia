using Themia.Sdk;
using Themia.Sdk.Bases.Head;

namespace Themia.Core.Model;

/// <summary>[S-25028] Which widgets have a title bar whose title can be given a font and a colour, and buttons that can wait for the pointer.</summary>
public static class TitleLook
{
    /// <summary>The widget can have a title bar, whether it stands now or not.</summary>
    public static bool Has(WidgetInstance widget) => widget?.Config is IHeaded;

    /// <summary>It stands now.</summary>
    public static bool Shows(WidgetInstance widget) => widget?.Config is IHeaded { Head.Place: not HeadPlace.Hidden };

    /// <summary>It has buttons: the kind's own (<see cref="WidgetTraits.TitleButtons"/>), or the chevron of one that rolls up.</summary>
    public static bool HasButtons(WidgetInstance widget)
        => widget?.Config is IHeaded headed && (ModuleCatalog.Of(widget.Kind).Traits.HasFlag(WidgetTraits.TitleButtons) || RollUps.Rolls(headed.Head));
}
