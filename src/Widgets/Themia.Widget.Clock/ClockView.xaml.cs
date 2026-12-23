using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Themia.Widget.Clock;

namespace Themia.App.Widgets;

/// <summary>
/// The clock, a one-readout widget on the family's steps ([S-6737]). Subscribes to the shared
/// <see cref="Ticker"/> at the cadence it actually draws, and unsubscribes when it leaves the tree.
/// <para>
/// [S-6011] Six styles, each one block in the card's inset of 12, placed by the widget's alignment ([S-6581]):
/// the Readout block for the digital, stacked and minimal faces ([S-6741]); the sentence on the Body to 68 steps
/// for the words ([S-6024]); split-flap cards for flip (<see cref="FlipCard"/>, [S-6742]); a dial from the
/// family's strokes and roles for analog ([S-6743]). Under the face (beside a dial on a strip) one line: the city
/// of a world clock and the offset as they fit (<see cref="ClockFace.Under"/>), on the step's line under. The date
/// is the Date widget's ([S-12805]).
/// </para>
/// <para>
/// [S-12804] The face fills its box: it is planned at its Size's step in the natural box (<see cref="ClockFace"/>)
/// and scaled as one to the card (<see cref="ReadingFit"/>, uniformly; down to its figures at the legibility floor, its meridiem
/// and line under giving way first, [S-12833]) until its ink, not its line's
/// leading, fills the card's height or its width, as a display clock is, so a larger card is a larger clock and never
/// a band round a small one (owner, 2026-11-19: "the clock widget has too big of a space at the top and bottom"). The dial is planned in the whole box.
/// </para>
/// <para>
/// [S-6025] The Thin row, Row and Tile styles draw no face of the clock's: its one item on that base (<see cref="ClockItem"/>),
/// in the base's own view (<see cref="ItemFace"/>), which lays it out.
/// </para>
/// </summary>
public sealed partial class ClockView : UserControl, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetAligned, IWidgetCorners, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    /// <inheritdoc />
    public CardOpen? Opens => ClockModule.Opens;

    /// <summary>[S-20058] Its fill reaches the card's edges, its face stands inside it: that padding goes when it is transparent.</summary>
    public ContentInset Inset => OwnsTopEdge ? ContentInset.None : ContentInset.Of(_config);

    /// <summary>[S-20768] Transparent, a face of the clock's own is given the card's whole box and stands in all of it; an item on a base keeps its base's edges.</summary>
    public bool OwnsTopEdge => _bare && _config.OnBase is null;

    private bool _bare;

    /// <summary>[S-20768] Transparent it keeps no inset (WR-127).</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (bare != _bare)
        {
            _bare = bare;
            Lay();
        }
    }

    /// <summary>The inset its face keeps in this card.</summary>
    private Func<double, double> Edge => _bare ? FormGrowth.NoInset : FormGrowth.InsetAt;

    /// <summary>
    /// [S-15803] The card's one item, edge to edge: a click opens Windows' Clock app ([S-2028]), so it lights under the
    /// pointer and pressed (WR-13, <see cref="ItemLight"/>), as a single metric or a text widget that opens its source.
    /// </summary>
    private readonly Border _item = new();

    private readonly ItemLight _light;

    /// <summary>The face's one block, at its planned step; the fit scales it to the box.</summary>
    private readonly StackPanel _stack = new();

    /// <summary>[S-12804] The face scaled up as one until its ink fills the content box (<see cref="ReadingFit"/>); the alignment places it.</summary>
    private readonly ReadingFit _fit = new() { Margin = default };

    /// <summary>[S-6741] The digital, stacked and minimal readout.</summary>
    private readonly ReadoutBlock _readout = new();

    /// <summary>[S-6013] The words.</summary>
    private readonly TextBlock _words = new() { TextWrapping = TextWrapping.Wrap, Foreground = Family.Brush(ColourRole.TextPrimary) };

    /// <summary>[S-20760] The sentence measured off the face, for the width its lines are set at (never drawn).</summary>
    private readonly TextBlock _wordsProbe = new() { LineStackingStrategy = LineStackingStrategy.BlockLineHeight };

    /// <summary>[S-6742] The cards and their line under them.</summary>
    private readonly StackPanel _flipUnder = new();

    /// <summary>[S-20763] A strip: the time and its line after it.</summary>
    private readonly StackPanel _strip = new() { Orientation = Orientation.Horizontal };

    /// <summary>[S-20765] The figures beside a dial, in the room it leaves.</summary>
    private readonly ReadingFit _figures = new() { Margin = default, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>[S-6741] The line under measured off the face, for which words it holds (never drawn).</summary>
    private readonly TextBlock _underProbe = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>The one line under the words, the cards or the dial.</summary>
    private readonly TextBlock _under = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>[S-6742] The cards, and the meridiem after the last one.</summary>
    private readonly StackPanel _flipLine = new() { Orientation = Orientation.Horizontal };
    private readonly StackPanel _flipRow = new() { FlowDirection = FlowDirection.LeftToRight, Spacing = FlipRules.Gap };
    private readonly TextBlock _flipMeridiem = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly List<FlipCard> _flipCards = [];

    /// <summary>[S-6743] The dial and its line, under it or beside it.</summary>
    private readonly Filled _figuresBox = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _dialLine = new();
    private readonly Canvas _dial = new() { FlowDirection = FlowDirection.LeftToRight, VerticalAlignment = VerticalAlignment.Center };

    private Ticker? _ticker;
    private ClockConfig _config = new();
    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    // The analog face is rebuilt when its diameter changes, so the hands' transforms and the second
    // hand are held here.
    private RotateTransform _hourRotation = new();
    private RotateTransform _minuteRotation = new();
    private RotateTransform _secondRotation = new();
    private Rectangle? _secondHand;
    private double _dialDiameter;

    // The last area the card gave the view, and what was planned for it.
    private WidgetArea _area;
    private ClockFit _fitted;
    private ClockForm _digits;
    private string _said = string.Empty;
    private bool _secondsDrawn;
    private bool _dialSeconds;
    private TypeStep _underStep = FamilyType.Caption;
    private double _underWidth;
    private string? _label;
    private ContentAlign _align = ContentAlign.Center;

    /// <summary>[S-11850] The sample's fixed instant (<see cref="ShowSampleAsync"/>), so every style shows the same time.</summary>
    private DateTimeOffset? _frozen;

    private DateTimeOffset Now => _frozen ?? DateTimeOffset.UtcNow;

    private readonly IWidgetHost _host;

    /// <summary>[S-6025] The base styles' item, made the first time one is drawn.</summary>
    private ItemFace? _face;

    public ClockView(IWidgetHost host)
    {
        _host = host;
        InitializeComponent();

        // [S-15803] The item stands on the card's top edge and runs to its foot and sides (a list's first row's edge,
        // ListEdge); [S-6703] the face stands in the card's inset inside it on every side, as before.
        ItemMark.Mark(_item);
        ListEdge.Apply(_item);
        _light = new ItemLight(_item);
        _fit.Margin = Family.Inset;
        _fit.Parts.Add(_stack);
        _figuresBox.Children.Add(_figures);
        _item.Child = _fit;
        Root.Children.Add(_item);
        _under.TextTrimming = TextTrimming.CharacterEllipsis;
        _flipMeridiem.VerticalAlignment = VerticalAlignment.Bottom;
        _flipMeridiem.Margin = new Thickness(FamilySpace.S2, 0, 0, 0);
        _words.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;

        Unloaded += (_, _) => Detach();
    }

    /// <summary>Wire the widget to its data. Called once when the card is built.</summary>
    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed += OnLanguage;
        _light.Set(Opens is not null);
        ApplyConfig(config);
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners) => _item.CornerRadius = corners;

    /// <summary>[S-1109] Names and the meridiem follow the language at once, not at the next tick.</summary>
    private void OnLanguage(Locale locale) => ApplyConfig(_config);

    /// <summary>Re-read the config after the user changed it, resubscribing if the cadence changed.</summary>
    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ClockConfig ?? new ClockConfig();
        _label = ClockFormatter.Lead(_config, Strings.Current);
        ToolTipService.SetToolTip(this, null);

        // [S-6016] A style lets go of what the last one built before the next is laid.
        if (_config.Style != ClockStyle.Analog)
        {
            _dial.Children.Clear();
            _secondHand = null;
            _dialDiameter = 0;
        }

        if (_config.Style != ClockStyle.Flip)
        {
            _flipRow.Children.Clear();
            _flipCards.Clear();
        }

        // [S-6012] A changed config or language redraws the cards at once: only a tick flips them.
        foreach (var card in _flipCards)
        {
            card.Redraw();
        }

        Lay();
        Resubscribe();
    }

    /// <summary>[S-1484] [S-6583] The widget's alignment, from the selection's page.</summary>
    public void ApplyAlign(ContentAlign align)
    {
        if (align == _align)
        {
            return;
        }

        _align = align;
        Lay();
    }

    /// <summary>[S-663] The card's word on how much room the clock has.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
        Resubscribe();
    }

    /// <summary>The card, from its top edge: the item stands on it, over the inset the card gives.</summary>
    private (double Width, double Height) Card()
        => _area.IsMeasured ? (_area.Width, _area.Height + (_bare ? 0 : FamilySpace.Inset)) : (ClockFace.Sizing(_config, Meridiem).Natural.Width, ClockFace.Sizing(_config, Meridiem).Natural.Height);

    /// <summary>The widest AM or PM of the language where the region writes 12-hour time, else empty.</summary>
    private static string Meridiem => RegionFormat.Current.Use24Hour ? string.Empty : ClockFormatter.WidestMeridiem(Strings.Current);

    /// <summary>[S-20763] Take the form the card holds (<see cref="ClockForms"/>), lay its parts, then draw the instant into it.</summary>
    private void Lay()
    {
        if (_config.OnBase is not null)
        {
            LayItem();
            return;
        }

        _item.Visibility = Visibility.Visible;
        if (_face is not null)
        {
            _face.Visibility = Visibility.Collapsed;
        }

        _item.Margin = _bare ? default : ListEdge.Margin;
        var (width, height) = Card();
        var style = _config.Style;
        var wantsLine = style != ClockStyle.Minimal && (_label is not null || _config.OffsetMode != ClockOffsetMode.None);
        _underStep = FamilyType.Under(style == ClockStyle.Word ? ClockFace.Words : ClockFace.Step);
        var line = wantsLine ? Math.Max(1, Drawn(WholeLine(Now, Strings.Current) ?? string.Empty)) : 0;
        var city = wantsLine ? Math.Max(1, Drawn(_label ?? Offset(Now, Strings.Current) ?? string.Empty)) : 0;
        var figure = new ClockFigure(style, _config.DrawsSeconds, Meridiem, line) { City = city, Drawn = Figures() };
        _fitted = ClockForms.Fit(figure, width, height, Edge, style == ClockStyle.Word ? WordsForm(width, height, line) : null);
        var form = _fitted.Form;
        _fit.Most = _fitted.Held ? _fitted.Scale : double.PositiveInfinity;
        var (before, after) = form.HasDial || form.HasWords || form.Cards ? default : Overhang(_fitted.Scale);
        // Its AM ends a pixel within a card with no inset: a letter drawn small is a hair wider than it measures, and the card's edge cut it.
        after = form.Meridiem || form.Shape == ClockShape.Line ? _bare ? 1 : 0 : after;
        _fit.Margin = new Thickness(_fitted.InsetX + before, _fitted.InsetY, _fitted.InsetX + after, _fitted.InsetY);

        // [S-20763] A world clock's dial moves its second hand only where it says whose time it is.
        _dialSeconds = _config.DrawsSeconds && (form.Under || !wantsLine);
        _secondsDrawn = form.Seconds || (form.HasDial && _dialSeconds);

        // The line under may run as wide as the card at the face's scale; past that it is the city, then cut.
        _underWidth = _fitted.Scale > 0 ? (width - (2 * _fitted.InsetX)) / _fitted.Scale : double.PositiveInfinity;
        if (form is { Cards: true, Shape: ClockShape.Line })
        {
            _underWidth = ClockForms.LineRoom(figure, form, _underWidth) + 1;
        }

        // Every part leaves its last parent first: a part has one parent, and the styles share some.
        _stack.Children.Clear();
        _dialLine.Children.Clear();
        _strip.Children.Clear();
        _flipUnder.Children.Clear();
        _figures.Parts.Clear();
        _flipLine.Children.Clear();

        switch (form.Shape)
        {
            case ClockShape.Words or ClockShape.WordsLine:
                LayWords(width, height, form);
                break;
            case ClockShape.Dial or ClockShape.DialRow or ClockShape.DialStack:
                LayDial(width - (2 * _fitted.InsetX), height - (2 * _fitted.InsetY), form, figure);
                break;
            default:
                _stack.Children.Add(LayTime(form));
                break;
        }

        ApplyAlignment();
        Render();
    }

    /// <summary>[S-20763] The figures' width as they are drawn, a share of the family's widest advances.</summary>
    private double Figures()
    {
        const string held = "88:88";
        Family.Step(_wordsProbe, _config.Style == ClockStyle.Minimal ? FamilyType.Regular(ClockFace.Step) : ClockFace.Step);
        return Math.Min(1, Wrapped.Measure(_wordsProbe, held, double.PositiveInfinity).Width / (HeroFit.Ems(held) * ClockFace.Step.FontSize));
    }

    /// <summary>
    /// [S-20763] How far a figure's ink stands out of the held one's ("8", by which the readout stands) at either end, once the face
    /// is drawn larger than its own size: a "4" or a "7" reaches further, so a large clock stood closer to its card's edge than its inset.
    /// </summary>
    private (double Before, double After) Overhang(double scale)
    {
        if (scale <= 1)
        {
            return default;
        }

        var font = _wordsProbe.FontFamily?.Source ?? string.Empty;
        var step = ClockFace.Step;
        var weight = _config.Style == ClockStyle.Minimal ? 400 : 600;
        InkRoom? Of(string figure) => InkMeter.Room(new InkText(figure, font, step.FontSize, weight, step.LineHeight, Tabular: true));
        if (Of("8") is not { } held)
        {
            return default;
        }

        var (before, after) = (0.0, 0.0);
        for (var figure = '0'; figure <= '9'; figure++)
        {
            if (Of(figure.ToString()) is { } room)
            {
                (before, after) = (Math.Max(before, held.Left - room.Left), Math.Max(after, held.Right - room.Right));
            }
        }

        return (before * (scale - 1), after * (scale - 1));
    }

    /// <summary>The time in figures or on its cards, its line under it or, on a strip, after it.</summary>
    private FrameworkElement LayTime(ClockForm form)
    {
        var strip = form.Under && form.Shape == ClockShape.Line;
        FrameworkElement time;
        if (form.Cards)
        {
            LayFlip(form);
            time = _flipLine;
        }
        else
        {
            // [S-6014] The minimal clock: the same readout at the regular weight, alone. [S-15800] Stacked lines set solid.
            LayReadout(ClockFace.Step, form, under: form.Under && !strip && !form.Large);
            time = _readout;
        }

        if (!strip)
        {
            if (!form.Under || !(form.Cards || form.Large))
            {
                return time;
            }

            _flipUnder.Children.Clear();
            _flipUnder.Children.Add(time);
            _underStep = form.UnderStep;
            Family.Step(_under, _underStep);
            _under.Margin = default;
            _under.MaxWidth = double.IsFinite(_underWidth) ? Math.Max(1, _underWidth) : double.PositiveInfinity;
            _flipUnder.Children.Add(_under);
            return _flipUnder;
        }

        _underStep = ClockForms.LineStep(form.Cards);
        Family.Step(_under, _underStep);
        _underWidth = form.Cards ? _underWidth : double.PositiveInfinity;
        _under.MaxWidth = double.IsFinite(_underWidth) ? Math.Max(1, _underWidth) : double.PositiveInfinity;

        // On the figures' baseline; beside the cards, on their middle.
        _under.VerticalAlignment = form.Cards ? VerticalAlignment.Center : VerticalAlignment.Top;
        _under.Margin = new Thickness(ClockForms.Beside, form.Cards ? 0 : LineInk.FaceBaseline * (ClockFace.Step.LineHeight - _underStep.LineHeight), 0, 0);
        _strip.Children.Add(time);
        _strip.Children.Add(_under);
        return _strip;
    }

    /// <summary>[S-6741] The figures on <paramref name="step"/>, held to their widest time and meridiem ([S-14319]): the face never moves or grows as the time runs.</summary>
    private void LayReadout(TypeStep step, ClockForm form, bool under)
    {
        var drawn = _config.Style == ClockStyle.Minimal ? FamilyType.Regular(step) : step;
        _digits = form with { Under = under };
        _readout.Use(form.Stacked ? ClockFace.Solid(drawn) : drawn, Aligned.Horizontal(_align));
        var template = ClockFormatter.Template(_config, Strings.Current).Split(':');
        var held = form.Seconds ? template : template[..Math.Min(2, template.Length)];
        _readout.Hold(string.Join(form.Stacked ? "\n" : ":", held), form.Meridiem ? " " + Meridiem : string.Empty);
        _underStep = FamilyType.Under(step);
        _readout.UnderText.TextTrimming = TextTrimming.CharacterEllipsis;
        _readout.UnderText.MaxWidth = double.IsFinite(_underWidth) ? Math.Max(1, _underWidth) : double.PositiveInfinity;
    }

    /// <summary>
    /// [S-20764] The sentence's form in the card: whole at the floor or over it, judged on the language's longest one so it does not come and go with
    /// the time; its line under it where that is legible, else after it in the same text. Null: the plain figures.
    /// </summary>
    private ClockForm? WordsForm(double width, double height, double line)
    {
        var longest = WordClock.Longest(Strings.Current);
        var step = ClockFace.Words;
        if (line > 0 && SetWords(width, height, longest, under: true).Scale * FamilyType.Under(step).FontSize >= ScaleFloor.Text)
        {
            return new ClockForm(ClockShape.Words, Under: true);
        }

        var said = line > 0 ? longest + After(height) : longest;
        return SetWords(width, height, said, under: false).Scale * step.FontSize < ScaleFloor.Text ? null
            : line > 0 ? new ClockForm(ClockShape.WordsLine, Under: true) : new ClockForm(ClockShape.Words);
    }

    /// <summary>The city (else the offset) as it follows the sentence in one text: after a point on a strip, on a line of its own in a card that holds two.</summary>
    private string After(double height)
        => (FormGrowth.Within(height, Edge) < 2 * ClockFace.Words.LineHeight * ScaleFloor.Least(ClockFace.Words.FontSize) ? "\u00A0·\u00A0" : "\n") + (_label ?? Offset(Now, Strings.Current));

    /// <summary>[S-20760] The width <paramref name="text"/> is set at in the card, measured as it is drawn.</summary>
    private TextSet SetWords(double width, double height, string text, bool under)
    {
        Family.Step(_wordsProbe, ClockFace.Words);
        var step = ClockFace.Words;
        var line = under ? FamilyType.Under(step) : step;
        var more = (under ? line.LineHeight : 0) - LineInk.Of(step).Over - LineInk.Of(line).Under;
        return Wrapped.Fit(_wordsProbe, text, FormGrowth.Within(width, Edge), FormGrowth.Within(height, Edge), (_, lines) => (lines.Width, lines.Height + more), ClockFace.WordsWidth, ClockForms.WordsHold);
    }

    /// <summary>[S-6013] The sentence, set for the card.</summary>
    private void LayWords(double width, double height, ClockForm form)
    {
        var after = form.Shape == ClockShape.WordsLine;
        Family.Step(_words, ClockFace.Words);
        _underStep = FamilyType.Under(ClockFace.Words);
        _said = ClockFormatter.Words(Now, _config, Strings.Current);
        var set = SetWords(width, height, after ? _said + After(height) : _said, form.Under && !after);
        _words.MaxWidth = Math.Max(1, set.Width);
        _words.Inlines.Clear();
        _words.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = _said });
        if (after)
        {
            _words.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = After(height), Foreground = Family.Brush(ColourRole.TextSecondary), FontWeight = Microsoft.UI.Text.FontWeights.Normal });
        }

        _underWidth = _words.MaxWidth;
        _stack.Children.Add(_words);
        if (form.Under && !after)
        {
            AddUnder();
        }
    }

    /// <summary>[S-6025] The item on its base, the base's view laying it out; the clock's own face is hidden.</summary>
    private void LayItem()
    {
        if (_face is null)
        {
            _face = new ItemFace(_host);
            Root.Children.Add(_face);
        }

        _item.Visibility = Visibility.Collapsed;
        _face.Visibility = Visibility.Visible;
        _face.In(_config);
        _secondsDrawn = _config.DrawsSeconds;
        if (_area.Width > 0)
        {
            _face.Size(_area);
        }

        Render();
    }

    private void AddUnder()
    {
        Family.Step(_under, _underStep);
        _under.Margin = default;
        _under.MaxWidth = double.IsFinite(_underWidth) ? Math.Max(1, _underWidth) : double.PositiveInfinity;
        _stack.Children.Add(_under);
    }

    /// <summary>[S-6742] The cards on their step, side by side or one above the other, the meridiem after the last.</summary>
    private void LayFlip(ClockForm form)
    {
        var count = form.Seconds ? 3 : 2;
        if (_flipCards.Count != count)
        {
            _flipRow.Children.Clear();
            _flipCards.Clear();
            for (var i = 0; i < count; i++)
            {
                var card = new FlipCard();
                _flipCards.Add(card);
                _flipRow.Children.Add(card.Root);
            }
        }

        var step = ClockFace.Step;
        foreach (var card in _flipCards)
        {
            card.Split = _fitted.Scale >= ClockForms.SplitFrom;
            card.Lay(new FlipPlan(step, FlipRules.CardWidth(step, ClockFace.Figures), form.Under));
        }

        _flipRow.Orientation = form.Stacked ? Orientation.Vertical : Orientation.Horizontal;
        Family.Step(_flipMeridiem, form.Shape == ClockShape.Line ? ClockForms.LineStep(cards: true) : FamilyType.Unit(step));
        _flipMeridiem.VerticalAlignment = form.Shape == ClockShape.Line ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        _flipLine.Children.Add(_flipRow);
        if (form.Meridiem)
        {
            _flipLine.Children.Add(_flipMeridiem);
        }
    }

    /// <summary>
    /// [S-6743] The dial, its line under it; [S-20765] in a card far from square the time in figures beside it or under it, its
    /// line with them. Over <see cref="ClockForms.DialWhole"/> it is planned at that side and drawn larger as one, so its marks
    /// and hands grow with it; under it, at its size, so its hairlines stay hairlines.
    /// </summary>
    private void LayDial(double width, double height, ClockForm form, ClockFigure figure)
    {
        var side = ClockFace.DialSide * _fitted.Scale;
        var larger = Math.Max(1, side / ClockForms.DialWhole);
        SizeDial(Math.Floor(side / larger));
        _underWidth = width / larger;
        _dialLine.Orientation = form.Shape == ClockShape.DialRow ? Orientation.Horizontal : Orientation.Vertical;
        _dialLine.Children.Add(_dial);
        if (form.Shape == ClockShape.Dial)
        {
            _dialLine.Spacing = ClockFace.DialGap;
            if (form.Under)
            {
                _underStep = FamilyType.Body;
                Family.Step(_under, _underStep);
                _under.Margin = default;
                _under.VerticalAlignment = VerticalAlignment.Center;
                _under.MaxWidth = _underWidth;
                _dialLine.Children.Add(_under);
            }
        }
        else
        {
            // The figures as large as the room the dial leaves draws them, on one line or stood up.
            var room = ClockForms.DialRoom(side, width, height, form.Shape);
            var time = form.Under ? ClockForms.Plain(figure) : ClockForms.Plain(figure) with { Line = 0 };
            var fit = ClockForms.Fit(time, room.Width, room.Height, FormGrowth.NoInset);
            var need = ClockForms.Need(time, fit.Form);
            _dialLine.Spacing = Math.Max(0, (form.Shape == ClockShape.DialRow ? width - room.Width : height - room.Height) - side) / larger;
            _figures.Width = Math.Max(1, Math.Min(room.Width, need.Width * fit.Scale) / larger);
            _figures.Height = Math.Max(1, Math.Min(room.Height, need.Height * fit.Scale) / larger);
            _figures.Most = fit.Held ? fit.Scale / larger : double.PositiveInfinity;
            _underWidth = room.Width / Math.Max(0.01, fit.Scale);
            _figures.Parts.Add(LayTime(fit.Form));
            _dialLine.Children.Add(_figuresBox);
        }

        _stack.Children.Add(_dialLine);
    }

    /// <summary>[S-20765] The box of the figures with a dial: their ink fills it, whatever scale they are drawn at in it (read through them, their lines' room at their own size stood the face off its middle).</summary>
    private sealed partial class Filled : Grid, IInked
    {
        public LineInk Ink => LineInk.None;

        public bool IsRow => false;
    }

    /// <summary>[S-1484] Left, centre or right ([S-6583]) for the face and every line of it.</summary>
    private void ApplyAlignment()
    {
        var horizontal = Aligned.Horizontal(_align);
        var text = Aligned.Text(_align);
        _stack.HorizontalAlignment = horizontal;
        _fit.Align = _align;
        _words.TextAlignment = text;
        _words.HorizontalAlignment = horizontal;
        _flipLine.HorizontalAlignment = horizontal;
        _dial.HorizontalAlignment = horizontal;

        _under.HorizontalAlignment = horizontal;
        _under.TextAlignment = text;
    }

    // -----------------------------------------------------------------------------------------
    // Analog face
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-6743] Size the dial; rebuilt only when the diameter changed (a tick moves three transforms).</summary>
    private void SizeDial(double diameter)
    {
        if (!_area.IsMeasured || !double.IsFinite(diameter) || diameter < 1)
        {
            _dial.Children.Clear();
            _secondHand = null;
            _dialDiameter = 0;
            return;
        }

        if (Math.Abs(diameter - _dialDiameter) < 1)
        {
            if (_secondHand is not null)
            {
                _secondHand.Visibility = _dialSeconds ? Visibility.Visible : Visibility.Collapsed;
            }

            return;
        }

        _dialDiameter = diameter;
        BuildDial(diameter);
    }

    /// <summary>
    /// [S-6743] The dial from the family's strokes and roles: the rim a hairline in the control stroke, twelve
    /// hour marks (stroke 2, secondary) and from 160 the minute marks (hairline, tertiary), the hour hand a
    /// track (4) and the minute hand a stroke (2) in the primary role, round, the second hand a stroke in the
    /// accent (the dial's one moving meter), the hub an 8 dot in the primary role.
    /// </summary>
    private void BuildDial(double diameter)
    {
        _dial.Children.Clear();
        _dial.Width = diameter;
        _dial.Height = diameter;
        var radius = diameter / 2;
        var hand = Family.Brush(ColourRole.TextPrimary);

        var rim = new Ellipse
        {
            Width = diameter - FamilyShape.Hairline,
            Height = diameter - FamilyShape.Hairline,
            Stroke = Family.Brush(ColourRole.ControlStroke),
            StrokeThickness = FamilyShape.Hairline,
        };

        Canvas.SetLeft(rim, FamilyShape.Hairline / 2);
        Canvas.SetTop(rim, FamilyShape.Hairline / 2);
        _dial.Children.Add(rim);

        // Sixty marks is the real Windows dial, but under 160 they are closer together than they are long.
        var minutes = diameter >= 160;

        // [S-15815] Under 64 twelve marks crowd into a star: a small dial keeps the quarters (12, 3, 6, 9) alone.
        var hours = diameter >= ClockFace.DialAllHours;
        var outer = radius - (FamilyShape.Hairline * 3);
        var hourMark = Family.Brush(ColourRole.TextSecondary);
        var minuteMark = Family.Brush(ColourRole.TextTertiary);

        for (var mark = 0; mark < 60; mark++)
        {
            var onHour = mark % 5 == 0;
            if ((!onHour && !minutes) || (onHour && !hours && mark % 15 != 0))
            {
                continue;
            }

            var angle = mark * 6 * Math.PI / 180;
            var length = onHour ? Math.Max(FamilySpace.S1, radius * 0.10) : Math.Max(FamilyShape.Stroke, radius * 0.04);
            var inner = outer - length;

            _dial.Children.Add(new Line
            {
                X1 = radius + (Math.Sin(angle) * inner),
                Y1 = radius - (Math.Cos(angle) * inner),
                X2 = radius + (Math.Sin(angle) * outer),
                Y2 = radius - (Math.Cos(angle) * outer),
                Stroke = onHour ? hourMark : minuteMark,
                StrokeThickness = onHour ? FamilyShape.Stroke : FamilyShape.Hairline,
            });
        }

        // Fresh transforms each rebuild: a transform with two owners is a rotation applied twice.
        _hourRotation = new RotateTransform();
        _minuteRotation = new RotateTransform();
        _secondRotation = new RotateTransform();

        AddHand(hand, radius * 0.50, FamilyShape.Track, 0, _hourRotation, radius);
        AddHand(hand, radius * 0.74, FamilyShape.Stroke, 0, _minuteRotation, radius);
        _secondHand = AddHand(Family.Brush(ColourRole.Accent), radius * 0.80, FamilyShape.Stroke, radius * 0.16, _secondRotation, radius);
        _secondHand.Visibility = _dialSeconds ? Visibility.Visible : Visibility.Collapsed;

        // [S-15815] The hub a fifth of a small dial at most, so its hands still show round it.
        var side = Math.Min(FamilySpace.S2, diameter / 5);
        var hub = new Ellipse { Width = side, Height = side, Fill = hand };
        Canvas.SetLeft(hub, radius - (side / 2));
        Canvas.SetTop(hub, radius - (side / 2));
        _dial.Children.Add(hub);
    }

    /// <summary>One hand: a round bar standing up from the centre, turned about where it meets the hub; <paramref name="tail"/> carries on past it.</summary>
    private Rectangle AddHand(Brush brush, double length, double thickness, double tail, RotateTransform rotation, double centre)
    {
        var bar = new Rectangle
        {
            Width = thickness,
            Height = length + tail,
            RadiusX = FamilyShape.Round(thickness, length + tail),
            RadiusY = FamilyShape.Round(thickness, length + tail),
            Fill = brush,
            RenderTransformOrigin = new Point(0.5, length / (length + tail)),
            RenderTransform = rotation,
        };

        Canvas.SetLeft(bar, centre - (thickness / 2));
        Canvas.SetTop(bar, centre - length);
        _dial.Children.Add(bar);
        return bar;
    }

    // -----------------------------------------------------------------------------------------
    // Ticking
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-52] Every second only while seconds are drawn (a readout that folded them away at a small size does not wake for them).</summary>
    private void Resubscribe()
    {
        if (!_tick.Set(_ticker, _secondsDrawn ? TimeSpan.FromSeconds(1) : TimeSpan.FromMinutes(1), Render))
        {
            Render();
        }
    }

    private void Render()
    {
        var now = Now;
        var locale = Strings.Current;
        if (_config.OnBase is { } on)
        {
            var use24Hour = RegionFormat.Current.Use24Hour;
            _face?.Show(ClockItem.Item(now, _config, on, locale, use24Hour), new ItemDraw([], ClockItem.ShapeOn(_config, on, locale, use24Hour)));
            return;
        }

        var reading = ClockFormatter.Read(now, _config, locale, RegionFormat.Current.Use24Hour);

        // [S-14201] New words or figures may ink higher or lower in the same box (a descender in the line under): the fit
        // places the face on its ink again, which XAML does not do while its size stays.
        _fit.Refit();

        var under = _fitted.Form.Under ? Line(now, locale) : null;
        if (_under.Text != (under ?? string.Empty))
        {
            _under.Text = under ?? string.Empty;
        }

        var form = _fitted.Form;
        if (form.HasWords)
        {
            var words = ClockFormatter.Words(now, _config, locale);
            if (words != _said)
            {
                Lay();
                return;
            }

            return;
        }

        if (form.Cards)
        {
            var cards = reading.Time.Split(':');
            for (var i = 0; i < _flipCards.Count && i < cards.Length; i++)
            {
                _flipCards[i].Show(cards[i], IsLoaded);
            }

            _flipMeridiem.Text = reading.Meridiem ?? string.Empty;
            return;
        }

        if (form.HasDial)
        {
            _hourRotation.Angle = reading.HourAngle;
            _minuteRotation.Angle = reading.MinuteAngle;
            _secondRotation.Angle = reading.SecondAngle;
            if (form.Shape == ClockShape.Dial)
            {
                return;
            }
        }

        // [S-6741] The digits: one line, or the hours over the minutes (over the seconds); a part the plan folded away is not drawn.
        var parts = reading.Time.Split(':');
        var shown = _digits.Seconds ? parts : parts[..Math.Min(2, parts.Length)];
        var value = string.Join(_digits.Stacked ? "\n" : ":", shown);
        var unit = _digits.Meridiem && reading.Meridiem is not null ? " " + reading.Meridiem : string.Empty;
        _readout.Show(value, unit, _digits.Under ? Line(now, locale) : null);
    }

    /// <summary>[S-6741] The one line under the face, as its room holds it.</summary>
    private string? Line(DateTimeOffset now, Locale locale) => ClockFace.Under(_underWidth, Drawn, _label, Offset(now, locale));

    /// <summary>The same line whole.</summary>
    private string? WholeLine(DateTimeOffset now, Locale locale) => ClockFace.Under(double.PositiveInfinity, _ => 0, _label, Offset(now, locale));

    private string? Offset(DateTimeOffset now, Locale locale)
        => _config.OffsetMode != ClockOffsetMode.None ? ClockFormatter.OffsetLine(now, _config, locale) : null;

    /// <summary>[S-6741] A line under as it is drawn on its step: its width, measured.</summary>
    private double Drawn(string text)
    {
        Family.Step(_underProbe, _underStep);
        _underProbe.Text = text;
        _underProbe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return _underProbe.DesiredSize.Width;
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _light.Set(false);
        _tick.Dispose();
    }
}
