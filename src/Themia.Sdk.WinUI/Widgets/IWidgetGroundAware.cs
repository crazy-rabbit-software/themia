using Themia.Core.Model;

namespace Themia.App.Widgets;

/// <summary>
/// [S-20056] A view that draws differently on its card and Transparent: a graph that keeps to the edges while the words over
/// it move out to them, a mark that stands in the padding. The card tells it before it is first laid and on every change; a
/// view whose padding is all round its content needs none of it (<see cref="IWidgetInset"/>).
/// </summary>
public interface IWidgetGroundAware
{
    void ApplyGround(WidgetGround ground);
}
