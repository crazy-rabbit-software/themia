using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.Core.Habits;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.HabitHistory;

namespace Themia.App.Widgets;

/// <summary>
/// [S-19221] [S-19222] [S-19223] A habit list's last weeks as a calendar grid: per habit (its name over its own grid, the
/// current period's cell ticking it as the tracker's box does; the config's rows of habits) or one grid for the whole list
/// shaded by how many were done, as the config says (<see cref="HabitHeatmap.Plan"/>). Every cell is a box of one fixed
/// size from the card's top edge, touching, the weeks from its left edge; a wider card holds more weeks, a taller one more
/// habits' grids, never larger cells. The cells are rebuilt only when the grid's shape changes; a tick or a rollover
/// recolours them.
/// <para>
/// The habits are the device-wide pool's (<see cref="IWidgetHost.Habits"/>), the habit tracker's too: this widget points at
/// a list and draws what the pool holds, its one write the current period's tick through the pool's write path.
/// </para>
/// </summary>
internal sealed partial class HabitHistoryView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20056] The squares stand edge to edge, the first week whole.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>How far in a habit's name stands over its squares.</summary>
    private double _nameInset = FamilySpace.Inset;

    /// <summary>[S-20056] A habit's name stands on a transparent card's edge.</summary>
    public void ApplyGround(WidgetGround ground)
    {
        var inset = ground == WidgetGround.Transparent ? 0 : FamilySpace.Inset;
        if (inset.Equals(_nameInset))
        {
            return;
        }

        _nameInset = inset;
        Render();
    }

    private readonly IWidgetHost _host;
    private readonly Canvas _heat = new() { Visibility = Visibility.Collapsed, Margin = ListEdge.Margin };
    private readonly List<Border> _heatCells = [];
    private readonly List<TextBlock> _heatNames = [];
    private (bool PerHabit, int Weeks, int Lines, double Box, int Grids) _heatShape;

    /// <summary>[S-20832] The headline of a card too small for a week of cells.</summary>
    private readonly ItemFace _headline;

    /// <summary>[S-19227] Why there is no grid: no pool, no list, no habit.</summary>
    private readonly MessageView _message = new();

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private IWidgetSurface? _surface;
    private Ticker? _ticker;
    private IHabitLists? _pool;
    private HabitHistoryConfig _config = new();
    private HabitList? _habitList;
    private WidgetArea _area;

    /// <summary>The period every cell is drawn against, read from the clock once per render.</summary>
    private HabitBucket _current;

    private bool _resolving;
    private bool _detached;

    public HabitHistoryView(IWidgetHost host)
    {
        _host = host;
        Children.Add(_heat);
        Children.Add(_message);
        _headline = new ItemFace(host) { Visibility = Visibility.Collapsed };
        _headline.List.Arrangement = Themia.Sdk.Items.ItemStyle.List;
        _headline.List.Alone = true;
        Children.Add(_headline);
    }

    /// <inheritdoc />
    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        _pool = _host.Habits;
        _links.Join(_surface?.Links);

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

        if (_tick.Set(_ticker, _config.TickInterval, OnTick))
        {
            return;
        }

        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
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

    /// <summary>Draw the grid, the clock read once for every cell.</summary>
    private void Render()
    {
        if (_detached)
        {
            return;
        }

        _current = Bucket(DateTimeOffset.Now);
        var count = Habits.Count;
        if (count == 0)
        {
            // [S-19227] The habit widgets' one sentence in the message base, in place of the grid.
            var (problem, sentence) = HabitStates.Empty(_pool, _habitList, _config.ListId);
            _message.Show(problem ? StatusKind.Problem : StatusKind.Empty, HabitHistoryModule.Glyph, sentence);
        }
        else
        {
            _message.Hide();
        }

        LayHeatmap(count);
    }

    /// <summary>Show the grid (or not) and draw it at the card's size.</summary>
    private void LayHeatmap(int count)
    {
        // [S-19223] The canvas stands on the card's top edge (ListEdge): its room is the card's whole box, clipped there.
        var width = Math.Max(0, _area.Width);
        var height = Math.Max(0, _area.Height + FamilySpace.Inset);
        var grid = ItemGrids.Of(this);
        var measured = count > 0 && _area.IsMeasured;
        var held = measured ? HabitHeatmap.Plan(width, height, _config.PerHabit, grid) : null;
        ShowHeadline(measured && held is null, count);
        var show = held is not null;
        _heat.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

        if (held is not { } plan)
        {
            if (_heatCells.Count > 0)
            {
                ClearHeatmap();
            }

            return;
        }

        _heat.Width = width;
        _heat.Height = height;
        _heat.Clip = new RectangleGeometry { Rect = new Windows.Foundation.Rect(0, 0, width, height) };

        var habits = Habits;
        var cadence = _config.Cadence;
        var firstDay = LocaleFormat.FirstDayOfWeek(Strings.Current);
        var zone = TimeZoneInfo.Local;

        // [S-20832] The bands' periods run on from one to the next: calendar weeks, or in a low card the last days.
        var periods = plan.Lines == HabitHeatmap.Rows
            ? HabitHeatmap.Cells(_current, cadence, zone, plan.Weeks * plan.Bands, firstDay)
            : HabitHeatmap.Last(_current, cadence, zone, plan.Weeks * plan.Bands);
        var each = plan.Weeks * plan.Lines;
        var logs = habits.Select(h => HabitRules.Log(h.Log)).ToList();

        // [S-19223] A grid per habit: every habit's whole block the card holds, touching.
        var grids = plan.PerHabit ? HabitHeatmap.Blocks(height, count, plan) : plan.Bands;
        var shape = (plan.PerHabit, plan.Weeks, plan.Lines, plan.Box, grids);
        if (shape != _heatShape)
        {
            BuildHeatCells(plan, grids);
            _heatShape = shape;
        }

        // [S-19222] [S-19223] [S-19224] The whole weeks from the card's left edge, touching (WR-3); the rows from the top edge down, each box on a whole pixel.
        var scale = grid.Raster;
        // One row in a card a little taller than it stands in the middle.
        var y = plan is { PerHabit: false, Lines: 1 } && height - plan.Box is > 0 and var over && over < plan.Box ? ItemSize.OnPixels(over / 2, scale) : 0;

        // [S-20838] The part of a box the width leaves stands half at either side.
        var x = Math.Max(0, (width - (plan.Weeks * plan.Box)) / 2);
        for (var g = 0; g < grids; g++)
        {
            if (plan.PerHabit)
            {
                var name = _heatNames[g];
                name.Text = habits[g].Name;
                name.Width = Math.Max(0, width - (2 * _nameInset));
                Canvas.SetLeft(name, _nameInset);
                Canvas.SetTop(name, ItemSize.OnPixels(y + ((plan.Name - FamilyType.Body.LineHeight) / 2), scale));
                ToolTipService.SetToolTip(name, habits[g].Name);
                y += plan.Name;
            }

            // The newest weeks first, the days of a low card in reading order.
            var band = plan.PerHabit ? 0 : plan.Lines == HabitHeatmap.Rows ? grids - 1 - g : g;
            for (var i = 0; i < each; i++)
            {
                var cell = _heatCells[(g * each) + i];
                // Each box from its edge on whole device pixels to the next one's, so boxes whose length is not whole pixels
                // (a cell of 10 DIP at 125 %) still touch.
                var (column, line) = (i / plan.Lines, i % plan.Lines);
                var left = ItemSize.OnPixels(x + (column * plan.Box), scale);
                var top = ItemSize.OnPixels(y + (line * plan.Box), scale);
                Canvas.SetLeft(cell, left);
                Canvas.SetTop(cell, top);
                cell.Width = ItemSize.OnPixels(x + ((column + 1) * plan.Box), scale) - left;
                cell.Height = ItemSize.OnPixels(y + ((line + 1) * plan.Box), scale) - top;

                cell.Visibility = Visibility.Visible;
                if (periods[(band * each) + i] is not { } period)
                {
                    // [S-19224] A period still to come: an empty track, saying nothing and ticking nothing.
                    Shade(cell, 0);
                    ToolTipService.SetToolTip(cell, null);
                    AutomationProperties.SetName(cell, string.Empty);
                    cell.Tag = null;
                    ForgetDay(cell);
                    continue;
                }

                MarkDay(cell, period, cadence.Period, plan.PerHabit); // [S-11924]
                var when = HabitPeriods.Describe(period, cadence);

                if (plan.PerHabit)
                {
                    var done = HabitRules.IsDone(logs[g], period);
                    Shade(cell, done ? 1 : 0);
                    var label = (done ? Str.WidgetsB_Habits_DotDone : Str.WidgetsB_Habits_DotNotDone).Format(("period", when));
                    ToolTipService.SetToolTip(cell, label);
                    AutomationProperties.SetName(cell, label);

                    // The current period's cell is the habit's box: a tap ticks it ([S-1421]).
                    cell.Tag = period.Key == _current.Key && Writable ? habits[g].Id : null;
                }
                else
                {
                    var done = logs.Count(log => HabitRules.IsDone(log, period));
                    Shade(cell, HabitHeatmap.Fill(done, count));
                    var label = HabitHistoryStr.HabitHistory_Cell.Format(("period", when), ("done", done), ("count", count));
                    ToolTipService.SetToolTip(cell, label);
                    AutomationProperties.SetName(cell, label);
                    cell.Tag = null;
                }
            }

            y += plan.GridHeight + plan.BandGap;
        }
    }

    /// <summary>[S-20832] How many of the list's habits are done in the current period, alone in the card.</summary>
    private void ShowHeadline(bool shown, int count)
    {
        _headline.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (!shown)
        {
            return;
        }

        var locale = Strings.Current;
        var done = Habits.Count(h => HabitRules.IsDone(HabitRules.Log(h.Log), _current));
        _headline.Show(
            HabitHeadline.Item(locale, HabitHistoryModule.Glyph, HabitHistoryStr.HabitHistory_Label.Text(), HabitPeriods.CurrentNoun(_config.Cadence.Period), done, count),
            new ItemDraw([], HabitHeadline.Shape) { Held = HabitHeadline.Widest(locale, count) });
        _headline.Size(_area);
    }

    /// <summary>
    /// [S-19221] A cell's mark is a column of the Chart block ([S-6717]): the track, filled from its foot in
    /// the accent to <paramref name="fill"/> (a habit's own cell is empty or full; a shared one is the
    /// share of the list done), never an opacity per share. [S-19223] The mark stands in its box's padding.
    /// </summary>
    private static void Shade(Border cell, double fill)
    {
        if (cell.Child is not Border { Child: Border level } mark)
        {
            return;
        }

        // A full mark is the accent's whole: its top corners round as the mark's are. A low level is
        // round at its own height, never more ([S-6704]: 4 or round).
        level.Height = mark.Height * fill;
        var radius = Math.Min(mark.CornerRadius.BottomLeft, level.Height / 2);
        level.CornerRadius = fill >= 1 ? new CornerRadius(radius) : new CornerRadius(0, 0, radius, radius);
        level.Visibility = fill > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BuildHeatCells(HabitHeatmapPlan plan, int grids)
    {
        ClearHeatmap();

        for (var g = 0; g < grids; g++)
        {
            if (plan.PerHabit)
            {
                var name = Family.Text(FamilyType.Body, ColourRole.TextPrimary);
                name.TextTrimming = TextTrimming.CharacterEllipsis;
                name.TextWrapping = TextWrapping.NoWrap;
                _heatNames.Add(name);
                _heat.Children.Add(name);
            }

            for (var i = 0; i < plan.Weeks * plan.Lines; i++)
            {
                var radius = HabitHeatmap.Radius(plan.Cell);

                // [S-19223] The box is the item (the pointer's, touching the next); the mark stands in its padding.
                var cell = new Border
                {
                    Width = plan.Box,
                    Height = plan.Box,
                    Padding = new Thickness(plan.Pad),
                    Background = Family.Brush(ColourRole.Clear),
                    Child = new Border
                    {
                        Width = plan.Cell,
                        Height = plan.Cell,
                        CornerRadius = new CornerRadius(radius),
                        Background = Family.Brush(ColourRole.Track),

                        // The level fills from the foot, its lower corners the mark's.
                        Child = new Border
                        {
                            VerticalAlignment = VerticalAlignment.Bottom,
                            Background = Family.Brush(ColourRole.Accent),
                            CornerRadius = new CornerRadius(0, 0, radius, radius),
                        },
                    },
                };

                ItemMark.Mark(cell);
                cell.Tapped += OnHeatCellTapped;
                _heatCells.Add(cell);
                _heat.Children.Add(cell);
            }
        }
    }

    private void ClearHeatmap()
    {
        foreach (var cell in _heatCells)
        {
            cell.Tapped -= OnHeatCellTapped;
            ForgetDay(cell);
        }

        _heatCells.Clear();
        _heatNames.Clear();
        _heat.Children.Clear();
        _heatShape = default;
    }

    /// <summary>[S-19221] A tap on a habit's current-period cell ticks it, as its box in the tracker would; every other cell only says what it was.</summary>
    private void OnHeatCellTapped(object sender, TappedRoutedEventArgs args)
    {
        if (sender is Border { Tag: string habitId })
        {
            args.Handled = true;
            Toggle(habitId);
        }
    }

    /// <summary>[S-1421] Tick or un-tick the current period, the clock read once for the write.</summary>
    private void Toggle(string habitId)
    {
        if (Writable && _habitList is { } list)
        {
            var key = Bucket(DateTimeOffset.Now).Key;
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

        _tick.Dispose();
        ClearHeatmap();
        _ticker = null;
    }
}
