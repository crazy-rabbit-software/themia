using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21510] The alarm's, the countdown's, the stopwatch's, the pomodoro's and the focus session's one view, the system widgets' own design: the
/// lists' title bar (<see cref="HeadFrame"/>) with the name and the time, and the body <see cref="TimeFrameLayout"/> lays out. A kind hands it a
/// <see cref="TimeShown"/> on every tick.
/// </summary>
/// <example>
/// The kind's view: <c>_frame = new TimeFrameView(host)</c>, <c>Children.Add(_frame)</c>; <c>Attach(surface)</c>, then <c>Use(config.Head)</c> on every
/// attach and config; <c>Size(area)</c>, <c>Ground</c>, <c>Show(shown)</c>, <c>Head.Actions</c> on the card's menu, <c>Detach()</c>. Its
/// <see cref="ContentInset"/> is <see cref="ContentInset.None"/>.
/// </example>
public sealed partial class TimeFrameView : Grid
{
    private readonly TimeFace _face = new();
    private readonly TextRuler _ruler = new();
    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius), IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    private HeadConfig _head = new();
    private WidgetGround _ground;
    private ColourRole? _plated;
    private bool _bare;
    private WidgetArea _area;
    private TimeShown? _shown;
    private readonly bool _renames;
    private readonly Func<string>? _own;

    /// <summary>[S-23301] The title bar's controls, what they were made for (a switch or how many buttons), and how many stand there now.</summary>
    private FrameworkElement? _control;
    private (bool Switches, int Count) _made;
    private int _held;

    /// <param name="host">The widget's host.</param>
    /// <param name="title">Where the kind's config holds its title (an alarm's name); left out, the head's own.</param>
    /// <param name="keep">What keeps a typed title.</param>
    /// <param name="renames">Whether the title is a name the user may change; a phase's is not.</param>
    public TimeFrameView(IWidgetHost host, Func<string>? title = null, Action<string>? keep = null, bool renames = true)
    {
        (_renames, _own) = (renames, title);
        Head.Head.Searchable = false;
        if (renames)
        {
            Head.Titled(Title, title, keep);
        }

        // [S-22601] The area begins one inset under the card's top edge.
        Head.Least(() => TimeFrameLayout.Least(_area.Width, _area.Height - ListEdge.Margin.Top), host);
        Head.BodySized = Stand;
        Head.Add(_face);

        // The plate is the card's ground: up to its top edge, where the bar stands too.
        ListEdge.Apply(_plate);
        Children.Add(_plate);
        Children.Add(Head);
    }

    /// <summary>The title bar and the body under it.</summary>
    public HeadFrame Head { get; } = new(trailStays: true);

    /// <summary>[S-20056] On its card, or transparent: the words and the bar then reach the card's edges.</summary>
    public WidgetGround Ground
    {
        set
        {
            _ground = value;
            Grounded();
        }
    }

    /// <summary>[S-21518] What warns on a transparent card brings its own plate; on it everything stands as on a card.</summary>
    private void Grounded()
    {
        var transparent = _ground == WidgetGround.Transparent;
        _bare = transparent && _plated is null;
        _plate.Visibility = transparent && _plated is not null ? Visibility.Visible : Visibility.Collapsed;
        if (_plated is { } role)
        {
            _plate.Background = Family.Brush(role);
        }

        Head.Ground = _bare ? WidgetGround.Transparent : WidgetGround.Card;
        Head.Apart = _bare;
        if (_area.IsMeasured)
        {
            Stand(Head.Size(_area));
        }
    }

    public void Attach(IWidgetSurface? surface) => Head.Attach(surface);

    public void Detach() => Head.Detach();

    /// <summary>The title bar as the config has it now.</summary>
    public void Use(HeadConfig head)
    {
        _head = head ?? throw new ArgumentNullException(nameof(head));
        Head.Show(head);
        if (_area.IsMeasured)
        {
            Stand(Head.Size(_area));
        }

        if (_shown is not null)
        {
            Word();
            Body();
        }
    }

    public void Size(WidgetArea area)
    {
        _area = area;
        Stand(Head.Size(area));
        Word();
        Body();
    }

    private void Stand(WidgetArea slot)
    {
        _band = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        _face.Stand(_band, _head.Place != HeadPlace.Hidden, _bare);
    }

    private double _band;

    /// <summary>Draw <paramref name="shown"/>.</summary>
    public void Show(TimeShown shown)
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        if (shown.Plate != _plated)
        {
            _plated = shown.Plate;
            Grounded();
        }

        // The time whole, and where that would cut the name its shorter wording ("6:45").
        IReadOnlyList<IReadOnlyList<MeterRun>> words = [], held = [];
        if (shown.Figure.Length > 0)
        {
            var brief = shown.Short.Count > 0 ? shown.Short[0] : shown.Figure;
            (words, held) = ([shown.Runs, shown.Cut(brief)], [shown.Held, shown.Cut(FigureTemplate.Of(brief))]);
        }

        Head.Head.Overview(words, 0, held);
        Head.Head.Answer(words, held);
        Word();
        Body();
    }

    /// <summary>[S-23301] The body, without what the title bar holds: with no bar drawn (hidden, or too small a card) it shows the control itself.</summary>
    private void Body()
    {
        if (_shown is { } shown)
        {
            _face.Show(_held > 0 && _band > 0 ? shown.UnderBar : shown);
        }
    }

    /// <summary>The card menu's lines for what the buttons of <paramref name="shown"/> do now.</summary>
    public static IReadOnlyList<WidgetAction> Actions(TimeShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return [.. (shown.Answers.Count > 0 ? shown.Answers : shown.Actions).Where(a => a.Enabled).Select(a => new WidgetAction(a.Glyph, a.Name, a.Run))];
    }

    // ---- the title ----------------------------------------------------------------------------

    /// <summary>The bar's line, and what the time takes of it at its widest.</summary>
    private (double Line, double Time) Room()
    {
        var line = _area.IsMeasured ? TimeFrameLayout.TitleRoom(_area.Width, _bare, _head.RollUp) - HeadForms.IconRoom(_head) : double.PositiveInfinity;
        var control = _shown is { } told ? TimeFrameLayout.ControlRoom([.. told.BarActions.Take(_held)]) : 0;
        var time = _shown is { Figure.Length: > 0 } shown ? TimeFrameLayout.TimeRoom(Math.Max(Wide(shown.Runs), Wide(shown.Held)), _head.RollUp && control <= 0) : 0;
        return (line, time + control);
    }

    /// <summary>[S-23301] The kind's controls at the bar's end: all of them where the bar has the room, else the main one, else none.</summary>
    private void Control()
    {
        var actions = _shown?.BarActions ?? [];
        _held = 0;
        if (_shown is not null && actions.Count > 0)
        {
            // The time in its whole wording: a card one step narrower, without the control, says it so.
            var own = _own?.Invoke() ?? _head.Title;
            var title = (string.IsNullOrWhiteSpace(own) ? _shown.Titles ?? _shown.Names : [own]).Min(n => _ruler.Wide(n, FamilyType.BodyStrong));
            var time = _shown.Figure.Length > 0 ? TimeFrameLayout.TimeRoom(Math.Max(Wide(_shown.Runs), Wide(_shown.Held)), false) : 0;
            var line = _area.IsMeasured ? TimeFrameLayout.TitleRoom(_area.Width, _bare, _head.RollUp) - HeadForms.IconRoom(_head) : double.PositiveInfinity;
            _held = new[] { actions.Count, 1 }.FirstOrDefault(n => TimeFrameLayout.InBar(line, title, time, TimeFrameLayout.ControlRoom([.. actions.Take(n)]), _head.RollUp));
        }

        if (_held > 0)
        {
            var made = (actions[0].On is not null, _held);
            if (_control is null || _made != made)
            {
                _made = made;
                _control = TimeButtons.InBar([.. actions.Take(_held)], Press);
            }

            TimeButtons.TellInBar(_control, actions);
        }

        // Taken out, never only hidden: a bar that ends in a button lets it stand past the inset, and the time would stand there instead.
        var stands = _held > 0 ? _control : null;
        if (!ReferenceEquals(Head.Head.Trail, stands))
        {
            Head.Head.Trail = stands;
        }
    }

    private void Press(int index)
    {
        if (_shown?.BarActions is { } actions && index < actions.Count && actions[index].Enabled)
        {
            actions[index].Run();
        }
    }

    private double Wide(IReadOnlyList<MeterRun> runs) => runs.Sum(r => _ruler.Wide(r.Text, MeterSteps.Of(r.Step)));

    /// <summary>[S-21510] The first name that is whole beside the time, else the shortest.</summary>
    private string Title()
    {
        if (_shown is not { } shown)
        {
            return string.Empty;
        }

        var names = shown.Titles ?? shown.Names;
        var (line, time) = Room();
        return names.FirstOrDefault(n => _ruler.Wide(n, FamilyType.BodyStrong) + time <= line) ?? names[^1];
    }

    /// <summary>[S-21515] [S-24107] The title again, and after it what the time means, where it has room.</summary>
    private void Word()
    {
        Control();
        if (_renames)
        {
            Head.Retitle();
        }
        else
        {
            Head.Head.Title = Title();
        }

        // [S-24107] The longest wording that is whole, its digits held at their widest: a tick never changes which one stands.
        var aside = string.Empty;
        if (_shown?.Asides is { Count: > 0 } asides)
        {
            var (line, time) = Room();
            aside = asides.FirstOrDefault(a =>
            {
                var (name, wide) = Head.Head.Rooms(FigureTemplate.Of(a));
                return TimeFrameLayout.Aside(line, name, wide, time);
            }) ?? string.Empty;
        }

        Head.Head.Aside = aside;
    }
}
