using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21510] The alarm's, the countdown's, the stopwatch's, the pomodoro's and the focus session's one view: the lists' title bar
/// (<see cref="HeadFrame"/>) with the kind's buttons or its switch at its end, and the body <see cref="TimeFrameLayout"/> lays out. A
/// kind hands it a <see cref="TimeShown"/> on every tick, and its table's element where it has one.
/// </summary>
/// <example>
/// The kind's view: <c>_frame = new TimeFrameView(host)</c>, <c>_frame.Head.Titled(...)</c>, <c>Children.Add(_frame)</c>;
/// <c>Attach(surface)</c>, then <c>Use(config.Head)</c> on every attach and config; <c>Size(area)</c>, <c>Ground</c>, <c>Show(shown)</c>,
/// <c>Head.Actions</c> on the card's menu, <c>Detach()</c>. Its <see cref="ContentInset"/> is <see cref="ContentInset.None"/>.
/// </example>
public sealed partial class TimeFrameView : Grid
{
    private readonly TimeFace _face = new();
    private readonly StackPanel _words = new() { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S2, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(HeadLayout.PartGap, 0, 0, 0) };
    private readonly StackPanel _glyphs = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
    private readonly List<FrameworkElement> _bar = [];

    private readonly Border _plate = new() { CornerRadius = new CornerRadius(ShellMetrics.OverlayRadius), IsHitTestVisible = false, Visibility = Visibility.Collapsed };

    private WidgetGround _ground;
    private ColourRole? _plated;
    private WidgetArea _area;
    private TimeShown? _shown;
    private string _shape = string.Empty;

    public TimeFrameView(IWidgetHost host)
    {
        Head.Head.Searchable = false;
        Head.Least(static () => TimeFrameLayout.Body, host);
        Head.BodySized = Stand;
        Head.Add(_face);

        // The plate is the card's ground: up to its top edge, where the bar stands too.
        ListEdge.Apply(_plate);
        Children.Add(_plate);
        Children.Add(Head);
    }

    /// <summary>The title bar and the body under it: its title and its menu lines are the kind's to ask for.</summary>
    public HeadFrame Head { get; } = new();

    /// <summary>A table of the kind's own (<see cref="TimeRows.Own"/>), drawn by the kind in the box it is told (<see cref="TableLaid"/>): rows of 30 under a heading of 20. Facts need none.</summary>
    public FrameworkElement? Table
    {
        get => _face.Table;
        set => _face.Table = value;
    }

    /// <summary>Told in the measure pass, before the table is measured: how many whole rows, in what box; null: none.</summary>
    public Action<TimeRowsPlan?>? TableLaid
    {
        get => _face.TableLaid;
        set => _face.TableLaid = value;
    }

    /// <summary>[S-20056] On its card, or transparent: the words and the title then reach the card's edges.</summary>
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
        var bare = transparent && _plated is null;
        _plate.Visibility = transparent && _plated is not null ? Visibility.Visible : Visibility.Collapsed;
        if (_plated is { } role)
        {
            _plate.Background = Family.Brush(role);
        }

