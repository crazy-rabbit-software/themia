using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Diagnostics;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Windows.System;

namespace Themia.Sdk.WinUI.Kit;

/// <summary>A box that stands in for a text while it is typed over.</summary>
internal interface ITypedOver
{
    /// <summary>What it holds.</summary>
    string Held { get; }

    /// <summary>It leaves, and the words come back.</summary>
    void StandOut();
}

/// <summary>
/// [S-24281] [S-24473] The box several lines are typed in, in place of the words it stands in for (<see cref="InlineBox"/>'s one line, made for a sheet of
/// them): their type, their place, and <b>their lines</b>. WinUI's one text box sets its lines at its face's own pitch whatever the words' is (16, 19, 27 in place of
/// 16, 20, 28), so every line after the first moved as it opened; the rich one can be told a line's height, and is told the words'. Nothing else of it is
/// rich: a paste is plain text, no key sets a format, and what it holds is read as plain lines.
/// </summary>
public sealed partial class WritingBox : RichEditBox, ITypedOver
{
    /// <summary>RichEdit's lengths are points, the words' DIPs: 72 and 96 to the inch.</summary>
    private const double Points = 72.0 / 96;

    private readonly WordsPlace _place;
    private readonly TextBlock _words;
    private readonly TranslateTransform _onBaseline = new();
    private string _drawn = string.Empty;
    private bool _keysWanted;
    private bool _drawing;

    /// <param name="words">The words it stands in for, in the room their panel gives them.</param>
    /// <param name="current">What it holds as it opens.</param>
    /// <param name="hint">What it says while it is empty.</param>
    /// <param name="edited">Hears every change the person makes.</param>
    /// <param name="ended">Losing the keys ends it with what it holds, Escape with null; it may hear more than one end.</param>
    /// <param name="keys">Asks the surface for the keys.</param>
    public WritingBox(TextBlock words, string current, string hint, Action<string> edited, Action<string?> ended, Action<bool>? keys)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(edited);
        ArgumentNullException.ThrowIfNull(ended);
        _words = words;
        _place = new WordsPlace(this, words);
        AcceptsReturn = true;
        TextWrapping = TextWrapping.Wrap;
        IsSpellCheckEnabled = false;
        IsTextPredictionEnabled = false;
        DisabledFormattingAccelerators = DisabledFormattingAccelerators.All;
        ClipboardCopyFormat = RichEditClipboardFormat.PlainText;
        SelectionFlyout = null;
        PlaceholderText = hint;
        InlineBox.Bared(this);
        foreach (var state in new[] { string.Empty, "PointerOver", "Focused" })
        {
            Resources["TextControlForeground" + state] = Family.Brush(ColourRole.TextPrimary);
            Resources["TextControlPlaceholderForeground" + state] = Family.Brush(ColourRole.TextDisabled);
        }

