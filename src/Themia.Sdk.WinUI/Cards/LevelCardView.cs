using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21008] A level's card drawn (brightness, volume): it asks the kind's rule for the card's size and draws the plan it gives
/// (<see cref="LevelPlan"/>), and decides nothing itself; with no level to set it shows the message base in its place. What is dragged, pressed or picked it says by the level's number and the row's.
/// </summary>
public sealed partial class LevelCardView : PlacedPanel
{
    private sealed class Level
    {
        public required LevelSlider Slider { get; init; }

        public ChartBar Bar { get; } = new();

        public required Button Mute { get; init; }

        public FontIcon Crossed { get; } = Family.Glyph(Themia.App.Shell.Glyphs.Mute);

        public CardTexts Texts { get; } = new();
    }

    private sealed partial class Pad : Grid
    {
        public int Key { get; set; }

        public int Row { get; set; }
    }

    private readonly Func<double, double, TextWidth, bool, LevelPlan> _rule;
    private readonly Func<string> _name;
    private readonly MessageView _message = new() { Margin = default };
    private readonly TextRuler _ruler = new();
    private readonly List<Level> _levels = [];
    private readonly CardTexts _captions = new();
    private readonly Dictionary<int, FactRowsView> _rows = [];
    private readonly List<Pad> _presses = [];
    private LevelPlan _plan = new([], [], []);
    private bool _bare;

    /// <param name="rule">The kind's arrangement for a width and a height, with how wide a text is and whether the card is transparent.</param>
    /// <param name="name">What the widget is called: it has no title bar that says it over a message.</param>
    public LevelCardView(Func<double, double, TextWidth, bool, LevelPlan> rule, Func<string> name)
    {
        _name = name ?? throw new ArgumentNullException(nameof(name));
        _rule = rule ?? throw new ArgumentNullException(nameof(rule));
    }

    /// <summary>The hand moved a level's slider: which level, 0..100.</summary>
    public event Action<int, double>? Moved;

    /// <summary>A level's thumb was taken (true) or let go.</summary>
    public event Action<int, bool>? HeldChanged;

    /// <summary>The mute button was pressed.</summary>
    public event Action? MutePressed;

    /// <summary>A row of the rows named <c>key</c> was pressed.</summary>
    public event Action<int, int>? RowPressed;

    /// <summary>The mute button's glyph and name now.</summary>
    public Func<(string Glyph, string Name)> MuteLook { get; set; } = static () => (string.Empty, string.Empty);

    /// <summary>What it says instead where there is no level to set, on the message base; null: there is one.</summary>
    public Func<ItemListState?> Absent { get; set; } = static () => null;

    /// <summary>The mark before a row (<see cref="FactRow.Led"/>).</summary>
    public Func<int, int, FrameworkElement?>? Lead { get; set; }

    /// <summary>Whether the rows named by a key can be pressed.</summary>
    public Func<int, bool> Presses { get; set; } = static _ => false;

    /// <summary>On a transparent card: no inset at the sides.</summary>
    public bool Bare
    {
        get => _bare;
        set
        {
            if (value != _bare)
            {
                _bare = value;
                Again();
            }
        }
    }

    /// <summary>How many levels it draws now.</summary>
    public int Levels => _plan.Levels.Count;

    /// <summary>What the kind says changed.</summary>
    public void Changed()
    {
        if (Absent() is { } state)
        {
            _message.Subject = _name();
            _message.Show(state);
        }
        else if (_message.State is not null)
        {
            _message.Hide();
        }

        Again();
    }

    /// <summary>The level whose slider or line the pointer is on; the first where it is on none.</summary>
    public int LevelAt(double x, double y)
    {
        for (var i = _plan.Levels.Count - 1; i > 0; i--)
        {
            var boxes = _plan.Levels[i].Texts.Select(t => t.Box).Append(_plan.Levels[i].Rail).ToList();
            if (y >= boxes.Min(b => b.Y) && y <= boxes.Max(b => b.Y + b.Height) && x >= boxes.Min(b => b.X) && x <= boxes.Max(b => b.X + b.Width))
            {
                return i;
            }
        }

        return 0;
    }

    protected override void Lay(double width, double height)
    {
        if (_message.State is not null)
        {
            _plan = new([], [], []);
            Put(_message, new GraphBox(0, 0, width, height));
            return;
        }

        _plan = _rule(width, height, _ruler.Wide, _bare);
        for (var i = 0; i < _plan.Levels.Count; i++)
        {
            Draw(_plan.Levels[i], At(i));
        }

        _captions.Draw(_plan.Captions, Put);
        var presses = 0;
        foreach (var rows in _plan.Rows)
        {
            if (!_rows.TryGetValue(rows.Key, out var view))
            {
                _rows[rows.Key] = view = new FactRowsView();
            }

            var key = rows.Key;
            view.Bare = _bare;
            view.Show(rows.Rows, i => Lead?.Invoke(key, i));
            Put(view, rows.Box);
            for (var i = 0; Presses(key) && i < rows.Rows.Count; i++)
            {
                Put(Press(presses++, key, i, rows.Rows[i].Name), new GraphBox(rows.Box.X, rows.Box.Y + (i * CardForms.Row), rows.Box.Width, CardForms.Row));
            }
        }
    }

    private Level At(int index)
    {
        while (_levels.Count <= index)
        {
            var i = _levels.Count;
            var slider = new LevelSlider();
            slider.Moved += value => Moved?.Invoke(i, value);
            slider.HeldChanged += held => HeldChanged?.Invoke(i, held);
            _levels.Add(new Level { Slider = slider, Mute = CardParts.Square(string.Empty, string.Empty, () => MutePressed?.Invoke()) });
        }

        return _levels[index];
    }

    private void Draw(LevelPart part, Level level)
    {
        level.Texts.Draw(part.Texts, Put);
        var said = part.Of;
        if (part.Drags)
        {
            level.Slider.Show(part.Percent, part.Role, $"{said.Name} {(said.State == LevelState.Muted ? said.MutedWord : said.Figure)}");
            Put(level.Slider, part.Rail);
        }
        else
        {
            level.Bar.Role(part.Role);
            level.Bar.Show(part.Percent / 100);
            Put(level.Bar, part.Rail);
        }

        if (part.Button.Width > 0)
        {
            var (glyph, name) = MuteLook();
            CardParts.Look(level.Mute, glyph, name);
            Put(level.Mute, part.Button);
        }

        Put(level.Crossed, part.Glyph);
    }

    /// <summary>The whole row is the target: a clear layer over it that lights as a list's row does.</summary>
    private Pad Press(int index, int key, int row, string name)
    {
        while (_presses.Count <= index)
        {
            var made = new Pad();
            made.PointerEntered += (_, _) => ItemFill.Paint(made, ItemRole.Row, ItemState.Hover);
            made.PointerExited += (_, _) => ItemFill.Paint(made, ItemRole.Row, ItemState.Rest);
            made.PointerCanceled += (_, _) => ItemFill.Paint(made, ItemRole.Row, ItemState.Rest);
            made.Tapped += OnTapped;
            ItemFill.Paint(made, ItemRole.Row, ItemState.Rest);
            _presses.Add(made);
        }

        var press = _presses[index];
        (press.Key, press.Row) = (key, row);
        AutomationProperties.SetName(press, name);
        return press;
    }

    private void OnTapped(object sender, TappedRoutedEventArgs args)
    {
        if (sender is Pad pad)
        {
            args.Handled = true;
            RowPressed?.Invoke(pad.Key, pad.Row);
        }
    }
}
