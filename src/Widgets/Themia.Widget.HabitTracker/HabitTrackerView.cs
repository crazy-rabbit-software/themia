using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.Bases.Head;
using Themia.Widget.HabitTracker;
using Themia.Sdk.Parts;
using Themia.Sdk.Readings;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1420]..[S-1429] A list of habits, a check to tick each period, how long the run is, and what the last few periods
/// looked like: the kit's check list ([S-7037]) with rows of the tracker's own (<see cref="HabitLook"/>, [S-21951]) under a title bar that says
/// how many are done today; in a smaller card the forms of <see cref="HabitCard"/> ([S-21950]). The last weeks as a grid are the habit
/// history's, a widget of its own (WR-85).
/// <para>
/// The habits are not in this widget's config. They live in the device-wide pool (<see cref="IWidgetHost.Habits"/>), and
/// the config names the list to show, so two widgets can track the same habits and a tick in one is a tick in the
/// other. Every change — a tick, an add, a rename, a move, a delete — goes through the pool's one write path and comes
/// back as its <see cref="IHabitLists.Changed"/>, so this view draws only what the pool holds.
/// </para>
/// </summary>
internal sealed partial class HabitTrackerView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetOwnsDrags, IWidgetContextActions, IWidgetGroundAware
{
    private readonly KitList _list;
    private readonly HabitLook _look = new();
    private readonly KitStatePanel _state;

    /// <summary>[S-20439] The head (its title, no search) and the habits beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>The head's rename box has the keys.</summary>
    private bool _heading;

    private IWidgetSurface? _surface;
    private Ticker? _ticker;
    private readonly IWidgetHost _host;
    private IHabitLists? _pool;
    private HabitTrackerConfig _config = new();

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private HabitList? _habitList;
    private WidgetArea _area;

    /// <summary>The card's whole slot.</summary>
    private WidgetArea _card;

    /// <summary>[S-21950] The habits in a card too small for the list.</summary>
    private readonly HabitCard _small;

    /// <summary>[S-21952] The columns' titles over the rows.</summary>
    private readonly HabitTitles _titles = new() { VerticalAlignment = VerticalAlignment.Top, Visibility = Visibility.Collapsed };

    /// <summary>[S-21950] "3/5 today": in the title bar, or over the list while the user hides that.</summary>
    private readonly TextBlock _figure = HabitWriting.Block(FamilyType.Caption);
    private readonly TextBlock _line = HabitWriting.Block(FamilyType.Body);
    private readonly TextRuler _ruler = new();

    /// <summary>The habits in the order they were last shown.</summary>
    private IReadOnlyList<string> _shown = [];

    /// <summary>The habit the keys are on: the list's cursor, which the small card's rows share.</summary>
    private string? _focused;

    /// <summary>Now.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>The period every row is drawn against, read from the clock once per render.</summary>
    private HabitBucket _current;

    private bool _resolving;
    private bool _detached;

    public HabitTrackerView(IWidgetHost host)
    {
        _host = host;
        _list = new KitList(host, HabitSpec.Spec, item => HabitSpec.Actions(item, _config.Cadence.Period, Writable), Run, _look)
        {
            Renamed = (item, name) => Rename(item.Id, name),
            Added = Add,
            Reordered = Reorder,
            TextInput = _ =>
            {
                UpdateKeyboard();
                Renamed();
            },
            CursorMoved = item =>
            {
                _focused = item?.Id;
                _small!.Focused = _focused;
            },
        };

        _small = new HabitCard { Toggle = Toggle, Pick = Focus, Add = BeginAdd, Lend = _list.Lend, Visibility = Visibility.Collapsed };

        // [S-6714] No list, no pool or no habits: the kit's state row where the first habit would be, over the list's slot.
        _state = new KitStatePanel(host) { Visibility = Visibility.Collapsed };
        _frame.Head.Searchable = false;
        _frame.Head.Keys = on =>
        {
            _heading = on;
            UpdateKeyboard();
        };
        _frame.Titled(static () => HabitTrackerStr.WidgetsA_Catalog_Habits_Label.Text());
        _frame.Over(_list);
        _frame.Add(_titles);
        _frame.Add(_line);
        _frame.Add(_small);
        _figure.VerticalAlignment = VerticalAlignment.Center;
        _frame.Head.Trail = _figure;
        _line.VerticalAlignment = VerticalAlignment.Top;
        _line.Margin = new Thickness(FamilySpace.Inset, CardForms.Middle(CardForms.Row, FamilyType.Body.LineHeight), FamilySpace.Inset, 0);
        _frame.Least(() => _typing ? new HeadItem(0, FamilyShape.Row1, Own: true) : HabitForms.Need(Habits.Count, NaturalRow));
        _frame.BodySized = slot =>
        {
            _area = slot;
            _moved = true;
            if (!_rendering)
            {
                Render();
            }
        };
        Children.Add(_frame);
        _list.Overlay(_state);

        // [S-18801] The state stands in the list's slot beside the head, never in the head's band.
        HeadView.Under(_state);
    }

