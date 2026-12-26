using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22690] A <see cref="MeterMarks"/> drawn in the field of its card. A mark that changed is written again in the element it has, so one that is
/// pointed at stays under the pointer while the picture round it changes; the same marks again draw nothing.
/// </summary>
public sealed partial class MeterMarksView : Panel
{
    private readonly List<(MeterMark Mark, FrameworkElement Element)> _drawn = [];
    private MeterMarks? _picture;
    private MeterField _field;
    private Size _laid;

    public MeterMarksView() => FlowDirection = FlowDirection.LeftToRight;

    /// <summary>An icon of a side, by the kind's word for it.</summary>
    public Func<string?, double, FrameworkElement>? Icons { get; set; }

    /// <summary>A thing that can be pointed at was drawn, or its element stands for another now: the kind's gestures and look on it.</summary>
    public Action<FrameworkElement, string>? Marked { get; set; }

    /// <summary>Its element stands for it no more.</summary>
    public Action<FrameworkElement>? Unmarked { get; set; }

    /// <summary>[S-24531] A mark that is of something (<see cref="MeterMark.Of"/>) was drawn, or stands for something else now: its place on the links.</summary>
    public Action<FrameworkElement, MeterMark>? Linked { get; set; }

    /// <summary>It is of nothing any more, or gone.</summary>
    public Action<FrameworkElement>? Unlinked { get; set; }

    /// <summary>The elements of the things that can be pointed at, in the picture's order.</summary>
    public IEnumerable<(string Key, FrameworkElement Element)> Targets => _drawn.Where(d => d.Mark is MeterTarget).Select(d => (((MeterTarget)d.Mark).Key, d.Element));

