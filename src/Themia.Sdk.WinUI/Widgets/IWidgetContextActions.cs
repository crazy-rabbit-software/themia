using Themia.App.Shell;
using Themia.Core.Shell;

namespace Themia.App.Widgets;

/// <summary>One command a view adds to its card's right-click menu.</summary>
/// <param name="Glyph">Segoe Fluent Icons code point.</param>
/// <param name="Text">The menu text, which may name the current state ("Pause", "Resume").</param>
/// <param name="Invoke">Runs on the UI thread when the item is clicked.</param>
/// <param name="Section">[S-23691] Where the line stands among the widget's own: what opens, what acts, what takes something away.</param>
public readonly record struct WidgetAction(string Glyph, string Text, Action Invoke, MenuSection Section = MenuSection.Act)
{
    /// <summary>
    /// [S-23690] The bar command this is: a view's line with the refresh glyph is its Refresh (read its source again now,
    /// [S-15830]), with the rename glyph its Rename ("Rename", "Rename fence", [S-23420]), with the copy or the paste glyph its
    /// Copy ("Copy quote"; a line of the Copy section copies something beside it) or Paste; every other line is null, a line of the list. Read from the glyph, so no view marks it twice.
    /// </summary>
    public QuickCommand? Quick =>
        Glyph == Glyphs.Refresh ? QuickCommand.Refresh
        : Glyph == Glyphs.Rename ? QuickCommand.Rename
        : Glyph == Glyphs.Copy && Section != MenuSection.Copy ? QuickCommand.Copy
        : Glyph == Glyphs.Paste ? QuickCommand.Paste
        : null;

    /// <summary>[S-23824] A Refresh that breaks off what the widget plays (a camera's picture): run where it is asked for, never with the others'.</summary>
    public bool Alone { get; init; }
}

/// <summary>
/// A view with commands that belong on the widget itself rather than in its settings: pausing a
/// camera, clearing a history. A <i>state</i> the user flips while looking at the widget, not a
/// setting they configure once. [S-1746] Never anything that changes how the widget looks (its view,
/// layout, sort, sizes, what it shows): those are settings, and live on its page only; [S-23694] nor a
/// setting its page has already, nor what a click on the card does (but what it shows, where its title bar has no picker standing, [S-24562]).
/// <para>
/// Read each time the menu opens, so the text can follow the state. The card puts these at the top
/// of the menu's list outside edit mode, under the bar ([S-23692]), and owns everything else on it; the ones that are bar
/// commands (<see cref="WidgetAction.Quick"/>) stand in the bar.
/// </para>
/// </summary>
public interface IWidgetContextActions
{
    IReadOnlyList<WidgetAction> ContextActions { get; }
}
