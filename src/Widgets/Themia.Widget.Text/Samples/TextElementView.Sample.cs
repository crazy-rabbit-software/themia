using Themia.App.Widgets;
using Themia.Core.Model;

namespace Themia.Widget.Text;

/// <summary>[S-11850] The gallery's card of own text: a header and a body where the person has typed neither, held by this view alone.</summary>
internal sealed partial class TextElementView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        if (_config.Text.Length == 0 && _config.Title.Length == 0)
        {
            ApplyConfig(new TextElementConfig { Title = TextStr.Text_SampleHeader.Text(), Text = TextStr.Text_Sample.Text() });
        }

        return Task.CompletedTask;
    }
}
