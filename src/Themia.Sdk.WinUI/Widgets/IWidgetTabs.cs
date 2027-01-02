using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>[S-25050] A tab of a widget's title bar: what the host asks it by, its words, and whether it is the one shown.</summary>
public readonly record struct WidgetTab(string Id, string Title, bool Shown);

/// <summary>
/// [S-25050]..[S-25060] A widget that can stand in one frame with others of its kind, as tabs of one title bar (the fences). In edit mode and while
/// something is dragged the pointer is the host's: it asks here which tab is at a point of the view's and has what it is about to do shown.
/// </summary>
public interface IWidgetTabs
{
    /// <summary>The tab at <paramref name="at"/>; null beside them, and for one alone.</summary>
    WidgetTab? TabAt(Point at);

    /// <summary>Whether <paramref name="at"/> is on the title bar: where another is dropped to join.</summary>
    bool OnTitleBar(Point at);

    /// <summary>Where among the tabs what is let go at <paramref name="at"/> stands.</summary>
    int TabGap(Point at);

    /// <summary>[S-25052] Show <paramref name="names"/> as tabs about to join at <paramref name="gap"/>, the title bar lit; null: nothing joins.</summary>
    void PreviewJoin(string? names, int gap);

    /// <summary>[S-25054] Mark where the tab <paramref name="id"/> of its own, held, would stand; null gap: nowhere here. Returns the place it would have.</summary>
    int PreviewTab(string id, int? gap);

    /// <summary>[S-25058] Light the tab that takes what is held; null: none.</summary>
    void LightTab(string? id);

    /// <summary>[S-25060] The tab after the shown one, or before it, round the end; null for one alone.</summary>
    string? NextTab(bool back);
}
