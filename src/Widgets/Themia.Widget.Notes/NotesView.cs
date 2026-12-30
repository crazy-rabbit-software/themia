using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Notes;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1346] A markdown note from the notes kept on this PC (<see cref="IWidgetHost.Notes"/>).
/// <para>
/// The widget is a window onto a note, not the note: its config holds only which note
/// (<see cref="NotesConfig.NoteId"/>), so the note outlives the widget, two widgets can show one
/// note, and switching or deleting a widget never touches the text. A widget with no note yet gets a
/// new one of its own the first time it is shown. A widget whose note was deleted elsewhere says so
/// rather than quietly showing another ([S-1347]).
/// </para>
/// <para>
/// The note is one text (<see cref="MarkdownEditor"/>), read and written in where it stands ([S-23540]; its formats are the text's own menus,
/// [S-14772]); a card with no room for its lines says what is in it (<see cref="NoteSmallView"/>). This view
/// binds both to the pool, saves on a debounce and on blur and detach, and draws the head ([S-20235]: the note's name,
/// what is left of its tasks, its picker and "…", the search icon, the problem glyph while a write failed) over the text alone.
/// A note it cannot show is a message under the head. It shows the one note at every size; another is picked or searched for in
/// the head, never from a list beside the text.
/// </para>
/// </summary>
internal sealed partial class NotesView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware, IWidgetLookAware, IWidgetContextActions, IWidgetKeys
{
    /// <summary>[S-21710] The text keeps its own insets, none on a Transparent card (<see cref="NoteForms.PageInset"/>): the card moves nothing.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20167] The head's hairline follows what the note stands on.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        _found.Ground = ground;
        _bare = ground == WidgetGround.Transparent;
        _frame.Apart = _bare;
        PadText();
        Lay();
    }

    /// <summary>[S-23545] The text is drawn with values, not with brushes: the design's now.</summary>
    public void ApplyLook(FontFamily? font)
    {
        _editor.Follow(font);
        FitLinesSoon();
    }

    /// <summary>[S-20164] The card menu's lines: the head's own, [S-24562] and the picker where the bar has none standing.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => Editable ? [.. _frame.Actions, .. Choosing, FullScreen.Line(EnterFullScreen)] : [.. _frame.Actions, .. Choosing];

    private const string Scope = "notes";

    /// <summary>
    /// [S-128] How long typing pauses before the note is handed to the pool. A write-rate limit, not
    /// a correctness path: <see cref="Flush"/> on blur and on <see cref="Detach"/> is what keeps the
    /// last sentence.
    /// </summary>
    private static readonly TimeSpan SaveDebounce = TimeSpan.FromMilliseconds(400);

    /// <summary>What the widget can show.</summary>
    private enum NoteState
    {
        /// <summary>The note, editable.</summary>
        Ready,

        /// <summary>A preview card (a debug render) with no note: the empty editor, nothing is created.</summary>
        Unbound,

        /// <summary>[S-1347] The note this widget shows was deleted.</summary>
        Deleted,

        /// <summary>The note exists but its file could not be read this time.</summary>
        Unreadable,

        /// <summary>No note pool at all.</summary>
        Unavailable,
    }

    private readonly MarkdownEditor _editor = new();

    /// <summary>[S-1347] [S-6714] What the widget says instead of the note it cannot show, under the head.</summary>
    private readonly MessageView _message = new() { Margin = default, Visibility = Visibility.Collapsed };

    /// <summary>[S-20235] The head and the body beside it (root [S-18800], [S-20290]): the note's name, its picker and "…", the search icon.</summary>
    private readonly HeadFrame _frame = new(ownsTopEdge: true);

    private HeadView Head => _frame.Head;

    /// <summary>[S-20236] The head's own buttons: the name is cut before they go (they are the way to another note).</summary>
    private readonly LineParts _tools = new() { NameGivesWayFirst = true };
    private readonly HeadPicker _picker;
    private readonly Border _more;

    /// <summary>[S-1362] The problem glyph while the note's last write failed, in the head before its search icon.</summary>
    private readonly KitStatus _status;
    private readonly DispatcherQueueTimer? _saveTimer;

    private IWidgetSurface? _surface;
    private readonly IWidgetHost _host;
    private INotes? _pool;
    private NotesConfig _config = new();
    private string? _shownId;
    private NoteState _state = NoteState.Unbound;
    private bool _dirty;
    private bool _resolving;
    private bool _editorFocused;

    /// <summary>A box in the head (the search's, the name's) has the keys.</summary>
    private bool _headFocused;

    /// <summary>[S-21723] "Edited 18 minutes ago" grows older.</summary>
    private IDisposable? _clock;

    private bool _detached;

    public NotesView(IWidgetHost host)
    {
        _host = host;

        _status = new KitStatus(host);
        _picker = new HeadPicker(_tools, this, Glyphs.Note, () => NotesStr.WidgetsC_Notes_ChooseNote.Text(), () => _pool is { } pool && !_detached ? PickerLines(pool.Notes, _shownId) : [], on => _surface?.RequestTextInput(on));
        _more = _tools.Add(LinePartKind.Button, ToolLine.Button(Glyphs.More, NotesStr.WidgetsC_Notes_MoreOptions.Text(), OnMoreClick));
        _found = NewFound(host);

        FillHead();

        _editor.TextEdited += OnTextEdited;
        _editor.LinkOpened += OnLinkOpened;
        Loaded += OnLoaded;

        // The dispatcher timer is the debounce. Where there is no dispatcher queue (a design-time or
        // test host) the note is still handed over on blur and on detach; only save-as-you-type is lost.
        _saveTimer = DispatcherQueue.GetForCurrentThread()?.CreateTimer();

        if (_saveTimer is null)
        {
            Log.Warn(Scope, "no dispatcher queue on this thread; the note saves on blur and on close only");
        }
        else
        {
            _saveTimer.Interval = SaveDebounce;
            _saveTimer.IsRepeating = false;
            _saveTimer.Tick += OnSaveTick;
        }

        Lay();
    }

    /// <summary>[S-20235] The head's parts, search and rename, and the body beside it: where the head stands is the frame's (root [S-20290]).</summary>
    private void FillHead()
    {
        Head.Trail = _tools;
        Head.Searched += OnSearch;
        Head.PickFirst = PickFound;
        Head.Renames = Rename;
        Head.Keys = on =>
        {
            _headFocused = on;
            UpdateKeyboard();
        };

        _frame.Least(static () => OneSize.FormsDecide);
        _frame.Add(_found);
        _frame.Add(_message);
        Children.Add(_frame);
        Children.Add(_small);
        _status.Place(this);
    }

    /// <summary>[S-14770] The head stands on the card's top edge, the editor pads itself: the card gives its top no inset.</summary>
    public bool OwnsTopEdge => true;

    /// <summary>
    /// [S-129] A Windows 11 text field with no chrome at rest, so the note reads as writing on the
    /// card — and [S-3962] none under the pointer either: the field does not light up as the pointer
    /// crosses it, nor when it is clicked into: focus draws no fill, accent frame or line either (user
    /// requirement); the caret alone says where the keys go.
    /// <para>
    /// The brushes are replaced through the control's own resource keys, not through its
    /// <c>Background</c>: the stock template's visual states assign the pointer-over and focused
    /// backgrounds straight onto the border element, which outranks any local value, and the field
    /// would light up as a solid rectangle the moment the pointer crossed it. A
    /// <see cref="RichEditBox"/> shares these keys with the text box.
    /// </para>
    /// </summary>
    private void BuildEditor()
    {
        if (_editor.Made || _detached || !IsLoaded || !ShowsText)
        {
            return;
        }

        // Nothing may wait to be laid out as the control is made (MarkdownEditor.Make).
        UpdateLayout();
        var box = _editor.Make();

        // [S-14303] The editor is the card's free field: the note's text stands from its top as written.
        FieldMark.Mark(box);
        var clear = Family.Brush(ColourRole.Clear);

        box.Resources["TextControlBackground"] = clear;
        box.Resources["TextControlBackgroundPointerOver"] = clear;
        box.Resources["TextControlBackgroundFocused"] = clear;
        box.Resources["TextControlBackgroundDisabled"] = clear;
        box.Resources["TextControlBackgroundReadOnly"] = clear;

        // [S-23540] One colour in every state: the control sets the whole text in another one as it takes the keys, over every mark's, where a state's
        // is not the one before (Themia light on a dark Windows). The hint too, which Windows' own dims on focus.
        foreach (var state in new[] { string.Empty, "PointerOver", "Focused", "Disabled", "ReadOnly" })
        {
            box.Resources["TextControlForeground" + state] = Family.Brush(ColourRole.TextPrimary);
            box.Resources["TextControlPlaceholderForeground" + state] = Family.Brush(ColourRole.TextTertiary);
        }

        // No frame at rest, under the pointer or on focus: the border is no thickness in every state
        // (the focused state's own thickness, which draws the accent line past the box's, included),
        // so no brush of it is ever drawn and none needs replacing.
        box.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
        box.UseSystemFocusVisuals = false;

        box.BorderThickness = new Thickness(0);
        box.CornerRadius = Family.Radius;

        // [S-14770] [S-14303] The field is the card's whole box under the head, edge to edge and to its foot (WR-3: "the inset is padding
        // inside the item, never a margin round the items"); the words stand in the insets of the note as it is read (PadText).
        box.Margin = default;
        box.MinHeight = 0;
        box.HorizontalAlignment = HorizontalAlignment.Stretch;
        box.VerticalAlignment = VerticalAlignment.Stretch;
        box.VerticalContentAlignment = VerticalAlignment.Top;
        box.Foreground = Family.Brush(ColourRole.TextPrimary);

        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);

        // [S-14773] Whole lines at the foot: measured once the text or the box is laid out again.
        box.TextChanged += OnTextLaid;
        box.SizeChanged += OnTextSized;
        box.Loaded += OnTextLoaded;
        box.GotFocus += OnEditorGotFocus;
        box.LostFocus += OnEditorLostFocus;
        PadText();
        _frame.Add(box);
        UpdateBody();
    }

    /// <summary>
    /// [S-21725] The view stands in its window and nothing is being built: the note's text is made, before it is first drawn. One that comes on
    /// show later (a card made larger) is made after the pass that asked for it.
    /// </summary>
    private void OnLoaded(object sender, RoutedEventArgs args) => BuildEditor();

    private void OnTextLaid(object sender, RoutedEventArgs args) => FitLinesSoon();

    private void OnTextSized(object sender, SizeChangedEventArgs args) => FitLinesSoon();

    private void OnTextLoaded(object sender, RoutedEventArgs args)
    {
        if (_editor.Scroller is { } scroll)
        {
            scroll.ViewChanged -= OnTextScrolled;
            scroll.ViewChanged += OnTextScrolled;
        }

        Land();
        FitLinesSoon();
    }

    /// <summary>Back at its top, the text's foot is measured again: scrolled, it was left alone.</summary>
    private void OnTextScrolled(object? sender, ScrollViewerViewChangedEventArgs args)
    {
        if (!args.IsIntermediate && sender is ScrollViewer { VerticalOffset: 0 })
        {
            FitLinesSoon();
        }
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        // A note changes when it is typed in, not when time passes; how long ago that was does.
        _clock = ticker.Subscribe(TimeSpan.FromMinutes(1), UpdatePhrase);
        _pool = _host.Notes;

        if (_pool is not null)
        {
            _pool.Changed += OnPoolChanged;
            _pool.SaveStateChanged += OnSaveStateChanged;
        }

        Strings.Changed += OnLanguage;
        _frame.Attach(_surface);
        ApplyConfig(config);
    }

    /// <summary>[S-1110] Re-read every text this view set; the note itself is the user's and stays.</summary>
    private void OnLanguage(Locale locale)
    {
        _editor.RefreshTexts();
        _frame.Relabel();
        _picker.Relabel();
        ToolLine.Retip(_more, NotesStr.WidgetsC_Notes_MoreOptions.Text());
        Lay();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as NotesConfig ?? new NotesConfig();
        StandHead();

        Resolve();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        StandHead();
        _found.Size(_frame.Size(area));
        Lay();
    }

    // -----------------------------------------------------------------------------------------
    // Which note
    // -----------------------------------------------------------------------------------------

    /// <summary>
    /// [S-1346] Find the note this widget shows and put it in the editor. With none chosen, a desktop
    /// widget gets a new note of its own and remembers it; a preview card does not, since nothing
    /// could ever reach that note again. A note that was deleted is not replaced ([S-1347]).
    /// </summary>
    private void Resolve()
    {
        if (_detached || _resolving)
        {
            return;
        }

        _resolving = true;

        try
        {
            var next = ResolveId();

            // Leaving a note: whatever was typed into it goes to it first, never to the next one.
            if (!string.Equals(next, _shownId, StringComparison.Ordinal))
            {
                Flush();
                _shownId = next;
                Show(newDocument: true);
            }
            else
            {
                Show(newDocument: false);
            }
        }
        finally
        {
            _resolving = false;
        }

        Lay();
    }

    private string? ResolveId()
    {
        if (_pool is null)
        {
            return null;
        }

        if (string.IsNullOrEmpty(_config.NoteId) && _surface is { IsPreview: false } surface)
        {
            _config.NoteId = _config.Introduces ? NoteIntroduction.In(_pool) : _pool.Create(NotesStr.Notes_NewName.Text());
            _config.Introduces = false;
            surface.RequestSave();
        }

        return _config.NoteId;
    }

    /// <summary>Put the shown note in the editor and decide the state. An unflushed local edit outranks the store.</summary>
    private void Show(bool newDocument)
    {
        var meta = _pool?.Find(_shownId);

        _state = _pool is null ? NoteState.Unavailable
            : _shownId is null ? NoteState.Unbound
            : meta is null ? NoteState.Deleted
            : NoteState.Ready;

        string? text = null;

        if (_state == NoteState.Ready)
        {
            var read = _pool!.Read(_shownId);
            if (read.Status == NoteReadStatus.Found)
            {
                text = read.Text;
            }
            else
            {
                _state = NoteState.Unreadable;
            }
        }

        if (_state != NoteState.Ready)
        {
            // [S-1342] Nothing to write into. A pending edit is dropped rather than resurrecting the note.
            _dirty = false;
            _saveTimer?.Stop();
        }

        _editor.IsReadOnly = !Editable;

        if (newDocument)
        {
            _came = null;
            _editor.Reset(text ?? string.Empty);
        }
        else if (!_dirty && text is not null)
        {
            // [S-1348] A change made elsewhere — another widget on this note, "Clear" in settings —
            // is taken only when nothing typed here is waiting: ours has not landed yet, and last
            // write wins.
            _editor.Load(text);
        }
    }

    /// <summary>The note can be typed in: a real note, or a preview's draft that is never saved.</summary>
    private bool Editable => _state is NoteState.Ready or NoteState.Unbound;

    /// <summary>
    /// The body under the head: what the search found while it has words in it ([S-20237]), else the note's text; or [S-1347] [S-6714] what the widget says when it cannot show one: the note's glyph for a note that is gone or a PC with
    /// no notes, the warning for a note whose file could not be read. A small card has the note's words alone ([S-21721]).
    /// </summary>
    private void UpdateBody()
    {
        var sentence = _state switch
        {
            NoteState.Deleted => NotesStr.Notes_Deleted.Text(),
            NoteState.Unreadable => NotesStr.WidgetsC_Notes_Unreadable.Text(),
            NoteState.Unavailable => NotesStr.WidgetsC_Notes_Unavailable.Text(),
            _ => null,
        };

        if (sentence is not null && _full is { } full)
        {
            // [S-23715] Deleted elsewhere, or unreadable: the card says so.
            full.Close();
            return;
        }

        var note = !Finding && sentence is null;
        var small = note && Small;
        ShowsText = IsFullScreen || (note && !small);
        _found.Visibility = Seen(Finding);
        _small.Visibility = Seen(small);
        _frame.Visibility = Seen(!small);
        if (_editor.Made)
        {
            _editor.Box.Visibility = Seen(ShowsText);
        }
        else if (ShowsText && IsLoaded)
        {
            DispatcherQueue.TryEnqueue(BuildEditor);
        }

        if (note || Finding)
        {
            _message.Hide();
        }
        else
        {
            // [S-1347] A deleted note's own way on: the picker, from the message too, in the title's words. It asks for a note as a set-up does.
            var gone = _state == NoteState.Deleted;
            _message.Show(
                gone ? StatusKind.Setup : _state == NoteState.Unreadable ? StatusKind.Problem : StatusKind.Empty,
                sentence!,
                gone ? new ItemStateAction(NotesStr.WidgetsC_Notes_ChooseNote.Text(), _picker.Open) : null,
                shorter: gone ? [NotesStr.Notes_DeletedShort.Text()] : null);
        }

        if (Finding)
        {
            ShowFound();
        }
        else if (small)
        {
            Say();
        }
    }

    /// <summary>The note's text is what the body shows.</summary>
    private bool ShowsText { get; set; }

    private static Visibility Seen(bool seen) => seen ? Visibility.Visible : Visibility.Collapsed;

    private void OnPoolChanged(string? id)
    {
        if (_detached || _resolving)
        {
            return;
        }

        if (id is null || string.Equals(id, _shownId, StringComparison.Ordinal))
        {
            Show(newDocument: false);
            Lay();
        }
        else if (Finding)
        {
            // [S-20237] Another note's text changed while its words are searched.
            UpdateBody();
        }
    }

    // -----------------------------------------------------------------------------------------
    // Typing and saving
    // -----------------------------------------------------------------------------------------

    private void OnTextEdited(string text)
    {
        UpdatePhrase();
        if (_detached || _state != NoteState.Ready)
        {
            // A preview's draft has nowhere to go.
            return;
        }

        _dirty = true;
        _saveTimer?.Start(); // restarts the countdown, so a run of keystrokes is one write
    }

    /// <summary>[S-23546] An address as the browser's, a mail one as the mail app's.</summary>
    private void OnLinkOpened(string link)
    {
        if (link.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
        {
            _host.Launcher.OpenMailLink(link);
        }
        else
        {
            _host.Launcher.Open(link);
        }
    }

    /// <summary>[S-14773] A fit of the foot is asked: one, after the layout the change asks for.</summary>
    private bool _fitPosted;

    private void FitLinesSoon()
    {
        if (_fitPosted || _detached || !_editor.Made)
        {
            return;
        }

        _fitPosted = DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, FitLines);
    }

    /// <summary>
    /// [S-14773] No line cut mid-height at the foot: the line the inset's foot would cut is not drawn, the foot's padding
    /// taking the room down to where the last whole line ends (<see cref="NotesLayout.CutLine"/>). Scrolled, the
    /// foot stays as it is: nothing under the reader's eyes may move, and the lines there are the scrolling's.
    /// </summary>
    private void FitLines()
    {
        _fitPosted = false;
        var box = _editor.Box;
        if (_detached || !(box.ActualHeight > 0) || _editor.Scroller is not { VerticalOffset: 0 })
        {
            return;
        }

        _editor.PlaceHint();
        var room = box.ActualHeight - box.Padding.Top;
        var bottoms = _editor.LineBottoms(room);
        var foot = NotesLayout.CutLine(room, bottoms);
        if (Math.Abs(box.Padding.Bottom - foot) > 0.01)
        {
            box.Padding = box.Padding with { Bottom = foot };
        }
    }

    /// <summary>
    /// Ask the surface for the keyboard. Outside edit mode it is unfocusable, so without this the
    /// caret blinks here while the letters go to whatever window actually has focus.
    /// </summary>
    private void OnEditorGotFocus(object sender, RoutedEventArgs args)
    {
        _editorFocused = true;
        UpdateKeyboard();
    }

    private void OnEditorLostFocus(object sender, RoutedEventArgs args)
    {
        _editorFocused = false;
        Flush();
        UpdateKeyboard();
    }

    /// <summary>Typing asks for the keyboard: the editor, and the head's boxes.</summary>
    private void UpdateKeyboard()
    {
        // [S-23713] Full screen asks for them itself, and is told by its host when another app takes them.
        if (!IsFullScreen)
        {
            _surface?.RequestTextInput(!_detached && (_editorFocused || _headFocused));
        }
    }

    private void OnSaveTick(DispatcherQueueTimer sender, object args) => Flush();

    /// <summary>
    /// Hand the editor's text to the pool. Idempotent: with nothing pending it does nothing, so
    /// calling it from four places costs nothing.
    /// </summary>
    private void Flush()
    {
        _saveTimer?.Stop();

        if (!_dirty)
        {
            return;
        }

        _dirty = false;

        if (_state == NoteState.Ready && _shownId is not null)
        {
            _pool?.Write(_shownId, _editor.Text);
        }

        UpdateStatus();
    }

    private void OnSaveStateChanged()
    {
        if (!_detached)
        {
            UpdateStatus();
        }
    }

    /// <summary>
    /// [S-1362] "Not saved, trying again" while the note's last write failed, in the head's words or its problem glyph (<see cref="UpdatePhrase"/>), and nothing
    /// at all otherwise: no word or character count, no "Saved" (user requirement).
    /// </summary>
    private void UpdateStatus() => ShowUnsaved(_state == NoteState.Ready && _pool?.WriteFailed == true);

    private void ShowUnsaved(bool unsaved)
    {
        var words = unsaved ? NotesStr.Notes_NotSavedTrying.Text() : string.Empty;
        var changed = words != _unsaved;
        _unsaved = words;
        if (changed)
        {
            PadText();
            UpdateBody();
            UpdatePhrase();
        }
    }

    // -----------------------------------------------------------------------------------------
    // The head
    // -----------------------------------------------------------------------------------------

    /// <summary>[S-20235] The head's name and buttons and the body for what is shown now. Cheap: nothing is rebuilt here.</summary>
    private void Lay()
    {
        if (_detached)
        {
            return;
        }

        UpdateTitle();
        UpdateOverview();
        _tools.Want(_more, NoteMenus.More(_state is NoteState.Ready or NoteState.Unbound).Count > 0);
        UpdateBody();
        UpdateStatus();
        UpdatePhrase();
    }

    /// <summary>[S-20236] "…": what acts on the note shown (<see cref="NoteMenus.More"/>), as a menu under it.</summary>
    private void OnMoreClick()
    {
        if (_detached || _state != NoteState.Ready || _shownId is not { } shown)
        {
            // A picture's "…" opens nothing: there is no note behind it.
            return;
        }

        OpenMore(shown);
    }

    private void OpenMore(string shown)
    {
        var entries = NoteMenus.More(noteShown: true).Select(item => item switch
        {
            NoteMenuItem.FullScreen => new ItemMenuEntry(Glyphs.FullScreen, Str.Kit_FullScreen.Text(), EnterFullScreen),
            NoteMenuItem.Rename => new ItemMenuEntry(Glyphs.Rename, NotesStr.WidgetsC_Notes_RenameEllipsis.Text(), Rename),
            _ => new ItemMenuEntry(Glyphs.Delete, NotesStr.WidgetsC_Notes_DeleteNoteEllipsis.Text(), () => _ = DeleteAsync(shown), Danger: true),
        });

        ItemMenu.Open(_more, entries);
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        // Before anything is unhooked: this is the last chance the last sentence has.
        _full?.Close(keepsKeys: false);
        Flush();
        _detached = true;
        _frame.Detach();
        _status.Detach();
        Strings.Changed -= OnLanguage;

        if (_saveTimer is not null)
        {
            _saveTimer.Stop();
            _saveTimer.Tick -= OnSaveTick;
        }

        if (_pool is not null)
        {
            _pool.Changed -= OnPoolChanged;
            _pool.SaveStateChanged -= OnSaveStateChanged;
        }

        _editor.TextEdited -= OnTextEdited;
        if (_editor.Made)
        {
            // [S-23910] The control outlives the card: whatever stays hooked keeps the card with it.
            _editor.Box.GotFocus -= OnEditorGotFocus;
            _editor.Box.LostFocus -= OnEditorLostFocus;
            _editor.Box.Loaded -= OnTextLoaded;
            _editor.Box.TextChanged -= OnTextLaid;
            _editor.Box.SizeChanged -= OnTextSized;
            if (_editor.Scroller is { } scroll)
            {
                scroll.ViewChanged -= OnTextScrolled;
            }
        }

        _editor.LinkOpened -= OnLinkOpened;
        Loaded -= OnLoaded;
        _clock?.Dispose();
        _clock = null;
        _editor.Detach();
        _surface?.RequestTextInput(false);
    }
}
