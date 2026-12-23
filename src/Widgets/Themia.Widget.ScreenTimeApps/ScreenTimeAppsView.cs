using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3350] The apps of the day (or the week, or the month), busiest first, as row items on the item base
/// (<see cref="ItemList"/>, WR-25, WR-30; <see cref="ScreenTimeAppItems"/> maps them) under the day's line ([S-454]). An item is
/// hovered or selected for every screen-time widget on the view: Screen time's reading and its graph follow the same app ([S-3353]), and
/// a click picks it. Nothing recorded, or nothing in the period, is the message base ([S-18670]).
/// <para>
/// The history is the app's one tracker ([S-458]); the widget has no timer of its own.
/// </para>
/// </summary>
internal sealed partial class ScreenTimeAppsView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetSizeAware, IWidgetGroundAware
{
    private readonly IWidgetHost _host;
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day line, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;
    private readonly ItemList _list;

    /// <summary>[S-20414] The head and, beside it, the day's line over the items; a list of a few apps searches nothing.</summary>
    private readonly HeadFrame _frame = new();

    /// <summary>The body: laid as in a card of its own, its content the inset under its top edge, which the list takes back.</summary>
    private readonly Grid _content = new() { Margin = new Thickness(0, FamilySpace.Inset, 0, 0) };

    /// <summary>Each item the list drew and its app, for the links' one look; and the items already hooked for the pointer.</summary>
    private readonly Dictionary<FrameworkElement, string> _rows = [];
    private readonly ConditionalWeakTable<FrameworkElement, object> _hooked = [];

    private IWidgetSurface? _surface;
    private ScreenTimeAppsConfig _config = new();
    private ScreenTimeData? _data;
    private IReadOnlyList<ScreenTimeSegment> _segments = [];
    private WidgetArea _area;

    public ScreenTimeAppsView(IWidgetHost host)
    {
        _host = host;
        _wiring = new ScreenTimeWiring(host, Render, ApplyFocus, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);
        _list = new ItemList(host)
        {
            Arrangement = ItemStyle.List,
            Opened = item => Select(item.Id),
            Menu = item => ScreenTimeAppItems.Menu(item, _host.IsPreview, () => _feed.Source),
            Lead = (lead, side) => lead.Key is { Length: > 0 } path ? AppIcon(lead, path, side) : null,
            Decorate = Hook,
            Redrawing = _rows.Clear,
            CursorMoved = item => Hover(item?.Id),
        };

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);

        // The space under the items takes taps, so a click there lets the selection go ([S-3302]).
        _content.Background = Family.Brush(ColourRole.Clear);
        _content.Tapped += (_, e) =>
        {
            if (ReferenceEquals(e.OriginalSource, _content) && _links.ClearSelection())
            {
                ApplyFocus();
            }
        };

        // [S-454] [S-12481] The day and its arrows, the content's first line; the items under it.
        _content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _nav.Line.Margin = Family.SideInset;
        SetRow(_list, 1);
        _content.Children.Add(_nav.Line);
        _content.Children.Add(_list);
        _frame.Head.Searchable = false;
        _frame.Titled(static () => ScreenTimeAppsStr.ScreenTimeApps_Label.Text());
        _frame.Add(_content);
        _frame.Lists(_list);
        _frame.BodySized = Sized;

