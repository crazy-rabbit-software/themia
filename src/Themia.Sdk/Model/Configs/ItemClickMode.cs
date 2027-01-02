using System.Text.Json.Serialization;

namespace Themia.Core.Model;

/// <summary>
/// [S-24973] How a widget that lists items, or an own icon, opens one: as the whole desktop does ([S-24971]), or always with a
/// single click. Walking into a folder is a single click either way: it only changes the widget.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ItemClickMode>))]
public enum ItemClickMode
{
    /// <summary>As the desktop is set to. Stored as "Double", what it was called while a double-click was the only other way.</summary>
    [JsonStringEnumMemberName("Double")]
    Default = 0,

    Single = 1,
}

/// <summary>[S-24971] [S-24973] The one rule of which click opens.</summary>
public static class ItemClicks
{
    /// <summary>Whether this click opens: the second of a double-click (<paramref name="twice"/>) or a single one, on a desktop that opens with one click or not (<paramref name="oneClick"/>).</summary>
    public static bool Opens(this ItemClickMode mode, bool twice, bool oneClick)
        => twice != (mode == ItemClickMode.Single || oneClick);
}
