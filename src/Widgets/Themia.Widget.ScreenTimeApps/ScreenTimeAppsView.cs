using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Geometry;
using Themia.Core.Links;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;
using Glyphs = Themia.App.Shell.Glyphs;

namespace Themia.Widget.ScreenTimeApps;

/// <summary>
/// [S-3350] The apps of the day (or the week, or the month), busiest first: the words are <see cref="ScreenTimeAppsShown"/>'s, what
/// stands where <see cref="ScreenTimeAppsArrangement"/>'s, drawn under the lists' title bar. An item is hovered or selected for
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
    private readonly Canvas _list = new();
    private readonly Grid _content = new();

    /// <summary>Each app's item, made when it is first seen and kept while the app is listed.</summary>
    private readonly Dictionary<string, ScreenTimeItemRow> _rows = new(StringComparer.Ordinal);

    private IWidgetSurface? _surface;
    private ScreenTimeAppsConfig _config = new();
    private ScreenTimeAppsShown _shown = ScreenTimeAppsShown.Off(ScreenTimePeriod.Week);
    private ScreenTimeAppsFace _face = ScreenTimeAppsFace.Empty;
    private WidgetArea _card;
    private WidgetArea _body;
    private WidgetGround _ground;
    private IReadOnlyList<DipRect> _grounds = [];
    private int _first;
    private int _carry;

    public ScreenTimeAppsView(IWidgetHost host)
    {
        // The app picked elsewhere has its days under the list, so its links draw it all again.
        _wiring = new ScreenTimeWiring(host, Render, Render, LinkTopics.HoveredApp, LinkTopics.SelectedApp);
        (_links, _nav, _feed) = (_wiring.Links, _wiring.Nav, _wiring.Feed);

        // [S-11928] A day selected on the view (a calendar's click) is the day a Day period shows.
        _wiring.FollowSelectedDay(LinkTopics.SelectedDate, () => _config.Period);

        // The space beside the items takes taps, so a click there lets the selection go ([S-3302]).
        _content.Background = Family.Brush(ColourRole.Clear);
        _content.Tapped += (_, _) =>
        {
            if (_links.ClearSelection())
            {
                Render();
            }
        };
        _content.PointerWheelChanged += OnWheel;
        _content.Children.Add(_still);
        _content.Children.Add(_list);

        _trail = new ScreenTimeBarTrail(_nav);
        _frame.Head.Searchable = false;
        _frame.Head.Trail = _trail.Parts;
        _frame.Titled(static () => ScreenTimeAppsStr.ScreenTimeApps_Label.Text());
        _frame.Least(static () => ScreenTimeAppsArrangement.Least);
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
        _list.Children.Clear();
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
        foreach (var gone in _rows.Keys.Except(_shown.Apps.Select(a => a.Key)).ToList())
        {
            _list.Children.Remove(_rows[gone]);
            PointerPreview.Forget(_rows[gone]);
            _rows.Remove(gone);
        }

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
            _shown, body.Width, body.Height + FamilySpace.Inset, body.Height < _card.Height, _ground == WidgetGround.Transparent, _config.Density, _ruler.Wide);
        _still.Show(_face.Still);
        _first = Math.Clamp(_first, 0, _face.LastFirst);
        Stand();
    }

    /// <summary>Stand the items the card reaches where the scroll has them; the last fade while more are below ([S-1281]).</summary>
    private void Stand()
    {
        var offset = _face.Offset(_first);
        var more = _first < _face.LastFirst;
        _list.Margin = new Thickness(0, _face.Top, 0, 0);
        _list.Clip = new RectangleGeometry { Rect = new Rect(0, 0, _body.Width, _face.Viewport) };
        List<DipRect> grounds = [.. _face.Cards];
        var line = -1d;
        for (var i = 0; i < _face.Rows.Count; i++)
        {
            var (key, box, face) = _face.Rows[i];
            var y = box.Y - offset;
            var seen = Math.Min(y + box.Height, _face.Viewport) - y;
            if (y < -0.5 || seen <= 0)
            {
                if (_rows.TryGetValue(key, out var hidden))
                {
                    hidden.Visibility = Visibility.Collapsed;
                }

                continue;
            }

            line = line < 0 ? y : line;
            var row = Row(key);
            row.Show(face, !_face.Apart && y > line, _face.TextStart);
            row.Visibility = Visibility.Visible;
            row.Width = box.Width;
            row.Height = box.Height;
            row.Opacity = y > line ? ListFade.Opacity(y, y + box.Height, _face.Viewport, more) : 1;
            Canvas.SetLeft(row, box.X);
            Canvas.SetTop(row, y);
            if (_face.Apart && row.Opacity > 0)
            {
                grounds.Add(new DipRect(box.X, _face.Top + y, box.Width, seen));
            }
        }

        Light();
        if (_ground == WidgetGround.Transparent && !grounds.SequenceEqual(_grounds))
        {
            _grounds = grounds;
            GroundsChanged?.Invoke();
        }
    }

    /// <summary>[S-3353] An app's item: the pointer on it is the view's hover, a click picks it, a right click hides it.</summary>
    private ScreenTimeItemRow Row(string key)
    {
        if (_rows.TryGetValue(key, out var known))
        {
            return known;
        }

        var row = new ScreenTimeItemRow(key);
        row.PointerEntered += (_, _) => Hover(key);
        row.PointerExited += (_, _) => Hover(null);
        row.PointerCanceled += (_, _) => Hover(null);
        row.Tapped += (_, args) =>
        {
            args.Handled = true;
            _links.Toggle(key);
            Render();
        };
        row.RightTapped += (_, args) => ItemMenu.Show(row, args, ScreenTimeLook.Menu(key, () => _feed.Source));
        PointerPreview.Register(row, _ => LinkLook.Row(row, LinkLight.Pointed));
        _list.Children.Add(row);
        return _rows[key] = row;
    }

    private void Hover(string? key)
    {
        if (_links.PointerHover(key))
        {
            Light();
        }
    }

    /// <summary>[S-3353] [S-11901] Light the item pointed at and the item picked (the links' one look).</summary>
    private void Light()
    {
        foreach (var (key, row) in _rows)
        {
            LinkLook.Row(row, LinkEmphasis.Light(key, _links.Pointed, _links.Picked));
        }
    }

    /// <summary>[S-16955] A wheel or touchpad turn: a line a notch; a list that shows every item lets it go on.</summary>
    private void OnWheel(object sender, PointerRoutedEventArgs args)
    {
        if (_face.LastFirst == 0)
        {
            return;
        }

        var properties = args.GetCurrentPoint(_content).Properties;
        (_first, _carry) = _face.Wheel(_first, _carry, properties.IsHorizontalMouseWheel ? -properties.MouseWheelDelta : properties.MouseWheelDelta);
        Stand();
        args.Handled = true;
    }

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

        var keys = _face.Rows.Select(r => r.Key).ToList();
        if (!_links.HandleKey(key, keys, Row, _feed.Source))
        {
            return false;
        }

        if (_links.Cursor is { } cursor && keys.IndexOf(cursor) is >= 0 and var at)
        {
            _first = _face.Reveal(at, _first);
        }

        Render();
        return true;
    }
}
