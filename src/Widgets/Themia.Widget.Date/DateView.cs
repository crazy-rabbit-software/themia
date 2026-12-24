using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Faces;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Faces;

namespace Themia.Widget.Date;

/// <summary>
/// [S-10800] Today, as <see cref="DateFace"/> plans it for the card, drawn ([S-21476]): it chooses nothing itself. Turns over within a minute of
/// midnight.
/// </summary>
internal sealed partial class DateView : Grid, IWidgetView, IWidgetAligned, IWidgetSizeAware, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    private readonly FacePanel _face = new();
    private bool _bare;
    private DateConfig _config = new();
    private ContentAlign _align = ContentAlign.Left;
    private WidgetArea _area;
    private IDisposable? _subscription;

    /// <summary>[S-11850] The sample's day; null on the desktop (today).</summary>
    private DateOnly? _frozen;

    public DateView() => Children.Add(_face);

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
        ApplyConfig(config);
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _subscription?.Dispose();
        _subscription = null;
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as DateConfig ?? new DateConfig();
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

    private void OnLanguage(Locale locale) => Draw();

    private void Draw()
    {
        var locale = Strings.Current;
        var day = _frozen ?? DateOnly.FromDateTime(DateTime.Now);
        var natural = DateModule.Natural(_config.Style);
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height) : (natural.Width, natural.Height);
        Func<DateSays, double, double, bool, Func<string, TypeStep, double>, FacePlace, DatePlan> plan = _config.Style switch
        {
            DateWidgetStyle.Page => DateFace.Page,
            DateWidgetStyle.Numbers => DateFace.Numbers,
            _ => DateFace.Written,
        };
        _face.Show(plan(DateWords.Says(locale, day, RegionFormat.Current), width, height, _bare, _face.Wide, FaceAlign.Of(_align)).Lines);
        ToolTipService.SetToolTip(this, DateWords.Full(locale, day));
    }
}
