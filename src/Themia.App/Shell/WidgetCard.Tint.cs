using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services.Files;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.App.Shell;

/// <summary>[S-25016] The tone of the card's file icons: every slot of its view asks the card, which has them draw again when it is another.</summary>
internal sealed partial class WidgetCard
{
    /// <summary>The tone the view's slots were last told of.</summary>
    private IconTint? _tint;

    /// <summary>An icon's is its fence's, or the app's while it is free; any other card's its own, or the app's.</summary>
    private IconTint? TintNow() => Model.Config is IDesktopItemConfig
        ? HostDesktopItems.Instance.TintOf(Model.Id, _host.Design)
        : IconTint.Of(_host.Design.IconTint, Model.IconTint, DesignApplier.IsDark);

    /// <summary>Draw the icons in the tone they have now, where that is another. A comparison otherwise.</summary>
    internal void RetintIcons()
    {
        if (TintNow() is var now && now == _tint)
        {
            return;
        }

        _tint = now;
        if (_view is UIElement view)
        {
            Retint(view);
        }
    }

    private static void Retint(DependencyObject at)
    {
        (at as IconSlot)?.Retint();
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            Retint(VisualTreeHelper.GetChild(at, i));
        }
    }
}
