using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-12481] [S-7064] The state of every widget that shows a source's data, in the widget's own content (no
/// card has a header to carry it, [S-12480]): the problem glyph and the busy ring, standing over the
/// content's top end corner at the inset, taking no room of the content's. The problem glyph is the one
/// stale rule ([S-7042]): it shows only while a copy is on screen that the last attempt of some source
/// could not improve on, its tooltip one line per source and problem ("Work: No network · updated
/// 10:42"); a click on it opens settings › Accounts when the problem is one only the user can mend there. The
/// age is never drawn here: it is on the Refresh line. The ring shows only while a fetch for one of the
/// widget's own sources is out ([S-2661]). With neither it is collapsed.
/// <para>
/// A view adds it as its last child (<see cref="Place"/>): over every row and column of its grid, so it
/// stands over whatever is at the top end and never moves what the view lays out.
/// </para>
/// </summary>
public sealed partial class KitStatus : StackPanel
{
    private readonly IWidgetHost _host;
    private readonly FontIcon _problem;
    private readonly ProgressRing _ring;

    private bool _offersAccounts;

    public KitStatus(IWidgetHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
        Orientation = Orientation.Horizontal;
        Spacing = LineRules.PartGap;
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Margin = new Thickness(0, FamilySpace.S1, FamilySpace.Inset, 0);
        RenderTransform = _stands;
        Canvas.SetZIndex(this, 1);
        Grid.SetRowSpan(this, Span);
        Grid.SetColumnSpan(this, Span);

        _problem = ToolLine.Problem(string.Empty);
        _problem.Tapped += OnProblemTapped;
        _ring = ToolLine.Busy();
        _ring.IsActive = false;
        Children.Add(_problem);
        Children.Add(_ring);
        Show([], busy: false);
    }

    /// <summary>Over every row and column a view's grid has.</summary>
    private const int Span = 64;

    /// <summary>
    /// Put the status over <paramref name="view"/>'s content: its last child, across its whole grid. [S-6754] A view that
    /// owns the card's top edge (a graph's plot) has no inset from the card over it: the status keeps it itself.
    /// </summary>
    public void Place(Panel view)
    {
        ArgumentNullException.ThrowIfNull(view);
        if (Parent is null)
        {
            _placedTop = (view is IWidgetTopEdge { OwnsTopEdge: true } ? FamilySpace.Inset : 0) + FamilySpace.S1;
            _top = _placedTop;
            Margin = Margin with { Top = _placedTop };
            view.Children.Add(this);
            LeaveRoom();
        }
    }

    private double _placedTop = FamilySpace.S1;

    /// <summary>
    /// [S-12813] Where the status stands: <paramref name="top"/> under the view's top and <paramref name="end"/> in from the
    /// card's end edge (a face that stands on the card's edges with a head band of its own, the month's weekday line, holds
    /// the glyph in that band at its end, as its cells hold their words, beside its words and over nothing of its cells),
    /// or, null, where <see cref="Place"/> put it (the inset in from the end).
    /// </summary>
    public void StandAt(double? top, double? end = null)
    {
        _top = top ?? _placedTop;
        _end = end ?? FamilySpace.Inset;
        Margin = Margin with { Top = _before is null ? _top : -FamilySpace.Inset, Right = _before is null ? _end : 0 };
    }

    /// <summary>[S-22620] How far from its own place it stands, before the end it stands before.</summary>
    private readonly Microsoft.UI.Xaml.Media.TranslateTransform _stands = new();

    private double _top = FamilySpace.S1;
    private double _end = FamilySpace.Inset;

    /// <summary>
    /// [S-12813] [S-12834] The part under the corner whose end (a value, a time) the mark stands before, centred on it; null: where
    /// <see cref="StandAt"/> puts it. The room is the texts' (<see cref="IStatusRoom"/>), so the end stays where every item's
    /// is in every state (WR-21) and the mark keeps its own room, over nothing (WR-20).
    /// </summary>
    private FrameworkElement? _before;
    private double _least = FamilySpace.Inset;

    /// <summary>[S-12834] <paramref name="part"/>'s top end part has <paramref name="end"/> (null: none): the status over it stands before it.</summary>
    /// <param name="least">What it keeps to the view's end.</param>
    public static void Before(FrameworkElement part, FrameworkElement? end, double least = FamilySpace.Inset)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Over(part) is { } status)
        {
            status._least = least;
            status.StandBefore(end);
        }
    }

    /// <summary>[S-20612] [S-20792] Whether the card of <paramref name="part"/> has room for the status over it: it is not drawn over what a small card
    /// reads (the card's menu still says why).</summary>
    public static void Holds(FrameworkElement part, bool holds)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (Over(part) is { } status)
        {
            status.Opacity = holds ? 1 : 0;
            status.IsHitTestVisible = holds;
        }
    }

    private void StandBefore(FrameworkElement? end)
    {
        if (ReferenceEquals(_before, end))
        {
            return;
        }

        if (_before is null)
        {
            LayoutUpdated += OnLayoutUpdated;
        }

        _before = end;
        if (end is null)
        {
            LayoutUpdated -= OnLayoutUpdated;
            (_stands.X, _stands.Y) = (0, 0);
            Margin = Margin with { Top = _top, Bottom = 0, Right = _end };
        }
        else
        {
            // It has the card's whole height and width: a view of one line, or one as narrow as the mark, its insets out of it, would cut it.
            Margin = Margin with { Top = -FamilySpace.Inset, Bottom = -FamilySpace.Inset, Right = 0 };
            InvalidateArrange();
        }
    }

    /// <summary>After a pass: stand before the end where it was laid (its box in the view's own coordinates).</summary>
    private void OnLayoutUpdated(object? sender, object args)
    {
        if (_before is not { } end || Parent is not FrameworkElement view || end.XamlRoot is null || XamlRoot is null
            || end.ActualWidth <= 0 || Visibility != Visibility.Visible)
        {
            return;
        }

        var box = end.TransformToVisual(view).TransformBounds(new Windows.Foundation.Rect(0, 0, end.ActualWidth, end.ActualHeight));
        var slot = Microsoft.UI.Xaml.Controls.Primitives.LayoutInformation.GetLayoutSlot(this);
        var right = Math.Max(_least, slot.Right - box.Left + FamilySpace.S2);

        // Over the view's top where the end stands there: a head (or a list) on the card's top edge is lifted by the inset the
        // card gives the view (ListEdge), so the top is negative; held at 0 the mark stood under the middle of the row.
        var top = box.Top - slot.Top + ((box.Height - ActualHeight) / 2);

        // [S-22620] Moved, never laid out again: a margin set from here asked for another pass, which could ask for this again without end.
        var (x, y) = (Margin.Right - right, top - Margin.Top);
        if (Math.Abs(_stands.X - x) > LayoutMath.Tolerance || Math.Abs(_stands.Y - y) > LayoutMath.Tolerance)
        {
            (_stands.X, _stands.Y) = (x, y);
        }
    }

    /// <summary>[S-12813] The glyph's side: what a head band must hold to take the status (<see cref="StandAt"/>).</summary>
    public static double Side => FamilyShape.Icon;

    /// <summary>
    /// Show the state: the problem lines (none hides the glyph), whether a fetch is out and whether the
    /// problem is mended in settings › Accounts.
    /// </summary>
    public void Show(IReadOnlyList<string> problems, bool busy, bool offersAccounts = false)
    {
        ArgumentNullException.ThrowIfNull(problems);

        _offersAccounts = offersAccounts;
        _problem.Visibility = problems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ToolTipService.SetToolTip(_problem, problems.Count > 0 ? string.Join("\n", problems) : null);
        _ring.IsActive = busy;
        _ring.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        Visibility = problems.Count > 0 || busy ? Visibility.Visible : Visibility.Collapsed;
        LeaveRoom();
    }

    /// <summary>
    /// [S-12813] The content under the status's corner leaves it room (a facts list's first row ends its value before
    /// the glyph, never under it): every part of the view that takes it (<see cref="IStatusRoom"/>) hears how wide it is.
    /// </summary>
    private void LeaveRoom()
    {
        var width = 0.0;
        if (Visibility == Visibility.Visible)
        {
            Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            width = Math.Max(0, DesiredSize.Width - Margin.Left - Margin.Right) + FamilySpace.S2;
        }

        // [S-22621] Said again only when it changed (a part built since asks for itself, <see cref="Ask"/>): a list says how it is every minute.
        if (Parent is Panel view && (width != _room || !_told))
        {
            _told = true;
            _room = width;
            foreach (var part in Rooms(view))
            {
                part.StatusRoom(width);
            }
        }
    }

    private double _room;

    /// <summary>Whether the view's parts have heard <see cref="_room"/> at all.</summary>
    private bool _told;

    /// <summary>
    /// [S-12834] Every part of the view that leaves the status room, however deep it stands (a list in the view's body). [S-22621] A list's own
    /// items are never walked: a thousand of them took most of a second, and it hands the room to its first one itself.
    /// </summary>
    private static IEnumerable<IStatusRoom> Rooms(DependencyObject node)
    {
        IEnumerable<UIElement> children = node switch
        {
            Panel panel => panel.Children,
            Border { Child: { } child } => [child],
            _ => [],
        };

        foreach (var child in children)
        {
            if (child is IStatusRoom part)
            {
                yield return part;
            }

            if (child is Themia.Sdk.WinUI.Items.ItemList or KitList or Themia.Sdk.WinUI.Lists.ListFaceView)
            {
                continue;
            }

            foreach (var deeper in Rooms(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>
    /// [S-12834] A part built after the status last spoke (a list a view draws anew) asks for its room when it stands in
    /// the view: the status of the nearest panel over it that has one.
    /// </summary>
    public static void Ask(FrameworkElement part)
    {
        ArgumentNullException.ThrowIfNull(part);
        if (part is IStatusRoom room && Over(part) is { } status)
        {
            room.StatusRoom(status._room);
        }
    }

    /// <summary>The status of the nearest panel over <paramref name="part"/> that has one (up the visual tree, or the logical one before it stands in it).</summary>
    private static KitStatus? Over(FrameworkElement part)
    {
        static DependencyObject? Up(DependencyObject node)
            => Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node) ?? (node as FrameworkElement)?.Parent;

        for (var node = Up(part); node is not null; node = Up(node))
        {
            if (node is Panel panel && panel.Children.OfType<KitStatus>().FirstOrDefault() is { } status)
            {
                return status;
            }

            // [S-22623] Its status stands in the widget: past the view every other widget of the desktop was searched too.
            if (node is IWidgetView)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>Whether the status over <paramref name="part"/> says its data is old (its problem glyph, not a fetch under way).</summary>
    internal static bool Stale(FrameworkElement part) => Over(part) is { _problem.Visibility: Visibility.Visible };

    /// <summary>Nothing to say: the glyph hidden, the ring stopped.</summary>
    public void Clear() => Show([], busy: false);

    public void Detach() => Clear();

    private void OnProblemTapped(object sender, TappedRoutedEventArgs args)
    {
        if (!_offersAccounts)
        {
            return;
        }

        args.Handled = true;
        if (!_host.ShowAccounts())
        {
            Log.Info("kit", "nothing here opens settings › Accounts");
        }
    }
}

/// <summary>[S-12813] A part under a status's corner that leaves it room (a facts list's first row).</summary>
public interface IStatusRoom
{
    /// <summary>The status's width over the content's top end corner (0: none shown).</summary>
    void StatusRoom(double width);
}
