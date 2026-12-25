using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.App.Shell;
using Themia.Sdk.WinUI;

namespace Themia.Widget.Text;

/// <summary>
/// [S-10101] [S-21282] The person's words in their card: the first typed line in the title bar, the others filling the card under it (<see cref="WordFill"/>);
/// with one line, or no bar, all of them fill it. With none yet, the widget's name and what to do.
/// </summary>
internal sealed partial class TextElementView : WordsView, IWidgetAligned, IWidgetContextActions
{
    private TextElementConfig _config = new();

    public TextElementView()
        : base(barred: true)
    {
    }

    protected override void OnApply(WidgetConfig config) => _config = config as TextElementConfig ?? new TextElementConfig();

    protected override string? Titled => TextElementConfig.Lines(_config.Text) is { Count: > 1 } lines ? lines[0] : null;

    public IReadOnlyList<WidgetAction> ContextActions => BarActions;

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => WordFill.Arrange(Said(_config, Beside != WordBar.None, GaveWay) with { Align = Align, Bare = Bare }, width, height, measure, Beside);

    protected override string Whole => string.Join('\n', Said(_config).Lines);

    /// <summary>[S-16431] [S-21282] What the card's body says for <paramref name="config"/>: under a title bar all but the first line, which it says.</summary>
    /// <param name="barred">The title bar says the first line.</param>
    /// <param name="gaveWay">The box has no room for the bar: the first line stands semibold over the others.</param>
    internal static FilledWords Said(TextElementConfig config, bool barred = false, bool gaveWay = false)
    {
        var lines = TextElementConfig.Lines(config.Text);
        if (lines.Count == 0)
        {
            return new FilledWords([TextStr.Text_Label.Text(), TextStr.Text_Why.Text()]) { Unset = true };
        }

        return new FilledWords(barred && lines.Count > 1 ? [.. lines.Skip(1).SkipWhile(static l => l.Length == 0)] : lines)
        {
            Strong = config.Weight == TextWeight.Semibold,
            Headed = gaveWay && lines.Count > 1,
        };
    }
}
