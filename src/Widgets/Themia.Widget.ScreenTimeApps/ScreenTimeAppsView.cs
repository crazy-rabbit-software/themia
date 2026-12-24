using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3350] The apps of the day (or the week, or the month), busiest first: the words are <see cref="ScreenTimeAppsShown"/>'s, what
/// stands where <see cref="ScreenTimeAppsArrangement"/>'s, the apps the shared list's items (<see cref="ScreenTimeAppsItems"/>) under its title bar. An item is hovered or selected for
/// every screen-time widget on the view: Screen time follows the same app ([S-3353]), and a click picks it.
/// <para>
/// The history is the app's one tracker ([S-458]); the widget has no timer of its own.
/// </para>
/// </summary>
internal sealed partial class ScreenTimeAppsView : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetSizeAware, IWidgetGrounds, IWidgetInset
{
    private readonly ScreenTimeLinks _links;
    private readonly ScreenTimeDayNav _nav;

    /// <summary>[S-450] [S-3310] The tracker, the day, the app links and the dates: joined and left as one.</summary>
    private readonly ScreenTimeWiring _wiring;

    /// <summary>[S-450] The tracker, followed as every screen-time widget follows it.</summary>
    private readonly ScreenTimeFeed _feed;

    private readonly HeadFrame _frame = new();
    private readonly ScreenTimeBarTrail _trail;
    private readonly FaceRuler _ruler = new();
    private readonly ScreenTimeFaceView _still = new();
    private readonly ItemList _list;

    /// <summary>The apps of a card too small for the list.</summary>
    private readonly Canvas _small = new();
    private IReadOnlyList<ScreenTimeAppsRow> _drawn = [];
    private readonly Grid _content = new();

    /// <summary>Each item drawn and its app, for the links' one look; and the ones already hooked for the pointer.</summary>
    private readonly Dictionary<FrameworkElement, string> _rows = [];
    private readonly ConditionalWeakTable<FrameworkElement, object> _hooked = [];

    private IWidgetSurface? _surface;
    private ScreenTimeAppsConfig _config = new();
    private ScreenTimeAppsShown _shown = ScreenTimeAppsShown.Off(ScreenTimePeriod.Week);
    private ScreenTimeAppsFace _face = ScreenTimeAppsFace.Empty;
    private WidgetArea _card;
    private WidgetArea _body;
    private WidgetGround _ground;
    private IReadOnlyList<DipRect> _grounds = [];

    public ScreenTimeAppsView(IWidgetHost host)
    {
        // The app picked elsewhere has its days under the list, so its links draw it all again.
        _wiring = new ScreenTimeWiring(host, Render, Render, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);

        _list = new ItemList(host)
        {
            Opened = item => Pick(item.Id),
            Menu = item => ScreenTimeLook.Menu(item.Id, () => _feed.Source),
            Lead = (lead, side) => lead.Key is { Length: > 0 } path ? ScreenTimeFaceView.Icon(path, side) : null,
            PartTitle = Themia.Sdk.Items.ItemParts.Name,
            Titles = true,
            Decorate = (item, row) => Hook(item.Id, row),
            Redrawing = _rows.Clear,
            CursorMoved = item => Point(item?.Id, pointer: false),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        _list.GroundsChanged += Ground;

        // The space beside the items takes taps, so a click there lets the selection go ([S-3302]).
        _content.Background = Family.Brush(ColourRole.Clear);
        _content.Tapped += (_, _) =>
        {
            if (_links.ClearSelection())
            {
                Render();
            }
        };
        _content.Children.Add(_still);
        _content.Children.Add(_small);
        _content.Children.Add(_list);

        _trail = new ScreenTimeBarTrail(_nav);
        _frame.Head.Searchable = false;
        _frame.Head.Trail = _trail.Parts;
        _frame.Titled(static () => ScreenTimeAppsStr.ScreenTimeApps_Label.Text());
        _frame.Least(static () => ScreenTimeAppsArrangement.Least, host);
        _frame.Add(_content);
        _frame.BodySized = Lay;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        Children.Add(_frame);
    }

    /// <summary>[S-454] The head's own, and back to today while a past day is pinned.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. _frame.Actions, .. _nav.ContextActions];

    /// <summary>[S-21168] Transparent, each item keeps its inset inside its own card.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-21168] Transparent, the items' cards.</summary>
    public IReadOnlyList<DipRect>? Grounds => _frame.Grounds(_ground == WidgetGround.Transparent ? _grounds : null);

    public event Action? GroundsChanged;

    public void ApplyGround(WidgetGround ground)
    {
        _ground = ground;
        _frame.Ground = ground;
        _frame.Apart = ground == WidgetGround.Transparent;
        Lay(_body);
        GroundsChanged?.Invoke();
    }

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
        _card = area;
        Lay(_frame.Size(area));
    }

