using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-14930]..[S-14935] The one face of every text widget (owner, 2026-11-21: "for text like the rain in x minutes or the
/// song name or album name make a shared class in the background that all of those widgets use. similar to how the metric
/// one works"): the kind's glyph leading its line where the kind has one, and its text on the Title step (a detail's
/// regular, secondary), wrapped to its card and filling it ([S-20761], <see cref="TextForms"/>). One block in the family's inset,
/// scaled as one (<see cref="ReadingFit"/>, WR-7, WR-14) until its ink fills the card's height or the width stops it, standing
/// at the card's content alignment across ([S-6583]) and centred on the other axis (owner, 2026-11-19, of the one-line
/// faces: "Centred is fine"); a text the card holds only under the legibility floor is cut at a word. The whole text is one item, the card edge to edge, lit under
/// the pointer where it opens something ([S-14935], <see cref="ItemLight"/>); a click, Enter and the card menu's first line
/// open its kind's source. Without a text the face stays: the kind's words for none, else "--", drawn unavailable
/// ([S-14932], [S-15713]), and a card with the room says why in one Caption line at its foot ([S-15710]); a text kept
/// through a failed refresh, or a failure with none, is the status's problem glyph's ([S-15711]). A family subclasses it
/// for its data and hands each read to <see cref="Present"/>; the face, its fit and what a click opens are this base's alone.
/// </summary>
public abstract partial class TextView : Grid, IWidgetView, IWidgetOpens, IWidgetContextActions, IWidgetSizeAware, IWidgetKeys,
    IWidgetCorners, IWidgetAligned, IWidgetSurfaceAware, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    /// <summary>[S-20055] Its fill reaches the card's edges, its words stand inside it; [S-20768] on a Transparent ground they fill the whole card.</summary>
    public ContentInset Inset => _bare ? ContentInset.None : ContentInset.Face;

    /// <summary>[S-20768] A Transparent card has no top inset to give.</summary>
    public bool OwnsTopEdge => _bare;

    /// <summary>[S-20768] Whether it stands on no card.</summary>
    private bool _bare;

    /// <summary>[S-20768] The ground it stands on changed.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var bare = ground == WidgetGround.Transparent;
        if (bare == _bare)
        {
            return;
        }

        _bare = bare;
        _item.Margin = bare ? default : ListEdge.Margin;
        _status.StandAt(bare ? FamilySpace.S1 : null, bare ? FamilySpace.S1 : null);
        Lay();
    }

    /// <summary>The words' inset from the card's edges.</summary>
    private double Edge => _bare ? 0 : FamilySpace.Inset;

    private const string Scope = "texts";

    private readonly IWidgetHost _host;
    private readonly TextKind _kind;
    private readonly KitStatus _status;

    /// <summary>[S-14935] The text's one item: the card from its top edge to its foot, side to side, the face inside it.</summary>
    private readonly Border _item = new();
    private readonly Face _face = new();
    private readonly ItemLight _light;

    /// <summary>[S-14930] The block (the lead and the line), scaled as one in the card's inset.</summary>
    private readonly ReadingFit _fit = new();
    private readonly StackPanel _block = new() { Orientation = Orientation.Horizontal };
    private FontIcon? _lead;

    /// <summary>[S-20762] The block's box, turned a quarter in a column its words are too wide for.</summary>
    private readonly Turned _turned;

    /// <summary>[S-20761] The form the card holds, and the glyph the least card shows in the text's place.</summary>
    private TextForm? _form;
    private FontIcon? _glyph;

    /// <summary>[S-20760] The text and its line under measured off the face, for the width they are set at (never drawn).</summary>
    private readonly TextBlock _probe = new();
    private readonly TextBlock _underProbe = new();

    /// <summary>[S-14934] The lead's box (the line's height, the glyph gap after it); null while the face has no lead.</summary>
    private Border? _leadBox;
    private readonly TextBlock _text;

    /// <summary>[S-15710] Why there is no text, one Caption line at the card's foot where the card has the room.</summary>
    private readonly TextBlock _why = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>[S-14937] The second, quieter line under the text, a part of the block while the face has one.</summary>
    private readonly TextBlock _under = Family.Text(TextRules.UnderStep, ColourRole.TextSecondary);

    /// <summary>[S-14939] The mark over the text, a part of the block while the face has one.</summary>
    private FontIcon? _mark;

    /// <summary>[S-14937]..[S-14939] The face's parts: its kind's until the family hands its own (<see cref="Shape"/>).</summary>
    private TextFace _faceParts;

    /// <summary>[S-14945] The step a press and the arrow keys take between the family's texts; null: a press opens the source.</summary>
    private Action<int>? _step;

    /// <summary>[S-14931] The text whole, of which the card may draw the start (<see cref="_text"/>).</summary>
    private string _words = string.Empty;

    private TextShown _shown = TextShown.None();
    private WidgetConfig? _config;

    /// <summary>[S-15712] The config a click opens for in place of the card's: a preview's sample place; null for the card's.</summary>
    private WidgetConfig? _openFor;
    private IWidgetSurface? _surface;
    private WidgetArea _area;
    private ContentAlign _align = ContentAlign.Left;
    private bool _hidden;

    // [S-12813] The status glyph's width over the card's top end corner while it shows (0: none).
    private double _statusRoom;

    // [S-15710] Why there is no text, while there is none and a reason is given.
    private string? _whyText;

    // [S-15713] Whether the face draws "--" for a reading it does not have.
    private bool _dashes;

    // [S-15721] Whether the status mark gives the why beside the face its room.
    private bool _markYields;

    /// <param name="host">The card's host: the status glyph's account link, the launcher a click opens through.</param>
    /// <param name="kind">The kind: its glyph, its lines, its tone, its words for none and what it opens.</param>
    protected TextView(IWidgetHost host, TextKind kind)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        _kind = kind ?? throw new ArgumentNullException(nameof(kind));
        _faceParts = TextFace.Of(kind);
        _status = new KitStatus(host);

        // [S-14935] The item stands on the card's top edge as a list's first row does, and runs to its foot.
        ItemMark.Mark(_item);
        ListEdge.Apply(_item);
        _light = new ItemLight(_item);
        _item.Child = _face;
        _face.Room = width =>
        {
            _statusRoom = width;
            Lay();
        };

        // [S-14934] The lead: the kind's glyph at the step's size, in a box of the first line's height so it stands on that
        // line (its ink counts as the line's, Ink), the glyph gap after it.
        var step = TextRules.StepOf(kind.Tone);
        if (kind.Lead)
        {
            _lead = Family.Glyph(kind.Glyph, step.FontSize, ColourRole.TextSecondary);
            _lead.VerticalAlignment = VerticalAlignment.Center;
            _leadBox = new Border
            {
                Child = _lead,
                Height = step.LineHeight,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0),
            };
            _block.Children.Add(_leadBox);
        }

        _text = Family.Text(step, Role(available: true));
        _text.TextTrimming = TextTrimming.WordEllipsis;
        _text.TextWrapping = TextWrapping.Wrap;
        _block.Children.Add(_text);
        _fit.Parts.Add(_block);
        _fit.Margin = new Thickness(FamilySpace.Inset);
        _turned = new Turned(new Grid { Children = { _fit } });
        _face.Children.Add(_turned);

        // [S-15710] The why's lines: at the foot of the inset, as wide as it, wrapped, the last cut at a word; never a target of its own.
        _why.TextWrapping = TextWrapping.Wrap;
        _why.TextTrimming = TextTrimming.WordEllipsis;
        _why.VerticalAlignment = VerticalAlignment.Bottom;
        _why.IsHitTestVisible = false;
        _why.Visibility = Visibility.Collapsed;
        _face.Children.Add(_why);

        Children.Add(_item);
        _status.Place(this);

        // [S-14945] A face that steps takes its press itself: Tapped, not the press, so the card's own drag in edit mode
        // (which captures the pointer on the press) never steps it.
        Tapped += OnTapped;
    }

    /// <summary>
    /// [S-14935] What a click opens: the kind's source for the card's config and what it shows; null for none now, and for a
    /// face whose press steps ([S-14945]: the press is one action).
    /// </summary>
    public CardOpen? Opens => _step is null && (_openFor ?? _config) is { } config && _kind.Opens is { } open ? open.Target(config, _shown) : null;

    /// <summary>[S-14935] The card menu's own lines: the line that opens the source first, then the family's.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => _kind.Opens is { } open && Opens is not null
            ? [new WidgetAction(Glyphs.Open, open.Label.Text(), () => Open()), .. OwnActions]
            : OwnActions;

    /// <summary>The family's own lines on the card menu (Refresh, where the source has one).</summary>
    protected virtual IReadOnlyList<WidgetAction> OwnActions => [];

    /// <summary>[S-14935] [S-14945] A click takes the keyboard only where a key acts: Enter opens something, or the face steps.</summary>
    public bool WantsKeys => (Opens is not null || _step is not null) && !_hidden;

    /// <summary>Whether the card is a preview (the add page's picture, a render): it reads and presses nothing of the machine.</summary>
    protected bool IsPreview => _surface?.IsPreview == true;

    public void Bind(IWidgetSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        _surface = surface;
        OnBind(surface);
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _config = config;
        Draw();
        OnAttach(ticker, config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config;
        _openFor = null;
        OnApply(config);
        Draw();
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _light.Set(false);
        OnDetach();
    }

    /// <summary>[S-14930] The card's box: the line's room in it.</summary>
    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Lay();
    }

    /// <summary>[S-6583] The block at the start, the middle or the end of the card.</summary>
    public void ApplyAlign(ContentAlign align)
    {
        _align = align;
        Lay();
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners) => _item.CornerRadius = corners;

    /// <summary>
    /// [S-14935] Enter opens the source while the card has the keyboard; [S-14945] a face that steps goes to its next text on
    /// Right, Space or Enter and to its last on Left (<see cref="TextRules.Press"/>); nothing else is the text's.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        switch (TextRules.Press(key, _step is not null && !_hidden, Opens is not null))
        {
            case TextPress.Open:
                return Open();
            case TextPress.Next:
                _step?.Invoke(1);
                return true;
            case TextPress.Previous:
                _step?.Invoke(-1);
                return true;
            default:
                return false;
        }
    }

    /// <summary>[S-14945] A click on a face that steps shows its next text, and is the face's own ([S-2004]).</summary>
    private void OnTapped(object sender, Microsoft.UI.Xaml.Input.TappedRoutedEventArgs args)
    {
        if (_step is not { } step || _hidden)
        {
            return;
        }

        args.Handled = true;
        step(1);
    }

    /// <summary>
    /// [S-14945] A press and the arrow keys step between the family's texts (<paramref name="step"/> takes +1 or -1), in
    /// place of opening its kind's source; null: they open it again. The item lights while it steps (WR-92: a click acts).
    /// </summary>
    protected void Steps(Action<int>? step)
    {
        _step = step;
        _light.Set(Opens is not null || _step is not null);
    }

    /// <summary>
    /// [S-14937]..[S-14939] The face's parts for the family's config (its lines, its line under, its mark, its set width): a
    /// family whose face changes with its config hands it on every config; never called, the face is its kind's.
    /// </summary>
    protected void Shape(TextFace face)
    {
        ArgumentNullException.ThrowIfNull(face);
        if (face == _faceParts)
        {
            return;
        }

        _faceParts = face;
        if (face.Mark is { } glyph)
        {
            _mark ??= Family.Glyph(glyph, TextRules.MarkSize, ColourRole.TextSecondary);
            _mark.Glyph = glyph;
            _mark.Width = TextRules.MarkSize;
            _mark.Height = TextRules.MarkSize;
            _mark.Margin = new Thickness(0, 0, 0, TextRules.MarkGap);
            _mark.IsHitTestVisible = false;
        }

        // [S-14946] The face's own type: its line's and its line under's steps and levels (the kind's where it has none).
        var step = TextRules.StepOf(face, _kind.Tone);
        Family.Step(_text, step);
        var under = TextRules.UnderStepOf(face);
        Family.Step(_under, under);
        _under.Foreground = Family.Brush(face.Type?.UnderLevel ?? ColourRole.TextSecondary);

        // [S-14947] The lead's own glyph, the config's: at its type's size in a box of the line's height, gone while it has none.
        if (face.Glyph is not null)
        {
            Lead(face.Glyph, face.Type?.LeadSize ?? step.FontSize, step.LineHeight);
        }

        _under.TextWrapping = TextWrapping.Wrap;
        _under.MinHeight = under.LineHeight;
        _under.IsHitTestVisible = false;

        // Its parts are composed for the card's form (Lay).
        _form = null;
        Draw();
    }

    /// <summary>
    /// [S-20761] The parts <paramref name="form"/> draws, top to bottom: the mark, the line (and its lead), the line under; or the
    /// glyph alone. The fit places each at the alignment and scales them as one.
    /// </summary>
    private void Compose(TextForm form)
    {
        if (form == _form)
        {
            return;
        }

        _form = form;
        _turned.On = form.Turned;
        if (_leadBox is not null)
        {
            _leadBox.Visibility = form.Lead ? Visibility.Visible : Visibility.Collapsed;

            // [S-20761] Before the first line, in its height; over the text, as tall as its glyph and the step gap over the capitals.
            var size = _lead?.FontSize ?? 0;
            var line = TextRules.StepOf(_faceParts, _kind.Tone);
            var around = form.Over ? 0 : Math.Max(0, (line.LineHeight - size) / 2);
            _block.Orientation = form.Over ? Orientation.Vertical : Orientation.Horizontal;
            _leadBox.Height = form.Over ? size : line.LineHeight;
            _leadBox.Padding = new Thickness(0, around, 0, around);
            _leadBox.Margin = form.Over ? new Thickness(0, 0, 0, TextRules.OverGap(line)) : new Thickness(0, 0, FamilySpace.GlyphGap, 0);
        }

        _fit.Parts.Clear();
        if (form.Shape == TextShape.Glyph)
        {
            _glyph ??= Family.Glyph(_kind.Glyph, TextRules.StepOf(_faceParts, _kind.Tone).FontSize, ColourRole.TextSecondary);
            _glyph.Glyph = _faceParts is { Lead: true, Glyph.Length: > 0 } ? _faceParts.Glyph : _kind.Glyph;

            // Fitted by its ink alone: a quotation mark inks a part of its box.
            _glyph.Margin = default;
            _glyph.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            var ink = Ink.Of(_glyph);
            _glyph.Margin = new Thickness(-ink.Left, 0, -ink.Right, 0);
            _fit.Parts.Add(_glyph);
            return;
        }

        if (form.Mark && _mark is not null)
        {
            _fit.Parts.Add(_mark);
        }

        _fit.Parts.Add(_block);
        if (form.Under)
        {
            _fit.Parts.Add(_under);
        }
    }

    /// <summary>[S-20761] The face's text and parts, measured as they are drawn.</summary>
    private TextMeasure Measured()
    {
        var step = TextRules.StepOf(_faceParts, _kind.Tone);
        var underStep = TextRules.UnderStepOf(_faceParts);
        Family.Step(_probe, step);
        Family.Step(_underProbe, underStep);
        var text = _words;
        var under = _under.Text;
        var lead = TextRules.LeadRoom(_faceParts);
        var word = _faceParts.Under && under.Length > 0 ? Wrapped.Longest(_underProbe, under) : 0;
        var underWhole = word > 0 ? Wrapped.Measure(_underProbe, under, double.PositiveInfinity).Width : 0;
        var underInk = Ink.Of(_underProbe).Ink;
        var least = Wrapped.Longest(_probe, text);
        var first = Wrapped.Measure(_probe, TextFill.First(text), double.PositiveInfinity).Width;
        var whole = Wrapped.Measure(_probe, text, double.PositiveInfinity).Width;
        var ink = Ink.Of(_probe).Ink;
        var memo = new Dictionary<double, Windows.Foundation.Size>();
        return new TextMeasure(step, _faceParts.Under ? underStep.FontSize : 0, _faceParts.Mark is not null, least, Math.Max(least, whole), (form, set) =>
        {
            if (!memo.TryGetValue(set, out var lines))
            {
                // As wide as it is drawn, not as the width it is set at asks: the scale is the one the fit reaches.
                var tall = Wrapped.Measure(_probe, text, set).Height;
                lines = new Windows.Foundation.Size(_probe.DesiredSize.Width, tall);
                memo[set] = lines;
            }

            var (width, height) = ((form.Lead && !form.Over ? lead : 0) + lines.Width, lines.Height - ink.Over);
            if (form.Over)
            {
                height += (_lead?.FontSize ?? 0) + TextRules.OverGap(step) + ink.Over;
            }

            if (form.Mark)
            {
                height += ink.Over + TextRules.MarkSize + TextRules.MarkGap;
            }

            if (!form.Under)
            {
                return (width, height - ink.Under);
            }

            var line = Wrapped.Measure(_underProbe, under, Math.Max(word, (form.Lead && !form.Over ? lead : 0) + set));
            return (Math.Max(width, line.Width), height + Math.Max(underStep.LineHeight, line.Height) - underInk.Under);
        })
        {
            Lead = lead,
            Glyph = _faceParts.Mark is not null ? TextRules.MarkSize : lead > 0 ? _lead?.FontSize ?? 0 : 0,
            Held = _faceParts.Set,
            First = first,
            UnderWhole = underWhole,
            Shrinks = !_faceParts.Under && _faceParts.Mark is null,
            Inset = _bare ? FormGrowth.NoInset : FamilySpace.InsetAt,
            Pad = TextRules.Pad(_faceParts),
            Natural = TextRules.Natural(_faceParts),
        };
    }

    /// <summary>
    /// [S-14947] The lead <paramref name="glyph"/> at <paramref name="size"/> in a box <paramref name="line"/> tall, made the
    /// first time: centred in it by the box's padding, so the ink walk (<see cref="Ink"/>) reads where the glyph's ink stands.
    /// </summary>
    private void Lead(string glyph, double size, double line)
    {
        if (_lead is null || _leadBox is null)
        {
            _lead = Family.Glyph(glyph, size, ColourRole.TextSecondary);
            _leadBox = new Border
            {
                Child = _lead,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 0, FamilySpace.GlyphGap, 0),
            };
            _block.Children.Insert(0, _leadBox);
        }

        _lead.Glyph = glyph;
        _lead.FontSize = size;
        _lead.Width = size;
        _lead.Height = size;
        _lead.VerticalAlignment = VerticalAlignment.Top;
        _leadBox.Height = line;
        var around = Math.Max(0, (line - size) / 2);
        _leadBox.Padding = new Thickness(0, around, 0, around);
    }

    /// <summary>The card's surface is known: a family that presses or reads the machine asks it whether this is a preview.</summary>
    protected virtual void OnBind(IWidgetSurface surface)
    {
    }

    /// <summary>Hold the family's data for <paramref name="config"/>, presenting what it holds at once.</summary>
    protected abstract void OnAttach(Ticker ticker, WidgetConfig config);

    /// <summary>A changed config: what the data is about may differ (another place).</summary>
    protected abstract void OnApply(WidgetConfig config);

    /// <summary>Let go of the data. Safe twice.</summary>
    protected abstract void OnDetach();

    /// <summary>[S-14931] Put one read on the face.</summary>
    protected void Present(TextShown shown)
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        Draw();
    }

    /// <summary>
    /// [S-15712] A preview's sample stands somewhere the card's config does not say (the sample place): a click opens, and the
    /// item lights, for <paramref name="config"/> until the card's config changes.
    /// </summary>
    protected void OpenFor(WidgetConfig config)
    {
        _openFor = config ?? throw new ArgumentNullException(nameof(config));
        Draw();
    }

    /// <summary>
    /// [S-1464] Paint nothing (a family's hide-when-idle), or paint again. Never in a preview card: it always draws; edit mode
    /// always shows it (the card's rule).
    /// </summary>
    protected void Hide(bool hide)
    {
        hide &= !IsPreview;
        if (hide == _hidden)
        {
            return;
        }

        _hidden = hide;
        _surface?.SetHidden(hide);
    }

    /// <summary>Another language: the family writes its text again, the face the kind's words.</summary>
    private void OnLanguage(Locale locale)
    {
        if (_config is { } config)
        {
            OnApply(config);
        }

        Draw();
    }

    private ColourRole Role(bool available)
        => !available ? ColourRole.TextDisabled : _faceParts.Type is { } type ? type.Level : _kind.Tone == TextTone.Secondary ? ColourRole.TextSecondary : ColourRole.TextPrimary;

    private void Draw()
    {
        var (text, available) = TextRules.Drawn(_shown, _kind.None?.Text() ?? string.Empty);
        _words = text;
        _text.Text = text;
        _dashes = !available && text == TextRules.NoText;
        _text.Foreground = Family.Brush(Role(available));
        if (_lead is not null)
        {
            _lead.Foreground = Family.Brush(available ? ColourRole.TextSecondary : ColourRole.TextDisabled);
        }

        // [S-14932] Why there is none is the face's tooltip; a text the card cuts is whole in its tooltip. [S-15710] It is
        // the line at the foot too where the card has the room (Lay); [S-15711] a failure the status mark's, as a stale text's.
        _whyText = !available && _shown.Why is { Length: > 0 } why ? why : null;
        ToolTipService.SetToolTip(_item, !available ? _whyText : text);
        _why.Text = _whyText ?? string.Empty;
        _status.Show(_markYields && !available ? [] : _shown.Problems, busy: false);

        // [S-14937] The line under: the read's, its line kept while it is empty (nothing moves as the texts turn).
        _under.Text = _faceParts.Under ? TextRules.Line(_shown.Under) : string.Empty;
        if (_mark is not null)
        {
            _mark.Foreground = Family.Brush(available ? ColourRole.TextSecondary : ColourRole.TextDisabled);
        }

        _light.Set(Opens is not null || _step is not null);
        Lay();

        // [S-14201] Another text may ink lower in the same box (a descender): the fit places the face on its ink again.
        _fit.Refit();
    }

    /// <summary>
    /// [S-14930] [S-14931] Lay the block in the card's inset: the line's room at the scale the box gives it, the block at the
    /// alignment across, leaving the status glyph its room at the end while one shows ([S-12813]).
    /// </summary>
    private void Lay()
    {
        // The item stands on the card's top edge: the card's box is the view's and the inset over it.
        var height = _area.IsMeasured ? _area.Height - _item.Margin.Top : 0;
        var end = Edge + _statusRoom;

        // [S-15710] The why's line takes its band at the foot; the face fills what is over it. [S-15716] A card too short for
        // it there says it beside the face, at the end, where the width holds it.
        var why = _whyText is not null && _area.IsMeasured && TextRules.SaysWhy(_area.Width, height, _faceParts.Lines);
        var band = why ? WhyBand(height) : 0;
        double? beside = null;
        var yields = false;
        if (_whyText is not null && _area.IsMeasured && !why)
        {
            // [S-15721] Beside the face the why stands for the status mark: where it fits only with the mark's room, the mark
            // gives it that room (the least card, 122 x 32, says why in words, not a badge).
            var marked = _shown.Problems.Count > 0;
            beside = Beside(height, Edge + (marked ? KitStatus.Side + FamilySpace.S2 : 0));
            if (beside is null && marked && Beside(height, Edge) is { } freed)
            {
                beside = freed;
                yields = true;
            }

            end = Edge + (yields ? 0 : _statusRoom);
        }

        if (yields != _markYields)
        {
            _markYields = yields;
            _status.Show(yields ? [] : _shown.Problems, busy: false);
        }

        _why.Visibility = why || beside is not null ? Visibility.Visible : Visibility.Collapsed;
        _why.Width = beside ?? double.NaN;
        if (beside is not null)
        {
            _why.MaxLines = Math.Max(1, (int)Math.Floor((height - (2 * FamilySpace.S1)) / FamilyType.Caption.LineHeight));
        }

        _why.HorizontalAlignment = beside is not null ? HorizontalAlignment.Right : HorizontalAlignment.Stretch;
        _why.VerticalAlignment = beside is not null ? VerticalAlignment.Center : VerticalAlignment.Bottom;
        _why.TextAlignment = beside is not null ? TextAlignment.Left : Aligned.Text(_align);
        var whyEnd = end;
        end += beside is { } taken ? taken + FamilySpace.ColumnGap : 0;
        _text.TextAlignment = Aligned.Text(_align);
        _under.TextAlignment = Aligned.Text(_align);

        // [S-20761] The form the room over the why and before the status mark holds: its lines' width, its scale, its insets.
        var side = end - Edge;
        var plan = _area.IsMeasured
            ? TextForms.Fit(Measured(), Math.Max(1, _area.Width - side), Math.Max(1, height - band))
            : new TextPlan(new TextForm(TextShape.Upright, _faceParts.Mark is not null, _faceParts.Under, _faceParts.Lead), _faceParts.Set > 0 ? _faceParts.Set : double.PositiveInfinity, 1, 0, FamilySpace.Inset, TextRules.Over(_faceParts));
        Compose(plan.Form);
        _fit.Align = plan.Form.Shape == TextShape.Glyph ? ContentAlign.Center : _align;
        _text.MaxLines = plan.Lines;
        _text.MaxWidth = plan.Set > 0 ? plan.Set : 1;
        if (plan.Form.Shape == TextShape.Upright && _area.IsMeasured && !plan.Set.Equals(_faceParts.Set))
        {
            // As wide as its lines were measured: at the width that just holds them a rounded one would break once more.
            _text.MaxWidth = Math.Max(_text.MaxWidth, Wrapped.Measure(_probe, _words, plan.Set).Width);
        }

        // [S-20761] A cut text ends before the first word no line holds; one that starts with such a word is cut inside it.
        var drawn = plan.Form.Cuts ? TextFill.Held(_words, word => Wrapped.Measure(_probe, word, double.PositiveInfinity).Width <= plan.Set + LayoutMath.Tolerance) : _words;
        var broken = drawn.Length == 0;
        if (plan.Form.Shape == TextShape.Cut && !broken)
        {
            // Ended here at a word its last line holds with the ellipsis: XAML cuts inside a word that stands alone there.
            _text.MaxWidth = plan.Set + 1;
            var tall = (plan.Lines + 0.5) * TextRules.StepOf(_faceParts, _kind.Tone).LineHeight;
            bool Fits(string words) => Wrapped.Measure(_probe, words, plan.Set + 1).Height <= tall;
            bool Stands(string last) => Wrapped.Measure(_probe, last, double.PositiveInfinity).Width <= plan.Set + 2;
            if (!Fits(drawn) && TextFill.Cut(drawn, Fits, Stands) is { Length: > 0 } cut)
            {
                drawn = cut;
            }
        }

        _text.Text = broken ? _words : drawn;
        _text.TextWrapping = broken || plan.Form.Turned ? TextWrapping.NoWrap : TextWrapping.Wrap;
        _text.TextTrimming = broken ? TextTrimming.CharacterEllipsis : TextTrimming.WordEllipsis;
        if (plan.Form is { Under: true, Cuts: true })
        {
            (_under.MaxLines, _under.TextTrimming, _under.MaxWidth) = (1, TextTrimming.WordEllipsis, plan.Set + (plan.Form is { Lead: true, Over: false } ? TextRules.LeadRoom(_faceParts) : 0));
        }
        else if (plan.Form.Under)
        {
            (_under.MaxLines, _under.TextTrimming) = (0, TextTrimming.None);
            _under.MaxWidth = Math.Max(Wrapped.Longest(_underProbe, _under.Text), plan.Set + (plan.Form is { Lead: true, Over: false } ? TextRules.LeadRoom(_faceParts) : 0));
        }

        // [S-15713] "--" is drawn at the scale the line it stands for has in the room, never blown up by its thin ink.
        _fit.Most = _dashes && _area.IsMeasured && !plan.Form.Cuts ? TextRules.DashScale(height - (2 * FamilySpace.InsetAt(height)) - band, _faceParts.Lines)
            : _area.IsMeasured && plan.Form.Shape != TextShape.Glyph ? plan.Scale * (plan.Form.Shape == TextShape.Upright ? Rounded : 1)
            : double.PositiveInfinity;

        // [S-16445] With its why at the foot the face stands on the why's line, the two one block centred in the card (WR-7:
        // the reading and its line stay together; WR-1: the height left shared alike over and under, never between them: a
        // 240 x 200 card stood its name 45 down and 47 over its why).
        var spare = 0.0;
        if (why)
        {
            _block.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            var ink = Ink.Of(_block);
            spare = WhyLine.Spare(_area.Width - Edge - end, height - (2 * Edge) - band, ink.Width, ink.Height - ink.Ink.Over - ink.Ink.Under, _fit.Most);
        }

        _fit.Foot = why;
        _fit.Margin = plan.Form.Turned
            ? new Thickness(plan.Along + _statusRoom, plan.Across, plan.Along + band, plan.Across + beside.GetValueOrDefault())
            : new Thickness(plan.Along, plan.Across, plan.Along + side, plan.Across + band + spare);
        _why.Margin = beside is not null ? new Thickness(0, 0, whyEnd, 0) : new Thickness(Edge, 0, Edge, Edge + spare);
    }

    /// <summary>[S-20766] What the measured lines' rounding takes of a whole text's size: the fit draws it as large as its ink fills the room.</summary>
    private const double Rounded = 1.01;

    /// <summary>[S-15710] The why's lines and their gap at the foot of a card <paramref name="height"/> tall: larger in a large card, wrapped, as many as leave the face its line.</summary>
    private double WhyBand(double height)
    {
        var step = TextRules.WhyStep(_area.Width, height);
        Family.Step(_why, step);
        _why.Width = double.NaN;
        _why.Visibility = Visibility.Visible;
        _why.MaxLines = Math.Max(1, (int)Math.Floor((height - (2 * Edge) - FamilySpace.S2 - TextRules.Step.LineHeight) / step.LineHeight));
        _why.Margin = default;
        _why.Measure(new Windows.Foundation.Size(Math.Max(1, _area.Width - (2 * Edge)), double.PositiveInfinity));
        return Math.Max(step.LineHeight, _why.DesiredSize.Height) + WhyLine.Band - FamilyType.Caption.LineHeight;
    }

    /// <summary>
    /// [S-15716] The why's width beside the face in a card <paramref name="height"/> tall whose face ends <paramref name="end"/>
    /// in from its end edge: what the width leaves after the face as drawn ("--" at its scale, <see cref="TextRules.DashScale"/>).
    /// </summary>
    private double? Beside(double height, double end)
    {
        var infinite = new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity);
        Family.Step(_why, FamilyType.Caption);
        _why.Width = double.NaN;
        _why.Visibility = Visibility.Visible;
        _why.Measure(infinite);
        var sentence = _why.DesiredSize.Width - _why.Margin.Left - _why.Margin.Right;
        var max = _text.MaxWidth;
        _text.Text = _words;
        _text.MaxWidth = double.PositiveInfinity;
        _text.Measure(infinite);
        var face = _text.DesiredSize.Width * (_dashes ? TextRules.DashScale(height - (2 * FamilySpace.Inset), _faceParts.Lines) : 1);
        _text.MaxWidth = max;
        return TextRules.WhyBeside(_area.Width - Edge - end, height, face + TextRules.LeadRoom(_faceParts.Lead), sentence);
    }

    /// <summary>
    /// [S-12813] The face: the status glyph over the card's top end corner tells it its width (<see cref="IStatusRoom"/>), so
    /// the block leaves it room.
    /// </summary>
    private sealed partial class Face : Grid, IStatusRoom
    {
        public Action<double>? Room { get; set; }

        public void StatusRoom(double width) => Room?.Invoke(width);
    }

    /// <summary>[S-14935] Open the source through the host's launcher; said in the log where nothing opened.</summary>
    private bool Open()
    {
        if (Opens is not { } target)
        {
            return false;
        }

        var outcome = _host.Launcher.OpenCard(target);
        if (outcome != LaunchOutcome.Opened)
        {
            Log.Warn(Scope, $"{_kind.Id}: opening its source opened nothing ({outcome})");
        }

        return true;
    }
}
