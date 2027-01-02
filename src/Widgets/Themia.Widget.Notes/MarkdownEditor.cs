using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using Themia.Core.Shell;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1366] [S-23540] The note's text, read and written in: markdown in place over a <see cref="RichEditBox"/>, with the
/// markdown source as the one truth. Syntax markers stay on screen, dimmed; their effect (weight,
/// slant, strike, size, a monospace face) is applied to the text around them as character
/// formatting, the same whether the text has the keys or not. Nothing is ever read back from the control's formatting — the text is read, parsed
/// (<see cref="NoteMarkdown"/>) and drawn again, so what is saved is exactly what was typed.
/// <para>
/// Every key the original intercepted goes through the pure rules in <see cref="NoteEditing"/>
/// ([S-1354]..[S-1359]); the control only applies the returned text as the smallest replacement
/// (<see cref="NoteText.Diff"/>) and places the caret. Undo is <see cref="NoteHistory"/>, with the
/// control's own stack switched off: that stack would also hold every formatting pass ([S-1360]).
/// Paste is plain text only ([S-1357]); the rich-text accelerators, the stock selection flyout and the
/// stock context menu (with its Bold/Italic/Underline) are gone, so no formatting the parser does
/// not know about can get in. An IME composition is never redrawn mid-way.
/// </para>
/// <para>
/// [S-14772] The formats are the text's own menus: the selection's bar (<see cref="SelectionBar"/>), beside the text the pointer selected when
/// it lets go, and the text's menu (a right-click, Shift+F10, the Menu key; <see cref="ItemMenu"/>), both from the rules of
/// <see cref="NoteMenus.Text"/>.
/// </para>
/// <para>
/// A composition, not a subclass: the view places <see cref="Box"/>, and this class owns its behaviour. The control is made when the note is
/// first on show (<see cref="Make"/>): until then the text stands here alone, loaded without it.
/// </para>
/// </summary>
internal sealed class MarkdownEditor
{
    private const string Scope = "notes-editor";

    /// <summary>RichEdit's lengths are points, the note's DIPs: 72 and 96 to the inch.</summary>
    private const double Points = 72.0 / 96;

    /// <summary>VK_PROCESSKEY: a key an input method editor is consuming. Never intercepted.</summary>
    private const int ImeProcessKey = 0xE5;

    private readonly Dictionary<FormatKey, ITextCharacterFormat> _formats = [];

    /// <summary>[S-14772] The selection's bar; made with the first selection.</summary>
    private SelectionBar? _bar;

    /// <summary>[S-24592] A command of the bar runs: it stays, for the next one.</summary>
    private bool _barRuns;

    private string _text = string.Empty;
    private List<NoteLine> _lines = NoteMarkdown.Parse(string.Empty);
    private int[] _lineStarts = [0];
    private NoteHistory _history = new(string.Empty);

    /// <summary>
    /// Whether the control reports the story's final paragraph mark as text. Probed once rather than
    /// assumed, because a wrong guess either loses a trailing newline or invents one on every read.
    /// </summary>
    private bool _finalMark;

    /// <summary>[S-23545] What the text is drawn with now; null before the control is made.</summary>
    private Look? _look;
    private FontFamily? _designFont;
    private bool _composing;
    private bool _readOnly;
    private bool _detached;

    /// <summary>[S-1881] Held: <c>RemoveHandler</c> removes only the delegate object that was added.</summary>
    private readonly PointerEventHandler _pressed;
    private readonly PointerEventHandler _released;

    public MarkdownEditor()
    {
        _pressed = OnPointerPressed;
        _released = OnPointerReleased;
    }

    /// <summary>
    /// Make the text control. Its constructor runs whatever layout the window has waiting, inside itself: made with a card's view, it laid out the
    /// cards placed before it in the middle of building the next one, which failed at some scales (E_FAIL). So the caller has nothing
    /// waiting (<c>UpdateLayout</c>), and no view makes it before it stands in its window ([S-21725]).
    /// </summary>
    public RichEditBox Make()
    {
        if (_box is { } made)
        {
            return made;
        }

        var box = new RichEditBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            IsSpellCheckEnabled = false,
            IsTextPredictionEnabled = false,
            DisabledFormattingAccelerators = DisabledFormattingAccelerators.All,
            ClipboardCopyFormat = RichEditClipboardFormat.PlainText,
            SelectionFlyout = null,
            PlaceholderText = NotesStr.Notes_Placeholder.Text(),
        };

        // [S-1360] One undo stack, and it is ours.
        box.Document.UndoLimit = 0;

        box.Document.SetText(TextSetOptions.None, "a");
        box.Document.GetText(TextGetOptions.None, out var probe);
        _finalMark = probe.Length > 1;
        box.Document.SetText(TextSetOptions.None, string.Empty);

        _box = box;
        SelectedText.KeepShown(box);
        BuildMenu(box);
        box.IsReadOnly = _readOnly;
        ScrollViewer.SetHorizontalScrollBarVisibility(box, ScrollBarVisibility.Disabled);
        WithWritable(() => Replace(_text));
        box.Document.Selection.SetRange(0, 0);
        Follow(_designFont);

        box.TextChanged += OnTextChanged;
        box.SelectionChanged += OnSelectionChanged;
        box.Paste += OnPaste;
        box.PreviewKeyDown += OnPreviewKeyDown;
        box.TextCompositionStarted += OnCompositionStarted;
        box.TextCompositionEnded += OnCompositionEnded;
        box.Loaded += OnLoaded;

