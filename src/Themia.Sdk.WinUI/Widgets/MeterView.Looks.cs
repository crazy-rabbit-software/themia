using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Services;
using Themia.App.Shell;
using Themia.App.Widgets.Meters;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.SystemData;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-6300] The meter's styles, each the reading and one part of the Chart block's under it
/// (<see cref="MeterLook"/>): a gauge, the items as rows, the battery, a ring, the signal bars, or the reading as the item base's item. The reading is the same Readout on the same
/// ladder in every look; only the part changes, and what one look builds or watches is released when
/// another is chosen ([S-6005]). Each look is one <see cref="IMeterLook"/>: it builds its part, shows a reading and the
/// items on it, lays it in the content box and lets it go; the view holds the one it draws. Where each goes is
/// <see cref="MeterPlan"/>'s.
/// </summary>
public sealed partial class MeterView
{
    private MeterLook _look = (MeterLook)(-1);

    /// <summary>The look the view draws now.</summary>
    private IMeterLook _shown = new Bare();

    private MeterItemsWatch? _items;
    private IReadOnlyList<MeterItem> _itemList = [];

    /// <summary>
    /// [S-6300] One of the meter's looks: the part it draws beside the reading, and where the reading stands in it.
    /// </summary>
    private interface IMeterLook
    {
        /// <summary>Whether it draws the kind's items (the rows), which the view watches for it.</summary>
        bool WantsItems => false;

        /// <summary>Build its part into the view, the reading moved where it stands in it.</summary>
        void Build();

        /// <summary>[S-6330] A reading on its own part: a sweep, a fill, the bars lit, a second figure.</summary>
        void Show(MeterReading reading, ColourRole role)
        {
        }

        /// <summary>[S-6330] The items on their parts, at once; a different count is a different layout.</summary>
        void ShowItems(IReadOnlyList<MeterItem> items, bool point)
        {
        }

        /// <summary>[S-11000] Its part laid in the content box (<paramref name="width"/> × <paramref name="height"/>, the insets' inside).</summary>
        void Lay(double width, double height)
        {
        }

        /// <summary>
        /// [S-12410] The height of the block the reading and its part make in that content box, centred in it; 0: it fills
        /// the box (a dial, rows, a scaled reading), none to centre.
        /// </summary>
        double Block(double width, double height) => 0;

        /// <summary>[S-12814] The block the reading stands in, scaled as one (the battery's, the signal bars'); null for the others.</summary>
        ReadingFit? Fit => null;

        /// <summary>
        /// [S-11912] The reading standing at a moment pointed at on a chart: <paramref name="value"/> then, <paramref name="caption"/>
        /// its time; false where the view's own reading says it (every look but the item's).
        /// </summary>
        bool Moment(string value, string caption) => false;

        /// <summary>Take its part down, the reading back in its row.</summary>
        void Release();
    }

    /// <summary>Use <paramref name="look"/>: build its part (once), let go of the previous one's, and watch its items.</summary>
    private void UseLook(MeterLook look)
    {
        if (look != _look)
        {
            _look = look;
            Release();
            _shown = Make(look);
            _band.Visibility = Visibility.Collapsed;
            _shown.Build();
        }

        WatchItems();
    }

    /// <summary>The look <paramref name="look"/> draws.</summary>
    private IMeterLook Make(MeterLook look) => look switch
    {
        MeterLook.Gauge or MeterLook.Ring => new Dial(this, half: look == MeterLook.Gauge),
        MeterLook.Item or MeterLook.GraphBehind or MeterLook.GraphUnder => new ItemReading(this, MeterSizing.GraphAt(look)),
        MeterLook.Rows => new Rows(this),
        MeterLook.Battery => new Battery(this),
        MeterLook.Signal => new Signal(this),
        _ => new Bare(),
    };