    internal void Show(MeterMarks? picture, MeterField field)
    {
        if (!ReferenceEquals(picture, _picture) || field != _field)
        {
            (_picture, _field, _laid) = (picture, field, default);
            InvalidateMeasure();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
        if (size != _laid)
        {
            _laid = size;
            var (width, height) = (size.Width - (2 * _field.Side), size.Height - _field.Top - _field.Bottom);
            Draw(_picture is { } picture && width >= 1 && height >= 1 ? picture.Lay(width, height) : []);
        }

        foreach (var (mark, element) in _drawn)
        {
            element.Measure(new Size(Math.Max(0, mark.Box.Width), Math.Max(0, mark.Box.Height)));
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var scale = XamlRoot?.RasterizationScale ?? 1;
        foreach (var (mark, element) in _drawn)
        {
            // [S-24202] Its edges on whole pixels, so the columns of a picture end on one row of them.
            var at = mark.Box with { X = mark.Box.X + _field.Side, Y = mark.Box.Y + _field.Top, Width = Math.Max(0, mark.Box.Width), Height = Math.Max(0, mark.Box.Height) };
            var box = mark is MeterFill ? CardPixels.Edges(at, scale) : at;
            element.Arrange(new Rect(box.X, box.Y, box.Width, box.Height));
        }

        return finalSize;
    }

    private void Draw(IReadOnlyList<MeterMark> marks)
    {
        for (var i = 0; i < marks.Count; i++)
        {
            if (i == _drawn.Count)
            {
                var made = Make(marks[i]);
                _drawn.Add((marks[i], made));
                Children.Add(made);
                Told(made, null, marks[i]);
            }
            else if (_drawn[i] is var (last, element) && last != marks[i])
            {
                if (!Write(element, marks[i]))
                {
                    element = Make(marks[i]);
                    Untold(i);
                    Children[i] = element;
                    last = null;
                }

                _drawn[i] = (marks[i], element);
                Told(element, last, marks[i]);
            }
        }

        while (_drawn.Count > marks.Count)
        {
            Untold(_drawn.Count - 1);
            Children.RemoveAt(_drawn.Count - 1);
            _drawn.RemoveAt(_drawn.Count - 1);
        }
    }

    private void Told(FrameworkElement element, MeterMark? last, MeterMark mark)
    {
        if (mark.Of is not null)
        {
            if (mark.Of != last?.Of)
            {
                Linked?.Invoke(element, mark);
            }
        }
        else if (last?.Of is not null)
        {
            Unlinked?.Invoke(element);
        }

        if (mark is not MeterTarget { Key: { } key } || (last as MeterTarget)?.Key == key)
        {
            return;
        }

        if (last is MeterTarget)
        {
            Unmarked?.Invoke(element);
        }

        Marked?.Invoke(element, key);
    }

    private void Untold(int at)
    {
        var (mark, element) = _drawn[at];
        if (mark is MeterTarget)
        {
            Unmarked?.Invoke(element);
        }

        if (mark.Of is not null)
        {
            Unlinked?.Invoke(element);
        }
    }

    private FrameworkElement Make(MeterMark mark)
    {
        FrameworkElement made = mark switch
        {
            MeterFill => new Border { IsHitTestVisible = false },
            MeterTarget { Along: null } => Target(),
            MeterBand or MeterTarget => new Bend(mark is MeterTarget),
            MeterIcon icon => Icon(icon),
            _ => Written(),
        };
        Write(made, mark);
        return made;
    }

    private FrameworkElement Icon(MeterIcon icon)
    {
        var made = Icons?.Invoke(icon.Key, icon.Box.Width) ?? Family.Glyph(Glyphs.Program, icon.Box.Width, ColourRole.TextSecondary);
        made.IsHitTestVisible = false;
        return made;
    }

    private static Border Target()
    {
        var target = new Border { Background = Family.Brush(ColourRole.Clear), CornerRadius = Family.Radius };
        WidgetItems.Mark(target);
        return target;
    }

    private static TextBlock Written()
    {
        var name = Family.Text(FamilyType.Body);
        Family.Figures(name);
        name.IsHitTestVisible = false;
        name.VerticalAlignment = VerticalAlignment.Center;
        return name;
    }

    /// <summary>Write <paramref name="mark"/> in an element made for one of its kind; false: it is of another.</summary>
    private static bool Write(FrameworkElement element, MeterMark mark)
    {
        switch (mark, element)
        {
            case (MeterFill fill, Border { IsHitTestVisible: false } box):
                box.Background = Paint(fill.Colour, fill.Role);
                LinkShade.Own(box, fill.Strength);
                var round = Math.Min(fill.Radius, Math.Min(fill.Box.Width, fill.Box.Height) / 2);
                box.CornerRadius = new CornerRadius(round);
                return true;
            case (MeterTarget { Along: null } target, Border { IsHitTestVisible: true } box):
                Say(box, target);
                return true;
            case (MeterBand band, Bend { Target: false } bend):
                bend.Show(band);
                return true;
            case (MeterTarget { Along: { } along } target, Bend { Target: true } bend):
                bend.Show(along with { Role = ColourRole.Clear, Colour = null });
                Say(bend, target);
                return true;
            case (MeterName words, TextBlock text):
                Family.Step(text, MeterSteps.Of(words.Step));
                text.Foreground = Family.Brush(words.Role);
                text.Text = words.Text;
                text.TextAlignment = words.Centred ? TextAlignment.Center : words.AtEnd ? TextAlignment.Right : TextAlignment.Left;
                return true;
            default:
                return false;
        }
    }

    private static Brush Paint(string? colour, ColourRole role) => colour is null ? Family.Brush(role) : Family.Data(colour);

    private static void Say(FrameworkElement element, MeterTarget target)
    {
        ToolTipService.SetToolTip(element, target.Tip);
        AutomationProperties.SetName(element, target.Tip);
    }

    /// <summary>A stretch of the band; its line alone takes the pointer.</summary>
    private sealed partial class Bend : Canvas
    {
        private readonly DrawnPath _path = new();
        private MeterBand? _band;
        private double _scale;

        public Bend(bool target)
        {
            (Target, IsHitTestVisible) = (target, target);
            Children.Add(_path.Shape);
        }

        public bool Target { get; }

        public void Show(MeterBand band)
        {
            _band = band;
            Draw();
            var shape = _path.Shape;
            shape.Fill = Paint(band.Colour, band.Role);
            shape.Opacity = band.Strength;
        }

        /// <summary>[S-24202] A display of another scale: the band stands on its pixels.</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_scale != (XamlRoot?.RasterizationScale ?? 1))
            {
                Draw();
            }

            return base.ArrangeOverride(finalSize);
        }

        private void Draw()
        {
            _scale = XamlRoot?.RasterizationScale ?? 1;
            if (_band is { } band)
            {
                var arch = MeterArches.OnPixels(band.Arch, _scale);
                _path.Show(MeterArches.Outline(arch, new(band.From, band.To, null, band.From <= 0, band.To >= 1), _scale));
            }
        }
    }
}
