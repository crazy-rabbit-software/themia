using Themia.App.Shell.Gallery;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-2050]): <c>sample</c> is the clock's sample (<see cref="ShowSampleAsync"/>); [S-12833] <c>world</c>
/// the sample as a world clock (Tokyo, how far ahead it is, seconds) and <c>world12</c> that in 12-hour time; [S-21474] <c>tomorrow</c>
/// a world clock whose date is the next day's (Kiritimati, on the other side of the date line); <c>seconds</c> the sample with its seconds, <c>h12</c> and
/// <c>h24</c> it on the 12- and the 24-hour clock, <c>quarter</c> at a quarter to eleven; [S-14319] <c>at0111</c> and <c>at1008</c> the sample at 1:11:11 and at 10:08:08, <c>noon</c> at 12:00, <c>late</c> at
/// 23:59:59 on the 24-hour clock with its seconds, to see the face hold its size and place whatever time it shows (compare their layouts with the sample's); [S-15802] <c>noZone</c> a world clock whose
/// zone this Windows does not resolve: its face tells local time and the city's line says why (WR-10); [S-25141] <c>named</c> the sample with a name
/// and <c>namedWorld</c> Tokyo's clock, how far ahead it is, under one.
/// </summary>
public sealed partial class ClockView : IWidgetPreviewState
{
    IReadOnlyList<string> IWidgetPreviewState.PreviewStates { get; } = ["sample", "world", "world12", "tomorrow", "seconds", "h12", "h24", "quarter", "at0111", "at1008", "noon", "late", "noZone", "named", "namedWorld"];

    /// <summary>
    /// [S-11603] A world state's own config (seconds, its city line): a render sizes the card by it, never at the default
    /// clock's.
    /// </summary>
    Themia.Core.Model.WidgetConfig? IWidgetPreviewState.DrawnConfig => _drawn;

    private ClockConfig? _drawn;

    Task IWidgetPreviewState.ShowPreviewStateAsync(string state)
    {
        if (!((IWidgetPreviewState)this).PreviewStates.Contains(state))
        {
            return Task.CompletedTask;
        }

        if (state is "world12" or "h12" or "h24" or "late")
        {
            RegionFormat.Apply(RegionFormat.Current with { Use24Hour = state is "h24" or "late" });
        }

        _config = (ClockConfig)_config.Clone();
        if (state is "world" or "world12" or "tomorrow" or "namedWorld")
        {
            _config.TimeZoneId = state == "tomorrow" ? "Pacific/Kiritimati" : "Asia/Tokyo";
            _config.OffsetMode = ClockOffsetMode.Local;
        }

        if (state is "world" or "world12" or "seconds" or "late")
        {
            _config.HiddenParts = [];
        }

        if (state is "named" or "namedWorld")
        {
            _config.Name = "Mum";
        }

        if (state == "noZone")
        {
            _config.TimeZoneId = "Etc/Nowhere";
        }

        _drawn = _config;
        TimeOnly? time = state switch
        {
            "at0111" => new(1, 11, 11),
            "at1008" => new(10, 8, 8),
            "noon" => new(12, 0, 0),
            "late" => new(23, 59, 59),
            "quarter" => new(10, 45, 0),
            _ => null,
        };
        if (time is not { } at)
        {
            return ShowSampleAsync();
        }

        _frozen = Themia.Sdk.Samples.SampleDay.At(Themia.Sdk.Samples.SampleDay.Today, at, _config.ResolveTimeZone());
        ApplyConfig(_config);
        return Task.CompletedTask;
    }
}
