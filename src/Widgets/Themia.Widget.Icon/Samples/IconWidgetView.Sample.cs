using Themia.App.Widgets;
using Themia.Core.Widgets;

namespace Themia.Widget.Icon;

/// <summary>[S-11850] The gallery's picture of the Icon widget: the default icon, the star. It reads nothing.</summary>
internal sealed partial class IconWidgetView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        Show(new IconShown(IconWidgetModule.Default));
        return Task.CompletedTask;
    }
}