    /// <summary>Take down the last look's part, and put the reading back in its row.</summary>
    private void Release()
    {
        _items?.Dispose();
        _items = null;
        _itemList = [];
        _shown.Release();
        _shown = new Bare();

        if (!Children.Contains(_reading))
        {
            Children.Add(_reading);
        }

        _reading.HorizontalAlignment = HorizontalAlignment.Left;
        _reading.VerticalAlignment = VerticalAlignment.Top;
        _reading.Margin = Family.SideInset;
        SetRow(_reading, 0);
    }

    /// <summary>[S-6300] The items of a rows look, from the hub; nothing for the others.</summary>
    private void WatchItems()
    {
        if (!_shown.WantsItems || _detached || _frozen)
        {
            _items?.Dispose();
            _items = null;
            return;
        }

        if (_items is not null)
        {
            return;
        }

        if (_host.System is not { } hub)
        {
            Log.Warn(Scope, $"no system hub for {_kind}'s items");
            ShowItems(_part.WaitingItems, point: false);
            return;
        }

        _items = _part.WatchItems(hub, OnItems);

        if (_items?.Current is { } current)
        {
            // [S-2506] What is read so far.
            ShowItems(current, point: false);
        }
        else
        {
            // [S-15161] Nothing read yet (the hub's first read still out): the items as they will stand, each "--".
            ShowItems(_part.WaitingItems, point: false);
        }
    }

    private void OnItems(IReadOnlyList<MeterItem> items)
    {
        if (!_detached)
        {
            ShowItems(items, point: true);
        }
    }

    /// <summary>
    /// [S-6330] Put the items on their parts, at once; a different count is a different layout.
    /// <paramref name="point"/>: a new read.
    /// </summary>
    private void ShowItems(IReadOnlyList<MeterItem> items, bool point)
    {
        var recount = items.Count != _itemList.Count;
        _itemList = items;
        _shown.ShowItems(items, point);
        if (recount)
        {
            Lay();
        }
    }

    /// <summary>[S-11000] Place the atom's parts for the current area.</summary>
    private void Lay()
    {
        if (_area.IsMeasured)
        {
            LaySized();
        }
    }

    /// <summary>
    /// [S-11000] An atom's face in the box it is given, the same parts at every size ([S-2438]): a
    /// reading at 28 in its drawing. A
    /// larger card is a longer chart, a larger dial or wider rows, never more parts.
    /// </summary>
    private void LaySized()
    {
        _reading.Visibility = Visibility.Visible;
        _reading.Use(FamilyType.Big28);

        Padding = default;

        // The reading's content box: the side insets and the foot's, joined or alone ([S-12483]).
        var width = Math.Max(0, _area.Width - (2 * FamilySpace.Inset));
        var height = Math.Max(0, _area.Height - FamilySpace.Inset);
        _shown.Lay(width, height);
        Padding = new Thickness(0, Centring(width, height), 0, 0);
    }

    /// <summary>
    /// [S-12410] [S-12808] A reading's block is drawn at its natural size (its battery or bars up to their most): what a
    /// larger box has beyond it stands alike over and under it (the one block rule, <see cref="BlockLayout.Fill(double, double, double, double, LineInk, double, double)"/>,
    /// at its own size), the foot's inset kept under it, never huddled at the top, joined or alone ([S-12483]); a whole
    /// device pixel down. At its natural box this is none; a dial, rows or a scaled reading fill the box and take none. Padding on
    /// the view itself, never its alignment: the card measures the view's own box as its area ([S-663]).
    /// </summary>
    private double Centring(double width, double height)
    {
        var block = _shown.Block(width, height);
        if (!(block > 0))
        {
            return 0;
        }

        // A whole device pixel down (the one rounding token, LayoutMath.Pixel), so the picture's edges stand on pixels.
        var pixel = LayoutMath.Pixel(XamlRoot?.RasterizationScale ?? 0);
        var top = BlockLayout.Fill(width, height, 0, block, LineInk.None, least: 1, most: 1).Top;
        return Math.Floor((top / pixel) + 1e-9) * pixel;
    }

    /// <summary>[S-6330] A reading on the look's own part.</summary>
    private void PresentLook(MeterReading reading, ColourRole role) => _shown.Show(reading, role);

