using Themia.App.Widgets;
using Themia.Sdk.Samples;

namespace Themia.Widget.MoonTimes;

/// <summary>[S-11850] A moon time's sample ([S-1917]): the sample day's place at its moment, as the moon reading's.</summary>
internal sealed partial class MoonMetricView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        var config = (MoonMetricConfig)_config.Clone();
        config.Latitude = SamplePlace.Latitude;
        config.Longitude = SamplePlace.Longitude;
        config.Place = SamplePlace.Name;

        // The sample's moment stands: the minute's tick would put this PC's clock in its place.
        OnDetach();
        _now = SampleDay.Now;
        _config = config;
        Render();
        return Task.CompletedTask;
    }
}
