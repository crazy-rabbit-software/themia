using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Text;

/// <summary>
/// [S-10101] Own text on the one text face (<see cref="TextView"/>): the person's words, one line cut at the card's edge;
/// with none yet, its name, unavailable, and why in the face's compact line ([S-16431]) until some are typed.
/// </summary>
internal sealed partial class TextElementView : TextView
{
    public TextElementView(IWidgetHost host)
        : base(host, ElementKinds.Text)
    {
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config) => OnApply(config);

    protected override void OnApply(WidgetConfig config) => Present(ElementKinds.Shown(config));

    protected override void OnDetach()
    {
    }
}
