using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-12835] [S-16959] A list's face with nothing in it (owner, 2026-11-19, WR-10: "No data, no account, not set up, offline: the
/// widget keeps its face (its graph, its rows, its month, its reading as "--") and says why in a compact line"; 2026-12-10,
/// WR-41: "Inside first item"): the rows the list keeps a place for, each the list's own row (the item base's row in the
/// density its pitch is, standing as a <see cref="RowBlock"/>'s face as a kit list's rows do, [S-17332]) as a placeholder, the
/// kind's glyph and "--" for its name and its value (<see cref="ItemStateRows"/>); with a state the first carries it, its
/// sentence its detail line and its way out the button at its end. [S-14810] At the list's one row size (their edges on whole
/// device pixels), from the slot's top, touching, as many as the room reaches, the last cut by the card's foot; each one of
/// the list's items (a Row block marks itself), so the face is judged as the list's rows are. Only the first takes the
/// pointer, for its button and its tooltip: a row to come, not a control.
/// </summary>
public sealed partial class EmptyRows : Panel
{
    private readonly IWidgetHost _host;
    private readonly List<(RowBlock Row, ItemView Face)> _rows = [];
    private ItemDensity? _density;
    private double _pitch = double.NaN;
    private double _first = double.NaN;
    private double _room;
    private string _glyph = string.Empty;
    private ItemListState? _state;