        Head.Ground = bare ? WidgetGround.Transparent : _ground == WidgetGround.Transparent ? WidgetGround.Card : _ground;
        Head.Apart = bare;
        _face.Bare = bare;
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
        ArgumentNullException.ThrowIfNull(head);
        Head.Show(head);
        Stand();
    }

    public void Size(WidgetArea area)
    {
        _area = area;
        Stand(Head.Size(area));
    }

    private void Stand(WidgetArea slot)
    {
        _slot = slot;
        Stand();
    }

    private WidgetArea _slot;
    private string _aside = string.Empty;

    private void Stand()
    {
        var barred = _area.IsMeasured && _slot.Height < _area.Height;
        _face.Under(barred, barred ? _area.Height - _slot.Height : 0);
        Fold();
    }

    /// <summary>Draw <paramref name="shown"/>; <paramref name="aside"/> stands after the title ("2 of 4", "paused").</summary>
    public void Show(TimeShown shown, string aside = "")
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        _aside = aside ?? string.Empty;
        if (shown.Plate != _plated)
        {
            _plated = shown.Plate;
            Grounded();
        }

        Head.Head.Overview(shown.Short.Glyph ? string.Empty : shown.Short.Text, shown.Short.Role ?? ColourRole.TextSecondary);
        Bar(shown);
        _face.Show(shown);
    }

    /// <summary>The card menu's lines for what the buttons of <paramref name="shown"/> do now.</summary>
    public static IReadOnlyList<WidgetAction> Actions(TimeShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return [.. (shown.Answers.Count > 0 ? shown.Answers : shown.Actions).Where(a => a.Enabled).Select(a => new WidgetAction(a.Glyph, a.Name, a.Run))];
    }

    /// <summary>The kind's title bar ends in its buttons: 24 line buttons, a word or the switch at their one size.</summary>
    private void Bar(TimeShown shown)
    {
        // What must be answered stands in the body, and nothing beside it in the bar.
        var actions = shown.Answers.Count > 0 ? [] : shown.Actions;
        var shape = string.Concat(actions.Select(a => a.On is not null ? 's' : a.Word is null ? 'g' : a.Main ? 'M' : 'w'));
        if (shape != _shape)
        {
            _shape = shape;
            _bar.Clear();
            _words.Children.Clear();
            _glyphs.Children.Clear();
            Head.Head.Trail = null;
            var glyphs = shape.Length > 0 && shape.All(c => c == 'g');
            for (var i = 0; i < actions.Count; i++)
            {
                var index = i;
                _bar.Add(glyphs ? Line(index, actions[i]) : Word(actions[i], () => Press(index)));
            }

            Head.Head.Trail = actions.Count == 0 ? null : glyphs ? _glyphs : _words;
        }

        for (var i = 0; i < actions.Count; i++)
        {
            if (_bar[i] is Border tool)
            {
                Tell(tool, actions[i]);
            }
            else
            {
                TimeButtons.Tell(_bar[i], actions[i], Look(actions[i]));
            }
        }

        Fold();
    }

    /// <summary>The bar's glyph buttons that stand at the card's width (<see cref="TimeFrameLayout.BarButtons"/>), and the aside where they leave it room.</summary>
    private void Fold()
    {
        if (!_area.IsMeasured)
        {
            Head.Head.Aside = _aside;
            return;
        }

        var chevron = Head.Head.Rolled is not null;
        var room = TimeFrameLayout.BarRoom(_area.Width, Head.Head.EdgeToEdge, chevron);
        var (name, aside) = Head.Head.Rooms(_aside);
        var stand = TimeFrameLayout.BarButtons(room, name, _glyphs.Children.Count);
        var trail = TimeFrameLayout.GlyphsWide(stand);
        if (Head.Head.Rolled == true)
        {
            // [S-22494] Rolled up the time stands in the buttons' place.
            trail = Head.Head.OverviewRoom;
        }
        else if (_words.Children.Count > 0)
        {
            _words.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            trail = _words.DesiredSize.Width;
        }

        Head.Head.Aside = TimeFrameLayout.BarAside(room, name, aside, trail) ? _aside : string.Empty;
        if (_glyphs.Children.Count == 0)
        {
            return;
        }

        for (var i = 0; i < _glyphs.Children.Count; i++)
        {
            _glyphs.Children[i].Visibility = i < stand ? Visibility.Visible : Visibility.Collapsed;

            // [S-22487] On a card's edge the last button's box ends there, its glyph at the box's end.
            if (_glyphs.Children[i] is Border tool)
            {
                ToolLine.Flush(tool, Head.Head.EdgeToEdge && !chevron && i == stand - 1);
            }
        }

        _glyphs.Visibility = stand > 0 ? Visibility.Visible : Visibility.Collapsed;

        // The last glyph stands on the inset, its button's padding past it; before the chevron it is a button beside a button.
        _glyphs.Margin = new Thickness(HeadLayout.PartGap, 0, chevron ? 0 : -HeadLayout.Overhang(Head.Head.EdgeToEdge), 0);
    }

    private static TimeButtonLook Look(TimeAction action) => action.On is not null ? TimeButtonLook.Switch : action.Word is null ? TimeButtonLook.Glyph : TimeButtonLook.Word;

    private FrameworkElement Word(TimeAction action, Action press)
    {
        var element = TimeButtons.Make(action, Look(action), press);
        if (element is Button { Content: TextBlock } button)
        {
            button.Height = FamilyShape.SmallButton;
            button.Padding = new Thickness(FamilySpace.S2, 0, FamilySpace.S2, 0);
        }

        _words.Children.Add(element);
        return element;
    }

    private Border Line(int index, TimeAction action)
    {
        var tool = ToolLine.Button(action.Glyph, action.Name, () => Press(index));
        _glyphs.Children.Add(tool);
        return tool;
    }

    private static void Tell(Border tool, TimeAction action)
    {
        if (tool.Child is FontIcon icon)
        {
            icon.Glyph = action.Glyph;
        }

        ToolLine.Retip(tool, action.Name);
        ToolLine.SetEnabled(tool, action.Enabled, action.Main ? ColourRole.Accent : ColourRole.TextSecondary);
    }

    private void Press(int index)
    {
        if (_shown is { Answers.Count: 0 } shown && index < shown.Actions.Count && shown.Actions[index].Enabled)
        {
            shown.Actions[index].Run();
        }
    }
}
