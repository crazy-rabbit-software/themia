using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Header;

/// <summary>
/// [S-9600] The Header widget's view: a heading drawn as <see cref="HeaderArrangement"/> says, and, three cells high, the lists' own title bar
/// ([S-21300]: the head base draws it, <see cref="HeadFrame"/>). [S-12483] The same whether a card joins it or not.
/// </summary>
internal sealed partial class HeaderView : WordsView, IWidgetAligned
{
    private HeaderConfig _config = new();
    private HeaderWords _words = new(string.Empty);
    private HeadFrame? _bar;
    private FontIcon? _lead;
    private readonly TextBlock _fact = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    protected override void OnApply(WidgetConfig config)
    {
        _config = config as HeaderConfig ?? new HeaderConfig();
        _words = HeaderText.Said(_config, HeaderStr.Header_TitleDefault.Text());
    }

    protected override WordPlan Arrange(double width, double height, WordMeasure measure)
        => HeaderArrangement.Arrange(_words with { Align = Align, Bare = Bare }, width, height, measure);

    protected override string Whole => string.Join('\n', new[] { _words.Title, _words.Place, _words.Caption }.Where(s => s.Length > 0));

    /// <summary>[S-21300] The lists' bar: the title and its glyph where every list's name stands, the one fact in the place of the parts after it.</summary>
    protected override FrameworkElement? Bar(WordPlan plan)
    {
        if (!plan.Bar)
        {
            return null;
        }

        if (_bar is null)
        {
            _bar = new HeadFrame(ownsTopEdge: true);
            _bar.Head.Searchable = false;
            _bar.Head.Trail = _fact;

            // Nothing stands under it: the bar is the whole card at every width.
            _bar.Least(() => default);
            _bar.Show(new HeadConfig { Place = HeadPlace.Top });
        }

        _bar.Head.Title = _words.Title;
        if (plan.Glyph is { } lead)
        {
            _lead ??= Family.Glyph(lead.Glyph, FamilyShape.Icon, ColourRole.TextPrimary);
            _lead.Glyph = lead.Glyph;
        }

        _bar.Head.Lead = plan.Glyph is null ? null : _lead;
        _bar.Head.Words.Foreground = Family.Brush(_words.Untitled ? ColourRole.TextTertiary : ColourRole.TextPrimary);
        var fact = plan.Of("fact")?.Text ?? string.Empty;
        _fact.Text = fact;
        _fact.Visibility = fact.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _bar.Ground = Bare ? WidgetGround.Transparent : WidgetGround.Card;
        _bar.Apart = Bare;
        _ = _bar.Size(Area);
        return _bar;
    }
}