    /// <summary>The reading into a look's box: out of the view's own row first.</summary>
    private void Move(FrameworkElement element, Panel to)
    {
        Children.Remove(element);
        to.Children.Add(element);
    }

    /// <summary>A look's part in the row under the reading.</summary>
    private void Body(FrameworkElement body)
    {
        SetRow(body, 1);
        Children.Add(body);
    }

    /// <summary>No look yet (before the first config): the reading in its row, nothing beside it.</summary>
    private sealed class Bare : IMeterLook
    {
        public void Build()
        {
        }

        public void Release()
        {
        }
    }

    /// <summary>
    /// [S-6302] [S-6266] The gauge or the ring: the dial and the reading in one box, the reading inside it. [S-17844] One face
    /// scaled as one, up and down (WR-7, WR-14, owner 2026-11-19: "All together, scaled"): the dial at its natural diameter
    /// (<see cref="MeterSizing.DialNatural"/>) with the reading at 28 in its bowl or hole, the box drawn in the one block panel
    /// (<see cref="ReadingFit"/>) until one axis stops it, centred on the other ([S-14324], owner 2026-11-20: "Centred is
    /// fine"): the arc, the glyph, the number and its unit grow and shrink together.
    /// </summary>
    private sealed class Dial(MeterView view, bool half) : IMeterLook
    {
        private readonly ChartRing _dial = new(half: half);
        private readonly PictureBox _box = new();

        public ReadingFit Fit { get; } = new();

        public void Build()
        {
            SetRowSpan(Fit, 2);
            view.Move(view._reading, _box);
            view._reading.HorizontalAlignment = HorizontalAlignment.Center;
            view._reading.VerticalAlignment = half ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            view._reading.Margin = default;
            _box.Children.Insert(0, _dial);
            Fit.Parts.Add(_box);
            view.Children.Add(Fit);
        }

        public void Show(MeterReading reading, ColourRole role)
        {
            // [S-6302] The reading's own share, in the colour the history would have; [S-1941] the middle for a thing not here.
            _dial.Role(role);
            _dial.Show(Unavailable.Fraction(reading) ?? 0);
        }

        /// <summary>[S-17844] The face at its natural diameter for the kind's widest reading: the block scales it to the box.</summary>
        public void Lay(double width, double height)
        {
            var look = half ? MeterLook.Gauge : MeterLook.Ring;
            var face = MeterSizing.DialFace(look, MeterSizing.DialNatural(look, view.Worst));
            _box.Width = face.Width;
            _box.Height = face.Height;
            _dial.Visibility = Visibility.Visible;
        }

        public void Release()
        {
            view.Children.Remove(Fit);
            Fit.Parts.Remove(_box);
            _box.Children.Remove(view._reading);
            _box.Children.Remove(_dial);
        }
    }

    /// <summary>
    /// [S-17190] The reading as the item base's items (owner, 2026-12-08, his pick "A: device item": "Same anatomy as the
    /// device widgets: icon, name + detail line, big value right, bar under icon where there is a share. Fixed sizes, no giant
    /// icons."): one List item a reading (the network's two) of the device item's one size from the card's top edge, as an
    /// item's face draws it (<see cref="ItemFace"/>); the card lights as one (the view's <c>OpensLight</c>), the list's own
    /// light is off. [S-17603] With a graph (<paramref name="graph"/>): the same items on the item base's graphed face
    /// (<see cref="ItemGraphFace"/>), the series the hub already keeps (the history the meter's band loads) behind the item
    /// or under it, one series a reading (<see cref="MeterPart.GraphValue"/>), in the config's graph type ([S-17720]).
    /// </summary>
    private sealed class ItemReading(MeterView view, ItemGraphAt? graph) : IMeterLook
    {
        private readonly ItemGraphFace? _face = graph is { } at ? new ItemGraphFace(view._host, at) : null;
        private ItemList? _plain;

        private ItemList List => _face?.List ?? (_plain ??= new ItemList(view._host));

