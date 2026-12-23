using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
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
        Tell(this);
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
        Tell(this);
    }

    /// <summary>[S-20791] What the message stands in, told as it comes and goes: a widget too small for its items shows it in the whole card.</summary>
    private static void Tell(MessageView message)
    {
        static DependencyObject? Up(DependencyObject node)
            => Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node) ?? (node as FrameworkElement)?.Parent;

        for (var node = Up(message); node is not null; node = Up(node))
        {
            if (node is IHoldsMessage holder)
            {
                holder.Message(message, message.Shown);
                return;
            }
        }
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

        // [S-20790] A failed load whose words do not fit says so with the warning mark, not with its kind's glyph.
        _glyph.Glyph = lay.Form == MessageForm.Icon && _state.Kind == StatusKind.Problem ? Glyphs.Warning : _state.Glyph;
        _grown.ScaleX = _grown.ScaleY = lay.Scale;
        if (lay.GlyphSize > 0)
        {
            _glyph.FontSize = _glyph.Width = _glyph.Height = lay.GlyphSize / lay.Scale;
        }

        _glyph.Measure(Of(lay.Glyph, lay.Scale));

        var centred = lay.Form is MessageForm.Stack or MessageForm.Text;
        _sentence.TextWrapping = lay.SentenceLines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        _sentence.MaxLines = Math.Max(1, lay.SentenceLines);
        _sentence.TextAlignment = centred ? TextAlignment.Center : TextAlignment.Left;
        _sentence.Measure(Of(lay.Sentence, lay.Scale));

        _detail.TextAlignment = centred ? TextAlignment.Center : TextAlignment.Left;
        _detail.Measure(Of(lay.Detail, lay.Scale));

        _action?.Measure(lay.Small ? default : Of(lay.Action, lay.Scale));
        _small?.Measure(lay.Small ? Of(lay.Action, lay.Scale) : default);
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Laid is not { } lay || _state is null)
        {
            return finalSize;
        }

        // Shown or not by opacity, never collapsed: the next measure reads every part's natural width.
        Stand(_glyph, lay.Glyph, lay.Scale);
        Stand(_sentence, lay.Sentence, lay.Scale);
        Stand(_detail, lay.Detail, lay.Scale);
        Stand(_action, lay.Small ? default : lay.Action, lay.Scale);
        Stand(_small, lay.Small ? lay.Action : default, lay.Scale);
        Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
        return finalSize;
    }

    /// <summary>The one scale every part is drawn at, from its own box's corner.</summary>
    private readonly Microsoft.UI.Xaml.Media.ScaleTransform _grown = new();

    private void Stand(FrameworkElement? part, DipRect box, double scale)
    {
        if (part is null)
        {
            return;
        }

        var shown = box.Width > 0 && box.Height > 0;
        part.Opacity = shown ? 1 : 0;
        part.IsHitTestVisible = shown;
        part.RenderTransform = _grown;
        part.Arrange(new Rect(box.X, box.Y, Math.Max(0, box.Width / scale), Math.Max(0, box.Height / scale)));
    }

    /// <summary>Each part on one line at its type, and the sentence's words, the way the layout reads them.</summary>
    private MessageMeasure Measures()
    {
        var sentence = Natural(_sentence, FamilyType.Body);
        var detail = _detail.Text.Length > 0 ? Natural(_detail, FamilyType.Caption) : 0;
        if (_wordsOf != (_sentence.Text, _sentence.FontSize))
        {
            _wordsOf = (_sentence.Text, _sentence.FontSize);
            Words();
        }

        return new MessageMeasure(sentence, detail, ButtonWidth(_action), ButtonWidth(_small)) { Words = _words, Space = _space };
    }

    private (string Text, double Size) _wordsOf;
    private IReadOnlyList<double> _words = [];
    private double _space;

    /// <summary>The widths the sentence may break between: its words, or in a script that breaks without spaces its letters.</summary>
    private void Words()
    {
        var probe = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
        double Wide(string text)
        {
            probe.Text = text;
            return Natural(probe, FamilyType.Body);
        }

        var words = new List<double>();
        foreach (var word in _sentence.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var wide = Wide(word);
            var letters = word.Any(c => c is >= '\u2E80' or (>= '\u0E00' and <= '\u0EFF')) ? word.Length : 1;
            words.AddRange(Enumerable.Repeat(wide / letters, letters));
        }

        _words = words;
        _space = Math.Max(0, Wide("n n") - Wide("nn"));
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

    private static Size Of(DipRect box, double scale) => new(Math.Max(0, box.Width / scale), Math.Max(0, box.Height / scale));
}

/// <summary>[S-20791] A part of a widget that stands differently while a message is shown somewhere in it.</summary>
internal interface IHoldsMessage
{
    void Message(MessageView message, bool shown);
}
