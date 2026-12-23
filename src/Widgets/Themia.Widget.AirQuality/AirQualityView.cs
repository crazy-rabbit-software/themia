using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Kit;
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Bases.Gauge;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.AirQuality;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11130] The air quality index at a place. Number: one item of the item base (<see cref="ItemFace"/>, as the battery's;
/// <see cref="AirLayout.Item"/>): the leaf, "Air quality", the band in words, the index with its scale at its end and its share
/// of the scale as the bar in the band's role ([S-5104]: never green, the colour never the only carrier). Gauge ([S-6170]): the
/// gauge base (<see cref="GaugeView"/>, [S-17860]): the index on its arc, the kind's name its one line. The pollutants and pollen are the air facts' atom. The answer comes
/// through the SDK's <see cref="SkyFeed{TWant, T}"/>, the same the air facts read.
/// </summary>
internal sealed partial class AirQualityView : Grid, IWidgetView, IWidgetContextActions, IWidgetAligned, IWidgetSizeAware, IWidgetInset, IWidgetGroundAware
{
    /// <summary>[S-20055] The item keeps its sides' inset; [S-20056] the gauge takes its own back.</summary>
    public ContentInset Inset => _config.Style == AirQualityStyle.Gauge ? ContentInset.None : ContentInset.Rows;

    /// <summary>[S-20056] On its card, or transparent without padding.</summary>
    public void ApplyGround(WidgetGround ground) => _gauge.ApplyGround(ground);

    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end.</summary>
    private readonly KitStatus _status;

    /// <summary>[S-11130] The Number style's face: the index as one item.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-6170] The Gauge style: the gauge base, the index on its arc, the kind's name its one line.</summary>
    private readonly GaugeView _gauge = new() { Visibility = Visibility.Collapsed };

    /// <summary>WR-47: a real error's message base, in place of the item or the gauge.</summary>
    private readonly MessageView _message = new();

    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private AirQualityConfig _config = new();

    public AirQualityView(IWidgetHost host)
    {
        _status = new KitStatus(host);
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Air, host.Weather.Show),
            () => _config.Interest(),
            Render);

        _face = new ItemFace(host) { Visibility = Visibility.Collapsed };
        _face.List.Alone = true;
        _gauge.Use(AirLayout.Gauge);
        Children.Add(_gauge);
        Children.Add(_face);
        Children.Add(_message);
        _status.Place(this);
    }

    /// <summary>[S-730] Refresh: the network now.</summary>
    public IReadOnlyList<WidgetAction> ContextActions =>
        _config.HasLocation ? [new WidgetAction(Glyphs.Refresh, OnlineParts.RefreshLabel(_feed.Held), _feed.Refresh)] : [];

    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _config = config as AirQualityConfig ?? new AirQualityConfig();
        _feed.Attach(ticker, TimeSpan.FromMinutes(1));
        ApplyConfig(config);
    }

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as AirQualityConfig ?? new AirQualityConfig();
        _feed.Reload();
    }

    /// <summary>The box: the Number style's item keeps its one size.</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>[S-6583] The gauge at the start, the middle or the end of the card.</summary>
    public void ApplyAlign(ContentAlign align) => _gauge.Align = align;

    public void Detach() => _feed.Detach();

    private AirQualityScale InForce => AirQualityRules.Resolve(_config.Scale, _config.Latitude, _config.Longitude);

    private void Render()
    {
        var scale = InForce;
        var gauge = _config.Style == AirQualityStyle.Gauge;

        // WR-47: a real error with nothing held is the message base in place of the face; WR-48: no index keeps the face, "--".
        var fault = _feed.Held is null && OnlineParts.ShowFault(_message, _feed.Status, AirQualityModule.Glyph, _feed.Refresh);
        if (!fault)
        {
            _message.Hide();
        }

        _gauge.Visibility = gauge && !fault ? Visibility.Visible : Visibility.Collapsed;
        _face.Visibility = !gauge && !fault ? Visibility.Visible : Visibility.Collapsed;
        if (fault)
        {
            _status.Clear();
            ToolTipService.SetToolTip(this, null);
            return;
        }

        if (_feed.Held is not { Value: { } air } held || AirQualityRules.Index(air, scale) is not { } index)
        {
            // [S-6734] Not set up is the card's Set up row; an answer without this index is one with nothing in it.
            // [S-12813] The face stays in its style: "--", the empty track (or ring), the reason its line.
            var why = OnlineParts.Caption(_feed.Held is not null ? FetchStatus.Empty : _feed.Status);
            _status.Clear();
            var nothing = AirLayout.Nothing(why);
            ToolTipService.SetToolTip(this, nothing.Tooltip);
            if (gauge)
            {
                _gauge.Show(new GaugeFill(null, "--", Title: AirQualityStr.Online_Air_Label.Text(), Segments: AirLayout.Bands(scale), ValueRole: ColourRole.TextDisabled) { Mark = AirQualityModule.Glyph });
                return;
            }

            _face.Show(nothing, new ItemDraw([], AirLayout.Shape));
            return;
        }

        _status.Show(OnlineParts.Problems(held), busy: false);
        if (!gauge)
        {
            var item = AirLayout.Item(scale, index);
            ToolTipService.SetToolTip(this, item.Tooltip);
            _face.Show(item, new ItemDraw([], AirLayout.Shape));
            return;
        }

        ToolTipService.SetToolTip(this, null);

        // [S-17860] The kind's name under the index (the owner's exception to [S-12801]), no band's word (WR-36: "there should
        // not be a second text line like the air quality uses for the "Fair" word"); the place is the group's Header widget's.
        _gauge.Show(new GaugeFill(
            AirQualityRules.ScalePosition(scale, index),
            AirText.Index(index),
            " " + AirText.ScaleUnit(scale),
            Title: AirQualityStr.Online_Air_Label.Text(),
            Segments: AirLayout.Bands(scale)) { Mark = AirQualityModule.Glyph });
    }
}
