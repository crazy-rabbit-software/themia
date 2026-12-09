using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Model;
using Themia.Core.Sync;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.AirQuality;

namespace Themia.App.Widgets;

/// <summary>
/// [S-11130] The air quality index at a place. Number: one item of the item base (<see cref="ItemFace"/>, as the battery's;
/// <see cref="AirLayout.Item"/>): the leaf, "Air quality", the band in words, the index with its scale at its end and its share
/// of the scale as the bar in the band's role ([S-5104]: never green, the colour never the only carrier). Gauge ([S-6170]): the
/// index on the Chart's half ring, its band under it. The pollutants and pollen are the air facts' atom. The answer comes
/// through the SDK's <see cref="SkyFeed{TWant, T}"/>, the same the air facts read.
/// </summary>
internal sealed partial class AirQualityView : Grid, IWidgetView, IWidgetContextActions, IWidgetAligned, IWidgetSizeAware
{
    /// <summary>[S-12481] The problem glyph ([S-7042]) over the content's top end.</summary>
    private readonly KitStatus _status;

    /// <summary>[S-11130] The Number style's face: the index as one item.</summary>
    private readonly ItemFace _face;

    /// <summary>[S-12808] The block, planned at the natural box and scaled up as one.</summary>
    private readonly ReadingFit _fit = new();

    /// <summary>[S-6170] The gauge: the half ring, the index in its bowl, the band under it.</summary>
    private readonly ChartRing _dial = new(half: true);
    private readonly ReadoutBlock _gaugeReading = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
    private readonly TextBlock _gaugeBand = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
    private readonly GaugeBox _gauge;

    private readonly SkyFeed<AirInterest, AirReading> _feed;
    private AirQualityConfig _config = new();

    public AirQualityView(IWidgetHost host)
    {
        _status = new KitStatus(host);
        _feed = new(
            () => new(h => host.Weather.Updated += h, h => host.Weather.Updated -= h, host.Weather.Key, host.Weather.Air, host.Weather.Show),
            () => _config.Interest(),
            Render);

        // [S-12410] The gauge is one block, centred in the room with the foot's inset counted with it ([S-12483]: the same
        // joined or alone): at its natural box nothing moves, a larger box spaces it, never huddled.
        _face = new ItemFace(host) { Visibility = Visibility.Collapsed };

        // [S-11130] WR-13: the card opens nothing (no OpensLight), so its one item lights under the pointer as a list's does.
        _face.List.LightsItems = true;
        _gaugeReading.Use(FamilyType.Big28);
        _gaugeBand.HorizontalAlignment = HorizontalAlignment.Center;
        _gaugeBand.TextAlignment = TextAlignment.Center;
        _gaugeBand.TextTrimming = TextTrimming.CharacterEllipsis;
        _gaugeBand.MaxWidth = AirLayout.Diameter;
        _gauge = new GaugeBox { Width = AirLayout.Diameter, Height = ChartRules.GaugeHeight(AirLayout.Diameter), Children = { _dial, _gaugeReading } };

        // [S-12833] The gauge is the fit's too: its half ring and its index scale as one, its band's words give way.
        _gauge.Visibility = Visibility.Collapsed;
        _gaugeBand.Visibility = Visibility.Collapsed;
        _fit.Parts.Add(_gauge);
        _fit.AddGivesWay(_gaugeBand, FamilyType.Caption.FontSize);
        Children.Add(_fit);
        Children.Add(_face);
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
        var gauge = _config.Style == AirQualityStyle.Gauge;
        _fit.Face = AirLayout.Face(_config);
        _fit.Visibility = gauge ? Visibility.Visible : Visibility.Collapsed;
        _face.Visibility = gauge ? Visibility.Collapsed : Visibility.Visible;
        _feed.Reload();
    }

    /// <summary>The box: the Number style's item keeps its one size.</summary>
    public void ApplySize(WidgetArea area) => _face.Size(area);

    /// <summary>[S-6583] The gauge at the start, the middle or the end of the card.</summary>
    public void ApplyAlign(ContentAlign align) => _fit.Align = align;

    public void Detach() => _feed.Detach();

    private AirQualityScale InForce => AirQualityRules.Resolve(_config.Scale, _config.Latitude, _config.Longitude);

    private void Render()
    {
        var scale = InForce;
        var gauge = _config.Style == AirQualityStyle.Gauge;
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
                _gauge.Visibility = Visibility.Visible;
                _gaugeBand.Visibility = Visibility.Visible;
                _dial.Show(0);
                _gaugeReading.Show("--", string.Empty, valueRole: ColourRole.TextDisabled);
                _gaugeBand.Text = why;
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
        var band = AirQualityRules.Band(scale, index);
        var tone = AirQualityRules.Tone(band);
        _gauge.Visibility = Visibility.Visible;
        _gaugeBand.Visibility = Visibility.Visible;
        _dial.Show(AirQualityRules.ScalePosition(scale, index));
        _dial.Role(AirQualityRules.ArcRole(tone));

        // [S-12801] The band alone: the place is the group's Header widget's to say, once.
        _gaugeReading.Show(AirText.Index(index), " " + AirText.ScaleUnit(scale), valueRole: AirQualityRules.ValueRole(tone));
        _gaugeBand.Text = AirText.Band(scale, band);
    }

    /// <summary>
    /// [S-6170] The gauge's box inks whole, its ring's top included: the fit centres the face on the ring, not on the index
    /// standing in its bowl (read as a panel of texts, the ring over the index was room, and the face stood 20 over its place,
    /// its ring cut by the card's top edge).
    /// </summary>
    private sealed partial class GaugeBox : Grid, IInked
    {
        public LineInk Ink => LineInk.None;

        public bool IsRow => false;
    }
}