    public EmptyRows(IWidgetHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));

        // Stretched: the slot's height is the room the rows fill (it asks for none itself).
        VerticalAlignment = VerticalAlignment.Stretch;
        SizeChanged += (_, args) => Room(args.NewSize.Height);
    }

    /// <summary>The list's row pitch (its rows' height as laid); unset, a one-line row's optimal on the card's grid.</summary>
    public double Pitch
    {
        get => _pitch;
        set
        {
            if (!value.Equals(_pitch))
            {
                _pitch = value;
                Fill();
            }
        }
    }

    /// <summary>
    /// [S-14811] The first row's own height where it stands in another row's place than the list's first (a check list's add
    /// row's); unset (NaN): the pitch.
    /// </summary>
    public double FirstHeight
    {
        get => _first;
        set
        {
            if (!value.Equals(_first))
            {
                _first = value;
                Fill();
            }
        }
    }

    /// <summary>[S-12813] What a row with nothing in it says for its name and its value: the family's default.</summary>
    public const string Placeholder = "--";

    /// <summary>The rows shown now.</summary>
    public int Count => _rows.Count;

    /// <summary>
    /// [S-16959] Show the rows as placeholders of the kind's <paramref name="glyph"/>, the first carrying
    /// <paramref name="state"/> (null: the plain rows, the card's own Set up line saying why).
    /// </summary>
    public void Show(string glyph, ItemListState? state)
    {
        _glyph = glyph ?? throw new ArgumentNullException(nameof(glyph));
        _state = state;
        Fill();
    }

    /// <summary>[S-12835] [S-14810] How many rows of <paramref name="pitch"/> <paramref name="room"/> reaches: the last cut by its end.</summary>
    public static int Reaches(double room, double pitch)
        => !double.IsFinite(room) || !double.IsFinite(pitch) || pitch <= 0 || room <= LayoutMath.Tolerance ? 0 : (int)Math.Ceiling((room - LayoutMath.Tolerance) / pitch);

    /// <summary>
    /// [S-16959] How many rows <paramref name="room"/> reaches when the first is <paramref name="first"/> tall and the rest
    /// <paramref name="pitch"/>: the last cut by its end.
    /// </summary>
    public static int Reaches(double room, double first, double pitch)
        => !double.IsFinite(room) || room <= LayoutMath.Tolerance ? 0 : 1 + Reaches(room - first, pitch);

    /// <summary>The room under what stands over the rows (the panel's slot): the rows follow it.</summary>
    public void Room(double height)
    {
        _room = double.IsFinite(height) ? Math.Max(0, height) : 0;
        Fill();
    }

    /// <summary>The panel asks for no height of its own: it takes the slot it is given and stands its rows in it.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        for (var i = 0; i < _rows.Count; i++)
        {
            _rows[i].Row.Measure(new Windows.Foundation.Size(width, _rows[i].Row.Height));
        }

        return new Windows.Foundation.Size(width, 0);
    }

    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
    {
        // [S-14810] Each row its one fixed size from the slot's top, its edges on whole device pixels; the last cut by the slot.
        for (var i = 0; i < _rows.Count; i++)
        {
            var (top, height) = Place(i);
            _rows[i].Row.Arrange(new Windows.Foundation.Rect(0, top, finalSize.Width, height));
        }

        return finalSize;
    }

    /// <summary>[S-14810] Where row <paramref name="index"/> stands and how tall: the first its own, the rest at the pitch after it.</summary>
    private (double Top, double Height) Place(int index)
    {
        var scale = XamlRoot?.RasterizationScale ?? 1;
        var first = new RowReach(FirstShown, 1, scale).Height(0);
        if (index == 0)
        {
            return (0, first);
        }

        var rest = new RowReach(PitchShown, Math.Max(1, _rows.Count - 1), scale);
        return (first + rest.Start(index - 1), rest.Height(index - 1));
    }

    /// <summary>[S-14810] The rows' one size: the list's pitch; unset, a one-line row's optimal on the card's grid.</summary>
    private double PitchShown => double.IsFinite(_pitch) && _pitch > 0 ? _pitch : LineRules.EdgeRow(ItemGrids.Of(this));

    /// <summary>[S-14811] The first row's size: its own where set, else the pitch.</summary>
    private double FirstShown => double.IsFinite(_first) && _first > 0 ? _first : PitchShown;

    /// <summary>
    /// [S-17330] The density whose row the pitch is (a Compact row's 30, a Dense row's 40, a Regular row's 60 on the default grid),
    /// else by the lines the pitch holds (a kit plan's two-line rows: Dense), so each placeholder is the list's row.
    /// </summary>
    private ItemDensity DensityShown
    {
        get
        {
            var grid = ItemGrids.Of(this);
            foreach (var density in new[] { ItemDensity.Compact, ItemDensity.Dense, ItemDensity.Regular })
            {
                if (Math.Abs(ItemSize.Optimal(ItemLayout.RowNatural(density), grid) - PitchShown) <= LayoutMath.Tolerance)
                {
                    return density;
                }
            }

            return PitchShown < ItemSize.Optimal(FamilyShape.RowHeight(2), grid) - LayoutMath.Tolerance ? ItemDensity.Compact
                : PitchShown < ItemSize.Optimal(ItemLayout.RowNatural(ItemDensity.Regular), grid) - LayoutMath.Tolerance ? ItemDensity.Dense
                : ItemDensity.Regular;
        }
    }

    private void Fill()
    {
        // [S-14810] As many as the room reaches, the last cut by the slot's end.
        var count = Reaches(_room, FirstShown, PitchShown);
        var density = DensityShown;
        if (_density != density)
        {
            Clear();
            _density = density;
        }

        while (_rows.Count > count)
        {
            var (row, face) = _rows[^1];
            face.Acted -= OnActed;
            Children.Remove(row);
            _rows.RemoveAt(_rows.Count - 1);
        }

        while (_rows.Count < count)
        {
            // [S-17332] The item base's row in the density, standing as a Row block's face, as a kit list's rows are drawn.
            var face = new ItemView(_host, ItemDensities.Style(density), ItemBarAt.Value);
            var row = new RowBlock(RowKind.List, 0);
            row.Face(face, face.TitleText, ItemLayout.LeadSide(density));
            face.Acted += OnActed;
            _rows.Add((row, face));
            Children.Add(row);
        }

        var items = _state is { } state ? ItemStateRows.Rows(state, count) : ItemStateRows.Plain(_glyph, count);
        for (var i = 0; i < _rows.Count; i++)
        {
            var (row, face) = _rows[i];
            var height = Place(i).Height;
            if (!row.Height.Equals(height))
            {
                row.Height = height;
            }

            face.Show(items[i], new ItemDraw([], default));

            // Only the first takes the pointer, for its button and its tooltip; nothing lights.
            row.IsHitTestVisible = i == 0 && _state is not null;
        }

        InvalidateMeasure();
        InvalidateArrange();
    }

    /// <summary>Take every row down: they are made again in another density.</summary>
    private void Clear()
    {
        foreach (var (row, face) in _rows)
        {
            face.Acted -= OnActed;
            Children.Remove(row);
        }

        _rows.Clear();
    }

    /// <summary>[S-16959] The first row's button: the state's way out.</summary>
    private void OnActed(ItemView face)
    {
        if (_rows.Count > 0 && ReferenceEquals(_rows[0].Face, face) && _state?.Action is { } action)
        {
            action.Run();
        }
    }
}
