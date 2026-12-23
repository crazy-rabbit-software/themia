using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-18646] The tile's face of an item (the Grid's cell, and a single item in the Tile base): its parts placed where the tile's
/// one rule puts them (<see cref="TileLayout.Slots"/>): the lead at the top left, the end at the top right, the title over the
/// subtitle under them, the bar along the foot. [S-18693] An item with a control has it at the top right and its value under the
/// title (WR-68). A part the kind draws keeps its place, empty on an item without it.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>[S-18646] Whether it is drawn as the tile (the Grid's cell on the base's cells).</summary>
    private bool _tile;

    /// <summary>[S-18646] The tile: every part from its top-left, nothing centred.</summary>
    private void BuildTile()
    {
        foreach (var text in new[] { _title, _subtitle })
        {
            text.TextAlignment = TextAlignment.Left;
        }

        _figure.TextAlignment = TextAlignment.Right;

        // [S-18649] A value wider than its kind's one size allows (a kind whose widest does not fit at the smallest step) is cut
        // with its ellipsis, its size kept.
        _figure.TextTrimming = TextTrimming.CharacterEllipsis;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = HorizontalAlignment.Right;
            part.VerticalAlignment = VerticalAlignment.Center;
        }

        _block.VerticalAlignment = VerticalAlignment.Center;
        _bar.HorizontalAlignment = HorizontalAlignment.Stretch;
        _bar.Height = Themia.Sdk.Kit.FamilyShape.Track;
        _bar.Margin = default;
        Children.Add(new TilePanel { Children = { _lead, _block, _title, _subtitle, _bar, TilePanel.Anchor() } });
    }

    /// <summary>
    /// [S-18685] Whether its tile is a single item's drawn alone, scaled as one to its box (WR-60); a list's tile keeps its cell.
    /// No effect on another face.
    /// </summary>
    internal bool ScalesTile
    {
        set
        {
            if (Children.OfType<TilePanel>().FirstOrDefault() is { } panel)
            {
                panel.Fitting = value ? FitTile : null;
                panel.Valued = () => _tileParts is { Whole: > 0 };
                panel.Step = () => DressedStep;
            }
        }
    }

    /// <summary>[S-20700] What was drawn by the last <see cref="Show"/>, before a form hid any of it; null: not read yet.</summary>
    private TileParts? _tileParts;
    private TileDress? _tileDress;
    private TextBlock? _tileProbe;

    /// <summary>[S-20708] The value's shorter statements, now.</summary>
    private TileWords _tileWords = new(null, string.Empty, string.Empty);

    /// <summary>What of a form its parts' texts depend on: another one sets them again.</summary>
    private readonly record struct TileDress(TileShows Shows, int ValueLines, int TitleLines, bool Centred, bool Large, bool Old);

    /// <summary>
    /// [S-20700] The form a card of <paramref name="width"/> by <paramref name="height"/> holds, its parts shown and set in its
    /// type; null: the natural card's own places. <paramref name="mark"/>: the room of the status mark in the card's corner.
    /// </summary>
    private TilePlan? FitTile(double width, double height, bool bare, double mark)
    {
        var read = _tileParts is null;
        var parts = _tileParts ??= ReadTile();
        var plan = TileForms.Fit(parts, width, height, bare, mark);

        // [S-20702] Old data with no room for its mark says so by its colour.
        var old = plan is { Mark: null } && mark > 0 && KitStatus.Stale(this);
        TileDress? dress = plan is null ? null : new TileDress(plan.Shows, plan.ValueLines, plan.TitleLines, plan.Centred, parts.Arrow <= 0 && plan.Size >= LargeFrom, old);
        if (read || dress != _tileDress)
        {
            _tileDress = dress;
            DressTile(dress, parts);
        }

        return plan;
    }

    /// <summary>From this size on a value is set in the large type step, whose letters are drawn for it.</summary>
    private const double LargeFrom = 21;

    /// <summary>The type step a form's value is set in, drawn at its size by its transform.</summary>
    private TypeStep DressedStep => _tileDress is { Large: true } ? FamilyType.Big28 : FamilyType.BodyStrong;

    /// <summary>[S-18681] Whether its kind's tile draws the number without its unit.</summary>
    private bool TileBare => _drawn?.Widest is { } widest && string.IsNullOrWhiteSpace(widest.Unit);

    /// <summary>Whether its tile holds its control's place (the value then stands under the name).</summary>
    private bool TileControlled => _drawn?.Shape.Controls > 0;

    /// <summary>[S-6026] Whether the tile's own shape draws its lead: a kind whose value needs the whole band states none there.</summary>
    private bool TileLeads => _drawnLead && _drawn is { Shape.Lead: true };

    private TypeStep TileStep => TileLayout.ValueStep(_drawn?.Widest, TileLeads, TileControlled);

    /// <summary>The parts' widths for one DIP of type, the value at its kind's widest (WR-15).</summary>
    private TileParts ReadTile()
    {
        var item = Item!;
        var end = _drawnBlock ? ShownEndDrawn() : null;
        var button = end == _action;
        var reading = item.End is { Kind: ItemEndKind.Reading } && end is not null;
        var probe = _tileProbe ??= new TextBlock { TextWrapping = TextWrapping.NoWrap };
        probe.FontFamily = _figure.FontFamily;

        double Measured(TypeStep step)
        {
            Family.Step(probe, step);
            Family.Figures(probe);
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return probe.DesiredSize.Width;
        }

        // Half a DIP more than it asks: a rounded box could cut its last letter. The wider of the two steps it is set in.
        double Value(string text, string unit)
        {
            if (text.Length == 0 && unit.Length == 0)
            {
                return 0;
            }

            Runs(probe, text, unit, true);
            return Math.Max((Measured(ValueStepOf(reading, false)) + 0.5) / FamilyType.BodyStrong.FontSize, (Measured(ValueStepOf(reading, true)) + 0.5) / FamilyType.Big28.FontSize);
        }

        double Words(string text, TypeStep step)
        {
            Runs(probe, text, string.Empty, false);
            return text.Length > 0 ? (Measured(step) + 0.5) / step.FontSize : 0;
        }

        // A text end ("Local disk") is the item's value too, its second text after it.
        var valued = item.End is { } && end is not null && !button;
        var unit = reading && !TileBare ? item.End!.Unit : string.Empty;
        var shown = valued ? new ReadoutText(ValueText(item.End!), unit) : default;
        var widest = _drawn?.Widest is { } stated && reading ? stated : shown;
        var dotted = LocaleFormat.Time(new TimeOnly(10, 42), HourCycle.H24).Contains('.', StringComparison.Ordinal);
        TileWords Said(ReadoutText text) => TileWords.Of(text.Value ?? string.Empty, text.Unit ?? string.Empty, item.End is { Span: true }, dotted);
        _tileWords = Said(shown);
        var worst = Said(widest);
        double Wider(Func<ReadoutText, TileWords, double> of) => valued ? Math.Max(of(shown, _tileWords), of(widest, worst)) : 0;
        double Whole(ReadoutText text) => Value(text.Value ?? string.Empty, text.Unit ?? string.Empty);
        var whole = Wider((text, _) => Whole(text));
        var lines = Wider((text, words) => words.Lines is { } two ? Math.Max(Value(two.First, string.Empty), Value(two.Second, string.Empty)) : Whole(text));
        lines = _tileWords.Lines is null ? 0 : lines;
        var name = item.Strong ? FamilyType.BodyStrong : FamilyType.Body;
        var title = _drawnTitle ? Words(_title.Text, name) : 0;
        var titleLines = _drawnTitle ? TileWords.OnLines(_title.Text, text => Words(text, name)) : 0;

        var controls = _controls is { Shown.Count: > 0 } ? _controls : null;
        FrameworkElement? pressed = button ? _action : controls;
        pressed?.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var arrow = _drawnArrow && reading ? ItemLayout.ArrowRoom : 0;

        // [S-20701] What the tile's own shape cuts of its value: past the band beside its lead, or past the line under its name.
        var room = TileControlled ? TileLayout.Width - (2 * FamilySpace.Inset) : TileLayout.EndRoom(TileLayout.Width, TileLeads);
        var cut = false;
        if (valued)
        {
            Runs(probe, shown.Value ?? string.Empty, shown.Unit ?? string.Empty, true);
            cut = Measured(reading ? TileStep : FamilyType.Body) + arrow > room + 1;
        }

        // [S-20708] The shortest statement at its kind's widest where the least card holds that; else as it is now ("3d", not "888d").
        var least = Wider((_, words) => Value(words.Least, string.Empty));
        least = least > TileForms.LeastWidth && valued ? Value(_tileWords.Least, string.Empty) : least;

        var parts = new TileParts
        {
            Lead = !_drawnLead || item.Lead is null ? 0 : _lead.ShowsPicture ? TileLayout.LeadSide : TileLayout.LeadGlyph,
            Least = least,
            Short = Wider((_, words) => Value(words.Short, string.Empty)),
            Whole = whole,
            Now = valued ? Whole(shown) + (arrow / FamilyType.BodyStrong.FontSize) : 0,
            Lines = lines < whole ? lines : 0,
            Title = title,
            TitleLines = titleLines < title ? titleLines : 0,
            Subtitle = _drawnSubtitle && _subtitle.Text.Length > 0 ? Words(_subtitle.Text, FamilyType.Caption) : 0,
            Bar = _drawnBar && _bar.Opacity > 0,
            Control = pressed is null ? 0 : Math.Ceiling(pressed.DesiredSize.Width),
            ControlHeight = pressed is null ? 0 : Math.Ceiling(pressed.DesiredSize.Height),
            ControlGlyph = pressed is null ? 0 : button ? _action.FontSize * ScaleFloor.Glyph / ScaleFloor.Text
                : controls!.Shown.Any(c => c.IsSwitch) ? pressed.DesiredSize.Height : FamilyShape.Icon,
            // One DIP more than the arrow's room: its column is laid on whole pixels, and the value beside it would lose its last letter.
            Arrow = arrow > 0 ? (arrow + 1) / FamilyType.BodyStrong.FontSize : 0,
            Missing = valued && TileWords.Missing(shown.Value),
            Cut = cut,
        };

        // Measured whole here, out of the panel's own pass, which measures it again in the room its form gives.
        pressed?.InvalidateMeasure();
        return parts;
    }

    /// <summary>The value as one text: a text end's second text after its first.</summary>
    private static string ValueText(ItemEnd end)
        => end.Kind != ItemEndKind.Reading && end.Second.Length > 0 ? end.Value + " · " + end.Second : end.Value;

    /// <summary>A reading's figures are strong, a text's words regular, as on the natural card.</summary>
    private static TypeStep ValueStepOf(bool reading, bool large)
    {
        var step = large ? FamilyType.Big28 : FamilyType.BodyStrong;
        return reading ? step : FamilyType.Regular(step);
    }

    /// <summary>Show the parts of a form (null: the tile's own places), hide the rest, and set the ones shown in its type.</summary>
    private void DressTile(TileDress? form, TileParts parts)
    {
        var end = _drawnBlock ? ShownEndDrawn() : null;
        var button = end == _action;
        var shows = form?.Shows ?? default;
        var valued = parts.Whole > 0;
        _lead.Visibility = If(form is null ? _drawnLead && (TileLeads || Item!.Lead is null) : shows.Lead);
        if (Item!.Lead is { Role: ColourRole.TextPrimary } lead && _drawnLead)
        {
            // [S-20702] Where the lead is all a card shows of old data, the lead is muted.
            _lead.Show(form is { Old: true, Shows.Says: TileSays.Nothing } ? lead with { Role = ColourRole.TextSecondary } : lead, _drawn!.Stock);
        }

        _title.Visibility = If(form is null || shows.Named || (!valued && shows.Says == TileSays.Whole));
        _subtitle.Visibility = If(form is null ? _drawnSubtitle : shows.Rest && parts.Subtitle > 0);
        _bar.Visibility = If(form is null ? _drawnBar : shows.Rest && parts.Bar);
        _block.Visibility = If(_drawnBlock && (form is null || (button ? shows.Control : shows.Says != TileSays.Nothing)));
        _arrow.Visibility = If(_drawnArrow && (form is null || shows.Named));
        if (_controls is not null)
        {
            _controls.Visibility = If(_controls.Shown.Count > 0 && (form is null || shows.Control));
        }

        // The texts: from the tile's left, or centred under each other.
        var text = form is { Centred: true } ? TextAlignment.Center : TextAlignment.Left;
        (_title.TextAlignment, _subtitle.TextAlignment) = (text, text);
        if (form is null)
        {
            TitleLines(TileControlled);
        }
        else
        {
            var lines = valued ? form.Value.TitleLines : form.Value.ValueLines;
            _title.MaxLines = lines;
            _title.TextWrapping = lines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
        }

        // The value: at the band's end in the tile, from its box's start or its middle in the other shapes.
        var across = form is null ? HorizontalAlignment.Right : text == TextAlignment.Center ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        _line.HorizontalAlignment = form is null ? HorizontalAlignment.Stretch : across;
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = across;
        }

        _figure.TextAlignment = form is null ? TextAlignment.Right : text;
        if (Item!.End is not { } value || end is null || button)
        {
            return;
        }

        var reading = value.Kind == ItemEndKind.Reading;
        _figure.MaxLines = form is { ValueLines: 2 } ? 2 : 1;

        // A form draws a text end on the value's own line, so it is said shorter or broken as a reading is.
        _ends.Visibility = If(!reading && form is null);
        _figure.Visibility = If(reading || form is not null);
        _figure.Foreground = Family.Brush(form is { Old: true } && value.Role == ColourRole.TextPrimary ? ColourRole.TextSecondary : value.Role);
        if (form is not { } dress)
        {
            Family.Step(_figure, TileStep);
            Runs(_figure, value.Value, value.Unit, !TileBare);
            return;
        }

        Family.Step(_figure, ValueStepOf(reading, dress.Large));
        if (shows.Says is TileSays.Least or TileSays.Short)
        {
            _figure.Inlines.Clear();
            Said(shows.Says == TileSays.Least ? _tileWords.Least : _tileWords.Short);
        }
        else if (dress.ValueLines == 2 && _tileWords.Lines is { } two)
        {
            _figure.Inlines.Clear();
            Said(two.First);
            _figure.Inlines.Add(new LineBreak());
            Said(two.Second);
        }
        else
        {
            Runs(_figure, ValueText(value), TileBare ? string.Empty : value.Unit, true);
        }

        // A piece of the value: its unit regular and secondary, as in the whole of it (WR-11).
        void Said(string piece)
        {
            var several = value.Value.Contains(" / ", StringComparison.Ordinal);
            foreach (var word in piece.Split(' '))
            {
                var gap = _figure.Inlines.Count > 0 && _figure.Inlines[^1] is Run ? " " : string.Empty;
                var unit = value.Unit.Split(' ').Contains(word) || (several && !word.Any(char.IsAsciiDigit));
                _figure.Inlines.Add(unit ? UnitRun(gap + word) : new Run { Text = gap + word });
            }
        }
    }

    /// <summary>The end's part the item has, whatever a form hid.</summary>
    private FrameworkElement? ShownEndDrawn() => Item?.End switch
    {
        null => null,
        { Kind: ItemEndKind.Action } => _action,
        { Kind: ItemEndKind.Reading } => _figure,
        _ => _ends,
    };

    /// <summary>[S-18646] The title on two lines where the item has no subtitle (<see cref="TileLayout.TitleLines"/>), else one.</summary>
    private void TileTitle(bool control)
    {
        // [S-20700] Another item, or other parts of it: its form is read again.
        _tileParts = null;
        Children.OfType<TilePanel>().FirstOrDefault()?.InvalidateMeasure();
        TitleLines(control);
    }

    private void TitleLines(bool control)
    {
        // [S-18693] A tile with a control has its value under the title: the title keeps its one line.
        var lines = control ? 1 : TileLayout.TitleLines(_subtitle.Text.Length > 0);
        _title.MaxLines = lines;
        _title.TextWrapping = lines > 1 ? TextWrapping.WrapWholeWords : TextWrapping.NoWrap;
    }
}

