using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.HabitTracker;

/// <summary>
/// [S-21950] The tracker in a card too small for its list: "3/5 today", and where they stand the habits with their checks, the open ones first
/// (<see cref="HabitForms.Plan"/>). A row does what a row of the list does but be dragged: its check ticks, a click takes the keys to it, its menu is the list's own.
/// </summary>
internal sealed partial class HabitCard : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly TextBlock _figure = HabitWriting.Block(FamilyType.Body);
    private readonly FontIcon _glyph = Family.Glyph(HabitTrackerModule.Glyph);
    private readonly TextBlock _subject = Words();
    private readonly TextBlock _under = Words();
    private readonly TextBlock _left = Words();
    private readonly List<Row> _rows = [];
    private AddFooterRow? _add;

    private HabitRecord? _record;
    private HabitCadence _cadence;
    private string? _focused;

    /// <summary>Ticks a habit.</summary>
    public required Action<string> Toggle { get; init; }

    /// <summary>Opens the list with a new habit's box.</summary>
    public required Action Add { get; init; }

    /// <summary>A habit's height in the list: from how high a card the list stands.</summary>
    public double ListRow { get; set; } = FamilyShape.Row1;

    /// <summary>A habit can be added.</summary>
    public bool Writable { get; set; }

    /// <summary>Takes the keys to a habit.</summary>
    public required Action<string> Pick { get; init; }

    /// <summary>Lends a row the menu of the list's own row for a habit.</summary>
    public required Func<FrameworkElement, string, IDisposable> Lend { get; init; }

    /// <summary>Whether a habit has a row here, and which.</summary>
    public FrameworkElement? RowOf(string id) => _rows.FirstOrDefault(row => row.Habit == id && Shows(row.Box))?.Box;

    /// <summary>The habit the keys are on.</summary>
    public string? Focused
    {
        set
        {
            _focused = value;
            Ring();
        }
    }

    /// <summary>[S-21950] The card is transparent: its content ends on its edges, so it cuts what stands past the inset.</summary>
    public bool Bare
    {
        set
        {
            if (_bare != value)
            {
                _bare = value;
                Again();
            }
        }
    }

    private bool _bare;

    /// <summary>Draw <paramref name="record"/>; null draws nothing and lets the menus go.</summary>
    public void Show(HabitRecord? record, HabitCadence cadence)
    {
        (_record, _cadence) = (record, cadence);
        Release();
        Again();
    }

    /// <summary>Let the rows' menus go.</summary>
    public void Release()
    {
        foreach (var row in _rows)
        {
            row.Release();
        }
    }

    /// <summary>The view is gone: its rows' menus and its add row.</summary>
    public void Detach()
    {
        Release();
        _add?.Detach();
    }

    protected override void Lay(double width, double height)
    {
        if (_record is not { Habits.Count: > 0 } record)
        {
            return;
        }

        var (plan, legible) = Write(record, width, height);
        if (legible)
        {
            Put(_figure, plan.Head.Figure);
        }
        else
        {
            Put(_glyph, new GraphBox(CardForms.Middle(width, FamilyShape.Icon), CardForms.Middle(height, FamilyShape.Icon), FamilyShape.Icon, FamilyShape.Icon));
        }

        Put(_subject, plan.Head.Subject);
        Put(_under, plan.Head.Span);
        Put(_left, plan.Left);
        for (var i = 0; i < plan.Rows.Count; i++)
        {
            Put(_rows[i].Box, plan.Rows[i]);
        }

        if (plan.Add.Height > 0)
        {
            _add ??= new AddFooterRow(string.Empty, () => Add());
            _add.Label = HabitSpec.Spec.AddLabel!();
            _add.LeadSide(FamilyShape.Icon);
            _add.Element.Height = plan.Add.Height;
            Put(_add.Element, plan.Add);
        }
    }

    /// <summary>The parts' words and looks for a card of this size, and whether its figure can be read there; with many habits the least card has their glyph.</summary>
    private (HabitCardPlan Plan, bool Legible) Write(HabitRecord record, double width, double height)
    {
        var locale = Strings.Current;
        var when = HabitPeriods.CurrentNoun(_cadence.Period);
        var subject = HabitTrackerStr.WidgetsA_Catalog_Habits_Label.Text();
        double Widest(HabitSays says) => HabitWriting.Wide(_ruler, HabitSpec.Say(says, record, _cadence, locale, most: true), FamilyType.Body);
        var texts = new HabitTexts(Widest(HabitSays.Named), Widest(HabitSays.Phrase), _ruler.Wide(subject, FamilyType.Caption), _ruler.Wide(when, FamilyType.Caption));

        var order = HabitOrder.Of(record.Habits, record.Periods[0], openFirst: true);
        var left = HabitSpec.Left(record, locale);
        HabitCardPlan In(IReadOnlyList<Habit> habits) => HabitForms.Plan(width, height, [.. habits.Select(h => Math.Ceiling(_ruler.Wide(HabitSpec.Name(h, locale), FamilyType.Body)))],
            record.Habits.Count - record.DoneAt(0), _ruler.Wide(left, FamilyType.Caption), texts, Writable, ListRow, _bare);
        var plan = In(order);

        // Where all of them stand, also in the list's own order, that is the one: a tick moves none of them.
        if (plan.Rows.Count >= record.Habits.Count && In(record.Habits) is var own && own.Rows.Count >= record.Habits.Count)
        {
            (order, plan) = (record.Habits, own);
        }

        var head = plan.Head;
        var legible = HabitWriting.Write(_ruler, _figure, head, HabitSpec.Say(head.Says, record, _cadence, locale), HabitSpec.Say(head.Says, record, _cadence, locale, most: true));
        ToolTipService.SetToolTip(_glyph, HabitSpec.Say(HabitSays.Phrase, record, _cadence, locale).Text);
        _subject.Text = subject;
        _subject.TextAlignment = TextAlignment.Center;
        _under.Text = when;
        _under.TextAlignment = head.Centred ? TextAlignment.Center : TextAlignment.Left;
        _left.Text = left;
        _left.TextAlignment = TextAlignment.Right;

        for (var i = 0; i < plan.Rows.Count; i++)
        {
            if (_rows.Count <= i)
            {
                _rows.Add(new Row(this));
            }

            _rows[i].Show(order[i], plan);
        }

        // A row the card has no room for now stands for no habit.
        foreach (var row in _rows.Skip(plan.Rows.Count))
        {
            row.Release();
        }

        Ring();
        return (plan, legible);
    }

    private void Ring()
    {
        foreach (var row in _rows)
        {
            row.Box.BorderBrush = Family.Brush(row.Habit is not null && row.Habit == _focused ? ColourRole.Accent : ColourRole.Clear);
        }
    }

    private static TextBlock Words()
    {
        var text = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
        Family.Figures(text);
        return text;
    }

    /// <summary>A habit's row: its check, and its name beside it.</summary>
    private sealed class Row
    {
        private readonly HabitCard _card;
        private readonly Border _check = new() { Background = Family.Brush(ColourRole.Clear), Width = HabitColumns.NameAt, HorizontalAlignment = HorizontalAlignment.Left };
        private readonly TextBlock _name = Family.Text(FamilyType.Body);

        public Row(HabitCard card)
        {
            _card = card;
            _name.VerticalAlignment = VerticalAlignment.Center;
            // The ring's line takes no room from a name on two lines.
            _name.Margin = new Thickness(HabitColumns.NameAt - FamilyShape.Stroke, -FamilyShape.Stroke, FamilySpace.Inset - FamilyShape.Stroke, -FamilyShape.Stroke);
            _check.Margin = new Thickness(-FamilyShape.Stroke, 0, 0, 0);
            Box = new Border
            {
                Child = new Grid { Children = { _name, _check } },
                BorderThickness = new Thickness(FamilyShape.Stroke),
                CornerRadius = Family.Radius,
                Background = Family.Brush(ColourRole.Clear),
            };
            ItemMark.Mark(Box);
            WidgetItems.Mark(Box);
            WidgetItems.Mark(_check);
            _check.Tapped += (_, args) =>
            {
                args.Handled = true;
                if (Habit is { } id)
                {
                    _card.Toggle(id);
                }
            };
            Box.Tapped += (_, args) =>
            {
                args.Handled = true;
                if (Habit is { } id)
                {
                    _card.Pick(id);
                }
            };
        }

        public Border Box { get; }

        public string? Habit { get; private set; }

        /// <summary>The menu of the list's row for its habit, this row's own: rows that change places never let another's go.</summary>
        private IDisposable? _menu;

        /// <summary>Stand for no habit, its menu let go.</summary>
        public void Release()
        {
            _menu?.Dispose();
            (_menu, Habit) = (null, null);
        }

        public void Show(Habit habit, HabitCardPlan plan)
        {
            var lines = plan.Form == HabitForm.Tile ? 2 : 1;
            var record = _card._record!;
            var locale = Strings.Current;
            var done = HabitRules.IsDone(HabitRules.Log(habit.Log), record.Periods[0]);
            var name = HabitSpec.Name(habit, locale);
            var ring = HabitLook.Check(done);
            ring.HorizontalAlignment = HorizontalAlignment.Left;
            ring.Margin = new Thickness(FamilySpace.Inset, 0, 0, 0);
            _check.Child = ring;
            _name.Text = name;
            Family.Step(_name, lines > 1 ? FamilyType.Caption : FamilyType.Body);
            _name.TextWrapping = lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
            _name.MaxLines = lines;
            _name.Foreground = Family.Brush(done ? ColourRole.TextSecondary : ColourRole.TextPrimary);
            var state = (done ? HabitTrackerStr.WidgetsB_Habits_StateDone : HabitTrackerStr.WidgetsB_Habits_StateNotDone).Format(("name", name), ("when", HabitPeriods.CurrentNoun(_card._cadence.Period)));
            ToolTipService.SetToolTip(Box, state);
            AutomationProperties.SetName(_check, state);
            if (Habit == habit.Id)
            {
                return;
            }

            Release();
            Habit = habit.Id;
            _menu = _card.Lend(Box, habit.Id);
        }
    }
}