        Document.SetText(TextSetOptions.None, (current ?? string.Empty).Replace('\n', '\r'));
        Follow(words);
        Paste += OnPaste;
        TextChanged += (_, _) =>
        {
            // A format set is a change to the control, not to the person.
            if (!_drawing && Held is var now && now != _drawn)
            {
                if (_look.Tight && Own(now) != _own)
                {
                    Draw();
                    StandOnBaseline();
                }

                _drawn = now;
                edited(now);
            }
        };
        KeyDown += (_, args) =>
        {
            if (args.Key is VirtualKey.Escape)
            {
                args.Handled = true;
                ended(null);
            }
        };
        GotFocus += (_, _) => keys?.Invoke(true);
        LostFocus += (_, _) => ended(Held);
        Loaded += (_, _) =>
        {
            // The control puts its own face on its text the first time it is laid out.
            UpdateLayout();
            Draw();
            Fit();
            StandOnBaseline();
            if (_keysWanted)
            {
                TakeKeys(_caret);
            }
        };
        BringIntoViewRequested += static (_, args) => args.Handled = true;
    }

    /// <summary>What it holds, a line each.</summary>
    public string Held
    {
        get
        {
            Document.GetText(TextGetOptions.None, out var text);

            // The control ends its text with a paragraph of its own; Shift+Enter breaks a line within one.
            return (text.EndsWith('\r') ? text[..^1] : text).Replace('\r', '\n').Replace('\v', '\n');
        }
    }

    /// <summary>Stand in for the words (<see cref="WordsPlace"/>).</summary>
    public void StandIn()
    {
        _place.In();
        VerticalAlignment = VerticalAlignment.Stretch;
    }

    /// <summary>Step out: the words come back where they stood.</summary>
    public void StandOut()
    {
        _keysWanted = false;
        _place.Out();
    }

    /// <summary>
    /// The keys in the box, the caret where <paramref name="at"/> points (where the person pressed: a text longer than the box stays where it stood), or at the end
    /// of its words: now, or as soon as it stands in its words' place and loads there.
    /// </summary>
    public void TakeKeys(Func<Windows.Foundation.Point>? at = null)
    {
        _caret = at;
        _keysWanted = !(_place.Standing && IsLoaded && Focus(FocusState.Programmatic));
        if (!_keysWanted)
        {
            var caret = _caret is null ? int.MaxValue : Document.GetRangeFromPoint(_caret(), PointOptions.ClientCoordinates).StartPosition;
            Document.Selection.SetRange(caret, caret);
        }
    }

    private Func<Windows.Foundation.Point>? _caret;

    /// <summary>The type of <paramref name="words"/> as it is now: what is typed may stand on another step than what was.</summary>
    internal void Follow(TextBlock words)
    {
        var look = Look.Of(words);
        if (look == _look)
        {
            return;
        }

        _look = look;
        (FontSize, FontFamily, FontWeight) = (words.FontSize, new Microsoft.UI.Xaml.Media.FontFamily(look.Face), words.FontWeight);
        _closer = 0;
        Draw();
        Fit();
        Place(_hint);
        StandOnBaseline();
    }

    private Look _look;
    private TextBlock? _hint;

    /// <summary>
    /// Whether every letter is of the face itself. A line told its exact height is drawn no further than its foot, which cuts the tails of a line as low as its letters
    /// (12 on 16); told its least it is whole, and as high: unless a letter comes from another script's higher face.
    /// </summary>
    private static bool Own(string text) => text.All(static c => c is < '\u0590' or >= '\u2000' and < '\u2070');

    private bool _own = true;

    /// <summary>What a line of the words is drawn with.</summary>
    private readonly record struct Look(string Face, double Size, int Weight, int Tracking, double Line, TextAlignment Align)
    {
        /// <summary>Its line is as low as the face's own: by less than a DIP it has room for the letters' tails.</summary>
        public bool Tight => Line < (Size * 4 / 3) + 1 && Line >= Math.Floor(Size * 4 / 3);

        public static Look Of(TextBlock words)
        {
            var (face, tracking) = InlineFit.WritingFace(InkMeter.FaceOf(words.FontFamily?.Source, words.FontSize), words.FontSize);
            return new(face, words.FontSize, words.FontWeight.Weight, words.CharacterSpacing + tracking, words.LineHeight, words.TextAlignment);
        }
    }

    /// <summary>How much further its letters are set apart than their tracking says, in DIPs (<see cref="Fit"/>).</summary>
    private double _closer;

    /// <summary>
    /// Its lines as wide as the words': the control's face is another cut of theirs at some sizes, a hundredth wider or narrower, which its longest line tells and
    /// its tracking takes back.
    /// </summary>
    private void Fit()
    {
        var lines = Held.Split('\n');
        var longest = Array.IndexOf(lines, lines.MaxBy(l => l.Length));
        var from = lines.Take(longest).Sum(l => l.Length + 1);
        var letters = lines[longest].Length;
        if (!IsLoaded || letters == 0)
        {
            return;
        }

        var (start, end) = (At(from), At(from + letters));
        while (letters > 1 && Math.Abs(end.Y - start.Y) > 1)
        {
            // It wraps: as much of it as stands on its first line.
            letters = Math.Max(1, lines[longest].LastIndexOf(' ', letters - 1));
            end = At(from + letters);
        }

        var probe = new TextBlock
        {
            // A space at its end would not be measured.
            Text = lines[longest][..letters] + End, FontFamily = _words.FontFamily, FontSize = _look.Size, FontWeight = _words.FontWeight, CharacterSpacing = _words.CharacterSpacing,
        };
        var whole = Wide(probe);
        probe.Text = End;
        var off = whole - Wide(probe) - (end.X - start.X);

        // The control tells whole DIPs: one is no more than its rounding.
        if (Math.Abs(off) > 1.5)
        {
            _closer += off / letters;
            Draw();
        }

        Windows.Foundation.Point At(int letter)
        {
            Document.GetRange(letter, letter).GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Baseline, PointOptions.ClientCoordinates, out var at);
            return at;
        }

        static double Wide(TextBlock block)
        {
            block.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            return block.DesiredSize.Width;
        }
    }

    private const string End = "|";

    /// <summary>All of its text, and what is typed next, in the words' type on the words' lines.</summary>
    private void Draw()
    {
        _drawing = true;
        _own = Own(Held);
        Document.BatchDisplayUpdates();
        try
        {
            var letters = Document.GetDefaultCharacterFormat();
            Set(letters);
            Document.SetDefaultCharacterFormat(letters);
            var lines = Document.GetDefaultParagraphFormat();
            Set(lines);
            Document.SetDefaultParagraphFormat(lines);
            var all = Document.GetRange(0, int.MaxValue);
            Set(all.CharacterFormat);
            Set(all.ParagraphFormat);
        }
        catch (Exception ex)
        {
            // A format the control refuses leaves its own: the text is what was typed either way.
            Log.Error("writing-box", "could not set the lines being typed as the words they replace", ex);
        }
        finally
        {
            Document.ApplyDisplayUpdates();
            _drawn = Held;
            _drawing = false;
        }

        void Set(object format)
        {
            if (format is ITextCharacterFormat type)
            {
                type.Name = _look.Face;
                type.Size = (float)(_look.Size * Points);
                type.Weight = _look.Weight;
                var apart = ((_look.Size * _look.Tracking / 1000) + _closer) * Points;
                type.Spacing = (float)apart;
            }
            else if (format is ITextParagraphFormat pitch)
            {
                pitch.SetLineSpacing(_own && _look.Tight ? LineSpacingRule.AtLeast : LineSpacingRule.Exactly, (float)(_look.Line * Points));
                pitch.SpaceBefore = pitch.SpaceAfter = 0;
                pitch.Alignment = _look.Align switch
                {
                    TextAlignment.Center => ParagraphAlignment.Center,
                    TextAlignment.Right => ParagraphAlignment.Right,
                    _ => ParagraphAlignment.Left,
                };
            }
        }
    }

    /// <summary>[S-15793] Its first line on the words' baseline, by whole pixels of the display, and with it every line after.</summary>
    private void StandOnBaseline()
    {
        if (!IsLoaded)
        {
            return;
        }

        Document.GetRange(0, 0).GetPoint(HorizontalCharacterAlignment.Left, VerticalCharacterAlignment.Baseline, PointOptions.ClientCoordinates, out var at);
        var scale = XamlRoot?.RasterizationScale ?? 1;

        // The control draws on the whole pixel above its place, and a place on a pixel is a little short of it in its numbers (10.4 DIPs at 125 %): less than half a pixel more.
        _onBaseline.Y = ItemSize.OnPixels(InlineBox.BaselineOf(_words, inLine: true), scale) - ItemSize.OnPixels(at.Y, scale) + (Short / scale);
    }

    private const double Short = 0.3;

    /// <summary>The clipboard's plain text alone goes in.</summary>
    private void OnPaste(object sender, TextControlPasteEventArgs args)
    {
        args.Handled = true;
        _ = PasteAsync();
    }

    private async Task PasteAsync()
    {
        try
        {
            var data = Windows.ApplicationModel.DataTransfer.Clipboard.GetContent();
            if (data.Contains(Windows.ApplicationModel.DataTransfer.StandardDataFormats.Text)
                && await data.GetTextAsync() is { Length: > 0 } text && _place.Standing)
            {
                Document.Selection.TypeText(text.ReplaceLineEndings("\r"));
            }
        }
        catch (Exception ex)
        {
            Log.Warn("writing-box", "the clipboard's text could not be read", ex);
        }
    }

    /// <summary>Its typed words moved onto their baseline, its hint set as the words are, no button in it.</summary>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild("ContentElement") is UIElement typed)
        {
            typed.RenderTransform = _onBaseline;
        }

        _hint = GetTemplateChild("PlaceholderTextContentPresenter") as TextBlock;
        Place(_hint);
    }

    private void Place(TextBlock? hint)
    {
        if (hint is null)
        {
            return;
        }

        hint.FontFamily = _words.FontFamily;
        hint.FontWeight = _words.FontWeight;
        hint.CharacterSpacing = _words.CharacterSpacing;
        hint.LineHeight = _words.LineHeight;
        hint.LineStackingStrategy = _words.LineStackingStrategy;
        hint.TextLineBounds = _words.TextLineBounds;
        hint.OpticalMarginAlignment = _words.OpticalMarginAlignment;
        hint.TextAlignment = _words.TextAlignment;
        hint.TextWrapping = TextWrapping.Wrap;
        hint.Padding = new Thickness(0);
        hint.Margin = new Thickness(0);
        hint.VerticalAlignment = VerticalAlignment.Top;
    }
}
