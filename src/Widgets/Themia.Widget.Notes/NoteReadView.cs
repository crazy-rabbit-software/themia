using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Widgets;
using Themia.Core.Notes;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.Notes;

/// <summary>
/// [S-21722] The note as it is read (<see cref="NoteReading"/>): its lines under each other, a task behind its ring, scrolled where they are more
/// than the card holds. A click on a ring ticks its task; a click anywhere else says which character of the note it was on.
/// </summary>
internal sealed partial class NoteReadView : Panel
{
    private readonly ScrollViewer _scroll;
    private readonly Page _page = new();

    public NoteReadView()
    {
        Background = Family.Brush(ColourRole.Clear);
        _scroll = new ScrollViewer
        {
            Content = _page,
            HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            IsTabStop = false,
        };
        _scroll.ViewChanged += (_, _) => _page.Reach(_scroll.VerticalOffset + (3 * _scroll.ViewportHeight));
        Children.Add(_scroll);
        Tapped += OnTapped;
    }

    /// <summary>A task's ring was clicked: its source line.</summary>
    public event Action<int>? Ticked;

    /// <summary>The text was clicked: the place in the note, the source line that was clicked, and where its baseline stands in this view.</summary>
    public event Action<int, int, double>? Picked;

    /// <summary>Show <paramref name="lines"/> of a note whose text is <paramref name="length"/> long; <paramref name="hint"/> stands for none.</summary>
    /// <param name="low">The open tasks alone, one under the other without a gap.</param>
    public void Show(IReadOnlyList<ReadLine> lines, int length, bool low, string hint, (double Side, double Top) inset)
    {
        _page.Show(lines, length, low, hint, inset);
        InvalidateMeasure();
    }

    /// <summary>Another note: from its top.</summary>
    public void ToTop() => _scroll.ChangeView(null, 0, null, disableAnimation: true);

