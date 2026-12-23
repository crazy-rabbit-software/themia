using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.Bases.Head;
using Themia.Widget.HabitTracker;
using Themia.Sdk.Parts;

namespace Themia.App.Widgets;

/// <summary>
/// [S-1420]..[S-1429] A list of habits, a box to tick each period, how long the run is, and what the last few periods
/// looked like: the kit's check look ([S-7074], [S-7037], <see cref="HabitSpec"/>, as Tasks), the history dots at each
/// row's end (<see cref="KitCheckLook.Trail"/>), the run and the dots each a part that can be left out ([S-11531]). The
/// last weeks as a grid are the habit history's, a widget of its own (WR-85).
/// <para>
/// The habits are not in this widget's config. They live in the device-wide pool (<see cref="IWidgetHost.Habits"/>), and
/// the config names the list to show, so two widgets can track the same habits and a tick in one is a tick in the
/// other. Every change — a tick, an add, a rename, a move, a delete — goes through the pool's one write path and comes
/// back as its <see cref="IHabitLists.Changed"/>, so this view draws only what the pool holds.
/// </para>
/// </summary>
internal sealed partial class HabitTrackerView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetKeys, IWidgetOwnsDrags, IWidgetContextActions, IWidgetGroundAware
{
    private const string Scope = "habits";

    private readonly KitList _list;
    private readonly KitCheckLook _look;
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

    /// <summary>[S-20831] The card's whole slot, the form the tracker stands in there, and the headline of the least of them.</summary>
    private WidgetArea _card;
    private HabitForm _form;
    private readonly ItemFace _headline;

    /// <summary>[S-20837] The habits as cells, in a card too small for the list.</summary>
    private readonly Grid _cells = new() { Visibility = Visibility.Collapsed };

    private HabitLayoutPlan? _plan;

    /// <summary>The period every row is drawn against, read from the clock once per render.</summary>
    private HabitBucket _current;

    private bool _resolving;
    private bool _detached;

