using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;
using Windows.Foundation;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using P = Themia.Sdk.Kit.ShellMetrics.Page;

namespace Themia.App.Shell;

/// <summary>
/// [S-24360] [S-24361] The outline: while a setting is pointed at, or has the keyboard, the parts of the preview's cards it changes
/// are outlined, the first with the setting's name. The parts are found in the cards as they are drawn, by what the look paints:
/// the theme's own brushes, the texts' steps, the items' roles.
/// </summary>
internal sealed partial class AppearancePreview
{
    private readonly Canvas _marks = new() { IsHitTestVisible = false };

    private (LookPart Part, string Name)? _part;

    private bool _markOwed;

    /// <inheritdoc/>
    public void Point(LookPart? part, string name)
    {
        _part = part is { } on ? (on, name) : null;
        Mark();
    }

    /// <summary>The look changed under an outline: drawn again once the cards stand in it.</summary>
    private void OweMark()
    {
        if (_part is null || _markOwed)
        {
            return;
        }

        _markOwed = true;
        _scene.LayoutUpdated += OnLaid;
    }

    private void OnLaid(object? sender, object e)
    {
        _scene.LayoutUpdated -= OnLaid;
        _markOwed = false;
        if (!_disposed)
        {
            Mark();
        }
    }

    private void Mark()
    {
        _marks.Children.Clear();
        if (_part is not { } wanted || _cards.Count == 0 || ActualWidth <= 0)
        {
            return;
        }

        var found = new List<DipRect>();
        foreach (var card in _cards)
        {
            if (BoxOf(card, card) is not { } bounds)
            {
                continue;
            }

            if (wanted.Part == LookPart.Cards)
            {
                found.Add(bounds);
                continue;
            }

            var parts = new List<DipRect>();
            Collect(card, card, wanted.Part, parts);
            found.AddRange(OutlineBoxes.Merged(parts, wanted.Part is LookPart.Text or LookPart.Body or LookPart.Numbers or LookPart.Colours ? P.OutlineReach : P.OutlinePad));
        }

        if (found.Count == 0)
        {
            // Nothing on these cards wears it now: what it is on is every card's.
            found.AddRange(_cards.Select(c => BoxOf(c, c)).OfType<DipRect>());
        }

        var boxes = OutlineBoxes.Merged(found, 0);
        var radius = wanted.Part == LookPart.Cards || found.Count == _cards.Count ? CardRound() : P.CardRadius;
        foreach (var box in boxes)
        {
            Outline(box, radius);
        }

        Label(boxes, wanted.Name);
    }

    /// <summary>The cards' corners as large as they are drawn here.</summary>
    private double CardRound() => DesignLook.CornerRadius(_design().CornerRadiusPx) * ((_scene.RenderTransform as CompositeTransform)?.ScaleX ?? 1);

    private void Outline(DipRect box, double radius)
    {
        // A dark line round the accent's, so that it is seen on any wallpaper and any card.
        const double off = P.OutlineOff + FamilyShape.Hairline;
        var left = Math.Max(0, box.X - off);
        var top = Math.Max(0, box.Y - off);
        var ring = new Border
        {
            Width = Math.Max(0, Math.Min(ActualWidth, box.Right + off) - left),
            Height = Math.Max(0, Math.Min(ActualHeight, box.Bottom + off) - top),
            BorderBrush = ShellBrush.Of(ShellRole.CardBase),
            BorderThickness = new Thickness(FamilyShape.Hairline),
            CornerRadius = new CornerRadius(radius + off),
            Child = new Border
            {
                BorderBrush = Family.Brush(ColourRole.Accent),
                BorderThickness = new Thickness(P.Outline),
                CornerRadius = new CornerRadius(radius + P.OutlineOff),
            },
        };
        Canvas.SetLeft(ring, left);
        Canvas.SetTop(ring, top);
        _marks.Children.Add(ring);
    }

    private void Label(IReadOnlyList<DipRect> boxes, string name)
    {
        var words = RowFrame.CaptionText(name);
        words.TextWrapping = TextWrapping.NoWrap;
        words.Foreground = Family.Brush(ColourRole.TextOnAccent);
        var label = new Border
        {
            Child = words,
            Padding = new Thickness(P.OutlinePad, 0, P.OutlinePad, 0),
            Background = Family.Brush(ColourRole.Accent),
            CornerRadius = new CornerRadius(P.CardRadius),
        };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var (width, height) = (label.DesiredSize.Width, label.DesiredSize.Height);
        const double off = P.OutlineOff + FamilyShape.Hairline;
        var at = OutlineBoxes.Label([.. boxes.Select(b => DipRect.FromEdges(Math.Max(0, b.X - off), Math.Max(0, b.Y - off), b.Right + off, b.Bottom + off))], width, height, ActualWidth);
        Canvas.SetLeft(label, at.X);
        Canvas.SetTop(label, at.Y);
        _marks.Children.Add(label);
    }

