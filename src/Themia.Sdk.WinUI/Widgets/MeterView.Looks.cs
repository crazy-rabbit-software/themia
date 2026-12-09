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
using Themia.Sdk.Bases.Gauge;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Gauge;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-6300] The meter's styles (<see cref="MeterLook"/>): a gauge, or the reading as the item base's item. The reading is the same Readout on the same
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

    /// <summary>
    /// [S-6300] One of the meter's looks: the part it draws beside the reading, and where the reading stands in it.
    /// </summary>
    private interface IMeterLook
    {
        /// <summary>Build its part into the view, the reading moved where it stands in it.</summary>
        void Build();

        /// <summary>[S-6330] A reading on its own part: a sweep, the item.</summary>
        void Show(MeterReading reading, ColourRole role)
        {
        }

        /// <summary>[S-11000] Its part laid in the content box (<paramref name="width"/> × <paramref name="height"/>, the insets' inside).</summary>
        void Lay(double width, double height)
        {
        }

        /// <summary>[S-12814] Hold the block the reading stands in at its scale (the gauge's) while a moment stands on it.</summary>
        void Hold(bool held)
        {
        }

        /// <summary>
        /// [S-11912] The reading standing at a moment pointed at on a chart: <paramref name="value"/> then, <paramref name="caption"/>
        /// its time; false where the view's own reading says it (every look but the item's).
        /// </summary>
        bool Moment(string value, string caption) => false;

        /// <summary>Take its part down, the reading back in its row.</summary>
        void Release();
    }

    /// <summary>Use <paramref name="look"/>: build its part (once) and let go of the previous one's.</summary>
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
    }

    /// <summary>The look <paramref name="look"/> draws.</summary>
    private IMeterLook Make(MeterLook look) => look switch
    {
        MeterLook.Gauge => new Dial(this),
        MeterLook.Item or MeterLook.GraphBehind or MeterLook.GraphUnder => new ItemReading(this, MeterSizing.GraphAt(look)),
        _ => new Bare(),
    };

    /// <summary>Take down the last look's part, and put the reading back in its row.</summary>
    private void Release()
    {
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
    /// reading at 28 in its drawing. A larger card is a larger dial, never more parts.
    /// </summary>
    private void LaySized()
    {
        _reading.Visibility = Visibility.Visible;
        _reading.Use(FamilyType.Big28);

        // The reading's content box: the side insets and the foot's, joined or alone ([S-12483]).
        var width = Math.Max(0, _area.Width - (2 * FamilySpace.Inset));
        var height = Math.Max(0, _area.Height - FamilySpace.Inset);
        _shown.Lay(width, height);
    }

    /// <summary>[S-6330] A reading on the look's own part.</summary>
    private void PresentLook(MeterReading reading, ColourRole role) => _shown.Show(reading, role);

    /// <summary>The reading into a look's box: out of the view's own row first.</summary>
    private void Move(FrameworkElement element, Panel to)
    {
        Children.Remove(element);
        to.Children.Add(element);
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
    /// [S-6302] [S-17860] The gauge: the gauge base (<see cref="GaugeView"/>), the reading's share on its arc and the reading
    /// with the kind's glyph in its bowl, one face scaled as one ([S-17844]).
    /// </summary>
    private sealed class Dial(MeterView view) : IMeterLook
    {
        private readonly GaugeView _gauge = new();

        public void Build()
        {
            view.Children.Remove(view._reading);
            SetRowSpan(_gauge, 2);
            _gauge.Use(new GaugeSpec(view.Worst));
            view.Children.Add(_gauge);
        }

        public void Show(MeterReading reading, ColourRole role)
        {
            if (view._standsAt is not null)
            {
                return;
            }

            // [S-6302] The reading's own share, in the colour the history would have; [S-1941] the middle for a thing not here.
            var split = ReadoutRules.Split(reading.Primary);
            _gauge.Show(new GaugeFill(
                Unavailable.Fraction(reading) ?? 0,
                split.Value,
                split.Unit,
                view.Lead(reading),
                Role: role,
                ValueRole: reading.Available ? ColourRole.TextPrimary : ColourRole.TextDisabled,
                GlyphRole: role is ColourRole.Caution or ColourRole.Critical ? role : ColourRole.TextSecondary));
        }

        /// <summary>[S-11914] The moment's value in the bowl, its time beside it; the arc stays at the reading's.</summary>
        public bool Moment(string value, string caption)
        {
            var split = ReadoutRules.Split(value);
            var last = view._last ?? view._part.Waiting;
            var role = MeterPlan.Role(view._part.PressureOf(last), last.Absent);
            _gauge.Show(new GaugeFill(Unavailable.Fraction(last) ?? 0, split.Value, split.Unit, Role: role, Aside: caption));
            return true;
        }

        public void Hold(bool held) => _gauge.Hold = held;

        public void Release() => view.Children.Remove(_gauge);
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
}
