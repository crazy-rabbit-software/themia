using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Faces;
using Themia.Sdk.Items;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Faces;
using Themia.Widget.Clock;

namespace Themia.App.Widgets;

/// <summary>
/// The clock ([S-6011]): what <see cref="ClockFace"/> plans for its card, drawn ([S-21473]): lines of text (<see cref="FacePanel"/>), the dial
/// (<see cref="DialView"/>) and the leaves (<see cref="FlipCard"/>). It chooses nothing itself. It ticks on the shared <see cref="Ticker"/> as often
/// as its plan draws a change ([S-52]) and stops when it leaves the tree.
/// </summary>
public sealed partial class ClockView : UserControl, IWidgetView, IWidgetOpens, IWidgetSizeAware, IWidgetAligned, IWidgetCorners, IWidgetInset, IWidgetTopEdge, IWidgetGroundAware
{
    /// <summary>
    /// [S-15803] The card's one item, edge to edge: a click opens Windows' Clock app ([S-2028]), so it lights under the
    /// pointer and pressed (WR-13, <see cref="ItemLight"/>).
    /// </summary>
    private readonly Border _item = new();

    private readonly ItemLight _light;
    private readonly FacePanel _face = new();
    private readonly DialView _dial = new();
    private readonly List<FlipCard> _leaves = [];

    /// <summary>The ticker subscription at the cadence the view needs now (<see cref="Ticker.Slot"/>).</summary>
    private readonly Ticker.Slot _tick = new();

    private Ticker? _ticker;
    private ClockConfig _config = new();
    private ContentAlign _align = ContentAlign.Center;
    private WidgetArea _area;
    private ClockPlan? _plan;
    private bool _bare;

    /// <summary>[S-11850] The sample's fixed instant (<see cref="ShowSampleAsync"/>), so every style shows the same time.</summary>
    private DateTimeOffset? _frozen;

    public ClockView()
    {
        ItemMark.Mark(_item);
        _light = new ItemLight(_item);
        _item.Child = _face;
        Content = _item;
        Unloaded += (_, _) => Detach();
    }

    /// <inheritdoc />
    public CardOpen? Opens => ClockModule.Opens;

    /// <summary>[S-20058] The face is given the card's whole box and its plan keeps the room it needs, none on a Transparent ground.</summary>
    public ContentInset Inset => ContentInset.None;

    /// <inheritdoc cref="Inset"/>
    public bool OwnsTopEdge => true;

    private DateTimeOffset Now => _frozen ?? DateTimeOffset.UtcNow;

    /// <summary>Wire the widget to its data. Called once when the card is built.</summary>
    public void Attach(Ticker ticker, WidgetConfig config)
    {
        _ticker = ticker;
        Strings.Changed += OnLanguage;
        _light.Set(Opens is not null);
        ApplyConfig(config);
    }

    public void Detach()
    {
        Strings.Changed -= OnLanguage;
        _light.Set(false);
        _tick.Dispose();
    }

    /// <summary>[S-1109] Names and the meridiem follow the language at once, not at the next tick.</summary>
    private void OnLanguage(Locale locale) => ApplyConfig(_config);

    public void ApplyConfig(WidgetConfig config)
    {
        _config = config as ClockConfig ?? new ClockConfig();

        // [S-6012] A changed config or language redraws the leaves at once: only a tick turns them.
        foreach (var leaf in _leaves)
        {
            leaf.Redraw();
        }

        Refresh();
    }

    /// <summary>[S-1484] [S-6583] The widget's alignment, from the selection's page.</summary>
    public void ApplyAlign(ContentAlign align)
    {
        _align = align;
        Refresh();
    }

    public void ApplySize(WidgetArea area)
    {
        _area = area;
        Refresh();
    }

    /// <summary>[S-20768] Transparent it keeps no inset (WR-127).</summary>
    public void ApplyGround(WidgetGround ground)
    {
        _bare = ground == WidgetGround.Transparent;
        Refresh();
    }

    /// <summary>[S-11883] The hover fill reaches the card's edges: it takes the card's corners.</summary>
    public void ApplyCorners(CornerRadius corners) => _item.CornerRadius = corners;

    /// <summary>Draw, and be woken as often as what is drawn changes: every second only while seconds are drawn ([S-52]).</summary>
    private void Refresh()
    {
        Draw();
        _tick.Set(_ticker, _plan?.Seconds == true ? TimeSpan.FromSeconds(1) : TimeSpan.FromMinutes(1), Draw);
    }

    private void Draw()
    {
        var (now, locale) = (Now, Strings.Current);
        var natural = ClockModule.Natural(_config.Style);
        var (width, height) = _area.IsMeasured ? (_area.Width, _area.Height) : (natural.Width, natural.Height);
        var says = ClockFormatter.Says(now, _config, locale, RegionFormat.Current.Use24Hour);
        Func<ClockSays, double, double, bool, Func<string, TypeStep, double>, FacePlace, ClockPlan> plan = _config.Style switch
        {
            ClockStyle.Analog => ClockFace.Analog,
            ClockStyle.Flip => ClockFace.Flip,
            ClockStyle.Word => ClockFace.Words,
            _ => ClockFace.Digital,
        };
        _plan = plan(says, width, height, _bare, _face.Wide, FaceAlign.Of(_align));

        List<(FrameworkElement, GraphBox)> parts = [];
        if (_plan.Dial is { } dial)
        {
            var reading = ClockFormatter.Read(now, _config, locale, RegionFormat.Current.Use24Hour);
            _dial.Lay(dial.Side, dial.Seconds, locale);
            _dial.Turn(reading.HourAngle, reading.MinuteAngle, reading.SecondAngle);
            parts.Add((_dial, new(dial.X, dial.Y, dial.Side, dial.Side)));
        }

        for (var i = 0; i < _plan.Leaves.Count; i++)
        {
            if (i == _leaves.Count)
            {
                _leaves.Add(new FlipCard());
            }

            var leaf = _plan.Leaves[i];
            _leaves[i].Lay(leaf.Step, leaf.Width, leaf.Height);
            _leaves[i].Show(leaf.Text, IsLoaded);
            parts.Add((_leaves[i].Root, new(leaf.X, leaf.Y, leaf.Width, leaf.Height)));
        }

        _face.Show(_plan.Lines, parts);
    }
}
