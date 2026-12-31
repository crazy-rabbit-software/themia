using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Shell;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24591] [S-24592] A text selection's bar: one low row of the family's tool buttons beside what is selected (<see cref="SelectionBarPlace"/>),
/// in a window of its own, so neither the card nor the surface cuts it. Not a flyout: one of Windows' takes the focus from the text as it opens,
/// and a text without the focus shows no selection. The text's owner shows it, tells it when the selection changed and hides it.
/// </summary>
public sealed class SelectionBar
{
    private const string Scope = "selection-bar";

    private readonly StackPanel _row = new() { Orientation = Orientation.Horizontal };
    private readonly Border _frame;
    private readonly Popup _popup;

    /// <summary>Where the pointer let go: kept clear of until the bar goes.</summary>
    private Point? _pointer;

    public SelectionBar()
    {
        _frame = new Border { Child = _row, Padding = new Thickness(FamilySpace.S1) };
        ChromeFrame.Apply(_frame);
        _popup = new Popup { Child = _frame, ShouldConstrainToRootBounds = false, IsLightDismissEnabled = false };
    }

    public bool IsOpen => _popup.IsOpen;

    /// <summary>
    /// Show <paramref name="entries"/> (a divider between groups) beside <paramref name="selection"/>, a box of <paramref name="text"/>, or hide
    /// where no side of it has room. Shown already, the same bar moves and its lights change. <paramref name="pointer"/>: where it let go, for a new one.
    /// </summary>
    public void Show(FrameworkElement text, GraphBox selection, IReadOnlyList<ItemMenuEntry> entries, Point? pointer = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(entries);
        if (text.XamlRoot is not { } root)
        {
            Hide();
            return;
        }

        _pointer = pointer ?? (IsOpen ? _pointer : null);
        _popup.XamlRoot = root;
        // Themia's own theme, not the text's: its card may be of the other mode's colours ([S-24885]).
        _frame.RequestedTheme = ThemeBrush.Theme;
        _row.FlowDirection = UiLanguage.Flow;
        Fill(entries);
        _frame.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _frame.DesiredSize;

        var place = text.TransformToVisual(null);
        var box = place.TransformBounds(new Rect(selection.X, selection.Y, selection.Width, selection.Height));
        var at = _pointer is { } p ? place.TransformPoint(p) : (Point?)null;
        if (SelectionBarPlace.Of(new GraphBox(box.X, box.Y, box.Width, box.Height), size.Width, size.Height, SelectedText.Room(root, box), at is { } on ? (on.X, on.Y) : null) is not { } stands)
        {
            Hide();
            return;
        }

        (_popup.HorizontalOffset, _popup.VerticalOffset) = (Math.Round(stands.X), Math.Round(stands.Y));
        _popup.IsOpen = true;
    }

    public void Hide()
    {
        _popup.IsOpen = false;
        _pointer = null;
    }

    private void Fill(IReadOnlyList<ItemMenuEntry> entries)
    {
        _row.Children.Clear();
        foreach (var entry in entries)
        {
            _row.Children.Add(entry.IsSeparator ? Divider() : Button(entry));
        }
    }

    private static Border Button(ItemMenuEntry entry)
    {
        // The glyph alone, never Explorer's two-tone picture: lit, it stands on the accent.
        var button = ToolLine.Tool(ItemMenu.GlyphFor(entry), FamilyShape.LineButton, ItemMenu.Tip(entry), () => Run(entry.Action));
        ToolLine.SetOn(button, entry.Checked is true);
        if (entry.Checked is true)
        {
            AutomationProperties.SetItemStatus(button, Str.Toggle_On.Text());
        }

        return button;
    }

    private static Border Divider() => new()
    {
        Width = FamilyShape.Hairline,
        Margin = new Thickness(FamilySpace.S1),
        Background = Family.Brush(ColourRole.Track),
    };

    private static void Run(Action? action)
    {
        try
        {
            action?.Invoke();
        }
        catch (Exception ex)
        {
            // A tap's handler: nothing may escape it. The command is not named, it may carry the user's words.
            Log.Error(Scope, "a command of the selection's bar failed", ex);
        }
    }
}
