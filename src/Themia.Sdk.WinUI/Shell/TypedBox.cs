using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Settings;

namespace Themia.Sdk.WinUI;

/// <summary>
/// [S-23820] A text box that says whether what stands in it is the user's (<see cref="TypedWords"/>): what it said when its
/// words were last given is kept on the box itself, and whether an input method composes in it.
/// </summary>
public static class TypedBox
{
    private static readonly DependencyProperty GivenProperty = DependencyProperty.RegisterAttached("Given", typeof(string), typeof(TypedBox), new PropertyMetadata(null));

    private static readonly DependencyProperty ComposingProperty = DependencyProperty.RegisterAttached("Composing", typeof(bool), typeof(TypedBox), new PropertyMetadata(false));

    /// <summary>Watch <paramref name="box"/> from here on: what it says now is what its owner knows.</summary>
    public static TextBox Watch(TextBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.TextCompositionStarted += (sender, _) => sender.SetValue(ComposingProperty, true);
        box.TextCompositionEnded += (sender, _) => sender.SetValue(ComposingProperty, false);
        Give(box);
        return box;
    }

    /// <summary>The words in <paramref name="box"/> are given (kept, picked with, taken back, or set by its owner): they are no longer only the user's.</summary>
    public static void Give(TextBox box)
    {
        ArgumentNullException.ThrowIfNull(box);
        box.SetValue(GivenProperty, box.Text);
    }

    /// <summary>Whether <paramref name="focused"/>, the element with the keyboard, is a box holding words not given yet.</summary>
    public static bool Holds(object? focused)
        => focused is TextBox box && TypedWords.Held(keyboard: true, box.Text, box.GetValue(GivenProperty) as string, box.GetValue(ComposingProperty) is true);
}
