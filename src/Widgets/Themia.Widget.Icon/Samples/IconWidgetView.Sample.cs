using Themia.App.Widgets;
using Themia.Core.Widgets;

namespace Themia.Widget.Icon;

/// <summary>[S-11850] The gallery's picture of the Icon widget: the icon its config picked, the star with none. It reads nothing, so the card already shows it.</summary>
internal sealed partial class IconWidgetView : IWidgetSample
{
    public Task ShowSampleAsync() => Task.CompletedTask;
}
