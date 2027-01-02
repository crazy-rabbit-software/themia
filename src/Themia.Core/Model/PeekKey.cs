using System.Text.Json.Serialization;

namespace Themia.Core.Model;

/// <summary>[S-25086] The system-wide key that shows the desktop over the open windows; what each is pressed with is <see cref="Shell.PeekKeys"/>'s.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PeekKey>))]
public enum PeekKey
{
    WinCtrlW = 0,
    WinShiftW = 1,
    WinShiftD = 2,
    WinF9 = 3,
    CtrlAltD = 4,

    /// <summary>No key is taken from Windows; the desktop's menu still has the line.</summary>
    Off = 5,
}
