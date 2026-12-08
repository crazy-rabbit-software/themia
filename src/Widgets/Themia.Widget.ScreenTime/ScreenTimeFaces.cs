using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.WinUI;

namespace Themia.Widget.ScreenTime;

/// <summary>
/// [S-17410] The screen-time widget's one view: the face its style draws (the reading, the apps, the chart's bars or calendar,
/// the ring), each the view it was as a kind of its own, built here and swapped for another when the style changes (the
/// face left detached, the new one bound, attached and sized as the card stands). Everything the card asks of a view is
/// the face's: its keys, its actions, its top edge, its size; a face without the part answers as a view without it does.
/// </summary>
internal sealed partial class ScreenTimeFaces : Grid, IWidgetView, IWidgetSurfaceAware, IWidgetKeys, IWidgetContextActions, IWidgetSizeAware, IWidgetTopEdge
{
    private readonly IWidgetHost _host;
    private IWidgetSurface? _surface;
    private Ticker? _ticker;
    private WidgetArea? _area;
    private bool _attached;

    /// <summary>The face shown and the look it draws.</summary>
    private FrameworkElement _face;
    private ScreenTimeFace _look;

    public ScreenTimeFaces(IWidgetHost host)
    {
        _host = host;
        _look = ScreenTimeFace.Reading;
        _face = Make(_look);
        Children.Add(_face);
    }

    /// <summary>[S-17410] Which of the four views a style draws: the chart's two styles are the one chart view.</summary>
    internal static ScreenTimeFace FaceOf(ScreenTimeStyle style) => style switch
    {
        ScreenTimeStyle.Apps => ScreenTimeFace.Apps,
        ScreenTimeStyle.Bars or ScreenTimeStyle.Calendar => ScreenTimeFace.Chart,
        ScreenTimeStyle.Donut => ScreenTimeFace.Donut,
        _ => ScreenTimeFace.Reading,
    };

    private FrameworkElement Make(ScreenTimeFace face) => face switch
    {
        ScreenTimeFace.Apps => new ScreenTimeAppsView(_host),
        ScreenTimeFace.Chart => new ScreenTimeChartView(_host),
        ScreenTimeFace.Donut => new ScreenTimeDonutView(_host),
        _ => new ScreenTimeView(_host),
    };

    private IWidgetView View => (IWidgetView)_face;

    public void Bind(IWidgetSurface surface)
    {
        _surface = surface;
        (_face as IWidgetSurfaceAware)?.Bind(surface);
    }

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Use(config);
        _attached = true;
        View.Attach(ticker, config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        if (Use(config) && _attached && _ticker is { } ticker)
        {
            View.Attach(ticker, config);
            if (_area is { } area)
            {
                (_face as IWidgetSizeAware)?.ApplySize(area);
            }

            return;
        }

        View.ApplyConfig(config);
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        (_face as IWidgetSizeAware)?.ApplySize(area);
    }

    public void Detach()
    {
        _attached = false;
        View.Detach();
    }

    /// <summary>[S-17410] The face <paramref name="config"/>'s style draws in place of the one shown; true when it changed.</summary>
    private bool Use(WidgetConfig config)
    {
        var look = FaceOf(config is ScreenTimeConfig { Style: var style } ? style : ScreenTimeStyle.Reading);
        if (look == _look)
        {
            return false;
        }

        if (_attached)
        {
            View.Detach();
        }

        Children.Remove(_face);
        _look = look;
        _face = Make(look);
        if (_surface is { } surface)
        {
            (_face as IWidgetSurfaceAware)?.Bind(surface);
        }

        Children.Add(_face);
        return true;
    }

    /// <inheritdoc />
    public IReadOnlyList<WidgetAction> ContextActions => (_face as IWidgetContextActions)?.ContextActions ?? [];

    /// <inheritdoc />
    public bool HandleKey(WidgetKey key) => _face is IWidgetKeys keys && keys.HandleKey(key);

    /// <inheritdoc />
    public bool WantsKeys => _face is IWidgetKeys keys && keys.WantsKeys;

    /// <inheritdoc />
    public bool OwnsTopEdge => _face is IWidgetTopEdge { OwnsTopEdge: true };

    /// <inheritdoc />
    public bool SetupOver => _face is IWidgetTopEdge { SetupOver: true };
}

/// <summary>[S-17410] The four views the screen-time styles draw with.</summary>
internal enum ScreenTimeFace
{
    Reading,
    Apps,
    Chart,
    Donut,
}
