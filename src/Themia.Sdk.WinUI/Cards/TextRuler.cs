using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21005] How wide a text is on a step, whole: what every "if it fits" of a card asks before a part is chosen. It measures the drawn letters
/// in a text of its own, in the design's font ([S-24821]), never in the tree, so measuring invalidates nothing; the widths are kept while the type stays the same.
/// </summary>
public sealed class TextRuler
{
    /// <summary>The most widths kept: a card says few texts, asks for what else could stand in each ([S-21182]), and a reading's figures come round again.</summary>
    private const int Most = 2048;

    private readonly TextBlock _text = Family.Faced(Family.Text(FamilyType.Caption));
    private readonly Dictionary<(string Text, TypeStep Step), double> _widths = [];
    private object? _type;

    /// <param name="figures">Whether the text it measures for is drawn with its figures all of one width (a reading's), or as they are (words).</param>
    /// <param name="boxed">[S-24896] Whether that text has its size from its box (a face's) and so is not enlarged by Windows' own text size.</param>
    public TextRuler(bool figures = true, bool boxed = false)
    {
        _text.IsTextScaleFactorEnabled = !boxed;
        if (figures)
        {
            Family.Figures(_text);
        }

        // The width as it is: the ruler rounds once, itself.
        _text.UseLayoutRounding = false;
    }

    /// <summary>The width of <paramref name="text"/> on <paramref name="step"/>.</summary>
    public double Wide(string text, TypeStep step)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        if (!ReferenceEquals(_type, FamilyLook.Type) || _widths.Count >= Most)
        {
            _type = FamilyLook.Type;
            _widths.Clear();
        }

        if (_widths.TryGetValue((text, step), out var known))
        {
            return known;
        }

        Family.Step(_text, step);
        return _widths[(text, step)] = RuledText.Wide(text, Laid);
    }

    private double Laid(string text)
    {
        _text.Text = text;
        _text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return _text.DesiredSize.Width;
    }
}
