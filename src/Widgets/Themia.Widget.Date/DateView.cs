using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Links;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Faces;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Faces;

namespace Themia.Widget.Date;

/// <summary>
/// [S-10800] Today, as <see cref="DateFace"/> plans it for the card, drawn ([S-21476]): it chooses nothing itself. Turns over within a minute of
/// midnight.
/// </summary>
internal sealed partial class DateView : Grid, IWidgetView, IWidgetAligned, IWidgetSizeAware, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware, IWidgetCorners, IWidgetContextActions, IWidgetSurfaceAware
{
    private readonly IWidgetHost _host;
    private readonly FacePanel _face = new();
    private readonly ArtPanel _art = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private bool _bare;
    private DateConfig _config = new();
    private ContentAlign _align = ContentAlign.Left;
    private WidgetArea _area;
    private IDisposable? _subscription;
    private IWidgetSurface? _surface;

    /// <summary>[S-24530] The card is the day it says.</summary>
    private readonly CardLinks _linked;

    /// <summary>[S-11850] The sample's day; null on the desktop (today).</summary>
    private DateOnly? _frozen;

    public DateView(IWidgetHost host)
    {
        _host = host;
        Children.Add(_face);
        Children.Add(_art);
        _linked = new CardLinks(this, () => [LinkTie.It(LinkTopics.HoveredDate, new DateLink(Day))], LinkTopics.HoveredDate);
    }

    public void Bind(IWidgetSurface surface) => _surface = surface;

    private DateOnly Day => _frozen ?? DateOnly.FromDateTime(DateTime.Now);

    /// <summary>[S-24082] Today as a desktop icon, which has the next event of the accounts signed in besides.</summary>
    public IReadOnlyList<WidgetAction> ContextActions => [DeskThingLines.Action(_host, DeskThings.Calendar(Strings.Current))];

    /// <summary>[S-11883] A day that runs over the card's edge is cut by the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners) => CornerRadius = corners;

    /// <summary>[S-20768] The face is given the card's whole box and its plan keeps the room it needs, none on a Transparent ground (WR-127).</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc cref="Inset"/>
    public bool OwnsTopEdge => true;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        Strings.Changed -= OnLanguage;
        Strings.Changed += OnLanguage;
        _subscription?.Dispose();
        _subscription = ticker.Subscribe(TimeSpan.FromMinutes(1), Draw);
        _linked.Join(_surface);
        ApplyConfig(config);
    }

    public void Detach()
    {
        _linked.Leave();
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DateConfig ?? new DateConfig();
        _art.Redraw();
        Draw();
    }

    /// <summary>[S-6583] The face at the start, the middle or the end of the card.</summary>
    public void ApplyAlign(ContentAlign align)
    {
        _align = align;
        Draw();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Draw();
    }

    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        Draw();
    }

    /// <summary>[S-11850] Hold the sample day.</summary>
    internal void Freeze(DateOnly day)
    {
        _frozen = day;
        Draw();
    }

    private void OnLanguage(Locale locale)
    {
        _art.Redraw();
        Draw();
    }

    /// <summary>[S-22982] The drawn face a style is; null: a face of lines.</summary>
    private static DateArtLook? Look(DateWidgetStyle style) => style switch
    {
        DateWidgetStyle.Written or DateWidgetStyle.Page or DateWidgetStyle.Numbers => null,
        DateWidgetStyle.BigDay => DateArtLook.BigDay,
        DateWidgetStyle.Stack => DateArtLook.Stack,
        DateWidgetStyle.Cropped => DateArtLook.Cropped,
        DateWidgetStyle.Line => DateArtLook.Line,
        DateWidgetStyle.Outline => DateArtLook.Outline,
        DateWidgetStyle.Columns => DateArtLook.Columns,
        DateWidgetStyle.DeskCalendar => DateArtLook.DeskCalendar,
        DateWidgetStyle.Block => DateArtLook.Block,
        DateWidgetStyle.Flip => DateArtLook.Flip,
        DateWidgetStyle.Wheels => DateArtLook.Wheels,
        DateWidgetStyle.Watch => DateArtLook.Watch,
        DateWidgetStyle.Dots => DateArtLook.Dots,
        DateWidgetStyle.Digital => DateArtLook.Digital,
        DateWidgetStyle.Stamp => DateArtLook.Stamp,
        DateWidgetStyle.Week => DateArtLook.Week,
        DateWidgetStyle.Neighbours => DateArtLook.Neighbours,
        DateWidgetStyle.Month => DateArtLook.Month,
        DateWidgetStyle.YearRing => DateArtLook.YearRing,
        DateWidgetStyle.Rings => DateArtLook.Rings,
        _ => null,
    };

    private void Draw()
    {
        var locale = Strings.Current;
        var day = Day;
        _linked.Say();
        var natural = DateModule.Natural(_config.Style);
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height) : (natural.Width, natural.Height);
        ToolTipService.SetToolTip(this, DateWords.Full(locale, day));
        var art = Look(_config.Style) is { } look ? DateArt.Of(look, DateWords.Art(locale, day, RegionFormat.Current), width, height, _bare, _art.Wide, FaceAlign.Of(_align)) : null;
        _art.Visibility = art is null ? Visibility.Collapsed : Visibility.Visible;
        _face.Visibility = art is null ? Visibility.Visible : Visibility.Collapsed;
        if (art is not null)
        {
            _art.Show(art, width, height);
            return;
        }

        // A card with no room for its picture shows the small date every style shares.
        Func<DateSays, double, double, bool, Func<string, TypeStep, double>, FacePlace, DatePlan> plan = _config.Style switch
        {
            DateWidgetStyle.Written => DateFace.Written,
            DateWidgetStyle.Numbers => DateFace.Numbers,
            _ => DateFace.Page,
        };
        _face.Show(plan(DateWords.Says(locale, day, RegionFormat.Current), width, height, _bare, _face.Wide, FaceAlign.Of(_align)).Lines);
    }
}