/// <summary>
/// [S-18646] The tile's parts laid by <see cref="TileLayout.Slots"/>: the lead centred in its slot, the end's block right-aligned
/// in the head band and centred down it (no wider than the band left of the lead), the title and the subtitle across (a
/// two-line title over both their lines), the bar along the foot.
/// </summary>
internal sealed partial class TilePanel : Panel
{
    /// <summary>[S-18676] The status mark's room at the head band's end: the end stands that much further in (0: none).</summary>
    public double Mark
    {
        get => _mark;
        set
        {
            if (!_mark.Equals(value))
            {
                _mark = value;
                InvalidateArrange();
            }
        }
    }

    private double _mark;

    /// <summary>
    /// [S-18685] [S-20700] A single item's tile, drawn alone (WR-60): the form its card holds, from the card's size, whether it is
    /// a Transparent one, and the status mark's room; null from it: the tile's own places. Null for a list's tile, whose cell is fixed.
    /// </summary>
    public Func<double, double, bool, double, TilePlan?>? Fitting
    {
        get => _fitting;
        set
        {
            if (value is null != _fitting is null)
            {
                _fitting = value;
                InvalidateMeasure();
            }
        }
    }

    private Func<double, double, bool, double, TilePlan?>? _fitting;

    /// <summary>Whether the item has a value: else its name stands in the value's place.</summary>
    public Func<bool> Valued { get; set; } = () => true;

