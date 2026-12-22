namespace Themia.Core.Model;

/// <summary>
/// [S-20050] What a widget stands on (owner, 2026-12-22, WR-126: "add the possibility to select card or with the background as
/// style ... this setting should basically be added to all the widgets"): its card, or nothing. It is no setting of its own
/// beside the widget's fill: it is read from the fill and written to it (Core's <c>WidgetGrounds</c>).
/// </summary>
public enum WidgetGround
{
    /// <summary>On its card: a fill (the app-wide one or its own colour) or its background picture.</summary>
    Card = 0,

    /// <summary>On nothing: no fill, no border, no picture; [S-20055] and no inner padding.</summary>
    Transparent = 1,
}
