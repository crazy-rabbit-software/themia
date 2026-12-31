using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21280] The face of a widget made of words alone (own text, the quote, the header, an icon and its name): it draws the
/// <see cref="WordPlan"/> its kind's pure rule gives for the card's box, every part at the plan's whole DIPs on the plan's step, and
/// decides nothing of its own. The card edge to edge is its one item; what the box leaves out is the item's tooltip ([S-21281]).
/// </summary>
public abstract partial class WordsView : Grid, IWidgetView, IWidgetSizeAware, IWidgetCorners, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware, IWidgetSurfaceAware
{
    private readonly Border _item = new();
    private readonly Face _face;
    private readonly ItemLight _light;
    private readonly WordRuler _ruler = new();
    private WidgetConfig? _config;
    private string? _tip;

    /// <param name="barred">[S-21282] Whether a title bar stands over the words (<see cref="Titled"/>); its place is the config's (<see cref="IHeaded"/>).</param>
    protected WordsView(bool barred = false)
    {
        _face = new Face(this);
        if (barred)
        {
            _frame = new HeadFrame(ownsTopEdge: true);
            _frame.Head.Searchable = false;
            _frame.Least(() => Titled is null ? NoBar : BarFrom);
            _frame.BodySized = _ => Draw();
            _frame.Add(_face);
        }

        _item.Child = _frame ?? (FrameworkElement)_face;
        ItemMark.Mark(_item);
        _light = new ItemLight(_item);
        Children.Add(_item);
    }

    /// <summary>[S-21282] The title bar over the words; null for a face without one.</summary>
    private readonly HeadFrame? _frame;
    private IWidgetSurface? _surface;

    /// <summary>The card it stands on; null before it is bound.</summary>
    protected IWidgetSurface? Surface => _surface;

    /// <summary>The body a title bar needs under it (a card from 90 high and 100 wide), and one no card has: words with nothing to title.</summary>
    private static readonly HeadItem BarFrom = new(FamilySpace.S3 * 8, WordFill.Barred - HeadLayout.NaturalBand, Own: true), NoBar = new(0, double.MaxValue / 4, Own: true);

    /// <summary>[S-21282] What the title bar says; null: the words stand without one.</summary>
    protected virtual string? Titled => null;

    /// <summary>Where the bar stands beside the words now.</summary>
    protected WordBar Beside => _frame is { Head.Visibility: Visibility.Visible } ? (_config as IHeaded)?.Head.Place == HeadPlace.Bottom ? WordBar.Under : WordBar.Over : WordBar.None;

    /// <summary>The bar is not hidden by the person, but its box has no room for it.</summary>
    protected bool GaveWay => _frame is not null && Beside == WordBar.None && Titled is not null && (_config as IHeaded)?.Head.Place != HeadPlace.Hidden;

    /// <summary>[S-20164] The title bar's own lines on the card's menu.</summary>
    protected IReadOnlyList<WidgetAction> BarActions => _frame?.Actions ?? [];

    /// <summary>Rolled up to its bar: its words take no click and no key.</summary>
    protected bool RolledUp => _frame?.TakesNoKeys ?? false;

    public void Bind(IWidgetSurface surface) => _surface = surface;

    /// <summary>[S-21281] The rule states every inset itself, the card none.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-21281] The rule's box is the card's, from its top edge.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>[S-20768] Whether it stands on no card: the words then begin at the box's own edge.</summary>
    protected bool Bare { get; private set; }

    /// <summary>[S-6583] Where the words stand across the card.</summary>
    protected ContentAlign Align { get; private set; } = ContentAlign.Left;

    /// <summary>The card's box as the host gave it, with its grid.</summary>
    protected WidgetArea Area { get; private set; }

    /// <summary>What the face draws in a box of this size: the kind's pure rule, asked with the drawn type's own measuring.</summary>
    protected abstract WordPlan Arrange(double width, double height, WordMeasure measure);

    /// <summary>[S-21281] Everything the widget says, for the tooltip of a box that leaves some of it out.</summary>
    protected abstract string Whole { get; }

    /// <summary>[S-21300] What stands over the whole face in place of the plan's parts: the lists' title bar (the header's), a message (a quote's, with none to say); null: the parts are drawn.</summary>
    protected virtual FrameworkElement? Bar(WordPlan plan) => null;

    /// <summary>The kind's config, on every attach and change, and again in another language.</summary>
    protected abstract void OnApply(WidgetConfig config);

    /// <summary>The view is on a card: subscribe. <see cref="OnApply"/> follows.</summary>
    protected virtual void OnAttach(Ticker ticker)
    {
    }

    /// <summary>Let go of what <see cref="OnAttach"/> took. Safe twice.</summary>
    protected virtual void OnDetach()
    {
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _frame?.Attach(_surface);
        OnAttach(ticker);
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config;
        OnApply(config);
        ShowBar();
        Draw();
    }

