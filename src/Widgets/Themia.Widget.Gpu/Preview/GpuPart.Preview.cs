using Themia.Core.Localization;
using Themia.App.Services;

namespace Themia.App.Widgets.Meters;

/// <summary>Debug renders only ([S-1917]): the reading <c>--state unavailable</c> shows.</summary>
internal abstract partial class GpuPart
{
    /// <summary>[S-1940] A PC with no adapter to read.</summary>
    public override MeterReading? AbsentReading => MeterReading.Missing(Str.Details_Gpu_NoAdapter.Text());
}
