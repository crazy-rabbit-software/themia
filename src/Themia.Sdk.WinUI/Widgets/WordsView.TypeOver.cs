using Microsoft.UI.Xaml;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>[S-23701] One of the words typed over where it stands (the header's title), in the one inline box ([S-13950]).</summary>
public abstract partial class WordsView
{
    private InlineBox? _naming;
    private Action<string?>? _named;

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
        _naming = InlineBox.Naming(drawn.Words, current, most, EndName, on => _surface?.RequestTextInput(on), drawn.Part.Lines);
        _naming.TextAlignment = Aligned.Text(drawn.Part.Typed().Align);
        if (_naming.TextAlignment == TextAlignment.Right)
        {
            // [S-23702] What the box is drawn closer by follows its last letter too, which would stand that much past the words' end.
            var past = Math.Max(0, drawn.Words.CharacterSpacing - _naming.CharacterSpacing) * _naming.FontSize / 1000;
            _naming.Padding = new Thickness(0, 0, past, 0);
        }

        _naming.StandIn();

        // A picture's state holds it open without the keys.
        if (_surface is { IsPreview: false })
        {
            _naming.TakeKeys();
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