        // [S-20793] The app the most time went to, as the overview's first icon.
        _frame.Headline = () => _list.Items.Count > 0 ? HeadlineItem.Of(_list.Items[0]) : null;
        _frame.HeadlineLead = (lead, side) => _list.Lead?.Invoke(lead, side);
        Children.Add(_frame);
    }

    /// <summary>[S-20167] Transparent, the head has no hairline; the items stay as they are.</summary>
    public void ApplyGround(WidgetGround ground) => _frame.Ground = ground;

    /// <summary>[S-454] The head's own, and back to today while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _nav.ContextActions];

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as ScreenTimeAppsConfig ?? new ScreenTimeAppsConfig();
        _frame.Attach(_surface);
        _frame.Show(_config.Head);
        _wiring.Attach(_surface);
        Render();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ScreenTimeAppsConfig ?? new ScreenTimeAppsConfig();
        _frame.Show(_config.Head);
        Render();
    }

    public void ApplySize(WidgetArea area)
    {
        Sized(_frame.Size(area));
    }

    /// <summary>The slot beside the head.</summary>
    private void Sized(WidgetArea body)
    {
        var rows = Held();
        _area = body;
        Size();
        if (Held() != rows)
        {
            Render();
        }
    }

    public void Detach()
    {
        _frame.Detach();
        _wiring.Detach();
        _rows.Clear();
    }

    /// <summary>[S-12815] Under the day line the items start under it and have the room under it; with none, on the card's top edge.</summary>
    private void Size()
    {
        var over = Over();
        _nav.Line.Opacity = over > 0 ? 1 : 0;
        _nav.Line.IsHitTestVisible = over > 0;
        _list.Margin = ListEdge.Margin with { Top = ListEdge.Margin.Top - (over > 0 || !_area.IsMeasured ? 0 : _nav.Line.ActualHeight) };
        _list.Size(_area.IsMeasured ? _area with { Height = Math.Max(0, _area.Height - over) } : _area);
    }

    /// <summary>The day line's band in whole cells of the card's grid; 0 with none, and [S-20798] where no app stands whole under it or its words have no room.</summary>
    private double Over()
    {
        var line = ScreenTimeAppsModule.DayLine(_config.Period) is > 0 and var band ? _area.Grid().Whole(band) : 0;
        return _area.IsMeasured && (_area.Height + FamilySpace.Inset < line + _list.Room.Height || _area.Width < _list.Room.Width) ? 0 : line;
    }

    /// <summary>
    /// [S-11510] The items the card holds whole: the room under the day's line down to the card's foot (the area stands one inset
    /// under the card's top, which the list's items take too); a new card's before it is measured.
    /// </summary>
    private int Held() => ScreenTimeAppItems.Held(_area.IsMeasured ? _area.Height + FamilySpace.Inset - Over() : double.NaN, _config, _area.Grid());

    /// <summary>
    /// [S-3351] [S-11510] The items the card holds; when apps are left over the last is "Other", so the items add up to the
    /// total. Nothing recorded, or no activity in the period, is the message base.
    /// </summary>
    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        // The words changed too, perhaps: the wiring draws again for them.
        _frame.Retitle();
        _nav.Update(_config.Period);
        Size();
        if (_feed.Source is null)
        {
            (_data, _segments) = (null, []);
            ShowOverview([]);
            _list.ShowState(new ItemListState(StatusKind.Empty, Glyphs.Hours, Str.WidgetsC_ScreenTime_NotRecording.Text()));
            return;
        }

        var data = ScreenTimeData.Build(_feed.Source, _config.Period, _nav.Pinned);
        _data = data;
        ShowOverview(ScreenTimeAppItems.Overview(data.Apps));
        if (data.Total <= 0)
        {
            _segments = [];
            _list.ShowState(new ItemListState(StatusKind.Empty, Glyphs.Hours, (data.Window ? Str.WidgetsC_ScreenTime_NoActivityPeriod : Str.Screentime_NoActivity).Text()));
            return;
        }

        var held = Held();
        _segments = ScreenTimeRules.Segments(data.Apps, data.Total, ScreenTimeRules.ListNamed(held, data.Apps.Count), Str.Screentime_Other.Text());
        var items = _segments.Take(held).Select(s => ScreenTimeAppItems.Item(s, data, _config)).ToList();
        _list.Show(items, new ItemDraw([], ScreenTimeAppItems.Shape(_config)));
        _frame.HeadlineChanged();
        ApplyFocus();
    }

    /// <summary>[S-20414] Rolled up, the head shows the icons of the apps the most time went to.</summary>
    private void ShowOverview(IReadOnlyList<ScreenTimeApp> apps)
        => _frame.Head.Overview([.. apps.Select(a => a.Path ?? a.App)], (i, side) => apps[i].Path is { Length: > 0 } path
            ? AppIcon(new ItemLead(Glyphs.Program, Key: path), path, side)
            : Family.Glyph(Glyphs.Program, side, ColourRole.TextSecondary));

    /// <summary>[S-2272] The app's icon at the lead's side over its glyph, the glyph standing until the icon is extracted.</summary>
    private static Grid AppIcon(ItemLead lead, string path, double side)
    {
        var fallback = Family.Glyph(lead.Glyph, Math.Min(side, FamilyShape.IconLarge), lead.Role);
        var holder = new Grid { Width = side, Height = side };
        var icon = new AppIconLead(fallback, () => holder, () => (int)Math.Ceiling(side * Math.Max(1, holder.XamlRoot?.RasterizationScale ?? 2)));
        icon.Image.Width = side;
        icon.Image.Height = side;
        holder.Children.Add(fallback);
        holder.Children.Add(icon.Image);
        holder.ActualThemeChanged += (_, _) => icon.ThemeChanged();
        icon.Show(path);
        return holder;
    }

    /// <summary>[S-3353] An item the list drew: its app, lit by the links, the pointer on it the view's hover.</summary>
    private void Hook(Item item, FrameworkElement row)
    {
        _rows[row] = item.Id;
        if (!_hooked.TryGetValue(row, out _))
        {
            _hooked.Add(row, row);
            row.PointerEntered += (_, _) => Hover(_rows.GetValueOrDefault(row), pointer: true);
            row.PointerExited += (_, _) => Hover(null, pointer: true);
            row.PointerCanceled += (_, _) => Hover(null, pointer: true);
        }

        ApplyFocus();
    }

    private void Hover(string? key, bool pointer = false)
    {
        if (pointer ? _links.PointerHover(key) : _links.Hover(key))
        {
            ApplyFocus();
        }
    }

    private void Select(string key)
    {
        _links.Toggle(key);
        ApplyFocus();
    }

    /// <summary>[S-3353] [S-11901] Light the item pointed at and the item picked (the links' one look).</summary>
    private void ApplyFocus()
    {
        if (_wiring.Detached || _data is not { } data)
        {
            return;
        }

        var pointed = ScreenTimeRules.FocusPart(_links.Pointed, _segments, data.Apps);
        var picked = ScreenTimeRules.FocusPart(_links.Picked, _segments, data.Apps);
        foreach (var (row, key) in _rows)
        {
            LinkLook.Row(row, LinkEmphasis.Light(key, pointed, picked));
        }
    }

    // ---- keys ([S-3307], [S-1989]) -------------------------------------------------------------

    /// <summary>[S-1989] The list, or the days to step, take the keyboard on a click.</summary>
    public bool WantsKeys => !_wiring.Detached && (_list.WantsKeys || ScreenTimeRules.ClampPeriod(_config.Period) == ScreenTimePeriod.Day);

    /// <summary>
    /// [S-3307] [S-1989] The list's keys move the cursor down the items, which lights the app in every screen-time widget on
    /// the view; Enter picks it; Left/Right step the day (a day period); Escape lets the cursor go.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_wiring.Detached || _frame.TakesNoKeys)
        {
            return false;
        }

        if (key is WidgetKey.Left or WidgetKey.Right)
        {
            return ScreenTimeRules.ClampPeriod(_config.Period) == ScreenTimePeriod.Day && _nav.StepKey(key == WidgetKey.Right);
        }

        return _list.HandleKey(key);
    }
}
