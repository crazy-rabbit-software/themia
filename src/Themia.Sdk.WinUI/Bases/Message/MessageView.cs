using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Message;

/// <summary>
/// [S-18670] [S-22520] The message base's view (owner, 2026-12-10, WR-44: "it should show a separate base design of the error
/// message or of the setup prompt"; WR-52: "V3 Stacked centred"). In place of a widget's face, never beside it: the glyph of a trouble,
/// the reason in the longest wording the card holds, its detail line, its one action, each where <see cref="MessageLayout"/> puts
/// it, the sentence and its lines whole in the tooltip. Its tone is the record's kind: a problem's glyph in the caution role, a
/// set-up's action the accent main action, a quiet one (empty, turned off, loading) neither. It stands on the card's top edge
/// (<see cref="ListEdge"/>) and keeps the inset inside itself, so it is laid in the card's whole box; the renders' layout JSON
/// names it by its type ([S-18675]). A widget hands it an <see cref="ItemListState"/>.
/// </summary>
public sealed partial class MessageView : Panel
{
    private readonly FontIcon _glyph = Family.Glyph(string.Empty, MessageLayout.Glyph, ColourRole.TextTertiary);
    private readonly TextBlock _name = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _sentence = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
    private readonly TextBlock _detail = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>The action's buttons, one a label and size (label under 0: its glyph); only the one the layout uses shows.</summary>
    private readonly List<(Button Button, int Label, bool Small)> _buttons = [];

    /// <summary>Never drawn: every width is read off it, so measuring writes nothing the card shows.</summary>
    private readonly TextBlock _probe = Family.Faced(Family.Text(FamilyType.Body, ColourRole.TextPrimary));

    private ItemListState? _state;

    public MessageView()
    {
        // Laid in the card's whole box: on its top edge, the inset kept inside.
        Margin = ListEdge.Margin;
        VerticalAlignment = VerticalAlignment.Stretch;
        HorizontalAlignment = HorizontalAlignment.Stretch;

        // The tooltip over the whole message; only the action takes a press.
        Background = Family.Brush(ColourRole.Clear);
        Children.Add(_glyph);
        Children.Add(_name);
        Children.Add(_sentence);
        Children.Add(_detail);
        Visibility = Visibility.Collapsed;

        // One reader: the sentence says the name too.
        AutomationProperties.SetAccessibilityView(_name, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);

        // Shown before it stood in its card, or taken out of it.
        Loaded += (_, _) => Ground(Shown);
        Unloaded += (_, _) => Ground(false);
    }

    /// <summary>The message shown (null: none).</summary>
    public ItemListState? State => _state;

    /// <summary>The layout as last measured (for the renders' layout JSON).</summary>
    public MessageLay? Laid { get; private set; }

    /// <summary>What the last measure read of the parts' natural widths (the renders' layout JSON judges the cuts by it).</summary>
    public MessageMeasure Measured { get; private set; } = new([]);

    /// <summary>Say <paramref name="state"/> in place of the face.</summary>
    public void Show(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var same = _state is { } was && was.Kind == state.Kind && was.Picture == state.Picture && was.Nameless == state.Nameless && was.Wordings.SequenceEqual(state.Wordings)
            && was.Detail == state.Detail && was.Action?.Label == state.Action?.Label && was.Action?.Shorter == state.Action?.Shorter
            && was.Action?.Glyph == state.Action?.Glyph;
        _state = state;
        if (!same)
        {
            var look = StatusRules.Look(state.Kind);
            _parts = null;
            _glyph.Foreground = Family.Brush(look.Glyph);
            _sentence.Foreground = Family.Brush(state.Kind == StatusKind.Empty ? ColourRole.TextSecondary : ColourRole.TextPrimary);

            Reword();
            _detail.Text = state.Detail ?? string.Empty;
            Buttons(state, look.MainAction);
        }

        ToolTipService.SetToolTip(this, state.Tooltip);
        Visibility = Visibility.Visible;
        InvalidateMeasure();
        Tell(this);
        Ground(true);
    }

