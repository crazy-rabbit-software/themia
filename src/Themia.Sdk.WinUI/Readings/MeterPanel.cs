using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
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
    private readonly List<MeterPlotView> _plots = [];
    private readonly List<ChartBar> _tracks = [];
    private readonly List<Ellipse> _dots = [];
    private readonly List<Border> _rules = [];
    private readonly List<Listed> _lists = [];
    private MeterFacts? _facts;
    private MeterRoom _room;

    /// <summary>How many programs stand now.</summary>
    public int Programs { get; private set; }

    /// <summary>The programs came in or went.</summary>
    public event Action? ProgramsChanged;

    public void Show(MeterFacts facts)
    {
        _facts = facts;
        ToolTipService.SetToolTip(this, facts.Tooltip.Length > 0 ? facts.Tooltip : null);
        Again();
    }

    /// <summary>What of the card is not the panel's: its title bar's height, whether the body may name the card, its ground.</summary>
    public void Stand(double bar, bool named, bool edgeless)
    {
        var room = new MeterRoom(0, 0, bar, named, edgeless);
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
        var (texts, plots, tracks, dots, rules, lists) = (0, 0, 0, 0, 0, 0);
        foreach (var part in face.Parts)
        {
            switch (part)
            {
                case MeterText text:
                    var written = Next(_texts, ref texts, static () => new Written());
                    written.Show(text);

                    // A letter's side may stand past its width: a text that is whole is never cut by a part of a DIP.
                    Put(written.Text, text.Cut ? text.Box : text.Box with { X = text.Box.X - (text.AtEnd ? 2 : 0), Width = text.Box.Width + 2 });
                    break;
                case MeterGraph graph:
                    var plot = Next(_plots, ref plots, static () => new MeterPlotView());
                    plot.Show(graph.Plot, graph.Marked, graph.Second, _room.Edgeless, graph.Hanging);
                    Put(plot, graph.Box);
                    break;
                case MeterDot dot:
                    var mark = Next(_dots, ref dots, static () => new Ellipse { IsHitTestVisible = false });
                    mark.Fill = Family.Brush(dot.Second ? ColourRole.AccentSecond : ColourRole.Accent);
                    Put(mark, dot.Box);
                    break;
                case MeterTrack track:
                    var bar = Next(_tracks, ref tracks, static () => new ChartBar());
                    bar.Role(track.Role);
                    bar.Show(track.Share);
                    Put(bar, track.Box);
                    break;
                case MeterRule rule:
                    Put(Next(_rules, ref rules, static () => new Border { Background = Family.Brush(ColourRole.Track), IsHitTestVisible = false }), rule.Box);
                    break;
                case MeterLines lines:
                    var list = Next(_lists, ref lists, static () => new Listed());
                    list.Show(lines.Rows);
                    Put(list.View, lines.Box);
                    break;
            }
        }

        if (face.Programs != Programs)
        {
            Programs = face.Programs;
            DispatcherQueue.TryEnqueue(() => ProgramsChanged?.Invoke());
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
        private object? _type;

        public TextBlock Text { get; } = Family.Text(FamilyType.Caption);

        public Written() => Family.Figures(Text);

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

    /// <summary>A run of rows with its programs' icons.</summary>
    private sealed class Listed
    {
        private readonly List<(Grid Lead, AppIconLead Icon)> _icons = [];

        public FactRowsView View { get; } = new() { Bare = true };

        public void Show(IReadOnlyList<MeterRow> rows) => View.Show([.. rows.Select(r => r.Fact)], i => Lead(i, rows[i].App));

        private Grid Lead(int row, string? app)
        {
            while (_icons.Count <= row)
            {
                var fallback = Family.Glyph(Themia.App.Shell.Glyphs.Program, FamilyShape.Icon, ColourRole.TextSecondary);
                var lead = new Grid();
                var icon = new AppIconLead(fallback, () => lead, () => (int)Math.Ceiling(FamilyShape.Icon * Math.Max(1, lead.XamlRoot?.RasterizationScale ?? 2)));
                lead.Children.Add(fallback);
                lead.Children.Add(icon.Image);
                lead.ActualThemeChanged += (_, _) => icon.ThemeChanged();
                _icons.Add((lead, icon));
            }

            _icons[row].Icon.Show(app is { Length: > 0 } ? app : null);
            return _icons[row].Lead;
        }
    }
}
