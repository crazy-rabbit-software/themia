namespace Themia.Core.Model;

/// <summary>
/// [S-5525] What a view does with an item that is new on the desktop (owner, 2026-12-25: "you should be able to configure the
/// behaviour for new icons, if you want them autoplaced or not"): a view's own setting, in its card on the Views page. Which
/// icons stand on a view is its arrangement, never a setting (<see cref="Desktop.DesktopViews"/>).
/// </summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<NewDesktopIcons>))]
public enum NewDesktopIcons
{
    /// <summary>A new item is placed at the first free spot ([S-5526]). The default.</summary>
    Placed,

    /// <summary>A new item stays off the view, listed in the gallery's Not on view tab ([S-13700]), until it is placed there.</summary>
    Unplaced,
}
