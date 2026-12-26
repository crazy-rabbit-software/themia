using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Windows.System;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>
/// [S-13950] The one inline text box (owner, 2026-11-19: "layout shifts for these kind of inputs should never happen"):
/// the box a widget types into in place of one of its texts (the add row's line, a row's title, a habit's name, a
/// fence's title, a folder item's name). It <b>stands in exactly the box of the words it replaces</b>
/// (<see cref="StandIn"/>): the same panel, place and cell, margin and alignment, the words' type (size, family, weight,
/// tracking, alignment) at their place, as tall as their line (<see cref="InlineFit"/>), so opening it, typing in it,
/// committing or cancelling it moves and resizes nothing else.
/// <para>
/// What WinUI's text box would add is taken out, in every state: its 32 minimum and 64 minimum width, its padding and
/// border (the words stand where the text stood), its fill and frame under the pointer and on focus (the caret, the
/// selection and the placeholder say where the keys go, as the note's field, [S-3962]), the clear button (a 30-wide
/// button that also asks for its own height) and the header. It never wraps taller: long words scroll in it, as in any
/// one-line box.
/// </para>
/// </summary>
public sealed partial class InlineBox : TextBox, ITypedOver
{
    /// <summary>Where the box stands in for its words.</summary>
    private readonly WordsPlace _place;

    /// <summary>The words it stands in for: its hint is drawn as they are.</summary>
    private readonly TextBlock _words;

    /// <param name="words">The words the box stands in for: it takes their type, their line and, open, their place.</param>
    /// <param name="text">What the box holds when it opens.</param>
    /// <param name="lines">[S-23702] The lines the words stand in: a box of more than one wraps inside them, as they do, and never grows taller.</param>
    public InlineBox(TextBlock words, string text, int lines = 1)
    {
        ArgumentNullException.ThrowIfNull(words);

        _place = new WordsPlace(this, words);
        _words = words;
        Text = text ?? string.Empty;
        AcceptsReturn = false;

        // The words' type, exactly: the box's text is theirs, at their place.
        FontSize = words.FontSize;
        // [S-15778] The words' face as DirectWrite draws it: XAML draws Segoe UI Variable at the optical size its size takes
        // (Text at 14), the platform's box the variable font's own default, wider and shorter; named, the box draws theirs.
        // [S-20455] A Caption's face the box does not know by name: the family, drawn closer.
        var (face, tracking) = InlineFit.BoxFace(InkMeter.FaceOf(words.FontFamily?.Source, words.FontSize), words.FontSize);
        FontFamily = new Microsoft.UI.Xaml.Media.FontFamily(face);
        FontWeight = words.FontWeight;
        FontStretch = words.FontStretch;
        CharacterSpacing = words.CharacterSpacing + tracking;
        TextAlignment = words.TextAlignment;
        Foreground = Family.Brush(ColourRole.TextPrimary);
        PlaceholderForeground = Family.Brush(ColourRole.TextSecondary);

        // What the platform's box adds around its text, gone: the minimums (32 tall, 64 wide), the padding, the frame;
        // its height is the words' line (WinUI's own line of Body is 19.3, inside it).
        var line = words.LineHeight > 0 ? words.LineHeight : FamilyType.LineOf(words.FontSize);
        var fit = InlineFit.Of(line, lines);
        TextWrapping = fit.Wraps ? TextWrapping.Wrap : TextWrapping.NoWrap;
        if (fit.Height > 0)
        {
            Height = fit.Height;
        }

        Bared(this);

        // Its caret scrolls the words inside it, never the list round it: the box stands where its words stood, which the
        // row they are in has brought into sight (its ring, [S-1288]); the platform's request on focus and on every key
        // scrolled a folder's tiles by 2.
        BringIntoViewRequested += OnBringIntoViewRequested;

        // The display's scale is known once it stands in its words' place.
        Loaded += (_, _) => StandOnBaseline();
    }

    /// <summary>
    /// [S-18802] The box that renames <paramref name="words"/>, holding <paramref name="current"/>, all of it selected: Enter or losing the keys ends it with
    /// what it holds, Escape with null (<paramref name="ended"/>, which may hear more than one end); <paramref name="keys"/> asks the surface for them.
    /// </summary>
    public static InlineBox Naming(TextBlock words, string current, int most, Action<string?> ended, Action<bool>? keys, int lines = 1)
    {
        ArgumentNullException.ThrowIfNull(ended);
        var box = new InlineBox(words, current, lines) { IsSpellCheckEnabled = false, MaxLength = most };
        box.KeyDown += (_, args) =>
        {
            if (args.Key is VirtualKey.Enter or VirtualKey.Escape)
            {
                args.Handled = true;
                ended(args.Key == VirtualKey.Enter ? box.Text : null);
            }
        };
        box.GotFocus += (_, _) => keys?.Invoke(true);
        box.LostFocus += (_, _) => ended(box.Text);
        box.Loaded += (_, _) => box.SelectAll();
        return box;
    }

    /// <summary>[S-20457] What moves the box's text onto its words' baseline: drawn moved, so its line keeps its room and never scrolls in it.</summary>
    private readonly TranslateTransform _onBaseline = new();

    /// <summary>
    /// [S-15793] [S-20457] The box's text on its words' baseline, by whole pixels of the display it stands on
    /// (<see cref="InlineFit.BaselineShift"/>): the platform's box stands it at its face's ascent, higher in a line of the same height; how much
    /// higher is the face's own (WR-111: a design's serif stood 3.3 DIP high).
    /// </summary>
    private void StandOnBaseline()
        => _onBaseline.Y = InlineFit.BaselineShift(BaselineOf(_words, inLine: true), BaselineOf(_words, inLine: false), (XamlRoot ?? _words.XamlRoot)?.RasterizationScale ?? 1);