    /// <summary>The title bar with the words' title as it is now.</summary>
    protected void ShowBar()
    {
        if (_frame is { } frame && _config is IHeaded headed)
        {
            frame.Head.Title = Titled ?? string.Empty;
            frame.Show(headed.Head);
        }
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _light.Set(false);
        EndName(null);
        _frame?.Detach();
        OnDetach();
    }

    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            OnApply(config);
            _frame?.Relabel();
            ShowBar();
            Draw();
        }
    }

    public void ApplySize(WidgetArea area)
    {
        if (area != Area)
        {
            // The box is set in its words' type, which another size may change: what was typed is kept.
            EndName(_naming?.Held);
        }

        Area = area;
        _ = _frame?.Size(area);
        Draw();
    }

    /// <summary>[S-6583] The person's alignment (a kind that takes one says so: <see cref="IWidgetAligned"/>).</summary>
    public void ApplyAlign(ContentAlign align)
    {
        Align = align;
        Draw();
    }

    public void ApplyGround(WidgetGround ground)
    {
        Bare = ground == WidgetGround.Transparent;
        if (_frame is { } frame)
        {
            (frame.Ground, frame.Apart) = (ground, Bare);
        }

        Draw();
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners) => _item.CornerRadius = corners;

    /// <summary>What it shows changed: ask the rule again and draw.</summary>
    protected void Draw() => _face.Redraw();

    /// <summary>[S-21281] Whether a click on it does something: the item lights under the pointer.</summary>
    protected void LightsUp(bool on) => _light.Set(on);

    /// <summary>What a screen reader calls the item, and its handle for the pointer.</summary>
    protected FrameworkElement Item => _item;

    private void Tip(string? tip)
    {
        if (tip != _tip)
        {
            _tip = tip;
            ToolTipService.SetToolTip(_item, tip);
        }
    }

    private static ColourRole Role(WordTone tone) => tone switch
    {
        WordTone.Secondary => ColourRole.TextSecondary,
        WordTone.Tertiary => ColourRole.TextTertiary,
        WordTone.Disabled => ColourRole.TextDisabled,
        _ => ColourRole.TextPrimary,
    };

    /// <summary>The plan on screen: a text block a part, kept from one plan to the next.</summary>
    private sealed partial class Face(WordsView view) : PlacedPanel
    {
        private readonly List<TextBlock> _texts = [];
        private FontIcon? _glyph;
        private Rectangle? _rule;
        private WordPlan _plan = WordPlan.Empty;

        /// <summary>The part of <paramref name="role"/> as it is drawn now, and its words; null where the box has none.</summary>
        public (WordPart Part, TextBlock Words)? Drawn(string role)
            => !_plan.Bar && _plan.Of(role) is { } part ? (part, _texts[_plan.Parts.ToList().IndexOf(part)]) : null;

        /// <summary>[S-24281] The words a box types over the body in place of; null: none is.</summary>
        public TextBlock? Sheet => _writes ? _sheet : null;

        private TextBlock? _sheet;
        private bool _writes;

        /// <summary>[S-24281] The body's words in one sheet from their first line to the body's foot, or as parts again.</summary>
        public void Write(bool on)
        {
            _writes = on;
            if (on)
            {
                Put(_sheet ??= Family.Text(FamilyType.Caption), new GraphBox(0, 0, 1, 1));
            }

            Redraw();
        }

        private void LaySheet(TextBlock sheet, WordPlan plan, double width, double height)
        {
            var words = plan.Parts.Where(p => p.Role == WordFill.Body).ToList();
            var first = words.Count > 0 ? words[0] : null;
            var step = first?.Step ?? WordRules.Step(12, false);
            Family.Step(sheet, step);
            sheet.TextAlignment = Aligned.Text(first?.Align ?? view.Align);
            var top = first?.Y ?? 0;
            var side = first?.X ?? 0;

            // Its foot is as far from the edge as its words' side, less the room a last line's letters hang in: a line typed past it scrolls until the words' next
            // step holds it.
            Put(sheet, new GraphBox(side, top, first?.Width ?? width, Math.Max(step.LineHeight, height - top - Math.Max(0, Math.Min(top, side) - FamilySpace.S1))));
            view.Typed?.Invoke(sheet);
        }

        /// <summary>[S-23701] What an input standing in for a text takes: the free room of its line.</summary>
        protected override GraphBox Room(UIElement part, GraphBox box)
        {
            if (ReferenceEquals(part, Sheet))
            {
                return box;
            }

            var (x, width, _) = _plan.Parts[_texts.IndexOf((TextBlock)part)].Typed();
            return box with { X = x, Width = width };
        }

        public void Redraw() => Again();

        protected override void Lay(double width, double height)
        {
            var plan = view.Arrange(width, height, view._ruler.Measure);
            _plan = plan;
            view.Tip(plan.LeftOut ? view.Whole : null);
            if (view.Bar(plan) is { } bar)
            {
                Put(bar, new GraphBox(0, 0, width, height));
                return;
            }

            if (Sheet is { } sheet)
            {
                LaySheet(sheet, plan, width, height);
            }

            for (var i = 0; i < plan.Parts.Count; i++)
            {
                if (i == _texts.Count)
                {
                    _texts.Add(Family.Text(FamilyType.Caption));
                }

                if (Sheet is null || plan.Parts[i].Role != WordFill.Body)
                {
                    Words(_texts[i], plan.Parts[i]);
                }
            }

            if (plan.Glyph is { } glyph)
            {
                _glyph ??= Family.Glyph(glyph.Glyph, glyph.Size, ColourRole.TextPrimary);
                (_glyph.Glyph, _glyph.FontSize, _glyph.Width, _glyph.Height) = (glyph.Glyph, glyph.Size, glyph.Size, glyph.Size);
                Put(_glyph, new GraphBox(glyph.X, glyph.Y, glyph.Size, glyph.Size));
            }

            if (plan.Rule is { } rule)
            {
                _rule ??= new Rectangle { Fill = Family.Brush(ColourRole.Track) };
                Put(_rule, new GraphBox(rule.X, rule.Y, rule.Width, FamilyShape.Hairline));
            }
        }

        private void Words(TextBlock block, WordPart part)
        {
            Family.Step(block, part.Step);
            block.Foreground = Family.Brush(Role(part.Tone));
            block.TextAlignment = Aligned.Text(part.Align);
            block.TextWrapping = part.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
            block.MaxLines = part.Lines;
            block.Text = part.Text;
            if (!part.ByInk)
            {
                Put(block, new GraphBox(part.X, part.Y, part.Width, part.Height));
                return;
            }

            // Its line is taller than its box: the line stands so that the ink is in the box's middle.
            block.Visibility = Visibility.Visible;
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var ink = Ink.Of(block);
            var inked = ink.Height - ink.Ink.Over - ink.Ink.Under;
            Put(block, new GraphBox(part.X, Math.Round(part.Y + ((part.Height - inked) / 2) - ink.Ink.Over), part.Width, part.Step.LineHeight));
        }
    }
}

