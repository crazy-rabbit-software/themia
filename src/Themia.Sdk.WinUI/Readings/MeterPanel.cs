using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Model;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Microsoft.UI.Xaml.Shapes;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-20958] A meter's body: the parts <see cref="MeterLayout"/> places for the box, and nothing it does not name (<see cref="PlacedPanel"/>).
/// Its parts are kept and written again, so a reading a second builds nothing.
/// </summary>
internal sealed partial class MeterPanel : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<Written> _texts = [];
    private readonly List<MeterArchView> _arcs = [];
    private readonly List<BarView> _drawn = [];
    private readonly List<MeterTraceView> _traces = [];
    private readonly List<SkyMoonDisc> _moons = [];
    private MeterFacts? _facts;
    private MeterRoom _room;

    public void Show(MeterFacts facts)
    {
        if (facts.Tooltip != (_facts?.Tooltip ?? string.Empty))
        {
            Tip(facts.Tooltip);
        }

        _facts = facts;
        Again();
    }

    private ToolTip? _tip;

    /// <summary>[S-24671] One tooltip whose words change with the reading: handed over as words, XAML built another and took the last one down every second.</summary>
    private void Tip(string words)
    {
        if (words.Length == 0)
        {
            ToolTipService.SetToolTip(this, _tip = null);
        }
        else if (_tip is { } tip)
        {
            tip.Content = words;
        }
        else
        {
            ToolTipService.SetToolTip(this, _tip = new ToolTip { Content = words });
        }
    }

    /// <summary>What of the card is not the panel's: its title bar's height, whether the body may name the card, its ground, its layout.</summary>
    public void Stand(double bar, bool named, bool edgeless, MeterStyle style, ChartType chart)
    {
        var room = new MeterRoom(0, 0, bar, named, edgeless, style, chart);
        if (room != _room)
        {
            _room = room;
            Again();
        }
    }

    protected override void Lay(double width, double height)
    {
        if (_facts is not { } facts)
        {
            return;
        }

        var face = MeterLayout.Fit(facts, _room with { Width = width, Height = height + _room.Bar }, (text, step) => _ruler.Wide(text, MeterSteps.Of(step)));
        var (texts, arcs, drawn, traces, moons) = (0, 0, 0, 0, 0);
        foreach (var part in face.Parts)
        {
            switch (part)
            {
                case MeterText text:
                    var written = Next(_texts, ref texts, static () => new Written());
                    written.Show(text);

                    // A letter's side may stand past its width: a text that is whole is never cut by a part of a DIP.
                    var box = text.Cut ? text.Box : text.Box with { X = text.Box.X - (text.AtEnd ? 2 : 0), Width = text.Box.Width + 2 };
                    Put(written.Text, box);

                    // [S-25146] On no card what warns has its shadow, in the same box.
                    if (written.Shade(_room.Edgeless) is { } under)
                    {
                        Put(under, box);
                    }

                    break;
                case MeterArch arc:
                    var ring = Next(_arcs, ref arcs, static () => new MeterArchView());
                    ring.Show(arc);
                    Put(ring, arc.Box);
                    break;
                case MeterDrawn picture:
                    var view = Next(_drawn, ref drawn, static () => new BarView { FlowDirection = FlowDirection.LeftToRight });
                    view.Show(picture.Pieces);
                    Put(view, picture.Box);
                    break;
                case MeterTraced traced:
                    var line = Next(_traces, ref traces, static () => new MeterTraceView());
                    line.Show(traced.Trace, _room.Edgeless, traced.Box);
                    Put(line, traced.Box);
                    break;
                case MeterMoon moon:
                    var disc = Next(_moons, ref moons, static () => new SkyMoonDisc());
                    disc.Resize(moon.Box.Width);
                    disc.Update(moon.Phase, moon.Southern, up: true);
                    Put(disc.Root, moon.Box);
                    break;
            }
        }
    }

    private static T Next<T>(List<T> parts, ref int at, Func<T> make)
    {
        if (at == parts.Count)
        {
            parts.Add(make());
        }

        return parts[at++];
    }

    /// <summary>A text of several steps on one baseline, written again only where it says something else.</summary>
    private sealed class Written
    {
        private IReadOnlyList<MeterRun> _runs = [];
        private readonly LevelShade _shade = new();
        private object? _type;

        public TextBlock Text { get; } = Family.Text(FamilyType.Caption);

        public Written() => Family.Figures(Text);

        public TextBlock? Shade(bool bare) => _shade.Of(Text, _runs.Select(static r => (MeterSteps.Of(r.Step), r.Role, r.Text)), bare);

        public void Show(MeterText text)
        {
            Text.TextAlignment = text.AtEnd ? TextAlignment.Right : TextAlignment.Left;
            if (ReferenceEquals(_type, FamilyLook.Type) && text.Runs.SequenceEqual(_runs))
            {
                return;
            }

            (_runs, _type) = (text.Runs, FamilyLook.Type);
            Text.TextTrimming = text.Cut ? TextTrimming.CharacterEllipsis : TextTrimming.None;
            Family.Step(Text, text.Runs.Select(r => MeterSteps.Of(r.Step)).MaxBy(s => s.LineHeight));
            Text.Inlines.Clear();
            foreach (var run in text.Runs)
            {
                Text.Inlines.Add(Family.Run(MeterSteps.Of(run.Step), run.Role, run.Text));
            }
        }
    }
}
