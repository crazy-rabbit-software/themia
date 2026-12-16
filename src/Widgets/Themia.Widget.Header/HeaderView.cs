using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Header;

/// <summary>
/// [S-9600] [S-9601] The Header widget's view: a face of the text base (<see cref="TextView"/>), which lays it out at the
/// widget's alignment and grows its one line as one until the width stops it ([S-14307]); this view maps its config to the
/// base's record (<see cref="HeaderText"/>). [S-12483] The same whether a card joins it or not.
/// </summary>
internal sealed partial class HeaderView : TextView
{
    private HeaderConfig _config = new();

    public HeaderView(IWidgetHost host)
        : base(host, HeaderText.Kind)
    {
    }

    protected override void OnAttach(Ticker ticker, WidgetConfig config) => OnApply(config);

    /// <summary>A config, or another language (the base asks again: the word for an untitled header is the new language's).</summary>
    protected override void OnApply(WidgetConfig config)
    {
        _config = config as HeaderConfig ?? new HeaderConfig();
        Shape(HeaderText.Face(_config));
        Present(HeaderText.Shown(_config, HeaderStr.Header_TitleDefault.Text()));
    }

    protected override void OnDetach()
    {
    }
}
