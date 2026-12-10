using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Message;

/// <summary>
/// [S-18670] [S-18671] The message base's view (owner, 2026-12-10, WR-44: "it should show a separate base design of the error
/// message or of the setup prompt"; WR-52: "V3 Stacked centred"). In place of a widget's face, never beside it: the kind's glyph,
/// the sentence, its detail line, its one action, laid by <see cref="MessageLayout"/> in the whole card (the stack, the row, the
/// line), the sentence and its lines whole in the tooltip. Its tone is the record's kind: a problem's glyph in the caution role, a
/// set-up's action the accent main action, a quiet one (empty, turned off, loading) neither. It stands on the card's top edge
/// (<see cref="ListEdge"/>) and keeps the inset inside itself, so it is laid in the card's whole box; the renders' layout JSON
/// names it by its type ([S-18675]). A widget hands it an <see cref="ItemListState"/>.
/// </summary>
public sealed partial class MessageView : Panel
{
    private readonly FontIcon _glyph = Family.Glyph(string.Empty, MessageLayout.Glyph, ColourRole.TextTertiary);
    private readonly TextBlock _sentence = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
    private readonly TextBlock _detail = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private Button? _action;
    private Button? _small;
    private ItemListState? _state;

    public MessageView()
    {
        // Laid in the card's whole box: on its top edge, the inset kept inside.
        Margin = ListEdge.Margin;
        VerticalAlignment = VerticalAlignment.Stretch;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        // The tooltip over the whole message; only the action takes a press.
        Background = Family.Brush(ColourRole.Clear);
        foreach (var text in new[] { _sentence, _detail })
        {
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.TextWrapping = TextWrapping.NoWrap;
            text.MaxLines = 1;
        }

        Children.Add(_glyph);
        Children.Add(_sentence);
        Children.Add(_detail);
        Visibility = Visibility.Collapsed;
    }

    /// <summary>The message shown (null: none).</summary>
    public ItemListState? State => _state;

    /// <summary>The layout as last measured (for the renders' layout JSON).</summary>
    public MessageLay? Laid { get; private set; }

    /// <summary>What the last measure read of the parts' natural widths (the renders' layout JSON judges the cuts by it).</summary>
    public MessageMeasure Measured { get; private set; }