    /// <summary>The type step the value is set in.</summary>
    public Func<TypeStep> Step { get; set; } = () => FamilyType.BodyStrong;

    /// <summary>[S-20700] Where the parts stand in a form; null in the tile's own places.</summary>
    private TilePlan? _plan;

    /// <summary>[S-20702] The status mark's room in the card's corner, which a form makes way for.</summary>
    public double MarkRoom
    {
        get => _markRoom;
        set
        {
            if (!_markRoom.Equals(value))
            {
                _markRoom = value;
                InvalidateMeasure();
            }
        }
    }

    private double _markRoom;

    /// <summary>[S-20702] Whether it stands in the tile's own shape, whose head band places the mark.</summary>
    public bool OwnShape => _plan is null;

    /// <summary>[S-20702] The empty part a form's status mark stands before, wherever the form puts it.</summary>
    public static FrameworkElement Anchor() => new Border { IsHitTestVisible = false, Width = 1, Height = FamilyShape.Icon };

    /// <inheritdoc cref="Anchor"/>
    public FrameworkElement Marked => (FrameworkElement)Children[AnchorAt];

    private const int AnchorAt = 5;

    /// <summary>How far left of the card a mark without room stands: its whole width out of it.</summary>
    private const double Out = 4 * FamilyShape.Icon;