    /// <summary>
    /// Say <paramref name="sentence"/> as a <paramref name="kind"/> message, with its one action when it
    /// has one; <paramref name="shorter"/>: the sentence said shorter, longest first.
    /// </summary>
    public void Show(StatusKind kind, string sentence, ItemStateAction? action = null, IReadOnlyList<string>? details = null, IReadOnlyList<string>? shorter = null)
        => Show(new ItemListState(kind, sentence, action, details) { Shorter = shorter ?? [] });

    /// <summary>
    /// [S-22530] What the widget is called where nothing else on the card says it (no title bar): over a sentence that names nothing it stands in
    /// Caption, where the card has two lines. Null: the title bar says it. <see cref="Themia.Sdk.WinUI.Bases.Head.HeadFrame"/> tells its own messages.
    /// </summary>
    public string? Subject
    {
        get => _subject;
        set
        {
            if (_subject != value)
            {
                _subject = value;
                _parts = null;
                Reword();
                InvalidateMeasure();
            }
        }
    }

    private string? _subject;

    /// <summary>Every wording as this card may say it, the longest first.</summary>
    public IReadOnlyList<string> Said { get; private set; } = [];

    /// <summary>However short the card says it, it is read out whole.</summary>
    private void Reword()
    {
        Said = _state?.Wordings ?? [];
        _name.Text = _state?.Name(_subject) ?? string.Empty;
        AutomationProperties.SetName(_sentence, _state?.Said(Strings.Current, _subject) is [var whole, ..] ? whole : string.Empty);
    }

    /// <summary>Whether a message stands in place of the face.</summary>
    public bool Shown => _state is not null && Visibility == Visibility.Visible;

    /// <summary>Nothing to say: the face is the widget's again.</summary>
    public void Hide()
    {
        Visibility = Visibility.Collapsed;
        _state = null;
        Tell(this);
        Ground(false);
    }

    /// <summary>[S-20791] What the message stands in, told as it comes and goes: a widget too small for its items shows it in the whole card.</summary>
    private static void Tell(MessageView message) => Over<IHoldsMessage>(message)?.Message(message, message.Shown);

    /// <summary>
    /// [S-22526] What a click on the card does while the message has an action and no room for its button; null: the button is there, or no action.
    /// </summary>
    internal Action? CardAction => Shown && _state?.Action is { } action && Laid is { } lay && !(lay.Action.Width > 0) ? action.Run : null;

    /// <summary>[S-22531] [S-22526] The card, which gives a trouble a ground where it draws none itself and stands in for a button without room.</summary>
    private void Ground(bool shown)
    {
        _grounds = Over<IGroundsMessage>(this) ?? _grounds;
        _grounds?.Stands(this, shown);
    }

    /// <summary>Kept for the message that is out of its card by the time it is told.</summary>
    private IGroundsMessage? _grounds;

    /// <summary>The nearest one a message stands in.</summary>
    private static T? Over<T>(MessageView message)
        where T : class
    {
        static DependencyObject? Up(DependencyObject node)
            => Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node) ?? (node as FrameworkElement)?.Parent;

        for (var node = Up(message); node is not null; node = Up(node))
        {
            if (node is T holder)
            {
                return holder;
            }
        }