    public HabitTrackerView(IWidgetHost host)
    {
        _host = host;
        _look = new KitCheckLook { Trail = Dots };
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
                Ring(_focused);
            },
        };

        // [S-6714] No list, no pool or no habits: the kit's state row where the first habit would be, over the list's slot.
        _state = new KitStatePanel(HabitTrackerModule.Glyph, host) { Visibility = Visibility.Collapsed };
        _frame.Head.Searchable = false;
        _frame.Head.Keys = on =>
        {
            _heading = on;
            UpdateKeyboard();
        };
        _frame.Titled(static () => HabitTrackerStr.WidgetsA_Catalog_Habits_Label.Text());
        _frame.Over(_list);
        _frame.Add(_cells);

        // [S-20936] The head stands where every habit, or a new card's rows, stand under it.
        _frame.Least(() => _renaming ? new HeadItem(0, FamilyShape.Row1, Own: true) : HabitForms.Need(_config, _card.Width, Habits.Count));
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
        _headline = new ItemFace(host) { Visibility = Visibility.Collapsed };
        _headline.List.Arrangement = Themia.Sdk.Items.ItemStyle.List;
        _headline.List.Alone = true;
        Children.Add(_headline);
        _list.Overlay(_state);

        // [S-18801] The state stands in the list's slot beside the head, never in the head's band.
        HeadView.Under(_state);
    }

    /// <summary>[S-20164] The head's own: Rename, Roll up.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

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

    /// <summary>[S-20831] Take the form the card holds; rolled up (or not measured yet) the widget keeps its head.</summary>
    private void Stand()
    {
        var up = !_card.IsMeasured || RollUps.IsUp(_config.Head);
        _form = up ? HabitForm.Adding : HabitForms.Of(_config, _card.Width, _card.Height + FamilySpace.ContentTop, Habits.Count);
        _frame.Show(_config.Head);
        _area = _frame.Size(_card);
        if (up)
        {
            return;
        }

        // [S-20938] A rename is the list's own, at every size; the head's box keeps the head.
        var headed = _frame.Head.Visibility == Visibility.Visible;
        _form = _renaming ? HabitForm.Adding : headed && _form > HabitForm.Headed ? HabitForm.Headed : !headed && _form == HabitForm.Headed ? HabitForm.Bare : _form;
    }

    /// <summary>A habit is being renamed: the list stands at every size, its row's box open.</summary>
    private bool _renaming;

    private void BeginRename(KitItem item)
    {
        // Also where the list stands already: a card made smaller keeps the box that is typed in.
        _renaming = true;
        if (_list.Visibility != Visibility.Visible)
        {
            Render();
        }

        _list.BeginRename(item);
        if (!_list.Editing)
        {
            _renaming = false;
            Render();
        }
    }

    /// <summary>The rename is over: the cells again, after the list has written the name.</summary>
    private void Renamed()
    {
        if (_renaming && !_list.Editing && !_detached)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (_renaming && !_list.Editing)
                {
                    _renaming = false;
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

    /// <summary>[S-1426] [S-14410] The dots a row shows: what the card's width holds (its natural width's before it is measured).</summary>
    private int HistoryDots => HabitSizing.HistoryFor(_config, _area.IsMeasured ? _area.Width : HabitSizing.Sizing(_config).Natural.Width);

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
        if (_detached || (_habitList is not null && Bucket(DateTimeOffset.Now).Key == _current.Key))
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
        _current = Bucket(DateTimeOffset.Now);
        Stand();
        _moved = false;

        var habits = Habits;

        // [S-20440] Rolled up, the head says how many are still to do in the period the boxes show, by the task list's glyph: a tick would read as done.
        var period = _config.Cadence.Period;
        _frame.Head.Overview(Glyphs.Task, _habitList is null ? null : HabitSpec.Open(habits, _current),
            n => HabitTrackerStr.HabitTracker_Head_Open.Format(("count", LocaleFormat.Integer(n)), ("when", HabitPeriods.CurrentNoun(period))));

        // [S-11531] What each row shows is the config's: its parts, its lines, the run's words.
        var plan = HabitLayout.Plan(new HabitLayoutInput(habits.Count, Writable, PartRules.Shows(_config, HabitTrackerPart.Streak) && !(_area.IsMeasured && _area.Width < HabitForms.StreakFrom), HistoryDots,
            Lines: _config.Lines, RunWords: _config.RunWords));
        _plan = plan;

        // [S-15771] The run's column kept in every row, so the dots of a row without a run stand where the others' do.
        _look.ValueWidth = plan.ValueWidth;

        var kitPlan = KitPlanner.Plan(_area, HabitSpec.Spec, new KitChoices(KitShow.Subtitle | (plan.Streak ? KitShow.When : KitShow.None))
        {
            Count = habits.Count,
            CanAdd = plan.AddRow && _form == HabitForm.Adding,
            Rows = new KitRowsChoice(HabitTrackerConfig.NaturalItems, plan.Lines),
        });

        // [S-20831] Too small for two rows: how many are done.
        var headline = _form == HabitForm.Headline && habits.Count > 0;
        var small = habits.Count > 0 && _form is HabitForm.Headed or HabitForm.Bare or HabitForm.Strip or HabitForm.Column;
        _list.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
        _cells.Visibility = small ? Visibility.Visible : Visibility.Collapsed;

        // In a card lower than a row, a row of its height: the name being typed stands whole.
        var room = _card.Height + FamilySpace.ContentTop;
        if (_renaming && _card.IsMeasured && room < kitPlan.RowHeight)
        {
            kitPlan = kitPlan with { RowHeight = room, Reach = default };
        }

        ClearCells();
        _frame.Visibility = headline ? Visibility.Collapsed : Visibility.Visible;
        _headline.Visibility = headline ? Visibility.Visible : Visibility.Collapsed;
        if (headline)
        {
            var words = Strings.Current;
            var done = habits.Count - HabitSpec.Open(habits, _current);
            _headline.Show(
                HabitHeadline.Item(words, HabitTrackerModule.Glyph, HeadLayout.Title(_config.Head.Title, HabitTrackerStr.WidgetsA_Catalog_Habits_Label.Text()), HabitPeriods.CurrentNoun(period), done, habits.Count),
                new ItemDraw([], HabitHeadline.Shape) { Held = HabitHeadline.Widest(words, habits.Count) });
            _headline.Size(_card);
        }

        if (_habitList is null)
        {
            _list.Clear(kitPlan);
        }
        else
        {
            var locale = Strings.Current;
            var cadence = _config.Cadence;
            _list.Show([.. habits.Select(h => HabitSpec.Item(h, HabitRules.Log(h.Log), _current, cadence, plan, locale))], kitPlan, _area, DateTimeOffset.Now);
        }

        // After the list, whose items the cells' menus and keys act on.
        if (small)
        {
            DrawCells(habits);
        }

        if (habits.Count == 0)
        {
            var (problem, sentence) = HabitStates.Empty(_pool, _habitList, _config.ListId);
            _state.Show(sentence, offerAccounts: false, problem: problem);
        }
        else
        {
            _state.Hide();
        }
    }

    /// <summary>
    /// [S-1426] A habit's history at its row's end: the newest periods the card's width holds as dots, done the accent and
    /// an open period the track ([S-6717]), each its period in the cadence's words and its state.
    /// </summary>
    private KitTrail? Dots(KitItem item)
    {
        var count = _plan?.Dots ?? 0;
        return count > 0 && Habits.FirstOrDefault(h => h.Id == item.Id) is { } habit ? Dots(habit, count) : null;
    }

    private KitTrail? Dots(Habit habit, int count)
    {
        var cadence = _config.Cadence;
        var recent = HabitRules.Recent(HabitRules.Log(habit.Log), _current, cadence, TimeZoneInfo.Local, count);
        var history = new StackPanel { Orientation = Orientation.Horizontal, Spacing = HabitLayout.DotGap, VerticalAlignment = VerticalAlignment.Center };
        foreach (var dot in recent)
        {
            var mark = new Microsoft.UI.Xaml.Controls.Border
            {
                Width = HabitLayout.DotSize,
                Height = HabitLayout.DotSize,
                CornerRadius = Family.Round(HabitLayout.DotSize, HabitLayout.DotSize),
                VerticalAlignment = VerticalAlignment.Center,
                Background = Family.Brush(dot.Done ? ColourRole.Accent : ColourRole.Track),
            };

            var label = (dot.Done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", HabitPeriods.Describe(dot.Bucket, cadence)));
            ToolTipService.SetToolTip(mark, label);
            AutomationProperties.SetName(mark, label);
            history.Children.Add(mark);
        }

        return recent.Count == 0 ? null : new KitTrail(history, (recent.Count * HabitLayout.DotPitch) - HabitLayout.DotGap);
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
            var key = Bucket(DateTimeOffset.Now).Key;
            _pool!.Update(list.Id, habits => HabitLists.ToggleHabit(habits, habitId, key));
        }
    }

    /// <summary>[S-1425] [S-786] The order a drag (or Alt+Shift+Up / Down, [S-3802]) left the habits in.</summary>
    private void Reorder(IReadOnlyList<string> ids)
    {
        if (Writable && _habitList is { } list)
        {
            _pool!.Update(list.Id, habits => HabitLists.ReorderHabits(habits, ids));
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
    public bool HandleKey(WidgetKey key) => !_detached && !_frame.TakesNoKeys && (_cells.Visibility == Visibility.Visible ? CellKey(key) : _list.Visibility == Visibility.Visible && _list.HandleKey(key));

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
        ClearCells();
        _tick.Dispose();
        _frame.Detach();
        _list.Detach();
        _state.Detach();
        _ticker = null;
        _surface?.RequestTextInput(false);
    }
}
