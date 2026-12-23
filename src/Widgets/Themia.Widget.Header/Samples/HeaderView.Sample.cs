using Themia.App.Widgets;

namespace Themia.Widget.Header;

/// <summary>
/// [S-11850] The add page's picture of the Header widget, in every build: a title ("My day") alone. A header that already has a title of its own (a ready-made
/// group's, [S-12485]) shows it: its words are the person's, not data a sample stands in for. Held by this view alone,
/// never written into a store.
/// </summary>
internal sealed partial class HeaderView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        if (string.IsNullOrWhiteSpace(_config.Text))
        {
            ApplyConfig(new HeaderConfig
            {
                Text = HeaderStr.Header_SampleTitle.Text(),
            });
        }

        return Task.CompletedTask;
    }
}