        private FrameworkElement Root => _face ?? (FrameworkElement)List;

        public void Build()
        {
            List.LightsItems = false;
            view.Children.Remove(view._reading);
            SetRowSpan(Root, 2);
            view.Children.Add(Root);
        }

        public void Show(MeterReading reading, ColourRole role)
        {
            if (view._standsAt is null)
            {
                Draw(view._part.Items(reading, role), role);
            }
        }

        public bool Moment(string value, string caption)
        {
            // The first item (the network's download) at the moment, its time in the detail's place.
            var items = view._part.Items(view._last ?? view._part.Waiting, ColourRole.Accent);
            if (items.Count == 0)
            {
                return true;
            }

            var split = ReadoutRules.Split(value);
            Draw([items[0] with { End = ItemEnd.Reading(split.Value, split.Unit), Subtitle = caption }, .. items.Skip(1)], ColourRole.Accent);
            return true;
        }

        private void Draw(IReadOnlyList<Item> items, ColourRole role)
        {
            var shape = ItemShape.Device with { Bar = items.Any(i => i.Bar is not null), Even = items.Count > 1 };
            var draw = new ItemDraw([], shape);
            if (_face is null)
            {
                List.Show(items, draw);
                return;
            }

            _face.Show(items, draw, Graphs(items.Count, role));
        }

        /// <summary>[S-17603] The meter's history as the items' graphs: its series' points the hub holds over the span.</summary>
        private IReadOnlyList<ItemGraph> Graphs(int items, ColourRole role)
        {
            var span = view._band.Capacity;
            var points = view._standIn ? Unavailable.History(span) : (IReadOnlyList<SeriesPoint>?)view._watch?.History(span) ?? [];
            var added = view._standIn ? points.Count : view._watch?.Added ?? points.Count;
            // [S-17721] One series a reading: what the kind draws of each point (its first value, an upload its second, a total both).
            var values = points.Select(view._part.GraphValue).ToArray();

            // The top the meter's own scale gives the span ([S-1124]: 100 % for a share, the peak doubled up from its floor for a
            // rate), so a graph says what the meter's history said. [S-17720] In the type the config says.
            var type = view._config is IChartLooks looks ? ChartLooks.Effective(looks) : ChartType.Area;
            return [new ItemGraph(values, null, 0, view._part.Scale.Ceiling(values, []), ItemGraphScale.Fixed, role, span, added, type)];
        }

        public void Lay(double width, double height)
        {
            if (_face is not null)
            {
                _face.Size(view._area);
            }
            else
            {
                List.Size(view._area);
            }
        }

        public void Release() => view.Children.Remove(Root);
    }

    /// <summary>
    /// [S-6304] [S-12807] [S-14810] Rows of items under the reading at their one size, the last the card's foot reaches cut by
    /// it. [S-14324] The reading's first ink stands on the content's top (WR-1: its figures, not its line's leading) and the
    /// first row right under its line (WR-2: no space over the first item).
    /// </summary>
    private sealed class Rows(MeterView view) : IMeterLook
    {
        private readonly SpreadStack _body = new();
        private readonly List<RowBlock> _rows = [];

        public bool WantsItems => true;

        public void Build() => view.Body(_body);

        public void ShowItems(IReadOnlyList<MeterItem> items, bool point)
        {
            while (_rows.Count > items.Count)
            {
                _body.Children.Remove(_rows[^1]);
                _rows.RemoveAt(_rows.Count - 1);
            }

            while (_rows.Count < items.Count)
            {
                var row = new RowBlock(RowKind.Fact, lead: 0);
                var made = new ChartBar();
                row.Meter(made, double.NaN);
                row.Tag = made;
                _rows.Add(row);
                _body.Children.Add(row);
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var known = item.Fraction is { } f && double.IsFinite(f);
                _rows[i].Show(item.Label ?? string.Empty, item.Value);
                _rows[i].Available = known;
                if (_rows[i].Tag is ChartBar bar)
                {
                    bar.Role(known ? MeterPlan.Role(item.Pressure, absent: false) : ColourRole.TextDisabled);
                    bar.Show(item.Fraction ?? 0);
                }
            }
        }