    /// <summary>
    /// [S-20704] What a Transparent card takes back of the padding its view keeps: the view then stands that far past the card
    /// on every side (the card's negative margins on it), and a form is laid in the card, not in the view.
    /// </summary>
    private (Thickness Past, bool Bare) Past()
    {
        var alone = true;
        // What stands past the card is the view's margins and those of the lists in it: some views stand under the card's top
        // inset, and their list goes back over it.
        var (left, top, right, bottom) = (0d, 0d, 0d, 0d);
        for (DependencyObject? node = this; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (node is ItemList list)
            {
                // Tiles side by side (a price and its holding) keep their insets: without them they would touch.
                alone = list.Children.OfType<ItemView>().Count(view => view.Visibility == Visibility.Visible) < 2;
            }

            if (node is FrameworkElement { Margin: var margin })
            {
                (left, top, right, bottom) = (left + margin.Left, top + margin.Top, right + margin.Right, bottom + margin.Bottom);
            }

            if (node is Themia.App.Widgets.IWidgetView)
            {
                var past = new Thickness(Math.Max(0, -left), Math.Max(0, -top), Math.Max(0, -right), Math.Max(0, -bottom));
                return (past, alone && past.Left > 0);
            }
        }

        return default;
    }

    private Thickness _past;

    private double _scale = 1;
    private double _laidWidth = TileLayout.Width;
    private readonly Microsoft.UI.Xaml.Media.CompositeTransform _transform = new();

