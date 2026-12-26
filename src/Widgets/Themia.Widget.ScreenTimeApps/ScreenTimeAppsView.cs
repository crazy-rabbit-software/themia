using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Cards;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Sdk.WinUI.Readings;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3350] [S-22660] The apps of the day (or the week, or the month), busiest first: as a graph on the system widgets' card
/// (<see cref="MeterFrame"/>, drawn by <see cref="ScreenTimeAppsFacts"/>), or, in the list style, as the shared list under its title bar. An app
/// is hovered or picked for every screen-time widget on the view: Screen time follows the same one ([S-3353]).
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

    /// <summary>The graph styles' card, and the list style's.</summary>
    private readonly MeterFrame _graph;
    private readonly HeadFrame _frame = new();
    private readonly ItemList _list;
    private readonly TextRuler _ruler = new();

    /// <summary>[S-22691] The apps' colours, from their icons.</summary>
    private readonly ScreenTimeColours _colours;

    /// <summary>Each app drawn and its key, for the links' one look; and the ones already hooked for the pointer.</summary>
    private readonly Dictionary<FrameworkElement, string> _drawn = [];
    private readonly ConditionalWeakTable<FrameworkElement, object> _hooked = [];

    /// <summary>[S-24531] The list's rows by their app, on the links by themselves; the graph draws its strengths itself.</summary>
    private readonly WidgetLinks _apps = new();
    private readonly LinkLights _rows;

    private static LinkTie? App(string? key) => LinkTie.It(LinkTopics.HoveredApp, key is null ? null : new AppLink(key));

    private IWidgetSurface? _surface;
    private ScreenTimeAppsConfig _config = new();
    private ScreenTimeAppsFacts _facts = new([], 0, ["--"], "--");
    private WidgetArea _area;
    private WidgetGround _ground;

    public ScreenTimeAppsView(IWidgetHost host)
    {
        // The apps that are not the one pointed at step back in the graph, so the links draw it again.
        _wiring = new ScreenTimeWiring(host, Render, Light, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        _rows = new LinkLights(_apps, LinkTopics.HoveredApp, LinkTopics.SelectedApp);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);

        _colours = new ScreenTimeColours(this, Render);
        _graph = new MeterFrame(host, static () => ScreenTimeAppsFacts.Titles);
        _graph.Picture.Icons = ScreenTimeLook.Icon;
        _graph.Picture.Marked = (element, key) => Hook(key, element);
        _graph.Picture.Unmarked = element => _drawn.Remove(element);

        _list = new ItemList(host)
        {
            Arrangement = ItemDensities.Style(ItemDensity.Compact),
            Opened = item => Pick(item.Id),
            Menu = item => ScreenTimeLook.Menu(item.Id, () => _feed.Source),
            Lead = (lead, side) => lead.Key is { Length: > 0 } path ? ScreenTimeLook.Icon(path, side) : null,
            PartTitle = Themia.Sdk.Items.ItemParts.Name,
            Decorate = (item, row) => _rows!.Row(row, [App(item.Id)]),
            Redrawing = () => _rows!.Clear(),
            CursorMoved = item => _rows!.Point(App(item?.Id)),
        };
        _frame.Head.Searchable = false;
        _frame.Titled(() => ScreenTimeAppsFacts.Titles[_area.Width is > 0 and < ShortUnder ? 1 : 0]);

        // A card too small for one app of the list says the whole time.
        _frame.Headline = () => _facts.Reasons.Count > 0 ? null
            : new Item("total", ScreenTimeAppsFacts.Titles[1], new ItemLead(Glyphs.Apps), End: ItemEnd.Length(Strings.Current, TimeSpan.FromSeconds(_facts.Total)));
        _frame.Over(_list);
        _frame.BodySized = _list.Size;
        _frame.GroundsChanged += () => GroundsChanged?.Invoke();
        _list.GroundsChanged += () => GroundsChanged?.Invoke();

        // The space beside the apps takes taps, so a click there lets the selection go ([S-3302]).
        Background = Family.Brush(ColourRole.Clear);
        Tapped += (_, _) =>
        {
            if (_links.ClearSelection())
            {
                Light();
            }
        };
        Children.Add(_graph);
    }

    /// <summary>Under this width the list's title bar has the short name.</summary>
    private const double ShortUnder = 200;

    /// <summary>[S-22667] The style is the shared list, and the card wide enough for a name; a narrower one has the bars.</summary>
    private bool Listed => _config.Style == ScreenTimeAppsStyle.List && (!_area.IsMeasured || _area.Width >= CardForms.Narrow);

    /// <summary>[S-454] The title bar's own, and back to today while a past day is shown.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [.. Listed ? _frame.Actions : _graph.Actions, .. _nav.ContextActions];

    /// <summary>[S-20056] Its body keeps the card's box and stands in from it itself.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <summary>[S-20054] Transparent, the list's items' cards.</summary>
    public IReadOnlyList<DipRect>? Grounds => Listed ? _frame.Grounds(_list.ViewGrounds) : null;

    public event Action? GroundsChanged;

    public void ApplyGround(WidgetGround ground)
    {
        var other = _ground != ground;
        _ground = ground;
        _graph.Ground = ground;
        _frame.Ground = ground;

        // [S-24286] Only a ground that changed is told: the card lays its edges again on it, which asks for the ground again.
        if (other)
        {
            GroundsChanged?.Invoke();
        }
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _wiring.Attach(_surface);
        _apps.Join(_surface?.Links);
        ApplyConfig(config);
        (Listed ? (Action<IWidgetSurface?>)_frame.Attach : _graph.Attach)(_surface);
        _attached = true;
    }

    private bool _attached;

    public void ApplyConfig(WidgetConfig config)
    {
        var listed = Listed;
        _config = config as ScreenTimeAppsConfig ?? new ScreenTimeAppsConfig();
        Stand(listed);
        ApplySize(_area);
        Render();
    }

    /// <summary>The style's card, its title bar as the config has it; <paramref name="listed"/>: the one there was.</summary>
    private void Stand(bool listed)
    {
        if (listed != Listed || Children.Count == 0)
        {
            Swap();
        }

        if (Listed)
        {
            _frame.Show(_config.Head);
        }
        else
        {
            _graph.Use(_config.Head, MeterStyle.Bars);
        }
    }

    /// <summary>The other of the two cards in this one's place: one is there at a time, and it alone hears its title bar's gestures.</summary>
    private void Swap()
    {
        Children.Clear();
        _drawn.Clear();
        _rows.Clear();
        Children.Add(Listed ? _frame : _graph);
        if (_attached)
        {
            if (Listed)
            {
                _graph.Detach();
                _frame.Attach(_surface);
            }
            else
            {
                _frame.Detach();
                _graph.Attach(_surface);
            }
        }

        GroundsChanged?.Invoke();
    }

    public void ApplySize(WidgetArea area)
    {
        var listed = Listed;
        _area = area;
        if (listed != Listed)
        {
            Stand(listed);
            Render();
        }

        if (Listed)
        {
            _frame.Retitle();
            _list.Size(_frame.Size(area));
        }
        else
        {
            _graph.Size(area);
        }
    }

    public void Detach()
    {
        _attached = false;
        _frame.Detach();
        _graph.Detach();
        _wiring.Detach();
        _rows.Clear();
        _apps.Leave();
        _drawn.Clear();
    }

    /// <summary>[S-3350] The period's apps; why there are none where there are none.</summary>
    private void Render()
    {
        if (_wiring.Detached)
        {
            return;
        }

        _facts = ScreenTimeAppsFacts.Of(_feed.Source, _config.Period, _nav.Pinned, apps => _colours.Of(apps, _feed.Source));
        if (Listed)
        {
            _frame.Retitle();
            var bare = _facts.Reasons.Count > 0;
            MeterRun[] Said(string time) => [new(time, MeterStep.BodyStrong, ColourRole.TextPrimary)];
            _frame.Head.Answer(bare ? [] : [Said(_facts.Figure.Value)], bare ? [] : [Said(_facts.Longest)]);

            // [S-20414] Rolled up, the head shows the icons of the apps the most time went to.
            IReadOnlyList<ScreenTimeAppsApp> top = [.. _facts.Apps.Take(ScreenTimeAppsConfig.OverviewItems)];
            _frame.Head.Overview([.. top.Select(a => a.Path ?? a.Key)], (i, side) => ScreenTimeLook.Icon(top[i].Path, side));
            if (bare)
            {
                _list.ShowState(new ItemListState(StatusKind.Empty, _facts.Reasons[0]));
            }
            else
            {
                _list.Show(ScreenTimeAppsItems.Of(_facts), new ItemDraw([], ScreenTimeAppsItems.Shape), ScreenTimeAppsItems.Parts);
            }
        }

        Light();
    }

    /// <summary>[S-3353] An app of the graph, the pointer on it the hover the others follow.</summary>
    private void Hook(string key, FrameworkElement part)
    {
        _drawn[part] = key;
        if (!_hooked.TryGetValue(part, out _))
        {
            _hooked.Add(part, part);
            part.PointerEntered += (_, _) => Point(_drawn.GetValueOrDefault(part));
            part.PointerExited += (_, _) => Point(null);
            part.PointerCanceled += (_, _) => Point(null);
            part.Tapped += (_, args) =>
            {
                if (_drawn.TryGetValue(part, out var app))
                {
                    args.Handled = true;
                    Pick(app);
                }
            };
            part.RightTapped += (_, args) =>
            {
                if (_drawn.TryGetValue(part, out var app))
                {
                    ItemMenu.Show(part, args, ScreenTimeLook.Menu(app, () => _feed.Source));
                }
            };
        }
    }

    private void Point(string? key)
    {
        if (_links.PointerHover(key))
        {
            Light();
        }
    }

    /// <summary>A click or Enter picks the app, whose days Screen time then shows; again lets it go.</summary>
    private void Pick(string key)
    {
        _links.Toggle(key);
        Light();
    }

    /// <summary>[S-3353] [S-11901] [S-11902] In a graph the others step back beside the app pointed at and the one picked; the list's rows are <see cref="_rows"/>'.</summary>
    private void Light()
    {
        if (_wiring.Detached)
        {
            return;
        }

        if (!Listed)
        {
            _graph.Show(_facts.Card(_config.Style, _links.Pointed, _links.Picked, (text, step) => _ruler.Wide(text, MeterSteps.Of(step))));
        }
    }

    // ---- keys ([S-3307], [S-1989]) -------------------------------------------------------------

    private bool Steps => ScreenTimeRules.ClampPeriod(_config.Period) == ScreenTimePeriod.Day;

    /// <summary>[S-1989] The apps, or the days to step, take the keyboard on a click.</summary>
    public bool WantsKeys => !_wiring.Detached && (_facts.Apps.Count > 0 || Steps);

    /// <summary>
    /// [S-3307] [S-1989] The keys move the cursor over the apps, which lights the app in every screen-time widget on the view; Enter picks it;
    /// Left/Right step the day (a day period); Escape lets the cursor go.
    /// </summary>
    public bool HandleKey(WidgetKey key)
    {
        if (_wiring.Detached || RollUps.IsUp(_config.Head))
        {
            return false;
        }

        if (key is WidgetKey.Left or WidgetKey.Right)
        {
            return Steps && _nav.StepKey(key == WidgetKey.Right);
        }

        if (Listed)
        {
            return _list.HandleKey(key);
        }

        List<string> shown = [.. _graph.Picture.Targets.Select(t => t.Key)];
        if (!_links.HandleKey(key, shown, app => _graph.Picture.Targets.FirstOrDefault(t => t.Key == app).Element, _feed.Source))
        {
            return false;
        }

        Light();
        return true;
    }
}
