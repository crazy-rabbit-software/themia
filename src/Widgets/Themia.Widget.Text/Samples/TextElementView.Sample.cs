using Themia.App.Widgets;
using Themia.Core.Model;

namespace Themia.Widget.Text;

/// <summary>[S-11850] The gallery's card of own text: words where the person has typed none, held by this view alone.</summary>
internal sealed partial class TextElementView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        if (string.IsNullOrWhiteSpace(_config.Text))
        {
            ApplyConfig(new TextElementConfig { Text = TextStr.Text_Sample.Text() });
        }

        return Task.CompletedTask;
    }
}