/// <summary>
/// [S-21280] A word face's measuring: one line by the cards' ruler (<see cref="TextRuler"/>), a wrapped text as the text engine
/// breaks it (<see cref="Wrapped"/>), and where its last line ends, which the engine tells only of a text on screen: the last line
/// starts at the first word that makes the text one line longer.
/// </summary>
internal sealed class WordRuler
{
    private const int Most = 1024;

    // The words are drawn with their figures as they are: measured all of one width, "14:00" was wider than it stands and lost its line.
    private readonly TextRuler _line = new(figures: false);
    private readonly TextBlock _probe = Family.Faced(Family.Text(FamilyType.Caption));
    private readonly Dictionary<(string Words, TypeStep Step, double Width), WordBox> _known = [];
    private object? _type;

    public WordBox Measure(string words, TypeStep step, double width)
    {
        if (double.IsPositiveInfinity(width))
        {
            var whole = _line.Wide(words, step);
            return new WordBox(whole, 1, whole, false);
        }

        if (!ReferenceEquals(_type, FamilyLook.Type) || _known.Count >= Most)
        {
            _type = FamilyLook.Type;
            _known.Clear();
        }

        if (!_known.TryGetValue((words, step, width), out var box))
        {
            _known[(words, step, width)] = box = Set(words, step, width);
        }

        return box;
    }

    private WordBox Set(string words, TypeStep step, double width)
    {
        var one = _line.Wide(words, step);
        if (one <= width)
        {
            return new WordBox(one, 1, one, false);
        }

        Family.Step(_probe, step);
        var size = Wrapped.Measure(_probe, words, width);
        var lines = Lines(size.Height, step);
        var broken = TextFill.Words(words).Any(w => _line.Wide(w, step) > width);
        return new WordBox(Math.Min(width, size.Width), lines, lines == 1 ? size.Width : Last(words, step, width, lines), broken);
    }

    private static int Lines(double height, TypeStep step) => Math.Max(1, (int)Math.Round(height / step.LineHeight));

    private double Last(string words, TypeStep step, double width, int lines)
    {
        var starts = new List<int>();
        var from = 0;
        foreach (var word in TextFill.Words(words))
        {
            var at = words.IndexOf(word, from, StringComparison.Ordinal);
            starts.Add(at);
            from = at + word.Length;
        }

        starts.Add(words.Length);
        var (low, high) = (0, starts.Count - 2);
        while (low < high)
        {
            // Whether the text up to and with this word reaches the last line already.
            var middle = (low + high) / 2;
            (low, high) = Lines(Wrapped.Measure(_probe, words[..starts[middle + 1]].TrimEnd(), width).Height, step) >= lines ? (low, middle) : (middle + 1, high);
        }

        return Math.Min(width, _line.Wide(words[starts[low]..], step));
    }
}