    public TilePanel() => RenderTransform = _transform;

    /// <summary>
    /// [S-19847] Where a mark of <paramref name="room"/> (card DIPs) stands in the head band and whether the lead stays
    /// (<see cref="TileLayout.MarkPlace"/>), from the end's width as laid beside the lead.
    /// </summary>
    public TileMarkPlace Place(double room)
        => Children.Count < 5 ? new TileMarkPlace(Leads, Corner: false)
            : Controls ? new TileMarkPlace(Leads, Corner: room > 0 && Children[1].DesiredSize.Width <= EndRoom(_laidWidth) - (room / _scale))
            : TileLayout.MarkPlace(_laidWidth, Children[1].DesiredSize.Width, room / _scale, Leads);

    /// <summary>Whether the tile draws a lead (its item has one).</summary>
    public bool Leads => Children.Count >= 5 && Children[0].Visibility == Visibility.Visible;

    /// <summary>[S-19847] Whether the lead gives way to the mark: not drawn, its room the end's.</summary>
    public bool LeadGives
    {
        get => _leadGives;
        set
        {
            if (value != _leadGives)
            {
                _leadGives = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _leadGives;

    /// <summary>[S-18685] The box the parts are laid in and the scale they are drawn at, for a box of <paramref name="size"/>.</summary>
    private (double Width, double Height, double Scale) Laid(Size size)
    {
        var width = double.IsFinite(size.Width) ? size.Width : TileLayout.Width;
        var height = double.IsFinite(size.Height) ? size.Height : TileLayout.Natural;
        // WR-90: the tile's own box, scaled as one and centred in the card (TileLayout.Centred).
        return _fitting is null ? (width, height, 1) : (TileLayout.Width, TileLayout.Natural, TileLayout.Scale(width, height));
    }

    /// <summary>[S-20700] A form's parts: each with its place and what it is drawn at over its own size.</summary>
    private IEnumerable<(FrameworkElement Part, TileBox Box, double Scale)> Placed(TilePlan plan)
    {
        FrameworkElement At(int index) => (FrameworkElement)Children[index];
        var body = FamilyType.Body.FontSize;
        var valued = Valued();
        var title = valued ? plan.Title : plan.Value;
        var end = valued || Controls ? (plan.Value.Box, plan.Value.Size / Step().FontSize) : (plan.Control.Box, plan.Control.Size);
        yield return (At(1), end.Item1, end.Item2);
        yield return (At(2), title.Box, title.Size / body);
        yield return (At(3), plan.Subtitle.Box, plan.Subtitle.Size / FamilyType.Caption.FontSize);
        yield return (At(4), plan.Bar.Box, plan.Bar.Size);
        if (Controls)
        {
            yield return (At(ControlsAt), plan.Control.Box, plan.Control.Size);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_fitting is not null && Children.Count >= 5)
        {
            var whole = (Width: double.IsFinite(availableSize.Width) ? availableSize.Width : TileLayout.Width, Height: double.IsFinite(availableSize.Height) ? availableSize.Height : TileLayout.Natural);
            (_past, var bare) = Past();
            _plan = _fitting(whole.Width - _past.Left - _past.Right, whole.Height - _past.Top - _past.Bottom, bare, _markRoom);
            if (_plan is { } plan)
            {
                Children[0].Measure(new Size(TileLayout.LeadSide, TileLayout.LeadSide));
                Children[AnchorAt].Measure(new Size(1, FamilyShape.Icon));
                foreach (var (part, box, scale) in Placed(plan))
                {
                    part.Measure(box.Width > 0 ? new Size(box.Width / scale, double.PositiveInfinity) : new Size(0, 0));
                }

                return new Size(whole.Width, whole.Height);
            }
        }

        var (width, height, _) = Laid(availableSize);
        var outer = new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : width, double.IsFinite(availableSize.Height) ? availableSize.Height : height);
        var slots = TileLayout.Slots(width, height);
        if (Children.Count < 5)
        {
            return outer;
        }

        if (Controls)
        {
            Children[ControlsAt].Measure(new Size(EndRoom(width), slots.Band.Height));
        }

        Children[0].Measure(new Size(slots.Lead.Width, slots.Lead.Height));
        Children[1].Measure(Controls ? new Size(slots.Value.Width, slots.Value.Height) : new Size(EndRoom(width), slots.Band.Height));
        var title = TitleBox(slots);
        Children[2].Measure(new Size(title.Width, title.Height));
        Children[3].Measure(new Size(slots.Subtitle.Width, slots.Subtitle.Height));
        Children[4].Measure(new Size(slots.Bar.Width, slots.Bar.Height));
        return outer;
    }

    /// <summary>[S-20700] A form's parts, each laid at its own size and drawn at its form's.</summary>
    private Size ArrangePlan(TilePlan plan, Size card)
    {
        (_transform.ScaleX, _transform.ScaleY, _transform.TranslateX, _transform.TranslateY) = (1, 1, _past.Left, _past.Top);
        Children[0].Opacity = 1;
        const double side = TileLayout.LeadSide;
        var lead = plan.Lead;
        Children[0].Arrange(new Rect(0, 0, side, side));
        var grown = lead.Shown ? lead.Size / TileLayout.LeadGlyph : 1;
        Draw(Children[0], grown, lead.Box.X + ((lead.Box.Width - (side * grown)) / 2), lead.Box.Y + ((lead.Box.Height - (side * grown)) / 2));
        foreach (var (part, box, scale) in Placed(plan))
        {
            if (box.Width <= 0)
            {
                part.Arrange(new Rect(0, 0, 0, 0));
                continue;
            }

            var height = part.DesiredSize.Height;
            part.Arrange(new Rect(0, 0, box.Width / scale, height));
            Draw(part, scale, box.X, box.Y + ((box.Height - (height * scale)) / 2));
        }

        // The mark stands its gap before the anchor; one without room is out of the card.
        var (right, middle) = plan.Mark ?? (-Out, card.Height / 2);
        Children[AnchorAt].Arrange(new Rect(right + FamilySpace.S2, middle - (FamilyShape.Icon / 2), 1, FamilyShape.Icon));
        return card;
    }

    private readonly Dictionary<UIElement, CompositeTransform> _drawn = [];

    /// <summary>Draw <paramref name="part"/> at <paramref name="scale"/> from a point of the card.</summary>
    private void Draw(UIElement part, double scale, double x, double y)
    {
        if (!_drawn.TryGetValue(part, out var drawn))
        {
            _drawn[part] = drawn = new CompositeTransform();
        }

        part.RenderTransformOrigin = default;
        part.RenderTransform = drawn;
        (drawn.ScaleX, drawn.ScaleY, drawn.TranslateX, drawn.TranslateY) = (scale, scale, x, y);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_plan is { } plan && Children.Count >= 5)
        {
            return ArrangePlan(plan, finalSize);
        }

        // The tile's own places: no part drawn at a size of its own.
        foreach (var part in _drawn.Keys)
        {
            Draw(part, 1, 0, 0);
        }

        var (width, height, scale) = Laid(finalSize);
        (_scale, _laidWidth) = (scale, width);

        // [S-18685] Drawn scale times larger from the inset's corner: the inset stays the family's; the whole face
        // centred in the card where the card is wider or taller than its shape (WR-90, WR-88).
        var shift = Themia.Sdk.Kit.FamilySpace.Inset * (1 - scale);
        var (x, y) = _fitting is not null ? TileLayout.Centred(finalSize.Width, finalSize.Height, scale) : (0, 0);
        (_transform.ScaleX, _transform.ScaleY, _transform.TranslateX, _transform.TranslateY) = (scale, scale, shift + x, shift + y);
        if (Children.Count < 5)
        {
            return finalSize;
        }

        var mark = _mark / scale;
        var slots = TileLayout.Slots(width, height);
        var (lead, end, title, subtitle, bar) = (Children[0], Children[1], Children[2], Children[3], Children[4]);
        // [S-19847] A lead that gives way to the mark is not drawn.
        lead.Opacity = _leadGives ? 0 : 1;
        var leadSize = lead.DesiredSize;
        lead.Arrange(new Rect(slots.Lead.X + ((slots.Lead.Width - leadSize.Width) / 2), slots.Lead.Y + ((slots.Lead.Height - leadSize.Height) / 2), leadSize.Width, leadSize.Height));
        if (Controls)
        {
            // [S-18693] WR-68: the one control at the top right, where the end stood; the value on the texts' second line, from
            // the inset's start, in the subtitle's place.
            var control = Children[ControlsAt];
            var controlWidth = Math.Min(control.DesiredSize.Width, EndRoom(width));
            var controlHeight = Math.Min(control.DesiredSize.Height, slots.Band.Height);
            control.Arrange(new Rect(slots.Band.X + slots.Band.Width - controlWidth, slots.Band.Y + ((slots.Band.Height - controlHeight) / 2), controlWidth, controlHeight));
            var valueWidth = Math.Min(end.DesiredSize.Width, slots.Value.Width);
            var valueHeight = Math.Min(end.DesiredSize.Height, slots.Value.Height);
            end.Arrange(new Rect(slots.Value.X, slots.Value.Y + ((slots.Value.Height - valueHeight) / 2), valueWidth, valueHeight));
            title.Arrange(Rect(slots.Title));
            subtitle.Arrange(new Rect(slots.Subtitle.X, slots.Subtitle.Y, 0, 0));
            bar.Arrange(Rect(slots.Bar));
            return finalSize;
        }

        var endWidth = Math.Max(0, Math.Min(end.DesiredSize.Width, EndRoom(width) - mark));
        var endHeight = Math.Min(end.DesiredSize.Height, slots.Band.Height);
        end.Arrange(new Rect(slots.Band.X + slots.Band.Width - mark - endWidth, slots.Band.Y + ((slots.Band.Height - endHeight) / 2), endWidth, endHeight));
        title.Arrange(Rect(TitleBox(slots)));
        subtitle.Arrange(Rect(slots.Subtitle));
        bar.Arrange(Rect(slots.Bar));
        return finalSize;
    }

    /// <summary>The title's box: its line, or the texts' whole room where it takes two lines.</summary>
    private TileBox TitleBox(TileSlots slots) => !Controls && Children[2] is TextBlock { MaxLines: > 1 } ? slots.Texts : slots.Title;

    /// <summary>The head band's room for the end: right of the lead (and its gap) where a lead is drawn ([S-19847]: and kept).</summary>
    private double EndRoom(double width) => TileLayout.EndRoom(width, Leads && !_leadGives);

    private static Rect Rect(TileBox box) => new(box.X, box.Y, box.Width, box.Height);

    /// <summary>[S-18693] Whether the tile has a control (its last part), at its top right (WR-68).</summary>
    private bool Controls => Children.Count > ControlsAt;

    private const int ControlsAt = AnchorAt + 1;
}
