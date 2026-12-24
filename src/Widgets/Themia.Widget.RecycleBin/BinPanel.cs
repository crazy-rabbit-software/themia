using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.Core.Geometry;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.RecycleBin;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21694] [S-21695] The Recycle Bin's texts and its two lists where <see cref="BinCard.Lay"/> puts them; it decides nothing of its own.
/// The lists (<paramref name="largest"/>, <paramref name="last"/>) are the view's, this fills them for the room they get.
/// </summary>
internal sealed partial class BinPanel(ItemList largest, ItemList last) : PlacedPanel
{
    private readonly Dictionary<BinPart, TextBlock> _texts = [];
    private readonly Dictionary<BinPart, (string Text, string Unit, TypeStep Step, BinSide Side, ColourRole Role)> _said = [];
    private readonly TextRuler _ruler = new();
    private readonly FontIcon _mark = Family.Glyph(Glyphs.RecycleBin, BinCard.MarkSide, ColourRole.TextSecondary);

    /// <summary>What the card says; null before it is first told.</summary>
    private BinWords? _words;

    private IReadOnlyList<RecycleBinItem> _items = [];
    private DateTimeOffset _now;

    /// <summary>The rows are to be made again; what they were last made for: the rows the first of two lists begins, null for one list.</summary>
    private bool _due = true;
    private int? _fit;

    /// <summary>The boxes the lists stand in, as last laid; none for a list that is not shown.</summary>
    private readonly Dictionary<ItemList, GraphBox> _lists = [];

    private WidgetArea _area;
    private bool _bare;

    /// <summary>A list came, went or moved: the grounds of its rows did too.</summary>
    public event Action? ListsMoved;

    /// <summary>[S-21698] Whether the card, as last laid, lights as one item.</summary>
    public bool LightsWhole { get; private set; } = true;

    /// <summary>The lists shown now, from left to right.</summary>
    public IReadOnlyList<ItemList> Lists => [.. new[] { largest, last }.Where(_lists.ContainsKey)];

    /// <summary>[S-20054] On no card, the boxes of the rows in this panel's DIPs, each row's own ground; null for the card's one.</summary>
    public IReadOnlyList<DipRect>? Grounds
    {
        get
        {
            List<DipRect>? boxes = null;
            foreach (var (list, box) in _lists)
            {
                if (list.Grounds is { } own)
                {
                    (boxes ??= []).AddRange(own.Select(r => new DipRect(box.X + r.X, box.Y + r.Y, r.Width, r.Height)));
                }
            }

            return boxes;
        }
    }

    /// <summary>Say <paramref name="words"/> and list <paramref name="items"/>, their ages as of <paramref name="now"/>.</summary>
    public void Show(BinWords words, IReadOnlyList<RecycleBinItem> items, DateTimeOffset now)
    {
        (_words, _items, _now, _due) = (words, items, now, true);
        Again();
    }

    /// <summary>The whole card, its title bar included (what the forms are chosen by), and whether it stands on no card.</summary>
    public void In(WidgetArea card, bool bare)
    {
        if (_area != card || _bare != bare)
        {
            (_area, _bare) = (card, bare);
            Again();
        }
    }

    private double Card => _area.IsMeasured ? _area.Height : 0;

    protected override void Lay(double width, double height)
    {
        var before = new Dictionary<ItemList, GraphBox>(_lists);
        _lists.Clear();
        if (_words is { } words)
        {
            var places = BinCard.Lay(width, Math.Max(height, Card), height, words, _ruler.Wide, _bare);
            LightsWhole = BinCard.LightsWhole(places);
            foreach (var place in places)
            {
                if (place.Part is BinPart.Largest or BinPart.Last)
                {
                    _lists[place.Part == BinPart.Largest ? largest : last] = place.Box;
                }
                else if (place.Part == BinPart.Mark)
                {
                    // The icon has a box of its own: letters smaller than it would be cut.
                    _mark.FontSize = _mark.Width = _mark.Height = place.Box.Height;

                    Put(_mark, place.Box);
                }
                else
                {
                    Put(Text(place, words), place.Box);
                }
            }
        }

        if (_lists.TryGetValue(largest, out var first))
        {
            Fill(_lists.ContainsKey(last) ? BinCard.Fit(first.Height, _bare) : null);
        }

        foreach (var (list, box) in _lists)
        {
            if (!before.TryGetValue(list, out var was) || was != box)
            {
                list.Size(_area with { Width = box.Width, Height = box.Height });
            }

            Put(list, box);
        }

        if (before.Count != _lists.Count || before.Any(b => !_lists.TryGetValue(b.Key, out var box) || box != b.Value))
        {
            ListsMoved?.Invoke();
        }
    }

    /// <summary>The rows, made again only where what they say or how the two lists part them changed.</summary>
    private void Fill(int? fit)
    {
        if (!_due && _fit == fit)
        {
            return;
        }

        (_due, _fit) = (false, fit);
        var rows = BinRows.Of(Strings.Current, _items, fit, _now);
        var draw = new ItemDraw([], BinRows.Shape(two: fit is not null));
        largest.Show(rows.Largest, draw);
        last.Show(rows.Last, draw);
    }

    /// <summary>The part's text, written only where it says or looks other than it did: a write in every pass would measure without end.</summary>
    private TextBlock Text(BinPlace place, BinWords words)
    {
        if (!_texts.TryGetValue(place.Part, out var text))
        {
            _texts[place.Part] = text = Family.Text(place.Step);
            Family.Figures(text);
        }

        var said = (Words(place), place.Unit, place.Step, place.Side, Role(place, words));
        if (_said.TryGetValue(place.Part, out var before) && before == said)
        {
            return text;
        }

        _said[place.Part] = said;
        Family.Step(text, place.Step);
        text.TextAlignment = place.Side switch
        {
            BinSide.Middle => TextAlignment.Center,
            BinSide.Right => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        text.Foreground = Family.Brush(Role(place, words));
        text.Inlines.Clear();
        text.Inlines.Add(Family.Run(place.Step, Role(place, words), Words(place)));
        if (place.Unit.Length > 0)
        {
            text.Inlines.Add(Family.Run(BinCard.Unit(place.Step), ColourRole.TextSecondary, place.Unit));
        }

        return text;
    }

    private static string Words(BinPlace place) => place.Part switch
    {
        BinPart.Message when place.Text.Length == 0 => RecycleBinStr.RecycleBin_EmptySentence.Text(),
        BinPart.LargestHead => RecycleBinStr.RecycleBin_Largest.Text(),
        BinPart.LastHead => RecycleBinStr.RecycleBin_DeletedLast.Text(),
        _ => place.Text,
    };

    /// <summary>The size is the answer and leads; a word in its place, the count and the context follow it.</summary>
    private ColourRole Role(BinPlace place, BinWords words) => place.Part switch
    {
        BinPart.Figure => words.Quiet ? ColourRole.TextSecondary : ColourRole.TextPrimary,
        BinPart.Number => words.Least.Length > 0 ? ColourRole.TextPrimary : ColourRole.TextSecondary,

        // Over the size the name is its label; beside it, the line's first word.
        BinPart.Name => place.Step == FamilyType.Caption && Card >= CardForms.Head ? ColourRole.TextSecondary : ColourRole.TextPrimary,
        BinPart.Message => ColourRole.TextTertiary,
        _ => ColourRole.TextSecondary,
    };
}