        public void Lay(double width, double height)
        {
            Stand();
            foreach (var row in _rows)
            {
                row.Visibility = Visibility.Visible;
                row.NameText.MaxWidth = width / 2;
            }
        }

        /// <summary>A reading shown: its ink may stand higher or lower (a placeholder's dashes), so it is stood again.</summary>
        public void Show(MeterReading reading, ColourRole role) => Stand();

        /// <summary>
        /// [S-14324] [S-17843] The reading's line on the head's whole cells (<see cref="MeterSizing.RowsHead"/>): its box ends
        /// where the first row starts (WR-1, WR-2: nothing between them), so the rows stand on whole cells at their one height
        /// (WR-6, WR-11) and the reading's first ink on the content's top within its figures' own leading.
        /// </summary>
        private void Stand()
        {
            var head = MeterSizing.RowsHead - FamilySpace.ContentTop;
            var margin = Family.SideInset with { Top = head - view._reading.Step.LineHeight };
            if (view._reading.Margin != margin)
            {
                view._reading.Margin = margin;
            }
        }

        public void Release() => view.Children.Remove(_body);
    }

    /// <summary>
    /// [S-6262] [S-14324] A reading over its picture (the battery, the signal bars), one block (WR-7, owner 2026-11-19: "All
    /// together, scaled"): the picture drawn at its natural size under the reading, 8 between them, and the two scaled up as
    /// one until their ink fills the content's height or the width stops them, standing centred on the other axis (owner,
    /// 2026-11-20: "Centred is fine"): the one block layout (<see cref="ReadingFit"/>), never a centring of the look's own.
    /// </summary>
    private abstract class Pictured : IMeterLook
    {
        protected Pictured(MeterView view, FrameworkElement picture)
        {
            View = view;
            Picture = picture;
            Picture.Margin = new Thickness(0, FamilySpace.S2, 0, 0);
        }

        protected MeterView View { get; }

        protected FrameworkElement Picture { get; }

        public ReadingFit Fit { get; } = new();

        public void Build()
        {
            SetRowSpan(Fit, 2);
            View.Children.Remove(View._reading);
            View._reading.Margin = default;
            Fit.Parts.Add(View._reading);
            Fit.Parts.Add(Picture);
            View.Children.Add(Fit);
        }

        public abstract void Show(MeterReading reading, ColourRole role);

        public void Release()
        {
            View.Children.Remove(Fit);
            Fit.Parts.Remove(View._reading);
            Fit.Parts.Remove(Picture);
        }
    }

    /// <summary>[S-14324] A picture in a block (the battery, the signal bars): it inks its whole box, its outline and its bars.</summary>
    private sealed partial class PictureBox : Grid, IInked
    {
        public LineInk Ink => LineInk.None;

        public bool IsRow => false;
    }

    /// <summary>[S-6262] The battery: its body (an outline of 2 in the secondary role, the one radius), the fill 4 inside the outline, the bolt, the cap.</summary>
    private sealed class Battery : Pictured
    {
        private readonly Border _fill;
        private readonly FontIcon _bolt;
        private readonly Grid _bodyBox;
        private readonly Border _cap;
        private readonly BatteryPicture _picture = MeterPlan.Picture(MeterSizing.BodyNatural);
        private double _charge;

        public Battery(MeterView view)
            : this(view, new Border { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(FamilySpace.S1) }, Family.Glyph(Glyphs.ChargingBolt, FamilyShape.Icon, ColourRole.TextPrimary), new Border { Width = MeterPlan.Cap, VerticalAlignment = VerticalAlignment.Center })
        {
        }