    public void Detach()
    {
        _frame.Detach();
        _wiring.Detach();
        _rows.Clear();
        _drawn = [];
    }

    /// <summary>[S-3351] Every app of the period, as many as the card shows; why there are none where there are none.</summary>
    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        // The words changed too, perhaps: the wiring draws again for them.
        _frame.Retitle();
        _trail.Retext();
        _shown = _feed.Source is { } source
            ? ScreenTimeAppsShown.Of(source, _config.Period, _nav.Pinned, _links.Picked)
            : ScreenTimeAppsShown.Off(_config.Period);
        ShowOverview([.. _shown.Apps.Take(ScreenTimeAppsConfig.OverviewItems)]);
        Lay(_body);
    }

    /// <summary>[S-20414] Rolled up, the head shows the icons of the apps the most time went to.</summary>
    private void ShowOverview(IReadOnlyList<ScreenTimeAppShown> apps)
        => _frame.Head.Overview([.. apps.Select(a => a.Path ?? a.Key)], (i, side) => ScreenTimeFaceView.Icon(apps[i].Path, side));

    /// <summary>The list in the slot beside the title bar.</summary>
    private void Lay(WidgetArea body)
    {
        _body = body;
        if (!body.IsMeasured)
        {
            return;
        }

        var (words, steps) = ScreenTimeAppsArrangement.Bar(_shown, _card.Width, _ruler.Wide(_frame.Head.Title, FamilyType.BodyStrong), _ruler.Wide);
        _trail.Show(words, false, null, null, steps);

        // The slot begins one inset under the card's top edge, which the frame takes back.
        _face = ScreenTimeAppsArrangement.Arrange(
            _shown, body.Width, body.Height + FamilySpace.Inset, body.Height < _card.Height, _ground == WidgetGround.Transparent, _config.Density, _card.Grid(), _ruler.Wide);
        _still.Show(_face.Still);
        Small(_face.Rows);

        _list.Visibility = _face.List is null ? Visibility.Collapsed : Visibility.Visible;
        if (_face.List is { } list)
        {
            _list.Margin = new Thickness(list.Box.X, list.Box.Y, 0, 0);
            (_list.Width, _list.Height) = (list.Box.Width, list.Box.Height);
            _list.Ground = _face.Cards.Any(c => c.Y <= list.Box.Y) ? WidgetGround.Card : _ground;
            _list.Arrangement = list.Style;
            _list.Fields = ScreenTimeAppsItems.Fields(_shown);
            _list.Size(_card with { Width = list.Box.Width, Height = Math.Max(0, list.Box.Height - FamilySpace.Inset) });
            _list.Show(ScreenTimeAppsItems.Of(_shown, list), new ItemDraw([], ScreenTimeAppsItems.Shape(list.Style)), ScreenTimeAppsItems.Parts);
        }

        Light();
        Ground();
    }

    /// <summary>[S-21168] Transparent, the items' cards and those beside them.</summary>
    private void Ground()
    {
        IReadOnlyList<DipRect> grounds = [.. _face.Cards, .. _face.List is null ? [] : _list.ViewGrounds ?? []];
        if (_ground == WidgetGround.Transparent && !grounds.SequenceEqual(_grounds))
        {
            _grounds = grounds;
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>The apps of a small card, left as they are where nothing in them changed: the pointer stays on them.</summary>
    private void Small(IReadOnlyList<ScreenTimeAppsRow> rows)
    {
        if (rows.Count == 0 && _drawn.Count == 0)
        {
            return;
        }

        if (rows.Count == _drawn.Count && rows.Zip(_drawn).All(p => p.First.Key == p.Second.Key && p.First.Box == p.Second.Box && p.First.Face.Same(p.Second.Face)))
        {
            return;
        }

        foreach (var row in _small.Children.OfType<FrameworkElement>())
        {
            PointerPreview.Forget(row);
            _rows.Remove(row);
        }

        _drawn = rows;
        _small.Children.Clear();
        foreach (var (key, box, face) in rows)
        {
            Small(key, box, face);
        }
    }

    /// <summary>[S-21166] An app of a card too small for the list, pointed at and picked as an item is.</summary>
    private void Small(string key, DipRect box, ScreenTimeFace face)
    {
        var row = new ScreenTimeItemRow(key) { Width = box.Width, Height = box.Height };
        row.Show(face, follows: false, 0);
        Canvas.SetLeft(row, box.X);
        Canvas.SetTop(row, box.Y);
        row.Tapped += (_, args) =>
        {
            args.Handled = true;
            Pick(key);
        };
        row.RightTapped += (_, args) => ItemMenu.Show(row, args, ScreenTimeLook.Menu(key, () => _feed.Source));
        PointerPreview.Register(row, _ => LinkLook.Row(row, LinkLight.Pointed));
        _small.Children.Add(row);
        Hook(key, row);
    }

    /// <summary>[S-3353] An item drawn: its app, lit by the links, the pointer on it the view's hover.</summary>
    private void Hook(string key, FrameworkElement row)
    {
        _rows[row] = key;
        if (!_hooked.TryGetValue(row, out _))
        {
            _hooked.Add(row, row);
            row.PointerEntered += (_, _) => Point(_rows.GetValueOrDefault(row), pointer: true);
            row.PointerExited += (_, _) => Point(null, pointer: true);
            row.PointerCanceled += (_, _) => Point(null, pointer: true);
        }

        Light(row, key);
    }

    private void Point(string? key, bool pointer)
    {
        if (pointer ? _links.PointerHover(key) : _links.Hover(key))
        {
            Light();
        }
    }

    /// <summary>A click or Enter picks the app, whose days then stand under the list; again lets it go.</summary>
    private void Pick(string key)
    {
        _links.Toggle(key);
        Render();
    }

    /// <summary>[S-3353] [S-11901] Light the item pointed at and the item picked (the links' one look).</summary>
    private void Light()
    {
        foreach (var (row, key) in _rows)
        {
            Light(row, key);
        }
    }

    private void Light(FrameworkElement row, string key) => LinkLook.Row(row, LinkEmphasis.Light(key, _links.Pointed, _links.Picked));

    // ---- keys ([S-3307], [S-1989]) -------------------------------------------------------------

    private bool Steps => ScreenTimeRules.ClampPeriod(_config.Period) == ScreenTimePeriod.Day;

    /// <summary>[S-1989] The list, or the days to step, take the keyboard on a click.</summary>
    public bool WantsKeys => !_wiring.Detached && (_shown.Apps.Count > 0 || Steps);

    /// <summary>
    /// [S-3307] [S-1989] The keys move the cursor down the items, which lights the app in every screen-time widget on the view and
    /// brings its item into the card; Enter picks it; Left/Right step the day (a day period); Escape lets the cursor go.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_wiring.Detached || _frame.TakesNoKeys)
        {
            return false;
        }

        if (key is WidgetKey.Left or WidgetKey.Right)
        {
            return Steps && _nav.StepKey(key == WidgetKey.Right);
        }

        if (_face.List is not null)
        {
            return _list.HandleKey(key);
        }

        if (!_links.HandleKey(key, [.. _face.Rows.Select(r => r.Key)], app => _rows.FirstOrDefault(r => r.Value == app).Key, _feed.Source))
        {
            return false;
        }

        Render();
        return true;
    }
}