    /// <summary>The letter the baseline is measured on: any text gives the same.</summary>
    private const string Capital = "H";

    /// <summary>How far under its top a text in <paramref name="words"/>' type draws its baseline: in their line, or in the face's own (its ascent).</summary>
    internal static double BaselineOf(TextBlock words, bool inLine)
    {
        var probe = new TextBlock { Text = Capital, FontSize = words.FontSize, FontWeight = words.FontWeight, FontStretch = words.FontStretch, FontFamily = words.FontFamily };
        if (inLine)
        {
            probe.LineHeight = words.LineHeight;
            probe.LineStackingStrategy = words.LineStackingStrategy;
            probe.TextLineBounds = words.TextLineBounds;
        }

        probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.BaselineOffset;
    }

    /// <summary>What the platform puts round a box's text taken out, in every state: its minimums, padding, frame and fills, its scroll bars and its focus frame.</summary>
    internal static void Bared(Control box)
    {
        (box.MinHeight, box.MinWidth) = (0, 0);
        box.Padding = new Thickness(0);
        box.BorderThickness = new Thickness(0);
        box.Background = Family.Brush(ColourRole.Clear);

        // ... in every state: the template's states set their own fill, frame and the focused frame's thickness straight on
        // its border, outranking a local value, so they are replaced through the control's own resource keys.
        foreach (var key in ClearKeys)
        {
            box.Resources[key] = Family.Brush(ColourRole.Clear);
        }

        box.Resources["TextControlBorderThemeThicknessFocused"] = new Thickness(0);
        box.UseSystemFocusVisuals = false;
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Hidden);
        ScrollViewer.SetHorizontalScrollBarVisibility(box, ScrollBarVisibility.Hidden);
    }

    private static void OnBringIntoViewRequested(UIElement sender, BringIntoViewRequestedEventArgs args) => args.Handled = true;

    /// <summary>
    /// The template's fills that would light the box up: at rest, under the pointer, focused, disabled, read only. Its frame
    /// is no thickness in every state (the focused state's own thickness included), so no brush of it is ever drawn.
    /// </summary>
    private static readonly string[] ClearKeys =
    [
        "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused", "TextControlBackgroundDisabled",
        "TextControlBackgroundReadOnly",
    ];

    string ITypedOver.Held => Text;

    /// <summary>Whether the box stands in for its words now.</summary>
    public bool Standing => _place.Standing;

    /// <summary>The keys were asked for before the box could take them: it takes them once it loads.</summary>
    private bool _keysWanted;

    /// <summary>
    /// Stand in for the words: the box takes their panel, their place in it, their grid cell and span, margin and
    /// alignment; the words are collapsed (<see cref="WordsPlace"/>).
    /// </summary>
    public void StandIn() => _place.In();

    /// <summary>Step out: the box leaves its panel and the words come back where they stood.</summary>
    public void StandOut()
    {
        _keysWanted = false;
        Loaded -= OnLoadedTakeKeys;
        _place.Out();
    }

    /// <summary>
    /// The keys in the box, the caret at the end of its words: now, or as soon as it stands in its words' place and
    /// loads there (a box asked for before its row was in the live tree).
    /// </summary>
    public void TakeKeys()
    {
        if (_place.Standing && Focus(FocusState.Programmatic))
        {
            SelectionStart = Text.Length;
            return;
        }

        if (!_keysWanted)
        {
            _keysWanted = true;
            Loaded += OnLoadedTakeKeys;
        }
    }

    private void OnLoadedTakeKeys(object sender, RoutedEventArgs args)
    {
        Loaded -= OnLoadedTakeKeys;
        if (_keysWanted && _place.Standing)
        {
            _keysWanted = false;
            Focus(FocusState.Programmatic);
            SelectionStart = Text.Length;
        }
    }

    /// <summary>
    /// The clear button out of the template: it is 30 wide and as tall as its glyph's room, more than a line of Caption.
    /// [S-15793] The hint (what the box says while it is empty) drawn as the words are: the template's own stood 2 DIP over
    /// the words' line (WR-111: "the add task button input field changes the font type when clicked"), so it is a text of
    /// the words' family, line and place in the box, not moved as the box's typed text is.
    /// </summary>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("ContentElement") is UIElement typed)
        {
            typed.RenderTransform = _onBaseline;
            StandOnBaseline();
        }

        if (GetTemplateChild("DeleteButton") is ButtonBase clear)
        {
            clear.MaxWidth = 0;
            clear.MaxHeight = 0;
            clear.IsHitTestVisible = false;
        }

        if (GetTemplateChild("PlaceholderTextContentPresenter") is TextBlock hint)
        {
            hint.FontFamily = _words.FontFamily;
            hint.LineHeight = _words.LineHeight;
            hint.LineStackingStrategy = _words.LineStackingStrategy;
            hint.TextLineBounds = _words.TextLineBounds;
            hint.OpticalMarginAlignment = _words.OpticalMarginAlignment;
            hint.Padding = new Thickness(0);
            hint.Margin = new Thickness(0);
            hint.VerticalAlignment = _words.VerticalAlignment == VerticalAlignment.Stretch ? VerticalAlignment.Top : _words.VerticalAlignment;
        }
    }
}