    /// <summary>Say <paramref name="state"/> in place of the face.</summary>
    public void Show(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var same = _state is { } was && was.Kind == state.Kind && was.Glyph == state.Glyph && was.Sentence == state.Sentence
            && was.Detail == state.Detail && was.Action?.Label == state.Action?.Label;
        _state = state;
        if (!same)
        {
            var look = StatusRules.Look(state.Kind);
            _glyph.Glyph = state.Glyph;
            _glyph.Foreground = Family.Brush(look.Glyph);
            _sentence.Text = state.Sentence;
            _sentence.Foreground = Family.Brush(state.Kind == StatusKind.Empty ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            _detail.Text = state.Detail ?? string.Empty;
            Buttons(state, look.MainAction);
        }

        ToolTipService.SetToolTip(this, state.Tooltip);
        Visibility = Visibility.Visible;
        InvalidateMeasure();
    }

    /// <summary>Say <paramref name="sentence"/> as a <paramref name="kind"/> message led by <paramref name="glyph"/>, with its one action when it has one.</summary>
    public void Show(StatusKind kind, string glyph, string sentence, string? action = null, Action? run = null, IReadOnlyList<string>? details = null)
        => Show(new ItemListState(kind, glyph, sentence, action is not null && run is not null ? new ItemStateAction(action, run) : null, details));

    /// <summary>Whether a message stands in place of the face.</summary>
    public bool Shown => _state is not null && Visibility == Visibility.Visible;

    /// <summary>Nothing to say: the face is the widget's again.</summary>
    public void Hide()
    {
        Visibility = Visibility.Collapsed;
        _state = null;
    }

    /// <summary>The action as the row's and the stack's button and as a line's small one; only the one the form uses shows.</summary>
    private void Buttons(ItemListState state, bool main)
    {
        foreach (var gone in new[] { _action, _small })
        {
            if (gone is not null)
            {
                Children.Remove(gone);
            }
        }

        _action = null;
        _small = null;
        if (state.Action is not { } action)
        {
            return;
        }

        _action = ControlsBlock.TextButton(action.Label, main, () => _state?.Action?.Run());
        _small = ControlsBlock.TextButton(action.Label, main, () => _state?.Action?.Run());
        // [S-18648] A line's action is the thin row item's button (WR-45): one metric.
        var small = ItemLayout.ActionButton(ItemStyle.ColumnList);
        _small.Height = small.Height;
        _small.Padding = new Thickness(small.Padding, 0, small.Padding, 0);
        _small.FontSize = small.Type.FontSize;
        if (_small.Content is TextBlock words)
        {
            Family.Step(words, small.Type);
        }

        foreach (var button in new[] { _action, _small })
        {
            AutomationProperties.SetHelpText(button, state.Sentence);
            Children.Add(button);
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var height = double.IsFinite(availableSize.Height) ? availableSize.Height : 0;
        if (_state is null)
        {
            return new Size(width, height);
        }

        Measured = Measures();
        var lay = MessageLayout.Lay(width, height, Measured);
        Laid = lay;

        _glyph.FontSize = lay.GlyphSize;
        _glyph.Width = lay.GlyphSize;
        _glyph.Height = lay.GlyphSize;
        _glyph.Measure(Of(lay.Glyph));

        var stacked = lay.Form == MessageForm.Stack;
        _sentence.TextWrapping = lay.SentenceLines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        _sentence.MaxLines = lay.SentenceLines;
        _sentence.TextAlignment = stacked ? TextAlignment.Center : TextAlignment.Left;
        _sentence.Measure(Of(lay.Sentence));

        Family.Step(_detail, lay.Form == MessageForm.Line ? FamilyType.Body : FamilyType.Caption);
        _detail.TextAlignment = stacked ? TextAlignment.Center : TextAlignment.Left;
        _detail.Measure(Of(lay.Detail));

        _action?.Measure(lay.Form == MessageForm.Line ? default : Of(lay.Action));
        _small?.Measure(lay.Form == MessageForm.Line ? Of(lay.Action) : default);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Laid is not { } lay || _state is null)
        {
            return finalSize;
        }

        _glyph.Arrange(Rect(lay.Glyph));
        _sentence.Arrange(Rect(lay.Sentence));
        _detail.Arrange(Rect(lay.Detail));
        // Shown or not by opacity, never collapsed: the next measure reads every part's natural width.
        Show(_detail, lay.Detail.Width > 0);
        var line = lay.Form == MessageForm.Line;
        if (_action is not null)
        {
            Show(_action, !line);
            _action.Arrange(line ? default : Rect(lay.Action));
        }

        if (_small is not null)
        {
            Show(_small, line);
            _small.Arrange(line ? Rect(lay.Action) : default);
        }

        Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
        return finalSize;
    }

    /// <summary>Each part on one line at its type, the way the layout reads them.</summary>
    private MessageMeasure Measures()
    {
        var sentence = Natural(_sentence, FamilyType.Body);
        var detail = _detail.Text.Length > 0 ? Natural(_detail, FamilyType.Caption) : 0;
        var lineDetail = _detail.Text.Length > 0 ? Natural(_detail, FamilyType.Body) : 0;
        return new MessageMeasure(sentence, detail, lineDetail, ButtonWidth(_action), ButtonWidth(_small));
    }

    private static double Natural(TextBlock text, TypeStep step)
    {
        Family.Step(text, step);
        text.TextWrapping = TextWrapping.NoWrap;
        text.MaxLines = 1;
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(text.DesiredSize.Width);
    }

    private static double ButtonWidth(Button? button)
    {
        if (button is null)
        {
            return 0;
        }

        button.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(button.DesiredSize.Width);
    }

    private static void Show(UIElement part, bool shown)
    {
        part.Opacity = shown ? 1 : 0;
        part.IsHitTestVisible = shown;
    }

    private static Size Of(DipRect box) => new(Math.Max(0, box.Width), Math.Max(0, box.Height));

    private static Rect Rect(DipRect box) => new(box.X, box.Y, Math.Max(0, box.Width), Math.Max(0, box.Height));
}
