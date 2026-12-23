using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Themia.App.Widgets;
using Themia.Core.Notes;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Notes;

/// <summary>[S-20854] A small note's words (<see cref="NoteGlance"/>), and the mark of one that was not saved in its own place.</summary>
internal sealed partial class NoteGlanceView : Grid
{
    private readonly TextBlock _words = Family.Text(FamilyType.Body);
    private readonly RotatedBox _turned = new() { Angle = 90 };
    private readonly TextBlock _line = Family.Text(FamilyType.Body);
    private readonly FontIcon _mark = ToolLine.Problem(string.Empty);

    private IReadOnlyList<GlanceLine> _lines = [];
    private string _unsaved = string.Empty;

    public NoteGlanceView()
    {
        // All of it takes the click that opens the text.
        Background = Family.Brush(ColourRole.Clear);
        foreach (var text in new[] { _words, _line })
        {
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        }

        _line.TextWrapping = TextWrapping.NoWrap;
        _line.VerticalAlignment = VerticalAlignment.Center;
        _turned.Children.Add(_line);
        Children.Add(_words);
        Children.Add(_turned);
        Children.Add(_mark);
    }

    /// <summary>The note's lines, and what keeps it from being saved (empty: nothing).</summary>
    public void Show(IReadOnlyList<GlanceLine> lines, string unsaved)
    {
        _lines = lines;
        _unsaved = unsaved;
        ToolTipService.SetToolTip(_mark, unsaved);
    }

    /// <summary>Lay them in a card <paramref name="width"/> by <paramref name="height"/>.</summary>
    public void Size(double width, double height)
    {
        if (_lines.Count == 0 || !(width > 0) || !(height > 0))
        {
            return;
        }

        var plan = NoteGlance.Plan(width, height, WordWidth(_lines[0]), _unsaved.Length > 0);
        Padding = new Thickness(plan.Side, plan.Over, plan.Side, plan.Over);
        var turned = plan.Way == GlanceWay.Turned;
        _turned.Visibility = turned ? Visibility.Visible : Visibility.Collapsed;
        _words.Visibility = !turned && plan.Mark != GlanceMark.Alone ? Visibility.Visible : Visibility.Collapsed;
        PlaceMark(plan);
        var text = turned ? _line : _words;
        text.FontSize = plan.Size;
        text.LineHeight = Math.Floor(plan.Size * NoteGlance.Leading);
        text.MaxLines = Math.Max(1, plan.Lines);
        var room = width - (2 * plan.Side) - (plan.Mark == GlanceMark.Beside ? FamilyShape.Icon + FamilySpace.S1 : 0);
        text.TextWrapping = plan.Way == GlanceWay.Lines && NoteGlance.Wraps(_lines, plan.Lines, plan.Size, room) ? TextWrapping.Wrap : TextWrapping.NoWrap;
        var few = plan.Way != GlanceWay.Lines;
        text.VerticalAlignment = few ? VerticalAlignment.Center : VerticalAlignment.Top;
        text.HorizontalAlignment = plan.Way == GlanceWay.Letter ? HorizontalAlignment.Center : HorizontalAlignment.Stretch;
        Fill(text, plan.Way);
    }

    private void PlaceMark(GlancePlan plan)
    {
        var mark = plan.Mark;
        _mark.Visibility = mark == GlanceMark.None ? Visibility.Collapsed : Visibility.Visible;
        var (beside, under) = (mark == GlanceMark.Beside, mark == GlanceMark.Under);
        _mark.HorizontalAlignment = beside ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        _mark.VerticalAlignment = beside && plan.Way == GlanceWay.Lines ? VerticalAlignment.Top : under ? VerticalAlignment.Bottom : VerticalAlignment.Center;
        var room = FamilyShape.Icon + FamilySpace.S1;
        _words.Margin = _turned.Margin = new Thickness(0, 0, beside ? room : 0, under ? room : 0);
    }

    private void Fill(TextBlock text, GlanceWay way)
    {
        text.Inlines.Clear();
        if (way == GlanceWay.Letter)
        {
            text.Inlines.Add(Run(System.Globalization.StringInfo.GetNextTextElement(_lines[0].Text), heading: true, done: false));
            return;
        }

        for (var i = 0; i < _lines.Count; i++)
        {
            if (i > 0)
            {
                text.Inlines.Add(way == GlanceWay.Lines ? new LineBreak() : Run(NoteGlance.Between, heading: false, done: true));
            }

            text.Inlines.Add(Run(_lines[i].Text, _lines[i].Heading, _lines[i].Done));
        }
    }

    private static Run Run(string words, bool heading, bool done) => new()
    {
        Text = words,
        FontWeight = heading ? FontWeights.SemiBold : FontWeights.Normal,
        Foreground = Family.Brush(done ? ColourRole.TextSecondary : ColourRole.TextPrimary),
    };

    /// <summary>How wide the longest word of <paramref name="line"/> is at size 1.</summary>
    private static double WordWidth(GlanceLine line) => HeroFit.Ems(NoteGlance.LongestWord(line.Text));
}