        private Battery(MeterView view, Border fill, FontIcon bolt, Border cap)
            : base(view, Body(fill, bolt, cap, out var box))
        {
            (_fill, _bolt, _cap, _bodyBox) = (fill, bolt, cap, box);

            // The picture at its natural size: the block scales it with the reading.
            _bodyBox.Width = _picture.BodyWidth;
            _bodyBox.Height = _picture.Height;
            _cap.Height = _picture.CapHeight;
            _cap.CornerRadius = Family.Round(MeterPlan.Cap, _picture.CapHeight);
            if (_picture.Bolt > 0)
            {
                _bolt.FontSize = _picture.Bolt;
                _bolt.Width = _picture.Bolt;
                _bolt.Height = _picture.Bolt;
            }
        }

        /// <summary>[S-1113] A battery fills from the left in every language, as Windows draws it: its body, then its cap.</summary>
        private static PictureBox Body(Border fill, FontIcon bolt, Border cap, out Grid box)
        {
            bolt.HorizontalAlignment = HorizontalAlignment.Center;
            bolt.Visibility = Visibility.Collapsed;
            box = new Grid
            {
                BorderThickness = new Thickness(FamilyShape.Stroke),
                CornerRadius = Family.Radius,
                Children = { fill, bolt },
            };
            SetColumn(cap, 1);
            return new PictureBox
            {
                FlowDirection = FlowDirection.LeftToRight,
                ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition { Width = GridLength.Auto } },
                Children = { box, cap },
            };
        }

        /// <summary>[S-6262] The charge at once in its role; no reading is an empty battery, no battery at all stands at the middle ([S-1941]).</summary>
        public override void Show(MeterReading reading, ColourRole role)
        {
            var outline = Family.Brush(reading.Absent ? ColourRole.TextDisabled : ColourRole.TextSecondary);
            _bodyBox.BorderBrush = outline;
            _cap.Background = outline;
            _fill.Background = Family.Brush(role);
            _bolt.Visibility = reading.Available && reading.Charging && _picture.Bolt > 0 ? Visibility.Visible : Visibility.Collapsed;

            var charge = Unavailable.Fraction(reading) ?? 0;
            if (!charge.Equals(_charge) || _fill.Width is not > 0 && charge > 0)
            {
                _charge = charge;
                _fill.Width = _picture.FillWidth(charge);
            }
        }
    }

    /// <summary>[S-6263] Four bars rising left to right, 4 apart, standing on one line, lit by the reading's latency.</summary>
    private sealed class Signal : Pictured
    {
        private readonly List<Border> _bars;
        private int _signal;
        private ColourRole _role = ColourRole.Accent;

        public Signal(MeterView view)
            : this(view, [])
        {
        }

        private Signal(MeterView view, List<Border> bars)
            : base(view, Bars(bars))
        {
            _bars = bars;
        }

        /// <summary>The bars at their natural size: the block scales them with the reading.</summary>
        private static PictureBox Bars(List<Border> bars)
        {
            var grid = new PictureBox { FlowDirection = FlowDirection.LeftToRight, ColumnSpacing = FamilySpace.S1 };
            var sizes = MeterPlan.SignalBars(double.PositiveInfinity, MeterSizing.SignalNatural);
            for (var i = 0; i < PingSignal.BarCount && i < sizes.Count; i++)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var bar = new Border
                {
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Background = Family.Brush(ColourRole.Track),
                    Width = sizes[i].Width,
                    Height = sizes[i].Height,
                    CornerRadius = sizes[i].Width >= 2 * FamilyShape.Radius ? Family.Radius : Family.Round(sizes[i].Width, sizes[i].Height),
                };
                SetColumn(bar, i);
                grid.Children.Add(bar);
                bars.Add(bar);
            }

            grid.Height = sizes.Count > 0 ? sizes[^1].Height : 0;
            return grid;
        }

        /// <summary>[S-6263] The bars the latency earns in the status role, the rest the track.</summary>
        public override void Show(MeterReading reading, ColourRole role)
        {
            _signal = PingSignal.Level(reading.Available ? reading.Value : null);
            _role = role;
            for (var i = 0; i < _bars.Count; i++)
            {
                _bars[i].Background = Family.Brush(i < _signal ? _role : ColourRole.Track);
            }
        }
    }
}