        return null;
    }

    /// <summary>The action's labels, the whole one first.</summary>
    private static string[] Labels(ItemStateAction? action)
        => action is null ? [] : action.Shorter is { Length: > 0 } shorter && shorter != action.Label ? [action.Label, shorter] : [action.Label];

    private void Buttons(ItemListState state, bool main)
    {
        foreach (var (gone, _, _) in _buttons)
        {
            Children.Remove(gone);
        }

        _buttons.Clear();
        if (state.Action is not { } action)
        {
            return;
        }

        var labels = Labels(action);
        for (var n = 0; n < labels.Length; n++)
        {
            _buttons.Add((ControlsBlock.TextButton(labels[n], main, Run), n, false));
            _buttons.Add((SmallButton(labels[n], main), n, true));
        }

        if (MessageRules.ActionGlyph(state) is { } glyph)
        {
            var button = ControlsBlock.IconButton(glyph, action.Label, Run, main);
            button.Width = button.Height = MessageLayout.SmallActionHeight;
            _buttons.Add((button, -1, true));
        }

        foreach (var (button, _, _) in _buttons)
        {
            AutomationProperties.SetName(button, action.Label);
            AutomationProperties.SetHelpText(button, state.Sentence);
            Children.Add(button);
        }

        void Run() => _state?.Action?.Run();

        // [S-18648] The small action is the thin row item's button (WR-45): one metric.
        Button SmallButton(string label, bool accent)
        {
            var made = ControlsBlock.TextButton(label, accent, Run);
            var small = ItemLayout.ActionButton(ItemStyle.ColumnList);
            made.Height = small.Height;
            made.Padding = new Thickness(small.Padding, 0, small.Padding, 0);
            made.FontSize = small.Type.FontSize;
            if (made.Content is TextBlock words)
            {
                Family.Step(words, small.Type);
            }

            return made;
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

        Measured = Parts();
        var lay = MessageLayout.Lay(width, height, Measured);
        Laid = lay;

        // [S-22521] [S-22529] The glyph says how it stands, never which kind it is.
        _glyph.Glyph = (lay.Form == MessageForm.Icon ? MessageRules.Mark(_state) : MessageRules.Picture(_state)) ?? string.Empty;
        _grown.ScaleX = _grown.ScaleY = lay.Scale;
        if (lay.GlyphSize > 0)
        {
            _glyph.FontSize = _glyph.Width = _glyph.Height = lay.GlyphSize / lay.Scale;
        }

        _glyph.Measure(Of(lay.Glyph, lay.Scale));

        var middle = lay.Form == MessageForm.Line ? TextAlignment.Left : TextAlignment.Center;
        _name.TextWrapping = lay.NameLines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        _name.TextAlignment = middle;
        _name.Measure(Of(lay.Name, lay.Scale));
        _sentence.Text = lay.Form == MessageForm.Dash ? MessageLayout.Unsaid : lay.Wording >= 0 ? Said[lay.Wording] : string.Empty;
        Family.Step(_sentence, lay.Caption ? FamilyType.Caption : FamilyType.Body);
        _sentence.TextWrapping = lay.SentenceLines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        _sentence.MaxLines = Math.Max(1, lay.SentenceLines);
        _sentence.TextAlignment = middle;
        _sentence.Measure(Of(lay.Sentence, lay.Scale));

        Family.Step(_detail, FamilyType.Caption);
        _detail.TextAlignment = middle;
        _detail.Measure(Of(lay.Detail, lay.Scale));

        foreach (var (button, label, small) in _buttons)
        {
            button.Measure(Stands(lay, label, small) ? Of(lay.Action, lay.Scale) : default);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Laid is not { } lay || _state is null)
        {
            return finalSize;
        }

        Stand(_glyph, lay.Glyph, lay.Scale);
        Stand(_name, lay.Name, lay.Scale);
        Stand(_sentence, lay.Sentence, lay.Scale);
        Stand(_detail, lay.Detail, lay.Scale);
        foreach (var (button, label, small) in _buttons)
        {
            Stand(button, Stands(lay, label, small) ? lay.Action : default, lay.Scale);
        }

        Clip = new Microsoft.UI.Xaml.Media.RectangleGeometry { Rect = new Rect(0, 0, finalSize.Width, finalSize.Height) };
        return finalSize;
    }

    private static bool Stands(MessageLay lay, int label, bool small) => lay.Action.Width > 0 && lay.Label == label && lay.Small == small;

    /// <summary>The one scale every part is drawn at, from its own box's corner.</summary>
    private readonly Microsoft.UI.Xaml.Media.ScaleTransform _grown = new();

    /// <summary>Shown or not by opacity, never collapsed: a part collapsed in a measure would ask for another.</summary>
    private void Stand(FrameworkElement part, DipRect box, double scale)
    {
        var shown = box.Width > 0 && box.Height > 0;
        part.Opacity = shown ? 1 : 0;
        part.IsHitTestVisible = shown;
        part.RenderTransform = _grown;
        part.Arrange(new Rect(box.X, box.Y, Math.Max(0, box.Width / scale), Math.Max(0, box.Height / scale)));
    }

    /// <summary>
    /// Every part's width at its step, the way the layout reads them: every wording at both steps and what it breaks
    /// between, the detail, the action's buttons. Read again only for another state, text size or font.
    /// </summary>
    private MessageMeasure Parts()
    {
        Family.Step(_probe, FamilyType.Body);
        var key = (FamilyType.TextScale, _probe.FontFamily?.Source, _probe.CharacterSpacing);
        if (_parts is { } held && _partsOf == key)
        {
            return held;
        }

        _partsOf = key;
        var small = ItemLayout.ActionButton(ItemStyle.ColumnList);
        return _parts = new MessageMeasure(
            [.. Said.Select(w => new MessageWords(Text(w, FamilyType.Body), Text(w, FamilyType.Caption)))],
            _detail.Text.Length > 0 ? Wide(_detail.Text, FamilyType.Caption) : 0,
            [.. Labels(_state?.Action).Select(l => new MessageLabel(
                ButtonWide(l, FamilyType.Body, FamilyShape.ButtonPadding), ButtonWide(l, small.Type, small.Padding)))],
            _state is { } shown && MessageRules.ActionGlyph(shown) is not null)
        {
            Name = _name.Text.Length > 0 ? Text(_name.Text, FamilyType.Caption) : null,
            Dash = Wide(MessageLayout.Unsaid, FamilyType.Caption),
            Pictured = _state is { } state && MessageRules.Picture(state) is not null,
        };
    }

    private MessageMeasure? _parts;
    private (double Scale, string? Font, int Spacing) _partsOf;

    /// <summary>With a spare one: a button on half a DIP is rounded to the screen's pixels, which would shave its last letter.</summary>
    private double ButtonWide(string label, TypeStep step, double padding) => Math.Ceiling(Wide(label, step) + (2 * (padding + FamilyShape.Hairline))) + 1;

    /// <summary>The widths the text may break between: its words, or in a script that breaks without spaces its letters.</summary>
    private MessageText Text(string text, TypeStep step)
    {
        var words = new List<double>();
        foreach (var word in text.Split(' '))
        {
            var wide = Wide(word, step);
            var letters = word.Any(c => c is >= '\u2E80' or (>= '\u0E00' and <= '\u0EFF')) ? word.Length : 1;
            words.AddRange(Enumerable.Repeat(wide / letters, letters));
        }

        return new MessageText(Wide(text, step), words, Math.Max(0, Wide("n n", step) - Wide("nn", step)));
    }

    private double Wide(string text, TypeStep step)
    {
        Family.Step(_probe, step);
        _probe.Text = text;
        _probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(_probe.DesiredSize.Width);
    }

    private static Size Of(DipRect box, double scale) => new(Math.Max(0, box.Width / scale), Math.Max(0, box.Height / scale));
}

/// <summary>[S-20791] A part of a widget that stands differently while a message is shown somewhere in it.</summary>
internal interface IHoldsMessage
{
    void Message(MessageView message, bool shown);
}

/// <summary>[S-22531] [S-22526] What a message stands on: the card, told as one in it comes, changes and goes.</summary>
internal interface IGroundsMessage
{
    void Stands(MessageView message, bool shown);
}
