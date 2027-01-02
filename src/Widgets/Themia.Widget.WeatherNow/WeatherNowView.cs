using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Bases;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.WeatherNow;

namespace Themia.App.Widgets;

/// <summary>
/// [S-24910] The weather now, in a layout of its own without a title bar: what <see cref="WeatherNowFacts"/> says, where <see cref="WeatherNowFace"/>
/// puts it. A failed load with nothing held is the message in its place ([S-24912]).
/// </summary>
internal sealed partial class WeatherNowView : Grid, IWidgetView, IWidgetSizeAware, IWidgetTopEdge, IWidgetInset, IWidgetGroundAware, IWidgetSurfaceAware,
    IWidgetOpens, IWidgetContextActions, IWidgetAligned
{
    /// <summary>How often it reads the clock again: the sun sets, a reading grows old.</summary>
    private static readonly TimeSpan Often = TimeSpan.FromMinutes(5);

    private readonly SkyFeed<WeatherInterest, CurrentWeather> _feed;
    private readonly IWidgetHost _host;
    private readonly Face _face = new();
    private readonly MessageView _fault = new() { Margin = default };
    private readonly OpensLight _light;
    private IWidgetSurface? _surface;
    private WeatherNowConfig _config = new();

    /// <summary>[S-11850] A sample's fixed moment; null on the desktop.</summary>
    private DateTimeOffset? _pinned;

    public WeatherNowView(IWidgetHost host)
    {
        _host = host;
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Reading, host.Weather.Show),
            () => WeatherInterests.For(_config),
            Render);
        _light = new OpensLight(this, () => _surface?.EditMode != true && Opens is not null);
        Children.Add(_face);
        Children.Add(_fault);
    }

    /// <summary>The layout keeps every inset itself, in the card's whole box.</summary>
    public bool OwnsTopEdge => true;

    /// <inheritdoc />
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc />
    public CardOpen? Opens => WeatherNowModule.Opens(_config, RegionFormat.Current.Temperature, Strings.Current);

    /// <summary>[S-730] "Refresh": the network now, past both the back-off and the cache. [S-24078] Its icon is of the same place, [S-24100] on Use my location where the device is.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        !_config.HasLocation ? []
            : [Again, DeskThingLines.Action(_host, _config.UseDeviceLocation ? DeskThings.WeatherHere(Strings.Current) : DeskThings.Weather(_config.LocationName, _config.Latitude!.Value, _config.Longitude!.Value))];

    private WidgetAction Again => new(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh);

    public void Bind(IWidgetSurface surface) => _surface = surface;

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _light.Attach();
        _feed.Attach(ticker, Often);
        _feed.Reload();
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = (WeatherNowConfig)config;
        _feed.Reload();
    }

    public void Detach()
    {
        _feed.Detach();
        _light.Detach();
    }

    public void ApplySize(WidgetArea area)
    {
        // The layout is asked in the measure pass, for the box it is given.
    }

    public void ApplyGround(WidgetGround ground) => _face.Bare(ground == WidgetGround.Transparent);

    /// <summary>[S-25150] Where the person put the weather across the card.</summary>
    public void ApplyAlign(ContentAlign align) => ApplyAlign(align, chosen: true);

    /// <inheritdoc />
    public void ApplyAlign(ContentAlign align, bool chosen)
        => _face.Place(!chosen ? null : align switch { ContentAlign.Center => NowAlign.Middle, ContentAlign.Right => NowAlign.End, _ => NowAlign.Start });

    private void Render()
    {
        if (_feed.Held is { Value: { } reading } held)
        {
            _fault.Hide();
            Show(WeatherNowFacts.Of(new NowSky(reading, _config.Latitude ?? 0, _config.Longitude ?? 0, _config.PlaceLabel,
                _feed.Want?.Unit ?? RegionFormat.Current.Temperature, _pinned ?? DateTimeOffset.Now, Strings.Current, OnlineParts.Since(held))), OnlineParts.Problems(held));
            return;
        }

        var status = _feed.Status;
        if (OnlineParts.ShowFault(_fault, status, _feed.Refresh))
        {
            _face.Visibility = Visibility.Collapsed;
            ToolTipService.SetToolTip(this, null);
            return;
        }

        IReadOnlyList<string> why = OnlineParts.Caption(status) is { Length: > 0 } said ? [said, .. FetchState.Shorter(status)] : [];
        Show(WeatherNowFacts.Nothing(why, _config.PlaceLabel), []);
    }

    private void Show(NowSays says, IReadOnlyList<string> problems)
    {
        _face.Visibility = Visibility.Visible;
        _face.Show(says);
        var tip = string.Join('\n', problems.Prepend(says.Tooltip).Where(t => t.Length > 0));
        ToolTipService.SetToolTip(this, tip.Length > 0 ? tip : null);
    }

    /// <summary>The parts of <see cref="WeatherNowFace"/>, drawn.</summary>
    private sealed partial class Face : PlacedPanel
    {
        private readonly Dictionary<(NowSlot Slot, int Fact), TextBlock> _texts = [];
        private readonly TextRuler _ruler = new();
        private readonly FontIcon _sky = Family.Glyph(Glyphs.Weather, FamilyShape.IconHuge, ColourRole.TextPrimary);
        private readonly FontIcon _mark = AnswerStale.Mark();
        private NowSays? _says;
        private bool _bare;
        private NowAlign? _place;

        public void Show(NowSays says)
        {
            _says = says;
            Again();
        }

        public void Bare(bool bare)
        {
            if (bare != _bare)
            {
                _bare = bare;
                Again();
            }
        }

        public void Place(NowAlign? place)
        {
            if (place != _place)
            {
                _place = place;
                Again();
            }
        }

        protected override void Lay(double width, double height)
        {
            if (_says is not { } says)
            {
                return;
            }

            foreach (var part in WeatherNowFace.Lay(says, width, height, _bare, _ruler.Wide, _place))
            {
                Put(part.Slot switch { NowSlot.Sky => Sky(part), NowSlot.Mark => _mark, _ => Words(part) }, part.Box);
            }
        }

        private FontIcon Sky(NowPart part)
        {
            (_sky.Glyph, _sky.FontSize, _sky.Width, _sky.Height) = (part.Text, part.Box.Width, part.Box.Width, part.Box.Width);
            return _sky;
        }

        private TextBlock Words(NowPart part)
        {
            if (!_texts.TryGetValue((part.Slot, part.Fact), out var text))
            {
                _texts[(part.Slot, part.Fact)] = text = Family.Text(part.Step);
                Family.Figures(text);
                text.VerticalAlignment = VerticalAlignment.Center;
                text.TextWrapping = TextWrapping.NoWrap;
                text.TextTrimming = TextTrimming.CharacterEllipsis;
            }

            Family.Step(text, part.Step);
            text.Text = part.Text;
            text.Foreground = Family.Brush(part.Role);
            text.TextAlignment = part.Align switch { NowAlign.Middle => TextAlignment.Center, NowAlign.End => TextAlignment.Right, _ => TextAlignment.Left };
            return text;
        }
    }
}
