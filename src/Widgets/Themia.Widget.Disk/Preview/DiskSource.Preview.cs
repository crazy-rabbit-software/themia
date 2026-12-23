using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Widgets;

namespace Themia.App.Widgets.Meters;

/// <summary>[S-1917] Debug renders: the drive the config names is gone.</summary>
internal sealed partial class DiskSource
{
    public override MeterReading? AbsentReading => MeterReading.Unavailable(Str.WidgetsB_Disk_Unavailable.Format(("drive", Letter ?? "E:")));
}
