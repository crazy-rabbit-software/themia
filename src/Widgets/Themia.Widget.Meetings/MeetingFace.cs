using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.Meetings;

/// <summary>
/// [S-21900] The Meeting's card drawn: every part where <see cref="MeetingCard"/> puts it in this box. It knows no meeting, only what is said of
/// one (<see cref="MeetingSaid"/>). The ground under the meeting's own parts (<see cref="Item"/>) is what lights and what a click opens; the rest
/// of the card is only its card.
/// </summary>
internal sealed partial class MeetingFace : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly TextBlock _when = Figures(FamilyType.Title, ColourRole.TextPrimary);
    private readonly TextBlock _short = Figures(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _span = Figures(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _name = Family.Text(FamilyType.Body);
    private readonly TextBlock _place = Figures(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _who = Figures(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly TextBlock _after = Figures(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly FontIcon _stale = Family.Glyph(Glyphs.Warning, FamilyShape.Icon, ColourRole.Caution);
    private readonly FontIcon _icon = Family.Glyph(Glyphs.Meeting, FamilyShape.Icon, ColourRole.TextPrimary);
    private readonly ChartBar _run = new();
    private readonly FactRowsView _facts = new();
    private readonly FactRowsView _days = new();
    private readonly List<(UIElement Part, GraphBox Box)> _stood = [];
    private (double Width, double Height)? _laid;
    private MeetingSaid? _said;
    private bool _bare;

    public MeetingFace()
    {
        _run.Role(ColourRole.Accent);
        Item.CornerRadius = Family.Radius;

        // The parts stand over the item, not in it: the pointer goes through them to it.
        foreach (var part in new UIElement[] { _when, _short, _span, _name, _place, _who, _after, _stale, _icon, _run, _facts, _days })
        {
            part.IsHitTestVisible = false;
        }
    }

    /// <summary>The meeting's own ground: under its parts, as wide as its column.</summary>
    public Border Item { get; } = new() { Background = Family.Brush(ColourRole.Clear) };

    /// <summary>Join, as every event of the group draws it; the view gives it for a meeting with a link.</summary>
    public FrameworkElement? Join { get; set; }

    /// <summary>The day's track with its axis.</summary>
    public FrameworkElement? Track { get; set; }

    /// <summary>The meetings after it: laid in a box, so many of their lines, with their heading or without.</summary>
    public FrameworkElement? Then { get; set; }

    /// <summary>Tells <see cref="Then"/> how many of its lines stand and whether it has its heading, before it is laid.</summary>
    public Action<int, bool>? ThenAs { get; set; }

    /// <summary>On a transparent card: nothing kept at the sides.</summary>
    public bool Bare
    {
        get => _bare;
        set
        {
            _bare = _facts.Bare = _days.Bare = value;
            _laid = null;
            Again();
        }
    }

    public void Show(MeetingSaid said)
    {
        _said = said;
        _laid = null;
        Again();
    }

    protected override void Lay(double width, double height)
    {
        if (_said is not { } said)
        {
            return;
        }

        // A text is written only for something new to say or a new size: written on every pass it would ask for the next one.
        if (_laid == (width, height))
        {
            foreach (var (part, box) in _stood)
            {
                Put(part, box);
            }

            return;
        }

        _laid = (width, height);
        _stood.Clear();
        var plan = MeetingCard.For(width, height, said, _ruler.Wide, _bare);
        Stand(Item, plan.Item);
        Write(_when, plan.When);
        _when.Foreground = Family.Brush(plan.Left ? ColourRole.Accent : ColourRole.TextPrimary);
        Write(_span, plan.Span);
        Write(_name, plan.Name);
        Write(_place, plan.Place);
        Write(_who, plan.Who);
        Write(_after, plan.After);
        if (plan.Short >= 0)
        {
            Pieces(said.Short[plan.Short], plan.When.Shown, said.Run is not null);
            Stand(_short, plan.ShortBox);
        }

        Stand(_stale, plan.Stale);
        _icon.Foreground = Family.Brush(said.Waiting is not null ? ColourRole.TextTertiary : said.Run is null ? ColourRole.TextPrimary : ColourRole.Accent);
        Stand(_icon, plan.Icon);
        if (said.Run is { } run)
        {
            _run.Show(run);
            Stand(_run, plan.Run);
        }

        _facts.Show(plan.Facts);
        Stand(_facts, plan.FactsBox);
        _days.Show(plan.Days);
        Stand(_days, plan.DaysBox);
        if (Join is { } join)
        {
            Stand(join, plan.Join);
        }

        if (Track is { } track)
        {
            Stand(track, plan.Track);
        }

        if (Then is { } then)
        {
            ThenAs?.Invoke(plan.ThenLines, plan.ThenHead);
            Stand(then, plan.Then);
        }
    }

    private void Stand(UIElement part, GraphBox box)
    {
        _stood.Add((part, box));
        Put(part, box);
    }

    private static TextBlock Figures(TypeStep step, ColourRole role)
    {
        var text = Family.Text(step, role);
        Family.Figures(text);
        return text;
    }

    private void Write(TextBlock block, MeetingText text)
    {
        if (!text.Shown)
        {
            return;
        }

        Family.Step(block, text.Step);
        block.Text = text.Text;
        block.TextAlignment = text.Middle ? TextAlignment.Center : TextAlignment.Left;
        block.TextWrapping = text.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        block.MaxLines = text.Lines;
        block.TextTrimming = TextTrimming.CharacterEllipsis;
        Stand(block, text.Box);
    }

    /// <summary>The small line: its figure strong and primary, the words round it secondary; under the start, which is the figure there, all of it quiet; alone under way, how long is left, in the accent.</summary>
    private void Pieces(FactValue value, bool under, bool running)
    {
        _short.TextAlignment = TextAlignment.Center;
        _short.Inlines.Clear();
        foreach (var piece in value.Pieces)
        {
            var quiet = under || piece.Quiet;
            _short.Inlines.Add(Family.Run(quiet ? FamilyType.Caption : MeetingCard.CaptionStrong, quiet ? ColourRole.TextSecondary : running ? ColourRole.Accent : ColourRole.TextPrimary, piece.Text));
        }
    }
}