    /// <summary>[S-20164] The head's own: Rename, Roll up.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        _small.Bare = ground == WidgetGround.Transparent;
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _pool = _host.Habits;
        _list.Attach();
        _frame.Attach(_surface);
        Strings.Changed += OnLanguage;

        if (_pool is not null)
        {
            _pool.Changed += OnPoolChanged;
        }

        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as HabitTrackerConfig ?? new HabitTrackerConfig();
        ResolveList();
        Stand();

        if (Resubscribe())
        {
            return;
        }

        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _card = area;
        Stand();
        Render();
    }

    /// <summary>The title bar as the card's size and the config have it, and the slot it leaves.</summary>
    private void Stand()
    {
        _frame.Show(_config.Head);
        _area = _frame.Size(_card);
    }

    private double CardHeight => _card.Height + FamilySpace.ContentTop;

    private bool Barred => _frame.Head.Visibility == Visibility.Visible;

    /// <summary>[S-21950] The list, or a form of a card too small for it. The list also while a habit is renamed or added, at every size, rolled up and before the card is measured.</summary>
    private bool Listed => _typing || Barred || !_card.IsMeasured || RollUps.IsUp(_config.Head) || Habits.Count == 0
        || HabitForms.Of(_card.Width, CardHeight, Habits.Count, NaturalRow) == HabitForm.List;

    /// <summary>A habit's height by the density.</summary>
    private double NaturalRow => ItemLayout.RowNatural(_config.Drawn());

    /// <summary>A habit is being renamed, or added from a small card (<see cref="_adding"/>): the list stands at every size, its box open.</summary>
    private bool _typing;

    private bool _adding;

    /// <summary>[S-20938] A small card's add row: the list in its place with a new habit's box, until that closes.</summary>
    private void BeginAdd()
    {
        (_typing, _adding) = (true, true);
        Render();
        _list.BeginAdd();
        if (!_list.Editing)
        {
            (_typing, _adding) = (false, false);
            Render();
        }
    }

    private void BeginRename(KitItem item)
    {
        // Also where the list stands already: a card made smaller keeps the box that is typed in.
        _typing = true;
        if (_list.Visibility != Visibility.Visible)
        {
            Render();
        }

        _list.BeginRename(item);
        if (!_list.Editing)
        {
            _typing = false;
            Render();
        }
    }

    /// <summary>The box is closed: the small card again, after the list has written the name.</summary>
    private void Renamed()
    {
        if (_typing && !_list.Editing && !_detached)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (_typing && !_list.Editing)
                {
                    (_typing, _adding) = (false, false);
                    Render();
                }
            });
        }
    }

    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    /// <summary>Whether a habit can be added or changed here: a list is chosen and the pool can be written.</summary>
    private bool Writable => _pool is { Writable: true } && _habitList is not null;

    /// <summary>
    /// [S-1420] Find the list this widget shows. With none chosen it takes the device's first list, creating one only
    /// when there is none, and remembers it; a list that was deleted is not replaced — the widget says so instead of
    /// showing somebody else's habits.
    /// </summary>
    private void ResolveList()
    {
        if (_pool is null || _resolving)
        {
            _habitList = null;
            return;
        }

        if (string.IsNullOrEmpty(_config.ListId))
        {
            _resolving = true;

            try
            {
                if (_pool.FirstOrCreate() is { } id)
                {
                    _config.ListId = id;
                    _surface?.RequestSave();
                }
            }
            finally
            {
                _resolving = false;
            }
        }

        _habitList = _pool.Find(_config.ListId);
    }

    /// <summary>Only when the cadence changed; a new subscription ticks at once, so the caller is done.</summary>
    private bool Resubscribe() => _tick.Set(_ticker, _config.TickInterval, OnTick);

    /// <summary>
    /// [S-1422] The only reason this widget wakes: a box ticked in a past period clears when the period does. Nothing is
    /// redrawn unless the period actually changed.
    /// </summary>
    private void OnTick()
    {
        if (_detached || (_habitList is not null && Bucket(_clock()).Key == _current.Key))
        {
            return;
        }

        Render();
    }

    private void OnPoolChanged()
    {
        if (_detached || _resolving)
        {
            return;
        }

        _habitList = _pool?.Find(_config.ListId);
        Render();
    }

    private HabitBucket Bucket(DateTimeOffset moment) => HabitPeriods.At(moment, _config.Cadence, TimeZoneInfo.Local);

    private IReadOnlyList<Habit> Habits => _habitList?.Habits ?? [];

    /// <summary>
    /// Draw the habits. The clock is read <b>once</b> here and passed down: a list drawn across a period boundary that
    /// read it per row would tick one habit against today and the next against yesterday, in the same frame.
    /// </summary>
    private void Render()
    {
        if (_detached || _rendering)
        {
            return;
        }

        _rendering = true;
        try
        {
            Draw();
            if (_moved)
            {
                // A message came or left while it was drawn, and the head with it.
                Draw();
            }
        }
        finally
        {
            _rendering = false;
        }
    }

    /// <summary>The list saying its need while it is drawn changes the slot, not the drawing again.</summary>
    private bool _rendering;

    /// <summary>The body's slot is another one than the drawing was laid in.</summary>
    private bool _moved;

    private void Draw()
    {
        _current = Bucket(_clock());
        Stand();
        _moved = false;

        var (habits, cadence, locale) = (Habits, _config.Cadence, Strings.Current);
        var record = HabitRecord.Of(habits, _current, cadence, TimeZoneInfo.Local);
        var listed = Listed;
        Say(habits.Count > 0 ? record : null, listed);

        _list.Visibility = listed ? Visibility.Visible : Visibility.Collapsed;
        _small.Visibility = listed ? Visibility.Collapsed : Visibility.Visible;

        // The room under the title bar, or under the line that says its figure while the user hides it.
        var top = _line.Visibility == Visibility.Visible ? CardForms.Row : 0;
        var width = _area.IsMeasured ? _area.Width : HabitListPlan.Sizing(NaturalRow).Natural.Width;
        var room = _area.Height + FamilySpace.ContentTop - top;
        double Run(int count) => _ruler.Wide(LocaleFormat.Integer(locale, count), FamilyType.Body) + _ruler.Wide(Unit(cadence, count, locale), FamilyType.Caption);
        var run = record.Runs.Append(HabitColumns.LongRun).Max(Run);
        var (streaks, history) = (PartRules.Shows(_config, HabitTrackerPart.Streak), PartRules.Shows(_config, HabitTrackerPart.History));
        var longest = habits.Select(h => _ruler.Wide(HabitSpec.Name(h, locale), FamilyType.Body)).DefaultIfEmpty(0).Max();
        var columns = HabitColumns.Of(width, streaks, history, run, HabitRecord.Year(cadence.Period) > 0, longest);

        // The rows' one height first: what stands beside them depends on it.
        var natural = NaturalRow;
        var grid = _area.Grid();
        var row = ItemSize.Optimal(natural, grid);
        var list = _area.IsMeasured && !_typing
            ? HabitListPlan.Of(room, CardHeight, habits.Count, row, columns.WantTitles, Writable)
            : new HabitListPlan(0, Writable && (_adding || !_typing), All: true);
        var rows = new HabitRows(record, cadence, list.Titles > 0 ? columns : columns.Untitled(), _config.Drawn(), streaks, history);
        _look.Rows = rows;
        var under = top + (listed ? list.Titles : 0);
        _list.Margin = new Thickness(0, under, 0, 0);
        _titles.Margin = new Thickness(0, top, 0, 0);
        _titles.Visibility = listed && list.Titles > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_titles.Visibility == Visibility.Visible)
        {
            _titles.Show(rows, width);
        }

        var area = _area.IsMeasured ? _area with { Height = Math.Max(0, _area.Height - under) } : _area;
        var plan = KitPlanner.Plan(area, HabitSpec.Spec, new KitChoices(KitShow.None)
        {
            Count = habits.Count,
            CanAdd = list.Add,
            Rows = new KitRowsChoice(HabitTrackerConfig.NaturalItems, ItemDensities.Lines(_config.Drawn())),
        });
        if (area.IsMeasured)
        {
            plan = plan.With(plan.AddRow ? ItemSize.RowsAboveOf(Math.Max(0, area.Height), natural, grid) : ItemSize.RowsOf(Math.Max(0, area.Height), natural, grid));
        }

        // In a card lower than a row, a row of its height: the name being typed stands whole.
        if (_typing && _card.IsMeasured && CardHeight < plan.RowHeight)
        {
            plan = plan with { RowHeight = CardHeight, Reach = default };
        }

        if (_habitList is null)
        {
            _shown = [];
            _list.Clear(plan);
        }
        else
        {
            var order = HabitOrder.Of(habits, _current, openFirst: listed && !list.All);
            _shown = [.. order.Select(h => h.Id)];
            var places = habits.Select((h, i) => (h.Id, i)).ToDictionary(p => p.Id, p => p.i, StringComparer.Ordinal);
            _list.Show([.. order.Select(h => HabitSpec.Item(record, places[h.Id], cadence, locale))], plan, area, _clock());
        }

        // After the list, whose items the small card's menus and keys act on.
        _small.Writable = Writable;
        _small.ListRow = NaturalRow;
        _small.Show(listed ? null : record, cadence);
        _small.Focused = _focused;

        if (habits.Count == 0)
        {
            HabitStates.Show(_state, _pool, _habitList, _config.ListId);
        }
        else
        {
            _state.Hide();
        }
    }

    /// <summary>The word after a run's figure, its space with it.</summary>
    private static string Unit(HabitCadence cadence, int count, Locale locale) => string.Concat(HabitLook.Units(cadence, count, locale).Pieces.Where(p => p.Quiet).Select(p => p.Text));

    /// <summary>[S-21950] Say how many are done: in the title bar whole beside the whole title ("3/5 today", with less room "3/5"), over the list with the subject while the user hides the bar; rolled up it is the bar's overview ([S-20439]).</summary>
    private void Say(HabitRecord? record, bool listed)
    {
        var barred = Barred;
        FactValue? said = null;
        if (record is not null)
        {
            var (cadence, locale) = (_config.Cadence, Strings.Current);
            var room = !_card.IsMeasured ? double.PositiveInfinity
                : _card.Width - (2 * FamilySpace.Inset) - (barred ? _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong) + FamilySpace.ColumnGap : 0);
            var figure = HabitSpec.Say(HabitSays.Figure, record, cadence, locale);
            FactValue[] ways = barred
                ? [HabitSpec.Figure(record, cadence, locale), figure]
                : [HabitSpec.Say(HabitSays.Phrase, record, cadence, locale), HabitSpec.Say(HabitSays.Named, record, cadence, locale), figure];
            var step = barred ? FamilyType.Caption : FamilyType.Body;
            var slack = HabitWriting.Slack(_ruler, figure.Text, HabitWords.Count(locale, record.Habits.Count, record.Habits.Count), step);
            said = ways.FirstOrDefault(way => HabitWriting.Wide(_ruler, way, step) + slack <= room);
        }

        _frame.Head.Overview(record is null ? [] : Rolled(most: false), held: record is null ? [] : Rolled(most: true));
        _figure.Visibility = barred && said is not null ? Visibility.Visible : Visibility.Collapsed;
        _line.Visibility = !barred && listed && !_typing && said is not null && _card.IsMeasured ? Visibility.Visible : Visibility.Collapsed;
        if (said is not null)
        {
            HabitWriting.Write(barred ? _figure : _line, said, barred ? FamilyType.Caption : FamilyType.Body);
        }

        IReadOnlyList<IReadOnlyList<MeterRun>> Rolled(bool most) => HabitSpec.Rolled(record, _config.Cadence, Strings.Current, most);
    }

    // ---- changes: every one goes through the pool ---------------------------------------------------

    /// <summary>[S-1425] A habit's action: tick it, rename it in place, delete it.</summary>
    private void Run(KitItem item, KitAction action)
    {
        switch (action.Id)
        {
            case HabitSpec.ToggleId:
                Toggle(item.Id);
                break;

            case HabitSpec.RenameId when Writable:
                BeginRename(item);
                break;

            case HabitSpec.DeleteId:
                Delete(item.Id);
                break;
        }
    }

    /// <summary>
    /// [S-1421] Tick or un-tick the period the box shows. The clock is read once, here, and the period it gives is both
    /// written and drawn — writing one period while drawing another left the original's box dead for a tick after every
    /// rollover.
    /// </summary>
    private void Toggle(string habitId)
    {
        if (Writable && _habitList is { } list)
        {
            var key = Bucket(_clock()).Key;
            _pool!.Update(list.Id, habits => HabitLists.ToggleHabit(habits, habitId, key));
        }
    }

    /// <summary>[S-1425] [S-786] [S-21952] The order a drag (or Alt+Shift+Up / Down, [S-3802]) left the habits in: the moved one alone changes its place in the list.</summary>
    private void Reorder(IReadOnlyList<string> ids)
    {
        if (Writable && _habitList is { } list)
        {
            var before = _shown;
            _pool!.Update(list.Id, habits => HabitLists.ReorderHabits(habits, HabitOrder.Moved([.. habits.Select(h => h.Id)], before, ids)));
        }
    }

    /// <summary>
    /// [S-1425] Delete a habit and its log, without a dialog: it sits behind a right-click or a focused row's Delete key,
    /// never a stray click.
    /// </summary>
    private void Delete(string habitId)
    {
        if (Writable && _habitList is { } list)
        {
            _pool!.Update(list.Id, habits => HabitLists.RemoveHabit(habits, habitId));
        }
    }

    /// <summary>[S-1425] A blank or unchanged name commits nothing.</summary>
    private void Rename(string habitId, string name)
    {
        if (Writable && _habitList is { } list && name.Trim() is { Length: > 0 } trimmed && Habits.FirstOrDefault(h => h.Id == habitId)?.Name != trimmed)
        {
            _pool!.Update(list.Id, habits => HabitLists.RenameHabit(habits, habitId, trimmed));
        }
    }

    private void Add(string name)
    {
        if (Writable && _habitList is { } list && name.Trim() is { Length: > 0 } trimmed)
        {
            _pool!.Update(list.Id, habits => HabitLists.AddHabit(habits, trimmed, HabitLists.NewId("habit")));
        }
    }

    // ---- the keyboard ([S-1428]) --------------------------------------------------------------------

    /// <summary>[S-809] Whether an editor (a habit's, or the head's title) is being typed into: the text box's share of the shell's keyboard lease.</summary>
    private void UpdateKeyboard() => _surface?.RequestTextInput(!_detached && (_list.Editing || _heading));

    /// <summary>[S-1428] The kit's one key map over the rows.</summary>
    public bool HandleKey(WidgetKey key) => !_detached && !_frame.TakesNoKeys && (_small.Visibility == Visibility.Visible ? SmallKey(key) : _list.Visibility == Visibility.Visible && _list.HandleKey(key));

    /// <summary>
    /// [S-20938] The list's key map over a small card's rows: its cursor steps past the habits that have no row there, the menu opens at the row,
    /// Space and Enter tick.
    /// </summary>
    private bool SmallKey(WidgetKey key)
    {
        if (key is WidgetKey.MoveUp or WidgetKey.MoveDown)
        {
            return false;
        }

        if (_focused is { } on && _small.RowOf(on) is { } at)
        {
            if (KitKeys.Decide(key, 0, 1).Command == KitKeyCommand.Menu)
            {
                return _list.OpenMenu(on, at);
            }

            if (key == WidgetKey.Enter)
            {
                key = WidgetKey.Space;
            }
        }

        var was = _focused;
        var used = _list.HandleKey(key);
        for (var i = 0; used && _focused is { } next && next != was && _small.RowOf(next) is null && i < _list.Items.Count; i++)
        {
            used = _list.HandleKey(key);
        }

        // The end of the list without a row there: the cursor stays where it was.
        if (_focused is { } last && _small.RowOf(last) is null && was is not null)
        {
            Focus(was);
        }

        return used;
    }

    private void Focus(string id)
    {
        for (var i = 0; i < _list.Items.Count; i++)
        {
            if (_list.Items[i].Id == id)
            {
                _list.Focus(i);
            }
        }
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;

        if (_pool is not null)
        {
            _pool.Changed -= OnPoolChanged;
        }

        Strings.Changed -= OnLanguage;
        _small.Detach();
        _tick.Dispose();
        _frame.Detach();
        _list.Detach();
        _state.Detach();
        _ticker = null;
        _surface?.RequestTextInput(false);
    }
}
