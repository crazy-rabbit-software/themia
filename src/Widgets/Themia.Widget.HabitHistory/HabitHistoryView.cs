using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.Bases;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Readings;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitHistory;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21170] How regular a habit list has been, on the system widgets' card (<see cref="MeterFrame"/>): the share of the last thirty
/// periods in its title bar, and one graph of the periods in the style (<see cref="HabitHistoryFacts"/>).
/// <para>
/// The habits are the device-wide pool's (<see cref="IWidgetHost.Habits"/>), the habit tracker's too: this widget points at
/// a list and draws what the pool holds, its one write the current period's tick through the pool's write path.
/// </para>
/// <para>
/// [S-19225] [S-11924] A square, a dot or a column is its day (<see cref="HabitPeriods.Day"/>, under a daily cadence): the pointer on one publishes
/// it (<see cref="LinkTopics.HoveredDate"/>), and while a day is pointed at, here or in another widget, the others step back.
/// </para>
/// </summary>
internal sealed partial class HabitHistoryView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetGroundAware, IWidgetContextActions, IWidgetInset
{
    private readonly IWidgetHost _host;
    private readonly MeterFrame _frame;
    private readonly TextRuler _ruler = new();
    private readonly WidgetLinks _links = new();

    /// <summary>Each thing of the graph that can be pointed at, and what it is.</summary>
    private readonly Dictionary<FrameworkElement, string> _targets = [];
    private readonly ConditionalWeakTable<FrameworkElement, object> _hooked = [];

    /// <summary>[S-11902] The marks by their day: a graph, whose others step back beside its own pointer's too.</summary>
    private readonly LinkLights _lights;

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

    /// <summary>The period every square is drawn against, read from the clock once per render.</summary>
    private HabitBucket _current;

    private bool _resolving;
    private bool _detached;

    public HabitHistoryView(IWidgetHost host)
    {
        _host = host;
        _frame = new MeterFrame(host, static () => HabitHistoryFacts.Titles);
        _frame.Picture.Marked = Mark;
        _frame.Picture.Unmarked = element => _targets.Remove(element);
        _state = new KitStatePanel(host) { Visibility = Visibility.Collapsed };
        _frame.Message(_state);
        _lights = new LinkLights(_links, graph: true, LinkTopics.HoveredDate);
        _frame.Picture.Linked = Link;
        _frame.Picture.Unlinked = _lights.Remove;
        Children.Add(_frame);
    }

    /// <summary>[S-20164] The head's own: Rename, Roll up.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => _frame.Actions;

    /// <inheritdoc />
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-20056] The body keeps the card's box and stands in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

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
        _frame.Use(_config.Head, MeterStyle.Bars);

        if (_tick.Set(_ticker, _config.TickInterval, OnTick))
        {
            return;
        }

        Render();
    }

    public void ApplySize(WidgetArea area) => _frame.Size(area);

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
            // [S-19227] The habit widgets' one sentence in the message base, in place of the graph.
            _record = null;
            HabitStates.Show(_state, _pool, _habitList, _config.ListId);
            _frame.Say(true);
            return;
        }

        _state.Hide();
        _frame.Say(false);
        _record = HabitRecord.Of(Habits, _current, _config.Cadence, TimeZoneInfo.Local);
        Draw();
    }

    private HabitRecord? _record;

    private void Draw()
    {
        if (_record is { } record)
        {
            _frame.Show(new HabitHistoryFacts(record, _config.Cadence, FirstDay(RegionFormat.Current.WeekStart), Writable)
                .Card(_config.Style, (text, step) => _ruler.Wide(text, MeterSteps.Of(step))));
        }
    }

    /// <summary>[S-21171] The weekday on the first row: the region's.</summary>
    private static DayOfWeek FirstDay(WeekStartDay start) => start switch
    {
        WeekStartDay.Monday => DayOfWeek.Monday,
        WeekStartDay.Sunday => DayOfWeek.Sunday,
        WeekStartDay.Saturday => DayOfWeek.Saturday,
    };

    private void Mark(FrameworkElement element, string key)
    {
        _targets[element] = key;
        if (_hooked.TryGetValue(element, out _))
        {
            return;
        }

        _hooked.Add(element, element);
        Taps.Each(element, () =>
        {
            if (HabitHistoryFacts.TickOf(_targets.GetValueOrDefault(element)) is not { } habit)
            {
                return false;
            }

            Toggle(habit);
            return true;
        });
    }

    /// <summary>[S-11924] A mark of a day: its target points at the day, what is drawn stands and steps back as the day.</summary>
    private void Link(FrameworkElement element, MeterMark mark)
    {
        LinkTie?[] day = [LinkTie.It(LinkTopics.HoveredDate, HabitHistoryFacts.DayOf(mark.Of) is { } date ? new DateLink(date) : null)];
        if (mark is MeterTarget)
        {
            _lights.Mark(element, day);
        }
        else
        {
            _lights.Echo(element, day);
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
        _lights.Clear();
        _links.Leave();

        if (_pool is not null)
        {
            _pool.Changed -= OnPoolChanged;
        }

        Strings.Changed -= OnLanguage;
        _tick.Dispose();
        _frame.Detach();
        _state.Detach();
        _ticker = null;
    }
}
