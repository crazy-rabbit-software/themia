using System.Text.Json.Serialization;

namespace Themia.Core.Model;

/// <summary>[S-24967] What a double-click on the empty desktop does.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DesktopDoubleClick>))]
public enum DesktopDoubleClick
{
    /// <summary>[S-24969] Everything on that display goes, and comes back with the next one.</summary>
    HideEverything = 0,

    /// <summary>[S-24803] The display's desktop icons and their fences go, or come back.</summary>
    HideIcons = 1,

    /// <summary>[S-24970] A program, a file or a folder of the user's choice opens.</summary>
    Open = 2,

    Nothing = 3,
}

/// <summary>[S-24971] How many clicks open an item on the desktop, in a fence and in a file list.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OpenItemsWith>))]
public enum OpenItemsWith
{
    /// <summary>What Windows is set to for folders, followed as it changes.</summary>
    Windows = 0,

    SingleClick = 1,

    DoubleClick = 2,
}
