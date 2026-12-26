using Themia.Core.Links;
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
/// [S-1420]..[S-1429] [S-22680] A list of habits and a check to tick each period, under a title bar that says how many are done: the kit's check list ([S-7037]) with
/// rows of the tracker's own (<see cref="HabitLook"/>), or one large check a habit (<see cref="HabitChecks"/>), which a card too small for rows has in every
/// style. The last weeks as a graph are the habit history's, a widget of its own (WR-85).
/// <para>
/// The habits are not in this widget's config. They live in the device-wide pool (<see cref="IWidgetHost.Habits"/>), and
/// the config names the list to show, so two widgets can track the same habits and a tick in one is a tick in the
/// other. Every change — a tick, an add, a rename, a move, a delete — goes through the pool's one write path and comes
/// back as its <see cref="IHabitLists.Changed"/>, so this view draws only what the pool holds.
/// </para>
/// </summary>
internal sealed partial class HabitTrackerView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetContextActions, IWidgetGroundAware
{
    private readonly KitList _list;
    private readonly HabitLook _look = new();
    private readonly KitStatePanel _state;

    /// <summary>[S-20439] The head (its title, no search) and the habits beside it.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>The head's rename box has the keys.</summary>
    private bool _heading;

    private IWidgetSurface? _surface;

    /// <summary>[S-24530] The squares of a row's last days, each its day.</summary>
    private readonly WidgetLinks _links = new();
    private readonly LinkLights _lights;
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

    /// <summary>[S-22682] The habits as large checks.</summary>
    private readonly HabitChecks _checks;

    /// <summary>The habits in the order they were last shown.</summary>
    private IReadOnlyList<string> _shown = [];

    /// <summary>The habit the keys are on: the list's cursor, which the large checks share.</summary>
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
        _lights = new LinkLights(_links, LinkTopics.HoveredDate);
        _look.Linked = (square, day) => _lights.Mark(square, [LinkTie.It(LinkTopics.HoveredDate, new DateLink(day))]);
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
            Redrawing = () => _lights!.Clear(),
            CursorMoved = item =>
            {
                _focused = item?.Id;
                _checks!.Focused = _focused;
            },
        };

        _checks = new HabitChecks { Toggle = Toggle, Pick = Focus, Lend = _list.Lend, Visibility = Visibility.Collapsed };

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
        _frame.Add(_checks);
        _frame.Least(() => _typing ? new HeadItem(0, FamilyShape.Row1, Own: true) : new HeadItem(CardForms.Of(HabitListPlan.LeastWidth), HabitListPlan.Row, Own: true));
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

    /// <summary>[S-20164] The head's own (Rename, Roll up), and [S-22682] Add a habit where no add row can stand.</summary>
    public IReadOnlyList<WidgetAction> ContextActions
        => Writable && !Listed ? [.. _frame.Actions, new WidgetAction(Glyphs.Add, HabitSpec.Spec.AddLabel!(), BeginAdd)] : _frame.Actions;

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _pool = _host.Habits;
        _list.Attach();
        _frame.Attach(_surface);
        _links.Join(_surface?.Links);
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

    /// <summary>[S-22680] The list; not in the large checks' style or a card too small for rows. The list also while a habit is renamed or added, and in both before the card is measured and with no habits.</summary>
    private bool Listed => _typing || Habits.Count == 0
        || (_config.Style != HabitTrackerStyle.Checks && (!_card.IsMeasured || HabitListPlan.Lists(_card.Width, CardHeight)));

    /// <summary>A habit is being renamed, or added from the large checks (<see cref="_adding"/>): the list stands at every size, its box open.</summary>
    private bool _typing;

    private bool _adding;

    /// <summary>[S-20938] Add a habit from the card's menu: the list in the checks' place with a new habit's box, until that closes.</summary>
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

    /// <summary>The box is closed: the large checks again, after the list has written the name.</summary>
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
        Say(habits.Count > 0 ? record : null, locale);

        _list.Visibility = listed ? Visibility.Visible : Visibility.Collapsed;
        _checks.Visibility = listed ? Visibility.Collapsed : Visibility.Visible;

        var natural = HabitListPlan.Row;
        var grid = _area.Grid();
        var list = _area.IsMeasured && !_typing
            ? HabitListPlan.Of(_area.Height + FamilySpace.ContentTop, habits.Count, ItemSize.Optimal(natural, grid), Writable)
            : new HabitListPlan(Writable && (_adding || !_typing), All: true);
        var end = _config.Style switch
        {
            HabitTrackerStyle.Week => HabitRowEnd.Week,
            HabitTrackerStyle.Run => HabitRowEnd.Run,
            _ => HabitRowEnd.None,
        };
        _look.Rows = new HabitRows(record, cadence, HabitListPlan.End(end, _area.IsMeasured ? _area.Width : HabitListPlan.Sizing().Natural.Width));

        var plan = KitChecks.Plan(_area, HabitSpec.Spec, new KitChoices(KitShow.None)
        {
            CanAdd = list.Add,
            Rows = new KitRowsChoice(HabitTrackerConfig.NaturalItems, 1),
        });
        if (_area.IsMeasured)
        {
            plan = plan.With(plan.AddRow ? ItemSize.RowsAboveOf(Math.Max(0, _area.Height), natural, grid) : ItemSize.RowsOf(Math.Max(0, _area.Height), natural, grid));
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
            _list.Show([.. order.Select(h => HabitSpec.Item(record, places[h.Id], cadence, locale))], plan, _area, _clock());
        }

        // After the list, whose items the checks' menus and keys act on.
        _checks.Show(listed ? null : record, cadence);
        _checks.Focused = _focused;

        if (habits.Count == 0)
        {
            HabitStates.Show(_state, _pool, _habitList, _config.ListId);
        }
        else
        {
            _state.Hide();
        }
    }

    /// <summary>[S-22680] How many are done, "3/5", at the title bar's end; rolled up it is the bar's overview.</summary>
    private void Say(HabitRecord? record, Locale locale)
    {
        IReadOnlyList<IReadOnlyList<MeterRun>> Words(bool most) => record is null ? [] : [[new MeterRun(HabitSpec.Count(record, locale, most), MeterStep.BodyStrong, ColourRole.TextPrimary)]];
        var (said, held) = (Words(most: false), Words(most: true));
        _frame.Head.Overview(said, held: held);
        _frame.Head.Answer(said, held);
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
    public bool HandleKey(WidgetKey key) => !_detached && !_frame.TakesNoKeys && (_checks.Visibility == Visibility.Visible ? CheckKey(key) : _list.Visibility == Visibility.Visible && _list.HandleKey(key));

    /// <summary>
    /// [S-20938] The list's key map over the large checks: its cursor steps past the habits that have none there, the menu opens at the check,
    /// Space and Enter tick.
    /// </summary>
    private bool CheckKey(WidgetKey key)
    {
        if (key is WidgetKey.MoveUp or WidgetKey.MoveDown)
        {
            return false;
        }

        if (_focused is { } on && _checks.CellOf(on) is { } at)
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
        for (var i = 0; used && _focused is { } next && next != was && _checks.CellOf(next) is null && i < _list.Items.Count; i++)
        {
            used = _list.HandleKey(key);
        }

        // The end of the list without a check there: the cursor stays where it was.
        if (_focused is { } last && _checks.CellOf(last) is null && was is not null)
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
        _checks.Release();
        _tick.Dispose();
        _frame.Detach();
        _list.Detach();
        _lights.Clear();
        _links.Leave();
        _state.Detach();
        _ticker = null;
        _surface?.RequestTextInput(false);
    }
}