        // [S-24885] Which card it stands on, and so which ink, is known once it is on it.
        box.Loaded += OnGround;
        box.ActualThemeChanged += OnThemed;
        box.LostFocus += OnLostFocus;
        box.AddHandler(UIElement.PointerPressedEvent, _pressed, handledEventsToo: true);
        box.AddHandler(UIElement.PointerReleasedEvent, _released, handledEventsToo: true);
        return box;
    }

    private void OnGround(object sender, RoutedEventArgs args) => Follow(_designFont);

    private void OnThemed(FrameworkElement sender, object args) => Follow(_designFont);

    private RichEditBox? _box;

    /// <summary>Whether the text was on show: its control is there.</summary>
    public bool Made => _box is not null;

    /// <summary>The text control, once it is made (<see cref="Make"/>). The view places it and gives it its chrome.</summary>
    public RichEditBox Box => _box ?? throw new InvalidOperationException("the text control is made when the note is on show");

    /// <summary>
    /// The text is on show: lay it out and draw every line once more. The control puts its own face on the whole text the first time
    /// it is laid out, so code drawn before that lost its face ([S-7067]).
    /// </summary>
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        Box.UpdateLayout();
        Restyle();
        Box.UpdateLayout();
        PlaceHint();
        if (Scroller is { } scroll)
        {
            scroll.ViewChanged -= OnTextScrolled;
            scroll.ViewChanged += OnTextScrolled;
        }
    }

    /// <summary>[S-23540] An empty note's hint stands on the line the first letter will: the control has it higher, on lines of its own.</summary>
    public void PlaceHint()
    {
        if (_text.Length > 0 || (_hint ??= Find<TextBlock>(Box)) is not { ActualHeight: > 0 } hint)
        {
            return;
        }

        var line = FamilyType.Body.LineHeight;
        if (hint.LineHeight != line)
        {
            (hint.LineHeight, hint.LineStackingStrategy) = (line, LineStackingStrategy.BlockLineHeight);
            Box.UpdateLayout();
        }

        Box.Document.GetRange(0, 0).GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Baseline, PointOptions.ClientCoordinates, out var text);

        // The hint's words begin in its own padding, the box's.
        var moved = hint.RenderTransform as TranslateTransform;
        var stands = hint.TransformToVisual(Box).TransformPoint(default).Y + hint.Padding.Top + hint.BaselineOffset - (moved?.Y ?? 0);
        hint.RenderTransform = new TranslateTransform { Y = Box.Padding.Top + text.Y - stands };
    }

    private TextBlock? _hint;

    /// <summary>The note as it stands, with <c>\n</c> line endings.</summary>
    public string Text => _text;

    /// <summary>
    /// [S-14773] Where the text's lines end as laid out now, in DIPs from the top of the text's room (inside the box's
    /// padding; each wrapped line its own), from the first on until one ends past <paramref name="limit"/>.
    /// </summary>
    public List<double> LineBottoms(double limit)
    {
        var bottoms = new List<double>();
        var range = Box.Document.GetRange(0, 0);
        var last = -1;
        for (var i = 0; i < 1000 && range.StartPosition > last; i++)
        {
            last = range.StartPosition;
            range.Expand(TextRangeUnit.Line);
            range.GetRect(PointOptions.ClientCoordinates, out var rect, out _);
            if (!(rect.Height > 0))
            {
                break;
            }

            bottoms.Add(rect.Bottom);
            if (rect.Bottom > limit)
            {
                break;
            }

            range.Collapse(false);
        }

        return bottoms;
    }

    /// <summary>Raised after every edit the user made (typing, a command, undo, paste) — never for <see cref="Load"/>.</summary>
    public event Action<string>? TextEdited;

    /// <summary>A note that is gone, or no note at all: shown, not editable.</summary>
    public bool IsReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            if (_box is not null)
            {
                _box.IsReadOnly = value;
            }

            if (value)
            {
                CloseBar();
            }
        }
    }

    /// <summary>
    /// [S-1348] Show <paramref name="text"/> as it is in the store — another note, or this note
    /// changed elsewhere. Starts a new undo history; raises no <see cref="TextEdited"/>.
    /// </summary>
    public void Load(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        // [S-1348] A word an input method is composing is the user's too: it is raised, and saved, as it ends.
        if (_composing)
        {
            return;
        }

        var clean = NoteEditing.NormalizeNewlines(text);
        if (string.Equals(clean, _text, StringComparison.Ordinal))
        {
            return;
        }

        var (start, end) = Selection();
        _history.Reset(clean);

        WithWritable(() => Replace(clean));
        Select(Math.Min(start, clean.Length), Math.Min(end, clean.Length));
        Commit(record: false, raise: false);
    }

    /// <summary>
    /// Show another note: always a new undo history (undo must never bring the previous note's text
    /// into this one), the caret at the start.
    /// </summary>
    public void Reset(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var clean = NoteEditing.NormalizeNewlines(text);
        _history.Reset(clean);

        WithWritable(() => Replace(clean));
        Select(0, 0);
        Commit(record: false, raise: false);
        _ = _box is null ? null : Scroller?.ChangeView(null, 0, null, disableAnimation: true);
    }

    /// <summary>[S-23715] What of the text is in sight now. The text object's "client" coordinates count from the text's top, not from what is in sight.</summary>
    public NotePlace Place()
    {
        var offset = Scroller?.VerticalOffset ?? 0;
        if (offset <= 0)
        {
            return new NotePlace(0, 0, Selection().Start, CaretSeen());
        }

        var first = Box.Document.GetRangeFromPoint(new Windows.Foundation.Point(0, offset + 1), PointOptions.ClientCoordinates).StartPosition;
        return new NotePlace(Math.Clamp(first, 0, _text.Length), offset, Selection().Start, CaretSeen());
    }

    /// <summary>[S-23715] Put <paramref name="place"/> at the top again, in a control of another width too, and the caret in sight if it was. Laid out before.</summary>
    public void Stand(NotePlace place)
    {
        Box.UpdateLayout();
        if (Scroller is not { } scroll)
        {
            return;
        }

        // The same place in the same control is the same scroll, part way down its line; else the line its first character stands on now.
        var at = Math.Min(place.First, _text.Length);
        Box.Document.GetRange(at, at).GetRect(PointOptions.ClientCoordinates, out var rect, out _);
        var line = at == 0 ? 0 : rect.Top - NoteType.Half;
        var target = Math.Abs(line - place.Offset) <= rect.Height + (2 * NoteType.Half) ? place.Offset : line;
        scroll.ChangeView(null, Math.Max(0, target), null, disableAnimation: true);
        Box.UpdateLayout();
        if (place.CaretSeen && !CaretSeen())
        {
            Box.Document.Selection.ScrollIntoView(PointOptions.None);
        }
    }

    private bool CaretSeen()
    {
        Box.Document.Selection.GetRect(PointOptions.ClientCoordinates, out var rect, out _);
        var above = Scroller?.VerticalOffset ?? 0;
        return rect.Bottom > above && rect.Top < above + Box.ActualHeight - Box.Padding.Top - Box.Padding.Bottom;
    }

    /// <summary>The text's own scroller, which its template makes; null before that.</summary>
    public ScrollViewer? Scroller => _scroller ??= Find<ScrollViewer>(Box);

    private ScrollViewer? _scroller;

    /// <summary>[S-24592] The bar goes with its text.</summary>
    private void OnTextScrolled(object? sender, ScrollViewerViewChangedEventArgs args) => FollowBar();

    private static T? Find<T>(DependencyObject at)
        where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(at); i++)
        {
            var child = VisualTreeHelper.GetChild(at, i);
            if ((child as T ?? Find<T>(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>[S-1359] Run a format on the selection, focusing the note first so the caret lands where the command left it.</summary>
    public void Run(NoteCommand command)
    {
        if (_readOnly || _detached)
        {
            return;
        }

        if (Box.FocusState == FocusState.Unfocused)
        {
            Box.Focus(FocusState.Programmatic);
        }

        var (start, end) = Selection();
        Apply(command switch
        {
            NoteCommand.Heading => NoteEditing.CycleHeading(_text, start, end),
            NoteCommand.Bold => NoteEditing.ToggleWrap(_text, start, end, "**"),
            NoteCommand.Italic => NoteEditing.ToggleWrap(_text, start, end, "*"),
            NoteCommand.Strike => NoteEditing.ToggleWrap(_text, start, end, "~~"),
            NoteCommand.Code => NoteEditing.ToggleWrap(_text, start, end, "`"),
            NoteCommand.Bullet => NoteEditing.ToggleBlock(_text, start, end, NoteBlock.Bullet),
            NoteCommand.Ordered => NoteEditing.ToggleBlock(_text, start, end, NoteBlock.Ordered),
            NoteCommand.Task => NoteEditing.ToggleBlock(_text, start, end, NoteBlock.Task),
            _ => NoteEditing.ToggleBlock(_text, start, end, NoteBlock.Quote),
        });
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        if (_box is not { } box)
        {
            return;
        }

        box.TextChanged -= OnTextChanged;
        box.SelectionChanged -= OnSelectionChanged;
        box.Paste -= OnPaste;
        box.PreviewKeyDown -= OnPreviewKeyDown;
        box.TextCompositionStarted -= OnCompositionStarted;
        box.TextCompositionEnded -= OnCompositionEnded;
        box.Loaded -= OnLoaded;
        box.Loaded -= OnGround;
        box.ActualThemeChanged -= OnThemed;
        box.LostFocus -= OnLostFocus;
        box.RemoveHandler(UIElement.PointerPressedEvent, _pressed);
        box.RemoveHandler(UIElement.PointerReleasedEvent, _released);
        box.ContextRequested -= OnContextRequested;
        box.ContextFlyout = null;
        if (_scroller is { } scroll)
        {
            scroll.ViewChanged -= OnTextScrolled;
        }

        CloseBar();
    }

    // -----------------------------------------------------------------------------------------
    // Text in, text out
    // -----------------------------------------------------------------------------------------

    /// <summary>The control's text in the note's terms: <c>\n</c> for its paragraph marks, no final mark.</summary>
    private string ReadControl()
    {
        if (_box is null)
        {
            return _held;
        }

        Box.Document.GetText(TextGetOptions.None, out var raw);
        raw = raw.Replace('\r', '\n');
        return _finalMark && raw.EndsWith('\n') ? raw[..^1] : raw;
    }

    /// <summary>The text while no control holds it.</summary>
    private string _held = string.Empty;

    private void Select(int start, int end) => _box?.Document.Selection.SetRange(start, end);

    private (int Start, int End) Selection()
    {
        if (_box is null)
        {
            return (0, 0);
        }

        var selection = Box.Document.Selection;
        var start = Math.Clamp(selection.StartPosition, 0, _text.Length);
        var end = Math.Clamp(selection.EndPosition, 0, _text.Length);
        return start <= end ? (start, end) : (end, start);
    }

    /// <summary>Swap only what changed, so the scroll position and every untouched line's formatting stay.</summary>
    private void Replace(string next)
    {
        if (_box is null)
        {
            _held = next;
            return;
        }

        var change = NoteText.Diff(ReadControl(), next);
        if (change.IsEmpty)
        {
            return;
        }

        var range = Box.Document.GetRange(change.Start, change.Start + change.RemoveLength);
        range.SetText(TextSetOptions.None, change.Insert.Replace('\n', '\r'));
    }

    private void WithWritable(Action action)
    {
        if (_box is null)
        {
            action();
            return;
        }

        var locked = Box.IsReadOnly;
        Box.IsReadOnly = false;

        try
        {
            action();
        }
        finally
        {
            Box.IsReadOnly = locked;
        }
    }

    /// <summary>Apply an edit from <see cref="NoteEditing"/>: the text, then the caret, then one commit.</summary>
    private void Apply(NoteEdit edit)
    {
        Replace(edit.Text);
        Select(edit.Start, edit.End);
        _box?.Document.Selection.ScrollIntoView(PointOptions.None);
        Commit(record: true, raise: true);
    }

    /// <summary>
    /// The one path from the control's text to everything else: parse, draw the lines that changed,
    /// record the step, tell the view. A change that left the text as it was (a formatting pass, or
    /// our own edit echoed back) does nothing.
    /// </summary>
    private void Commit(bool record, bool raise)
    {
        var now = ReadControl();
        if (string.Equals(now, _text, StringComparison.Ordinal))
        {
            return;
        }

        var before = _text;
        var beforeLines = _lines;

        _text = now;
        _lines = NoteMarkdown.Parse(now);
        _lineStarts = LineStarts(now);

        // [S-1361] Most of a long note (another one shown, a page pasted, a fence opened at its top) is quicker drawn whole than line by line.
        var redraw = NoteText.LinesToRedraw(before, beforeLines, now, _lines);
        if (redraw.Count > WholeFrom)
        {
            DrawWhole();
        }
        else
        {
            Draw(redraw);
        }

        if (record)
        {
            var (start, end) = Selection();
            _history.Record(now, start, end);
        }

        if (raise)
        {
            // [S-14772] The text was typed in: the selection's bar has done its work. [S-24592] After a command of its own it stays, at what is selected now.
            if (!_barRuns)
            {
                CloseBar();
            }

            TextEdited?.Invoke(now);
        }
    }

    /// <summary>The lines from which the text is drawn whole.</summary>
    private const int WholeFrom = 50;

    private static int[] LineStarts(string text)
    {
        var starts = new List<int> { 0 };
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                starts.Add(i + 1);
            }
        }

        return [.. starts];
    }

    // -----------------------------------------------------------------------------------------
    // Drawing
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-1358] The text roles a note is drawn in: never the accent ([S-6706]).</summary>
    private enum Ink
    {
        Primary,
        Secondary,
        Tertiary,
    }

    private readonly record struct FormatKey(NoteLetters Letters, bool Italic, bool Strike, bool Link, Ink Ink);

    /// <summary>
    /// [S-23545] What the text is drawn with, as values: the control takes no brush and no text step, so what the design has is asked again when it
    /// may have changed (<see cref="Follow"/>).
    /// </summary>
    private sealed record Look(string Face, double Scale, bool Narrow, TypeLook Type, Color Primary, Color Secondary, Color Tertiary)
    {
        public Color Of(Ink ink) => ink switch { Ink.Secondary => Secondary, Ink.Tertiary => Tertiary, _ => Primary };
    }

    /// <summary>[S-23545] Draw the text as the design has it now, on <paramref name="font"/> (null: Windows' own); nothing where that is as it was.</summary>
    public void Follow(FontFamily? font)
    {
        _designFont = font;
        if (_box is not { } box || _detached)
        {
            return;
        }

        // [S-6738] The control draws a text colour without its alpha: the roles as the opaque colours they show on the card.
        var look = new Look(NoteType.Face(font?.Source), FamilyType.TextScale, _narrow, FamilyLook.Type,
            HexBrush.OnCard(ColourRole.TextPrimary, box), HexBrush.OnCard(ColourRole.TextSecondary, box), HexBrush.OnCard(ColourRole.TextTertiary, box));
        box.FontSize = FamilyType.Body.FontSize;
        if (look != _look)
        {
            _look = look;
            box.FontFamily = Font;
            Restyle();
        }
    }

    /// <summary>[S-23541] The card has no room for larger headings.</summary>
    public bool Narrow
    {
        get => _narrow;
        set
        {
            if (value != _narrow)
            {
                _narrow = value;
                Follow(_designFont);
            }
        }
    }

    private bool _narrow;

    /// <summary>Forget every cached format and draw the whole text: what it stands on (its size, its colours, its face) changed.</summary>
    private void Restyle()
    {
        _formats.Clear();
        _hang.Clear();
        DrawWhole();
    }

    /// <summary>
    /// [S-1361] Draw every line at once, as one rich text (<see cref="NoteRtf"/>); the caret and the scroll stay. The control is asked for its text
    /// after: what it made of the rich text must never be taken for an edit.
    /// </summary>
    private void DrawWhole()
    {
        if (_box is not { } box || _look is not { } look || _lines.Count == 0)
        {
            return;
        }

        var coarse = _lines.Sum(line => line.Spans.Count(span => NoteType.Of(line, span, look.Narrow) is NoteLetters.Strong or NoteLetters.Title)) > HeavyMost;
        if (coarse != _coarse)
        {
            _coarse = coarse;
            _formats.Clear();
        }

        var (start, end) = Selection();
        var scrolled = Scroller?.VerticalOffset ?? 0;
        var paragraphs = _lines.ConvertAll(line => new NoteParagraph(
            Twips(NoteType.Step(NoteType.Of(line, look.Narrow)).LineHeight),
            Twips(NoteType.Half),
            Twips(Hang(line)),
            [.. line.Spans.Select(span => (span.Text, LookOf(KeyFor(line, span))))],
            LookOf(EndOf(line))));
        var rtf = NoteRtf.Of([look.Face, FamilyType.CodeFont], [.. Enum.GetValues<Ink>().Select(ink => look.Of(ink)).Select(c => (c.R, c.G, c.B))], paragraphs);

        _drawing = true;
        try
        {
            WithWritable(() =>
            {
                box.Document.SetText(TextSetOptions.FormatRtf, rtf);
                if (!string.Equals(ReadControl(), _text, StringComparison.Ordinal))
                {
                    Log.Error(Scope, "the control read the note's rich text as another text; it stands plain");
                    box.Document.SetText(TextSetOptions.None, _text.Replace('\n', '\r'));
                }
            });
            Draw(() =>
            {
                for (var i = 0; i < _lines.Count && !_coarse; i++)
                {
                    Weigh(_lines[i], _lineStarts[i]);
                }

                // The last line's end is the control's own: the rich text sets none.
                DrawLine(_lines.Count - 1);
            });
            Select(start, end);
        }
        finally
        {
            _drawing = false;
        }

        _ = Scroller?.ChangeView(null, scrolled, null, disableAnimation: true);
    }

    /// <summary>The weights of a line that stands as the rich text set it: every run that is not regular, those beside each other at once.</summary>
    private void Weigh(NoteLine line, int at)
    {
        var from = at;
        var weight = Regular;
        void Set(int next)
        {
            if (weight != Regular && at > from)
            {
                Box.Document.GetRange(from, at).CharacterFormat.Weight = weight;
            }

            (from, weight) = (at, next);
        }

        foreach (var span in line.Spans)
        {
            if (WeightOf(KeyFor(line, span)) is var own && own != weight)
            {
                Set(own);
            }

            at += span.Text.Length;
        }

        Set(WeightOf(EndOf(line)));
        at++;
        Set(Regular);
    }

    private const int Regular = 400;
    private const int Bold = 700;

    /// <summary>
    /// [S-1361] The note has more heavy runs than are weighed one by one in good time (thousands of lines took seconds): they are in the control's
    /// own bold, which a rich text brings. Decided as the whole note is drawn, so a line drawn after stands as the ones beside it.
    /// </summary>
    private bool _coarse;
    private const int HeavyMost = 300;

    /// <summary>The whole text is being set again: the caret's way through it is no step of the user's.</summary>
    private bool _drawing;

    private static int Twips(double dips) => (int)Math.Round(dips * Points * 20);

        private void Draw(IEnumerable<int> lines) => Draw(() =>
    {
        foreach (var index in lines)
        {
            DrawLine(index);
        }
    });

    private void Draw(Action draw)
    {
        if (_box?.Document is not { } document || _look is null)
        {
            return;
        }

        document.BatchDisplayUpdates();

        try
        {
            draw();
        }
        catch (Exception ex)
        {
            // A formatting call that fails leaves a line plain; the text is untouched either way.
            Log.Error(Scope, "could not draw the note's formatting", ex);
        }
        finally
        {
            document.ApplyDisplayUpdates();
        }
    }

    /// <summary>
    /// [S-1352] Every span gets a whole format: the spans cover the line exactly, so this also
    /// resets whatever a drop or an inherited format left on it.
    /// </summary>
    private void DrawLine(int index)
    {
        if (index < 0 || index >= _lines.Count || index >= _lineStarts.Length)
        {
            return;
        }

        var line = _lines[index];
        var at = _lineStarts[index];
        Pitch(Box.Document.GetRange(at, at + line.Spans.Sum(s => s.Text.Length)), NoteType.Of(line, _look!.Narrow), Hang(line));
        foreach (var span in line.Spans)
        {
            Put(Box.Document.GetRange(at, at + span.Text.Length), KeyFor(line, span));
            at += span.Text.Length;
        }

        // The line's end too: an empty line's caret, and the first letter typed there, are set as it is.
        Put(Box.Document.GetRange(at, at + 1), EndOf(line));
    }

    /// <summary>How a line's end is set: as its plain words.</summary>
    private FormatKey EndOf(NoteLine line) => new(NoteType.Of(line, _look!.Narrow), false, false, false, Ink.Primary);

    private void Put(ITextRange range, FormatKey key)
    {
        range.CharacterFormat = Format(key);

        // The face is set on the range itself as well: a whole-format assignment carries the
        // weight, slant and colour, but the control keeps the run's face.
        range.CharacterFormat.Name = Face(key.Letters);
    }

    /// <summary>[S-6700] The lines of a paragraph: its step's exactly, half a list's gap over and under it, a wrapped line under its words, not its mark.</summary>
    private static void Pitch(ITextRange range, NoteLetters letters, double hang)
    {
        var paragraph = range.ParagraphFormat;
        paragraph.SetLineSpacing(LineSpacingRule.Exactly, (float)(NoteType.Step(letters).LineHeight * Points));
        paragraph.SpaceBefore = paragraph.SpaceAfter = (float)(NoteType.Half * Points);
        paragraph.SetIndents((float)(-hang * Points), (float)(hang * Points), 0);
    }

    /// <summary>[S-23543] How far a list's or a quote's wrapped lines stand in: as wide as its mark is drawn, no more than a narrow card has room for.</summary>
    private double Hang(NoteLine line)
    {
        // A tab stands where the control's own stops are: behind one, the lines begin at the edge.
        var mark = line.Mark == 0 ? string.Empty : line.Source[..line.Mark];
        if (mark.Length == 0 || mark.Contains('\t', StringComparison.Ordinal))
        {
            return 0;
        }

        if (!_hang.TryGetValue(mark, out var wide))
        {
            // Whole DIPs: the same whether the line is drawn alone or with the note.
            wide = _hang[mark] = Math.Round(Math.Min(Wide(mark + End) - Wide(End), NoteType.HangMost * FamilyType.TextScale));
        }

        return wide;
    }

    /// <summary>A text's width does not count the spaces it ends in: measured before this one, they are.</summary>
    private const string End = "|";

    private readonly Dictionary<string, double> _hang = new(StringComparer.Ordinal);

    /// <summary>The design's font, or Windows' own.</summary>
    private FontFamily Font => _designFont ?? FontFamily.XamlAutoFontFamily;

    private double Wide(string words)
    {
        var probe = Family.Text(NoteType.Step(NoteType.Plain), text: words);
        probe.FontFamily = Font;
        probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width;
    }

    private FormatKey KeyFor(NoteLine line, NoteSpan span)
    {
        var letters = NoteType.Of(line, span, _look!.Narrow);

        // [S-1358] The marks (and a task's box) are tertiary, never the accent; a done task, code and a quote are secondary.
        var ink = span.Has(NoteSpanStyle.Box) || span.Has(NoteSpanStyle.Marker) ? Ink.Tertiary
            : letters == NoteLetters.Code || line.Kind == NoteLineKind.Quote || (line.Kind == NoteLineKind.Task && line.Checked) ? Ink.Secondary
            : Ink.Primary;

        // A mark is never struck, slanted or underlined: it is no word of the note.
        var mark = span.Has(NoteSpanStyle.Marker);
        return new FormatKey(letters, !mark && span.Has(NoteSpanStyle.Italic), !mark && span.Has(NoteSpanStyle.Strike), !mark && span.Has(NoteSpanStyle.Link), ink);
    }

    private string Face(NoteLetters letters) => letters == NoteLetters.Code ? FamilyType.CodeFont : _look!.Face;

    /// <summary>[S-2135] The design's weight for a run's step, as every text of the family has it.</summary>
    private int WeightOf(FormatKey key)
    {
        var step = NoteType.Step(key.Letters);
        var weight = _look!.Type.WeightOf(step.SemiBold, figure: false);
        return !_coarse ? weight : weight > (Regular + Bold) / 2 ? Bold : Regular;
    }

    /// <summary>[S-2136] A run's look, with the design's tracking for its step.</summary>
    private NoteRunLook LookOf(FormatKey key)
    {
        var step = NoteType.Step(key.Letters);
        var size = FamilyType.BaseOf(step);
        return new NoteRunLook(
            key.Letters == NoteLetters.Code ? 1 : 0,
            (int)Math.Round(step.FontSize * Points * 2),
            _coarse && WeightOf(key) == Bold,
            Twips(step.FontSize * _look!.Type.TrackingOf(size) / 1000),
            key.Italic,
            key.Strike,
            key.Link,
            (int)key.Ink);
    }

    private ITextCharacterFormat Format(FormatKey key)
    {
        if (_formats.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var look = LookOf(key);
        var format = Box.Document.GetDefaultCharacterFormat().GetClone();
        format.Name = Face(key.Letters);
        format.Size = look.HalfPoints / 2f;
        format.Weight = WeightOf(key);
        format.Spacing = look.Tracking / 20f;
        format.Italic = key.Italic ? FormatEffect.On : FormatEffect.Off;
        format.Strikethrough = key.Strike ? FormatEffect.On : FormatEffect.Off;
        format.Underline = key.Link ? UnderlineType.Single : UnderlineType.None;
        format.ForegroundColor = _look!.Of(key.Ink);

        _formats[key] = format;
        return format;
    }

    // -----------------------------------------------------------------------------------------
    // Input
    // -----------------------------------------------------------------------------------------

    private void OnTextChanged(object sender, RoutedEventArgs args)
    {
        if (_composing || _detached)
        {
            return;
        }

        Commit(record: true, raise: true);
    }

    private void OnCompositionStarted(RichEditBox sender, TextCompositionStartedEventArgs args) => _composing = true;

    /// <summary>The composition is text now; draw it, record it, save it.</summary>
    private void OnCompositionEnded(RichEditBox sender, TextCompositionEndedEventArgs args)
    {
        _composing = false;

        if (!_detached)
        {
            Commit(record: true, raise: true);
        }
    }

    private void OnSelectionChanged(object sender, RoutedEventArgs args)
    {
        if (_composing || _detached || _drawing)
        {
            return;
        }

        var (start, end) = Selection();
        _history.Record(_text, start, end);
        FollowBar();
    }

    private static bool Down(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    /// <summary>
    /// [S-1354]..[S-1356], [S-1360] The keys the note answers itself, caught before the control acts on
    /// them. Ctrl with anything other than clipboard, selection and caret keys is swallowed: RichEdit
    /// binds alignment, spacing, sub/superscript and list numbering to Ctrl chords, and each would put
    /// formatting into the note that the markdown does not hold. Ctrl+Alt is AltGr — how many layouts
    /// type @, € or { — so it always passes.
    /// </summary>
    private void OnPreviewKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (_detached)
        {
            return;
        }

        if (!IsModifier(args.Key))
        {
            // [S-14772] Back at the keyboard: the selection's bar goes (Escape closes it and nothing else).
            if (_bar is { IsOpen: true } && args.Key == VirtualKey.Escape)
            {
                args.Handled = true;
                CloseBar();
                return;
            }

            // [S-24592] Shift+arrows and Ctrl+A select on: it goes along.
            if (!Selects(args.Key))
            {
                CloseBar();
            }
        }

        if (_composing || _readOnly || (int)args.Key == ImeProcessKey)
        {
            return;
        }

        var ctrl = Down(VirtualKey.Control);
        var shift = Down(VirtualKey.Shift);
        var alt = Down(VirtualKey.Menu);
        var (start, end) = Selection();

        if (ctrl && !alt)
        {
            args.Handled = true;

            switch (args.Key)
            {
                case VirtualKey.B:
                    Apply(NoteEditing.ToggleWrap(_text, start, end, "**"));
                    return;

                case VirtualKey.I:
                    Apply(NoteEditing.ToggleWrap(_text, start, end, "*"));
                    return;

                case VirtualKey.Z:
                    Step(redo: shift);
                    return;

                case VirtualKey.Y:
                    Step(redo: true);
                    return;

                case VirtualKey.A or VirtualKey.C or VirtualKey.X or VirtualKey.V or VirtualKey.Insert
                    or VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down
                    or VirtualKey.Home or VirtualKey.End or VirtualKey.PageUp or VirtualKey.PageDown
                    or VirtualKey.Back or VirtualKey.Delete
                    or VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl
                    or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift:
                    args.Handled = false;
                    return;

                default:
                    return;
            }
        }

        switch (args.Key)
        {
            case VirtualKey.Enter when !alt:
                args.Handled = true;

                // Shift+Enter is a plain break: no list marker carried over.
                Apply(shift ? NoteEditing.InsertText(_text, start, end, "\n") : NoteEditing.PressEnter(_text, start, end));
                return;

            case VirtualKey.Tab when !ctrl && !alt:
                args.Handled = true;
                Apply(NoteEditing.ShiftIndent(_text, start, end, outdent: shift));
                return;
        }
    }

    /// <summary>[S-1360] Undo or redo: the snapshot's text and selection, without recording a new step.</summary>
    private void Step(bool redo)
    {
        if ((redo ? _history.Redo() : _history.Undo()) is not { } snapshot)
        {
            return;
        }

        Replace(snapshot.Text);
        Box.Document.Selection.SetRange(snapshot.Start, snapshot.End);
        Box.Document.Selection.ScrollIntoView(PointOptions.None);
        Commit(record: false, raise: true);
    }

    /// <summary>[S-1357] The control's own paste is cancelled; the clipboard's plain text goes in through the rules.</summary>
    private void OnPaste(object sender, TextControlPasteEventArgs args)
    {
        args.Handled = true;

        if (!_readOnly && !_detached)
        {
            _ = PasteAsync();
        }
    }

    private async Task PasteAsync()
    {
        try
        {
            var content = Clipboard.GetContent();
            if (!content.Contains(StandardDataFormats.Text))
            {
                return;
            }

            var text = await content.GetTextAsync();
            if (_detached || _readOnly || string.IsNullOrEmpty(text))
            {
                return;
            }

            // Read after the await: the caret may have moved while the clipboard answered.
            var (start, end) = Selection();
            Apply(NoteEditing.InsertText(_text, start, end, text));
        }
        catch (Exception ex)
        {
            // The clipboard is another process's: busy, or holding something that is not text.
            Log.Warn(Scope, "could not paste", ex);
        }
    }

    private static bool Selects(VirtualKey key) => key switch
    {
        VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down or VirtualKey.Home or VirtualKey.End or VirtualKey.PageUp or VirtualKey.PageDown => Down(VirtualKey.Shift),
        VirtualKey.A => Down(VirtualKey.Control) && !Down(VirtualKey.Menu),
        _ => false,
    };

    private static bool IsModifier(VirtualKey key) => key is VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl
        or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu
        or VirtualKey.LeftWindows or VirtualKey.RightWindows;

    /// <summary>[S-14772] A press in the text (to place the caret, to select again, a right-click) closes the selection's bar.</summary>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        CloseBar();
        _pressedLink = LinkAt(OffsetAt(args.GetCurrentPoint(Box).Position));
    }

    /// <summary>[S-23546] The link the last press was on, for a Ctrl+click and the menu a right-click opens; null elsewhere.</summary>
    private string? _pressedLink;

    /// <summary>[S-23546] A link was Ctrl+clicked, or its menu's line chosen: open it.</summary>
    public event Action<string>? LinkOpened;

    /// <summary>The place in the note of the character under <paramref name="at"/>, a point of <see cref="Box"/>; -1 beside the text.</summary>
    private int OffsetAt(Windows.Foundation.Point at)
    {
        // From the text's top, as the text object counts: in a scrolled note a link was looked for that far too high.
        var room = new Windows.Foundation.Point(at.X - Box.Padding.Left, at.Y - Box.Padding.Top + (Scroller?.VerticalOffset ?? 0));
        var range = Box.Document.GetRangeFromPoint(room, PointOptions.ClientCoordinates);
        foreach (var start in new[] { range.StartPosition, range.StartPosition - 1 })
        {
            if (start < 0 || start >= _text.Length)
            {
                continue;
            }

            // The nearest place between two characters: the one after it, or the one before it.
            Box.Document.GetRange(start, start + 1).GetRect(PointOptions.ClientCoordinates, out var rect, out _);
            if (room.X >= rect.Left && room.X <= rect.Right && room.Y >= rect.Top - NoteType.Half && room.Y <= rect.Bottom + NoteType.Half)
            {
                return start;
            }
        }

        return -1;
    }

    private string? LinkAt(int offset)
    {
        if (offset < 0 || offset > _text.Length)
        {
            return null;
        }

        var line = NoteEditing.LineIndexAt(_text, offset);
        return line < _lines.Count ? NoteLinks.At(_lines[line], offset - _lineStarts[line]) : null;
    }

    /// <summary>
    /// [S-1358] A click on a task's <c>[ ]</c> ticks it; length-preserving, so the caret stays put. [S-14772] Letting go over
    /// text the pointer selected opens the selection's bar there (<see cref="NoteMenus.OpensOnRelease"/>).
    /// </summary>
    private void OnPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_detached)
        {
            return;
        }

        var point = args.GetCurrentPoint(Box);
        var left = point.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased;

        // [S-23546] Ctrl+click, let go on the link it was pressed on: a click alone writes in it, as in any editor. The control selected the
        // sentence for it: the caret stands where it was clicked instead.
        if (left && _pressedLink is { } link && Down(VirtualKey.Control) && OffsetAt(point.Position) is >= 0 and var on && LinkAt(on) == link)
        {
            Select(on, on);
            LinkOpened?.Invoke(link);
            return;
        }

        if (_readOnly)
        {
            return;
        }

        var (start, end) = Selection();

        if (NoteMenus.OpensOnRelease(left, start, end, _readOnly))
        {
            OpenBar(point.Position);
            return;
        }

        if (!left || start != end || NoteEditing.TaskBoxAt(_text, start) is not { } line || NoteEditing.ToggleTaskLine(_text, line) is not { } toggled)
        {
            return;
        }

        Apply(new NoteEdit(toggled, start, end));
    }

    /// <summary>[S-14772] Focus that leaves the text for anything but a menu closes the selection's bar.</summary>
    private void OnLostFocus(object sender, RoutedEventArgs args)
    {
        if (!SelectedText.MenuHasFocus(Box))
        {
            CloseBar();
        }
    }

    // -----------------------------------------------------------------------------------------
    // The text's menus
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-14772] [S-24592] Open the selection's bar beside what is selected: the common formats, lit for what is in force there, the keyboard left to
    /// the text. <paramref name="pointer"/>: where the pointer let go, a point of <see cref="Box"/>.
    /// </summary>
    public void OpenBar(Windows.Foundation.Point? pointer)
    {
        if (SelectionBox() is not { } selected)
        {
            CloseBar();
            return;
        }

        var entries = Entries(NoteMenuOpening.Selected).ConvertAll(entry => entry.IsSeparator ? entry : entry with { Action = () => RunFromBar(entry.Action) });
        (_bar ??= new SelectionBar()).Show(Box, selected, entries, pointer);
    }

    /// <summary>[S-24592] What is selected, its look or its place changed under an open bar: it moves along, or goes with the selection.</summary>
    private void FollowBar()
    {
        if (_bar is { IsOpen: true } && !_barRuns)
        {
            OpenBar(null);
        }
    }

    private void RunFromBar(Action? command)
    {
        _barRuns = true;
        try
        {
            command?.Invoke();
        }
        finally
        {
            _barRuns = false;
        }

        // The words it stands over have moved: laid out before they are measured.
        Box.UpdateLayout();
        FollowBar();
    }

    /// <summary>The box round what is selected and in sight, in <see cref="Box"/>; null: nothing is.</summary>
    private GraphBox? SelectionBox()
    {
        var (start, end) = Selection();
        if (start == end)
        {
            return null;
        }

        // From the text's top, as the text object counts: what is in sight begins at the scroll.
        Box.Document.Selection.GetRect(PointOptions.ClientCoordinates, out var rect, out _);
        var padding = Box.Padding;
        return SelectionBarPlace.InSight(
            new GraphBox(padding.Left + rect.X, padding.Top + rect.Y - (Scroller?.VerticalOffset ?? 0), Math.Max(1, rect.Width), rect.Height),
            new GraphBox(0, 0, Box.ActualWidth, Box.ActualHeight));
    }

    private void CloseBar() => _bar?.Hide();

    /// <summary>[S-14772] The text's menu (<paramref name="opening"/>) as menu entries, from the rules (<see cref="NoteMenus.Text"/>).</summary>
    private List<ItemMenuEntry> Entries(NoteMenuOpening opening)
    {
        var (start, end) = Selection();
        var lines = NoteMenus.Text(opening, start != end, _readOnly, _menuLink is not null, _history.CanUndo, _history.CanRedo, NoteEditing.ActiveMarks(_text, start, end));
        return [.. lines.Select(Entry)];
    }

    private ItemMenuEntry Entry(NoteMenuLine line)
    {
        if (line.Divider)
        {
            return ItemMenuEntry.Separator;
        }

        return line.Item switch
        {
            NoteMenuItem.Cut => new(Glyphs.Cut, NotesStr.Common_Cut.Text(), () => Box.Document.Selection.Cut(), Disabled: line.Disabled, Quick: line.Quick, Shortcut: KeyChord.Ctrl(ChordKey.X)),
            NoteMenuItem.Copy => new(Glyphs.Copy, Str.Common_Copy.Text(), () => Box.Document.Selection.Copy(), Disabled: line.Disabled, Quick: line.Quick, Shortcut: KeyChord.Ctrl(ChordKey.C)),
            NoteMenuItem.Paste => new(Glyphs.Paste, NotesStr.Common_Paste.Text(), () => _ = PasteAsync(), Disabled: line.Disabled, Quick: line.Quick, Shortcut: KeyChord.Ctrl(ChordKey.V)),
            NoteMenuItem.Undo => new(Glyphs.Undo, NotesStr.WidgetsC_Notes_Editor_Undo.Text(), () => Step(redo: false), Disabled: line.Disabled, Shortcut: KeyChord.Ctrl(ChordKey.Z)),
            NoteMenuItem.Redo => new(Glyphs.Reset, NotesStr.WidgetsC_Notes_Editor_Redo.Text(), () => Step(redo: true), Disabled: line.Disabled, Shortcut: KeyChord.Ctrl(ChordKey.Y)),
            NoteMenuItem.OpenLink => new(Glyphs.OpenExternal, NotesStr.Notes_OpenLink.Text(), OpenMenuLink),
            NoteMenuItem.SelectAll => new(null, Str.Folder_SelectAll.Text(), () => Box.Document.Selection.SetRange(0, _text.Length), Shortcut: KeyChord.Ctrl(ChordKey.A)),
            _ => Format(line),
        };
    }

    /// <summary>
    /// [S-1365] A format's line: its icon (Segoe Fluent's where the font has one, checked against it; "H" and "1." where it has
    /// none), its name, its key where it has one, lit while in force ([S-1359]).
    /// </summary>
    private ItemMenuEntry Format(NoteMenuLine line)
    {
        var command = line.Format ?? NoteCommand.Bold;
        var (glyph, name, keys) = command switch
        {
            NoteCommand.Bold => (Glyphs.Bold, NotesStr.Widget_Notes_Fmt_Bold.Text(), KeyChord.Ctrl(ChordKey.B)),
            NoteCommand.Italic => (Glyphs.Italic, NotesStr.Widget_Notes_Fmt_Italic.Text(), KeyChord.Ctrl(ChordKey.I)),
            NoteCommand.Strike => (Glyphs.Strikethrough, NotesStr.Widget_Notes_Fmt_Strike.Text(), (KeyChord?)null),
            NoteCommand.Code => (Glyphs.Code, NotesStr.Widget_Notes_Fmt_Code.Text(), null),
            NoteCommand.Heading => ("H", NotesStr.WidgetsC_Notes_Editor_HeadingTip.Text(), null),
            NoteCommand.Bullet => (Glyphs.BulletList, NotesStr.Widget_Notes_Fmt_Bullet.Text(), null),
            NoteCommand.Ordered => ("1.", NotesStr.Widget_Notes_Fmt_Numbered.Text(), null),
            NoteCommand.Task => (Glyphs.Checklist, NotesStr.Widget_Notes_Fmt_Task.Text(), null),
            _ => (Glyphs.Quote, NotesStr.Widget_Notes_Fmt_Quote.Text(), null),
        };

        return new ItemMenuEntry(glyph, name, () => Run(command), Disabled: line.Disabled, Checked: line.On, Quick: line.Quick, Shortcut: keys);
    }

    private string? _menuLink;

    private void OpenMenuLink()
    {
        if (_menuLink is { } link)
        {
            LinkOpened?.Invoke(link);
        }
    }

    /// <summary>[S-1110] Re-read the texts this editor set once (the placeholder) after the language changed; the menus are built on every open.</summary>
    public void RefreshTexts()
    {
        if (_box is not null)
        {
            _box.PlaceholderText = NotesStr.Notes_Placeholder.Text();
        }
    }

    /// <summary>
    /// [S-14772] The text's own menu, in place of the control's: that one carries Bold, Italic and Underline, which would put
    /// formatting into the note that its markdown does not hold. Opened by a right-click, Shift+F10 or the Menu key.
    /// </summary>
    private void BuildMenu(RichEditBox box)
    {
        // One with an icon row, whatever the note holds: Cut, Copy and Paste always stand in it (NoteMenus.Text).
        var menu = (CommandBarFlyout)ItemMenu.Build(Entries(NoteMenuOpening.Context))!;
        menu.Opening += (_, _) =>
        {
            CloseBar();
            ItemMenu.Fill(menu, Entries(NoteMenuOpening.Context));
        };

        // [S-23546] A right-click on a link has a line that opens it; the keyboard's menu asks the caret.
        box.ContextRequested += OnContextRequested;
        box.ContextFlyout = menu;
    }

    /// <summary>[S-24593] Asked for, with nothing selected: the text's menu opens at the pointer by itself, as every menu.</summary>
    private void OnContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        Windows.Foundation.Point? at = args.TryGetPosition(sender, out var point) ? point : null;
        _menuLink = LinkAt(at is { } on ? OffsetAt(on) : Selection().Start);
        args.Handled = SelectionBox() is not null;
        if (args.Handled)
        {
            OpenMenu(at);
        }
    }

    /// <summary>
    /// [S-24593] Open the text's menu for what is selected, on a side of it (<see cref="SelectionBarPlace.MenuOf"/>), so what it acts on can be read.
    /// <paramref name="at"/>: the pointer, if it asked.
    /// </summary>
    public void OpenMenu(Windows.Foundation.Point? at)
    {
        if (Box.ContextFlyout is not { } menu || Box.XamlRoot is not { } root || SelectionBox() is not { } selected)
        {
            return;
        }

        var local = new Windows.Foundation.Rect(selected.X, selected.Y, selected.Width, selected.Height);
        var shown = Box.TransformToVisual(null).TransformBounds(local);
        var room = SelectedText.Room(root, shown);
        var x = Math.Clamp(at?.X ?? selected.X, 0, Box.ActualWidth);
        var (placement, position) = SelectionBarPlace.MenuOf(new(shown.X, shown.Y, shown.Width, shown.Height), Entries(NoteMenuOpening.Context).Count, room) switch
        {
            MenuSide.Over => (FlyoutPlacementMode.TopEdgeAlignedLeft, new Windows.Foundation.Point(x, local.Top)),
            MenuSide.Right => (FlyoutPlacementMode.RightEdgeAlignedTop, new Windows.Foundation.Point(local.Right + FamilySpace.S1, local.Top)),
            MenuSide.Left => (FlyoutPlacementMode.LeftEdgeAlignedTop, new Windows.Foundation.Point(local.Left - FamilySpace.S1, local.Top)),
            _ => (FlyoutPlacementMode.BottomEdgeAlignedLeft, new Windows.Foundation.Point(x, local.Bottom)),
        };
        FlyoutShow.At(menu, Box, new FlyoutShowOptions { ShowMode = FlyoutShowMode.Standard, Placement = placement, Position = position });
    }
}
