using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.Bases;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitHistory;

namespace Themia.App.Widgets;

/// <summary>
/// [S-19221] [S-21940] How regular a habit list has been: its title bar with the share of the last thirty periods, and under it the weeks as
/// squares, one grid for the list or one per habit as the style says (<see cref="HabitHistoryCard"/>, arranged by <see cref="HabitHistoryLayout"/>).
/// <para>
/// The habits are the device-wide pool's (<see cref="IWidgetHost.Habits"/>), the habit tracker's too: this widget points at
/// a list and draws what the pool holds, its one write the current period's tick through the pool's write path.
/// </para>
/// </summary>
internal sealed partial class HabitHistoryView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetGroundAware, IWidgetContextActions
{
    private readonly IWidgetHost _host;
    private readonly HeadFrame _frame = new();
    private readonly HabitHistoryCard _card;
    private readonly TextRuler _ruler = new();

    /// <summary>[S-21940] The title bar's figure, whole or not there.</summary>
    private readonly TextBlock _figure = HabitWriting.Block(FamilyType.Caption);

    /// <summary>[S-19227] Why there is no grid: no pool, no list, no habit.</summary>
    private readonly KitStatePanel _state;

    /// <summary>Now.</summary>
    private Func<DateTimeOffset> _clock = static () => DateTimeOffset.Now;

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private IWidgetSurface? _surface;
    private Ticker? _ticker;
    private IHabitLists? _pool;
    private HabitHistoryConfig _config = new();
    private HabitList? _habitList;
    private WidgetArea _area;

    /// <summary>The period every square is drawn against, read from the clock once per render.</summary>
    private HabitBucket _current;

    private bool _resolving;
    private bool _detached;

    public HabitHistoryView(IWidgetHost host)
    {
        _host = host;
        _figure.VerticalAlignment = VerticalAlignment.Center;
        _card = new HabitHistoryCard { Band = () => _frame.Head.Visibility == Visibility.Visible ? _frame.Head.Height : 0 };
        _frame.Head.Searchable = false;
        _frame.Titled(static () => HabitHistoryStr.HabitHistory_Label.Text());
        _frame.Head.Trail = _figure;
        _frame.Add(_card);
        _state = new KitStatePanel(host) { Visibility = Visibility.Collapsed };
        _frame.Message(_state);
        _frame.Least(static () => HabitHistoryLayout.Need);
        _frame.BodySized = _ => _card.Refit();
        Children.Add(_frame);
    }

    /// <summary>[S-20164] The head's own: Rename, Roll up.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground)
    {
        _frame.Ground = ground;
        _card.Bare = ground == WidgetGround.Transparent;
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _pool = _host.Habits;
        _links.Join(_surface?.Links);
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
        _config = config as HabitHistoryConfig ?? new HabitHistoryConfig();
        ResolveList();
        _frame.Show(_config.Head);
        _frame.Size(_area);

        if (_tick.Set(_ticker, _config.TickInterval, OnTick))
        {
            return;
        }

        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        _frame.Size(area);
        _card.Refit();
        Say();
    }

    /// <summary>Another language, or another first day of the week.</summary>
    private void OnLanguage(Locale locale)
    {
        _frame.Relabel();
        Render();
    }

    /// <summary>Whether a habit can be ticked here: a list is chosen and the pool can be written.</summary>
    private bool Writable => _pool is { Writable: true } && _habitList is not null;

    private IReadOnlyList<Habit> Habits => _habitList?.Habits ?? [];

    /// <summary>
    /// [S-1420] Find the list this widget shows, as the tracker does: with none chosen the device's first list (one created
    /// only when there is none), remembered; a list that was deleted is not replaced, the widget says so.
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

    /// <summary>[S-1422] The only reason it wakes: the current period's cell moves on when the period does.</summary>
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

    /// <summary>Draw the history, the clock read once and the log read once.</summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        _current = Bucket(_clock());
        if (Habits.Count == 0)
        {
            // [S-19227] The habit widgets' one sentence in the message base, in place of the grid.
            _card.Facts = null;
            _card.Clear();
            HabitStates.Show(_state, _pool, _habitList, _config.ListId);
        }
        else
        {
            _state.Hide();
            var record = HabitRecord.Of(Habits, _current, _config.Cadence, TimeZoneInfo.Local);
            _card.Facts = new HabitHistoryFacts(record, _config.Cadence, _config.Style, FirstDay(RegionFormat.Current.WeekStart), MarkDay, ForgetDay, Writable ? Toggle : null);
        }

        Say();
    }

    /// <summary>[S-21941] The weekday on the first row: the region's.</summary>
    private static DayOfWeek FirstDay(WeekStartDay start) => start switch
    {
        WeekStartDay.Monday => DayOfWeek.Monday,
        WeekStartDay.Sunday => DayOfWeek.Sunday,
        WeekStartDay.Saturday => DayOfWeek.Saturday,
    };

    /// <summary>[S-21940] The title bar's figure: the longest way of saying it that stands whole beside the whole title; none beside that says nothing. Rolled up they are the bar's overview ([S-21940]).</summary>
    private void Say()
    {
        FactValue? said = null;
        IReadOnlyList<FactValue> rolled = [], held = [];
        if (_card.Facts is { } facts && _area.IsMeasured)
        {
            var room = _area.Width - (2 * FamilySpace.Inset) - _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong) - FamilySpace.ColumnGap;
            FactValue[] ways = [HabitHistoryWords.Compared(Strings.Current, facts.Record, facts.Cadence), HabitHistoryWords.Phrase(Strings.Current, facts.Record, facts.Cadence), FactValue.Plain(HabitHistoryWords.Percent(Strings.Current, facts.Record.Percent()))];
            var slack = HabitWriting.Slack(_ruler, HabitHistoryWords.Percent(Strings.Current, facts.Record.Percent()), HabitHistoryWords.Percent(Strings.Current, 100), FamilyType.Caption);
            rolled = ways;
            held = [HabitHistoryWords.Compared(Strings.Current, facts.Record, facts.Cadence, whole: true), HabitHistoryWords.Phrase(Strings.Current, facts.Record, facts.Cadence, whole: true), FactValue.Plain(HabitHistoryWords.Percent(Strings.Current, 100))];
            said = ways.FirstOrDefault(way => HabitWriting.Wide(_ruler, way, FamilyType.Caption) + slack <= room);
        }

        _frame.Head.Overview([.. rolled.Select(HabitFigure.Runs)], held: [.. held.Select(HabitFigure.Runs)]);
        _figure.Visibility = said is null ? Visibility.Collapsed : Visibility.Visible;
        if (said is not null)
        {
            HabitWriting.Write(_figure, said, FamilyType.Caption);
        }
    }

    /// <summary>[S-1421] Tick or un-tick the current period, the clock read once for the write.</summary>
    private void Toggle(string habitId)
    {
        if (Writable && _habitList is { } list)
        {
            var key = Bucket(_clock()).Key;
            _pool!.Update(list.Id, habits => HabitLists.ToggleHabit(habits, habitId, key));
        }
    }

    public void Detach()
    {
        if (_detached)
        {
            return;
        }

        _detached = true;
        _links.Leave();

        if (_pool is not null)
        {
            _pool.Changed -= OnPoolChanged;
        }

        Strings.Changed -= OnLanguage;
        _tick.Dispose();
        _card.Detach();
        _frame.Detach();
        _state.Detach();
        _ticker = null;
    }
}