    /// <summary>Scroll so the line of the note that <paramref name="line"/> is, or the one after it, has its baseline at <paramref name="stood"/> of this view.</summary>
    public void Bring(int line, double stood)
    {
        _page.Reach(double.PositiveInfinity, line);
        UpdateLayout();
        if (_page.BaselineOf(line) is { } at)
        {
            _scroll.ChangeView(null, Math.Max(0, at - stood), null, disableAnimation: true);
        }
    }


    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, double.IsFinite(availableSize.Height) ? availableSize.Height : 0);
        _page.Room = size.Height;
        _scroll.Measure(size);

        // [S-14773] Whole lines at the foot: the view ends where the last line that fits does.
        _cut = NotesLayout.CutLine(size.Height, _page.Bottoms);
        if (_cut > 0)
        {
            _scroll.Measure(new Size(size.Width, size.Height - _cut));
        }

        return size;
    }

    private double _cut;

    protected override Size ArrangeOverride(Size finalSize)
    {
        _scroll.Arrange(new Rect(0, 0, finalSize.Width, Math.Max(0, finalSize.Height - _cut)));
        return finalSize;
    }

    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;
        Pick(args.GetPosition(this));
    }

    /// <summary>A click at <paramref name="point"/> of this view.</summary>
    public void Pick(Point point)
    {
        var (ticks, line, at) = _page.Hit(new Point(point.X, point.Y + _scroll.VerticalOffset));
        if (ticks)
        {
            Ticked?.Invoke(line);
        }
        else
        {
            Picked?.Invoke(at, line, (_page.BaselineOf(line) ?? 0) - _scroll.VerticalOffset);
        }
    }

    /// <summary>The lines in their column.</summary>
    private sealed partial class Page : Panel
    {
        /// <summary>The lines drawn at first and with every step further down: a long note is not built whole for the card's few lines.</summary>
        private const int Step = 120;

        /// <summary>The room a line's mark has, and where its words start behind it.</summary>
        private const double MarkRoom = FamilyShape.Icon, WordsAt = MarkRoom + FamilySpace.S2;

        private const double Check = 8, Dot = 4;

        private readonly List<Drawn> _drawn = [];
        private readonly TextBlock _hint = Family.Text(FamilyType.Body, ColourRole.TextTertiary);
        private IReadOnlyList<ReadLine> _lines = [];
        private (double Side, double Top) _inset;
        private int _length;
        private bool _low;
        private double _reached;

        /// <summary>A line as it stands: its words from <paramref name="Left"/>, the top of its first text line, the height of its words.</summary>
        private sealed class Drawn(ReadLine line, TextBlock text, FrameworkElement? mark)
        {
            public ReadLine Line => line;

            public TextBlock Text => text;

            public FrameworkElement? Mark => mark;

            public double Left, Top, Height, End;
        }

        public Page()
        {
            _hint.TextWrapping = TextWrapping.Wrap;
        }

        /// <summary>The height the page is seen in.</summary>
        public double Room { get; set; }

        /// <summary>Where each text line ends, from the page's top.</summary>
        public IReadOnlyList<double> Bottoms { get; private set; } = [];

        public void Show(IReadOnlyList<ReadLine> lines, int length, bool low, string hint, (double Side, double Top) inset)
        {
            var same = low == _low && _lines.Count == lines.Count && _lines.Zip(lines).All(p => Same(p.First, p.Second));
            (_lines, _length, _low, _inset) = (lines, length, low, inset);
            _hint.Text = lines.Count == 0 ? hint : string.Empty;
            if (!same || Children.Count == 0)
            {
                var most = Math.Max(Step, _drawn.Count);
                Children.Clear();
                _drawn.Clear();
                Children.Add(_hint);
                Draw(most);
            }

            InvalidateMeasure();
        }

        private static bool Same(ReadLine a, ReadLine b)
            => (a.Kind, a.Line, a.At, a.End, a.Indent, a.Mark) == (b.Kind, b.Line, b.At, b.End, b.Indent, b.Mark) && a.Runs.SequenceEqual(b.Runs);

        /// <summary>Draw on until the lines pass <paramref name="end"/>, or the source line <paramref name="line"/> is drawn.</summary>
        public void Reach(double end, int line = int.MaxValue)
        {
            if (_drawn.Count < _lines.Count && end > _reached && (line == int.MaxValue || _drawn.Count == 0 || _drawn[^1].Line.Line < line))
            {
                var upTo = _drawn.Count + Step;
                while (line != int.MaxValue && upTo < _lines.Count && _lines[upTo - 1].Line < line)
                {
                    upTo += Step;
                }

                Draw(upTo);
                InvalidateMeasure();
            }
        }

        private void Draw(int upTo)
        {
            for (var i = _drawn.Count; i < Math.Min(upTo, _lines.Count); i++)
            {
                var line = _lines[i];
                var drawn = new Drawn(line, Words(line), MarkOf(line));
                _drawn.Add(drawn);
                Children.Add(drawn.Text);
                if (drawn.Mark is { } mark)
                {
                    Children.Add(mark);
                }
            }
        }

        /// <summary>The first baseline of the source line <paramref name="line"/>, or of the first drawn one after it, or the hint's; null past the last.</summary>
        public double? BaselineOf(int line) => _drawn.Count == 0 ? _inset.Top + NoteReading.Half + _hint.BaselineOffset
            : _drawn.FirstOrDefault(d => d.Line.Line >= line) is { } drawn ? drawn.Top + drawn.Text.BaselineOffset : null;

        /// <summary>What a click at <paramref name="at"/> is on: a task's ring, else the character of the note.</summary>
        public (bool Ticks, int Line, int At) Hit(Point at)
        {
            var hit = _drawn.FirstOrDefault(d => at.Y < d.End);
            return hit is null ? (false, _drawn.Count > 0 ? _drawn[^1].Line.Line : 0, _length)
                : hit.Line.Ticks && at.X < hit.Left - (FamilySpace.S2 / 2) ? (true, hit.Line.Line, hit.Line.At)
                : (false, hit.Line.Line, CharacterAt(hit, new Point(at.X - hit.Left, at.Y - hit.Top)));
        }

        /// <summary>The place in the note of the character of <paramref name="drawn"/> nearest to <paramref name="at"/>, on the text line it is on.</summary>
        private static int CharacterAt(Drawn drawn, Point at)
        {
            var (best, off) = (drawn.Line.At, double.PositiveInfinity);
            var pitch = FamilyType.Body.LineHeight;
            var row = Math.Floor(Math.Max(0, at.Y) / pitch);
            foreach (var (run, source) in drawn.Text.Inlines.OfType<Run>().Zip(drawn.Line.Runs))
            {
                for (var i = 0; i <= source.Text.Length; i++)
                {
                    if (run.ContentStart.GetPositionAtOffset(i, LogicalDirection.Forward) is not { } pointer)
                    {
                        break;
                    }

                    var rect = pointer.GetCharacterRect(LogicalDirection.Forward);
                    var middle = rect.Y + (rect.Height / 2);
                    var away = Math.Abs(rect.X - at.X) + (Math.Floor(Math.Max(0, middle) / pitch) == row ? 0 : 100_000 * (1 + Math.Abs(middle - at.Y)));
                    if (away < off)
                    {
                        (best, off) = (source.At + i, away);
                    }
                }
            }

            return best;
        }

        private static TextBlock Words(ReadLine line)
        {
            var step = line.Kind == ReadKind.Heading ? FamilyType.BodyStrong : FamilyType.Body;
            var role = line.Kind is ReadKind.Done or ReadKind.Quote or ReadKind.Code ? ColourRole.TextSecondary : ColourRole.TextPrimary;
            var text = Family.Text(step, role);
            text.TextWrapping = TextWrapping.Wrap;
            foreach (var part in line.Runs)
            {
                var run = Family.Run(part.Style.HasFlag(NoteSpanStyle.Bold) ? FamilyType.BodyStrong : step, part.Style.HasFlag(NoteSpanStyle.Code) ? ColourRole.TextSecondary : role, part.Text);
                run.FontStyle = part.Style.HasFlag(NoteSpanStyle.Italic) ? Windows.UI.Text.FontStyle.Italic : Windows.UI.Text.FontStyle.Normal;
                run.TextDecorations = part.Style.HasFlag(NoteSpanStyle.Strike) ? Windows.UI.Text.TextDecorations.Strikethrough : Windows.UI.Text.TextDecorations.None;
                if (part.Style.HasFlag(NoteSpanStyle.Code))
                {
                    run.FontFamily = new FontFamily(MarkdownEditor.MonoFont);
                }

                text.Inlines.Add(run);
            }

            return text;
        }

        private static FrameworkElement? MarkOf(ReadLine line)
        {
            switch (line.Kind)
            {
                case ReadKind.Open or ReadKind.Done:
                    var ring = new Border
                    {
                        Width = MarkRoom,
                        Height = MarkRoom,
                        CornerRadius = Family.Round(MarkRoom, MarkRoom),
                        BorderThickness = new Thickness(FamilyShape.Stroke),
                        BorderBrush = Family.Brush(ColourRole.TextSecondary),
                    };
                    if (line.Kind == ReadKind.Done)
                    {
                        ring.Child = Family.Glyph(Glyphs.Done, Check);
                    }

                    AutomationProperties.SetName(ring, line.Words);
                    return ring;
                case ReadKind.Bullet:
                    return new Ellipse { Width = Dot, Height = Dot, Fill = Family.Brush(ColourRole.TextSecondary) };
                case ReadKind.Ordered:
                    var number = Family.Text(FamilyType.Body, ColourRole.TextSecondary, line.Mark);
                    number.TextWrapping = TextWrapping.NoWrap;
                    return number;
                case ReadKind.Rule:
                    return new Rectangle { Height = FamilyShape.Hairline, Fill = Family.Brush(ColourRole.Track) };
                default:
                    return null;
            }
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
            var room = Math.Min(NoteForms.Widest, Math.Max(0, width - (2 * _inset.Side)));
            var pitch = FamilyType.Body.LineHeight;
            var bottoms = new List<double>();
            var y = _inset.Top;
            _hint.Measure(new Size(room, double.PositiveInfinity));
            if (_hint.Text.Length > 0)
            {
                y += NoteReading.Half + _hint.DesiredSize.Height;
                bottoms.Add(y);
            }

            ReadLine? before = null;
            foreach (var drawn in _drawn)
            {
                var line = drawn.Line;
                var (over, under) = _low ? (0, 0) : NoteReading.Gaps(line, before);
                drawn.Left = _inset.Side;
                if (line.Marked)
                {
                    drawn.Mark?.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    var mark = line.Kind == ReadKind.Ordered ? Math.Max(MarkRoom, Math.Ceiling(drawn.Mark?.DesiredSize.Width ?? 0)) + FamilySpace.S2 : WordsAt;

                    // An indent gives way before the words have less than half the room.
                    drawn.Left += (_low ? 0 : Math.Min(line.Indent * WordsAt, Math.Max(0, (room / 2) - mark))) + mark;
                }
                else
                {
                    drawn.Mark?.Measure(new Size(room, pitch));
                }

                drawn.Text.Measure(new Size(Math.Max(0, _inset.Side + room - drawn.Left), double.PositiveInfinity));
                drawn.Top = y + over;
                drawn.Height = Math.Max(pitch, drawn.Text.DesiredSize.Height);
                for (var bottom = pitch; bottom <= drawn.Height + 0.5; bottom += pitch)
                {
                    bottoms.Add(drawn.Top + bottom);
                }

                y = drawn.End = drawn.Top + drawn.Height + under;
                before = line;
            }

            (Bottoms, _reached) = (bottoms, y);

            // Scrolled to its end the last line stands on the inset, as it does in any list.
            return new Size(width, y > Room ? y + FamilySpace.Inset : y);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var room = Math.Min(NoteForms.Widest, Math.Max(0, finalSize.Width - (2 * _inset.Side)));
            var pitch = FamilyType.Body.LineHeight;
            _hint.Arrange(new Rect(_inset.Side, _inset.Top + NoteReading.Half, room, _hint.DesiredSize.Height));
            foreach (var drawn in _drawn)
            {
                drawn.Text.Arrange(new Rect(drawn.Left, drawn.Top, Math.Max(0, _inset.Side + room - drawn.Left), drawn.Height));
                if (drawn.Mark is { } mark)
                {
                    var high = mark.DesiredSize.Height;
                    var middle = drawn.Top + Math.Round((pitch - high) / 2);
                    mark.Arrange(drawn.Line.Kind switch
                    {
                        ReadKind.Rule => new Rect(_inset.Side, middle, room, high),
                        ReadKind.Bullet => new Rect(drawn.Left - WordsAt + ((MarkRoom - Dot) / 2), middle, Dot, Dot),
                        ReadKind.Ordered => new Rect(drawn.Left - FamilySpace.S2 - Math.Max(MarkRoom, Math.Ceiling(mark.DesiredSize.Width)), drawn.Top, Math.Max(MarkRoom, Math.Ceiling(mark.DesiredSize.Width)), high),
                        _ => new Rect(drawn.Left - WordsAt, middle, MarkRoom, MarkRoom),
                    });
                }
            }

            return finalSize;
        }
    }
}
