using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Widget.Text;

/// <summary>[S-10101] The person's words in their card, drawn as <see cref="TextArrangement"/> says; with none yet, the widget's name and what to do.</summary>
internal sealed partial class TextElementView : WordsView, IWidgetAligned
{
    private TextElementConfig _config = new();

    protected override void OnApply(WidgetConfig config) => _config = config as TextElementConfig ?? new TextElementConfig();

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => TextArrangement.Arrange(Said(_config) with { Align = Align, Bare = Bare }, width, height, measure);

    protected override string Whole => string.Join('\n', Said(_config).Lines);

    /// <summary>[S-16431] [S-21282] What the card says for <paramref name="config"/>.</summary>
    internal static TextWords Said(TextElementConfig config)
    {
        var lines = TextElementConfig.Lines(config.Text);
        var unset = lines.Count == 0;
        return new TextWords(unset ? [TextStr.Text_Label.Text(), TextStr.Text_Why.Text()] : lines, left => TextStr.Text_More.Format(("count", LocaleFormat.Number(left, 0))))
        {
            Strong = config.Weight == TextWeight.Semibold,
            Headline = config.Headline,
            Unset = unset,
        };
    }
}
