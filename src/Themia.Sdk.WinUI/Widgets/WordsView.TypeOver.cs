using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Widgets;

/// <summary>[S-23701] One of the words typed over where it stands (the header's title), in the one inline box ([S-13950]).</summary>
public abstract partial class WordsView
{
    private ITypedOver? _naming;
    private Action<string?>? _named;

    /// <summary>[S-24281] The box over the body follows its words' type; null while none is open.</summary>
    private Action<TextBlock>? Typed { get; set; }

    /// <summary>[S-24281] What a double-click on the title bar does: its title is a text the person types.</summary>
    protected Action? BarRenames
    {
        init
        {
            if (_frame is { } frame)
            {
                frame.Head.Renames = value;
            }
        }
    }

    /// <summary>[S-24281] The title bar's title becomes a box holding <paramref name="current"/>, as every bar's does.</summary>
    protected void TypeBar(string current, Action<string?> done) => _frame?.Head.Rename(current, done, takeKeys: _surface is { IsPreview: false });

    /// <summary>[S-24281] Whether <paramref name="at"/>, a point of this view, is on the drawn part of <paramref name="role"/>.</summary>
    protected bool OverPart(string role, Point at)
        => _face.Drawn(role) is { } drawn && TransformToVisual(_face).TransformPoint(at) is var on && on.Y >= drawn.Part.Y && on.Y < drawn.Part.Y + drawn.Part.Height;

    /// <summary>
    /// [S-24281] The words of the body become one box holding <paramref name="current"/>, on the step the plan sets what is typed on
    /// (<paramref name="typed"/> hears every change before the plan is asked again), <paramref name="hint"/> while it is empty: Enter starts a line,
    /// losing the keys keeps it (<paramref name="done"/>), Escape takes it back (null). [S-24473] Nothing moves as it opens: its lines stand on the words' own, and the caret
    /// where <paramref name="at"/> says, in this view, or at the end.
    /// </summary>
    protected void TypeWords(string current, string hint, Action<string> typed, Action<string?> done, Point? at = null)
    {
        ArgumentNullException.ThrowIfNull(typed);
        ArgumentNullException.ThrowIfNull(done);
        if (_naming is not null)
        {
            return;
        }

        _face.Write(true);
        if (_face.Sheet is not { } sheet)
        {
            return;
        }

        var box = new WritingBox(sheet, current, hint, Changed, EndName, on => _surface?.RequestTextInput(on));
        _named = kept =>
        {
            Typed = null;
            _face.Write(false);
            done(kept);
        };
        _naming = box;
        Typed = box.Follow;
        box.StandIn();
        if (_surface is { IsPreview: false })
        {
            box.TakeKeys(at is { } pressed ? () => TransformToVisual(box).TransformPoint(pressed) : null);
        }

        void Changed(string now)
        {
            typed(now);
            Draw();
        }
    }

    /// <summary>
    /// The part of <paramref name="role"/> becomes a box holding <paramref name="current"/>, all of it selected: Enter or losing the keys keeps what it
    /// holds (<paramref name="done"/>), Escape takes it back (null). Nothing where the box draws no such part, or one is open already.
    /// </summary>
    protected void TypeOver(string role, string current, int most, Action<string?> done)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (_naming is not null || _face.Drawn(role) is not { } drawn)
        {
            return;
        }

        _named = done;
        var box = InlineBox.Naming(drawn.Words, current, most, EndName, on => _surface?.RequestTextInput(on), drawn.Part.Lines);
        _naming = box;
        box.TextAlignment = Aligned.Text(drawn.Part.Typed().Align);
        if (box.TextAlignment == TextAlignment.Right)
        {
            // [S-23702] What the box is drawn closer by follows its last letter too, which would stand that much past the words' end.
            var past = Math.Max(0, drawn.Words.CharacterSpacing - box.CharacterSpacing) * box.FontSize / 1000;
            box.Padding = new Thickness(0, 0, past, 0);
        }

        box.StandIn();

        // A picture's state holds it open without the keys.
        if (_surface is { IsPreview: false })
        {
            box.TakeKeys();
        }
    }

    private void EndName(string? kept)
    {
        if (_naming is not { } box || _named is not { } done)
        {
            return;
        }

        (_naming, _named) = (null, null);
        box.StandOut();
        _surface?.RequestTextInput(false);
        done(kept);
    }
}
