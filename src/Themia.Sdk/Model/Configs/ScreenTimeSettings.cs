using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>[S-3321] What a screen-time widget covers: one day, or a rolling window ending today.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ScreenTimePeriod>))]
public enum ScreenTimePeriod
{
    Day = 0,

    /// <summary>The last 7 days, never the calendar week.</summary>
    Week = 1,

    /// <summary>The last 30 days, never the calendar month.</summary>
    Month = 2,
}

/// <summary>[S-6074] The screen-time rows only some faces draw with.</summary>
public enum ScreenTimeSetting
{
    /// <summary>Each app's average per day: the list, over a week or a month.</summary>
    Average,
}