    /// <summary>What <paramref name="element"/> takes of the preview, cut by its <paramref name="card"/>; null where it is not seen.</summary>
    private DipRect? BoxOf(FrameworkElement element, WidgetCard card)
    {
        var own = new Rect(0, 0, element.ActualWidth, element.ActualHeight);
        if (element is TextBlock text)
        {
            // A text's block is often as wide as its row: the words alone count, from the first letter to the last of one line.
            var first = text.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            var last = text.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            if (Math.Abs(first.Y - last.Y) < 1 && last.Right > first.X)
            {
                own = new Rect(first.X, 0, last.Right - first.X, element.ActualHeight);
            }
        }
        else if (element is Path { Data: { } drawn, Stretch: Stretch.None })
        {
            own = drawn.Bounds;
        }

        if (own.IsEmpty || own.Width <= 0 || own.Height <= 0)
        {
            return null;
        }

        var box = element.TransformToVisual(this).TransformBounds(own);
        var bounds = ReferenceEquals(element, card) ? box : card.TransformToVisual(this).TransformBounds(new Rect(0, 0, card.ActualWidth, card.ActualHeight));
        box.Intersect(bounds);
        return box.IsEmpty || box.Width <= 0 || box.Height <= 0 ? null : new DipRect(box.X, box.Y, box.Width, box.Height);
    }

    private void Collect(DependencyObject node, WidgetCard card, LookPart part, List<DipRect> found)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            if (VisualTreeHelper.GetChild(node, i) is not UIElement { Visibility: Visibility.Visible, Opacity: > 0 } child)
            {
                continue;
            }

            if (child is MeterBarsView && part == LookPart.Graphs)
            {
                // A meter's graph is laid over its whole card: what it draws there is the graph.
                Drawn(child, card, found);
                continue;
            }

            if (child is FrameworkElement element && Wears(element, part))
            {
                if (BoxOf(element, card) is { } box)
                {
                    found.Add(box);
                }

                continue;
            }

            Collect(child, card, part, found);
        }
    }

    /// <summary>The boxes of what is drawn as paths under <paramref name="node"/>.</summary>
    private void Drawn(DependencyObject node, WidgetCard card, List<DipRect> found)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            if (child is Path path && BoxOf(path, card) is { } box)
            {
                found.Add(box);
            }

            Drawn(child, card, found);
        }
    }

    private static bool Wears(FrameworkElement element, LookPart part) => part switch
    {
        LookPart.Accent => Brushes(element).Any(Accented),
        LookPart.Colours => Brushes(element).Any(b => Accented(b) || Family.IsData(b)),
        LookPart.Text => element is TextBlock { Text.Length: > 0 },
        LookPart.Titles => element is TextBlock { Text.Length: > 0 } title && Family.StrongStep(title) == true && !FigureText.Is(title.Text),
        LookPart.Numbers => element is TextBlock { Text.Length: > 0 } number
            && (Family.StrongStep(number) == true ? FigureText.Is(number.Text) : number.Inlines.OfType<Run>().Any(r => Family.StrongStep(r) == true && FigureText.Is(r.Text))),
        LookPart.Body => element is TextBlock { Text.Length: > 0 } body && Family.StrongStep(body) == false,
        LookPart.Items => ItemInks.RoleOf(element) is { } role && role != ItemRole.Track,
        LookPart.Tracks => ItemInks.RoleOf(element) == ItemRole.Track || (element is Border { Background: { } fill } && ReferenceEquals(fill, Family.Brush(ColourRole.Track))),
        LookPart.Graphs => element is Chart,
        _ => false,
    };

    private static IEnumerable<Brush?> Brushes(FrameworkElement element) => element switch
    {
        Shape shape => [shape.Fill, shape.Stroke],
        Border border => [border.Background, border.BorderBrush],
        Panel panel => [panel.Background],
        TextBlock text => [text.Foreground],
        IconElement icon => [icon.Foreground],
        _ => [],
    };

    /// <summary>One of the brushes the accent recolours ([S-820]).</summary>
    private static bool Accented(Brush? brush)
        => brush is not null && (ReferenceEquals(brush, Family.Brush(ColourRole.Accent)) || ReferenceEquals(brush, Family.Brush(ColourRole.AccentSecond))
            || DesignLook.AccentBrushKeys.Any(key => ReferenceEquals(brush, ThemeBrush.Of(key, default))));
}
