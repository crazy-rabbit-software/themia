using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-24904] The values of a title bar in a line: "↓ 3.4 MB/s, ↑ 0.2 MB/s". Each is a text of its own, as wide as it is, whose tooltip and name for a
/// screen reader say what it means ([S-24905]); all stand on one baseline.
/// </summary>
internal sealed partial class HeadValues : Panel
{
    /// <summary>A text's width on a step, as it is drawn here.</summary>
    public static MeterRuler Ruler { get; } = static (text, step) => ItemRuler.Measure.Wide(text, MeterSteps.Of(step));

    private readonly List<Value> _values = [];
    private TypeLook? _type;

    /// <summary>One of its texts, all on one baseline; null: it says nothing.</summary>
    public TextBlock? Line => _values.Count > 0 ? _values.MaxBy(static v => v.Text.BaselineOffset)!.Text : null;

    /// <summary>[S-22623] The texts standing are written again: a reading a second makes none, and an open tooltip stays.</summary>
    /// <param name="bare">[S-25146] No card is under them: what warns has its shadow.</param>
    public void Show(IReadOnlyList<MeterRun> words, bool bare)
    {
        var values = MeterLayout.Values(words);
        if (!ReferenceEquals(_type, FamilyLook.Type))
        {
            _type = FamilyLook.Type;
            Children.Clear();
            _values.Clear();
        }

        while (_values.Count > values.Count)
        {
            Children.Remove(_values[^1].Box);
            Children.Remove(_values[^1].Comma);
            _values.RemoveAt(_values.Count - 1);
        }

        for (var i = 0; i < values.Count; i++)
        {
            if (i == _values.Count)
            {
                _values.Add(new Value());
                Children.Add(_values[i].Box);
                Children.Add(_values[i].Comma);
            }

            _values[i].Show(values[i], bare);
        }

        InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var (wide, over, under) = (0.0, 0.0, 0.0);
        foreach (var value in _values)
        {
            value.Box.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            value.Comma.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            wide += value.Box.DesiredSize.Width + value.Comma.DesiredSize.Width + value.Gap;
            over = Math.Max(over, value.Text.BaselineOffset);
            under = Math.Max(under, value.Box.DesiredSize.Height - value.Text.BaselineOffset);
        }

        return new Size(wide, over + under);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var line = Line?.BaselineOffset ?? 0;
        var x = 0.0;
        foreach (var value in _values)
        {
            var size = value.Box.DesiredSize;
            value.Box.Arrange(new Rect(x, line - value.Text.BaselineOffset, size.Width, size.Height));
            x += size.Width;
            var comma = value.Comma.DesiredSize;
            value.Comma.Arrange(new Rect(x, line - value.Comma.BaselineOffset, comma.Width, comma.Height));
            x += comma.Width + value.Gap;
        }

        return finalSize;
    }

    private sealed class Value
    {
        private readonly List<(Run Run, MeterRun Said)> _runs = [];
        private readonly Grid _lines = new();
        private readonly LevelShade _shade = new();
        private string _tip = string.Empty;

        public Value()
        {
            Family.Figures(Text);
            Family.Figures(Comma);
            AutomationProperties.SetAccessibilityView(Comma, Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
            Box.Child = _lines;
            _lines.Children.Add(Text);
        }

        public TextBlock Text { get; } = Family.Text(FamilyType.Caption);

        /// <summary>
        /// What parts it from the next value, a text of its own: in a line that runs from the right it stands at the value's left, which the
        /// value's own letters, written from the left, would not give it.
        /// </summary>
        public TextBlock Comma { get; } = Family.Text(FamilyType.Caption);

        /// <summary>What the pointer finds, between the letters too.</summary>
        public Border Box { get; } = new() { Background = Family.Brush(ColourRole.Clear) };

        /// <summary>The blank before the next value.</summary>
        public double Gap { get; private set; }

        public void Show(MeterValue value, bool bare)
        {
            Gap = value.Comma is { } comma ? MeterLayout.Gap(comma, Ruler) : 0;
            Comma.Text = value.Comma is { } ends ? ends.Text.TrimEnd() : string.Empty;
            Comma.Foreground = Family.Brush(value.Comma?.Role ?? ColourRole.TextSecondary);
            var says = value.Runs;
            if (_runs.Count == says.Count && _runs.Zip(says, static (stands, say) => (stands.Said.Step, stands.Said.Role) == (say.Step, say.Role)).All(static s => s))
            {
                for (var i = 0; i < says.Count; i++)
                {
                    if (_runs[i].Said.Text != says[i].Text)
                    {
                        Family.Say(_runs[i].Run, says[i].Text);
                    }

                    _runs[i] = (_runs[i].Run, says[i]);
                }
            }
            else
            {
                _runs.Clear();
                Text.Inlines.Clear();
                foreach (var say in says)
                {
                    var run = Family.Run(MeterSteps.Of(say.Step), say.Role, say.Text);
                    _runs.Add((run, say));
                    Text.Inlines.Add(run);
                }
            }

            _shade.Stand(_lines, Text, says.Select(static s => (MeterSteps.Of(s.Step), s.Role, s.Text)), bare);
            if (_tip != value.Tip)
            {
                _tip = value.Tip;
                ToolTipService.SetToolTip(Box, _tip.Length > 0 ? _tip : null);
            }

            AutomationProperties.SetName(Text, value.Spoken);
        }
    }
}
