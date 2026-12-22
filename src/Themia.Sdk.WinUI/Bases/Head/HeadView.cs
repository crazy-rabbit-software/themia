using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.System;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-18800] [S-18803] The head base's view: the fence's title bar as it was built, for every kind that has one (fence, folder,
/// contacts, email, tasks; owner, 2026-12-17, WR-108). One row on the card's top edge, its height the kind's
/// (<see cref="HeadLayout.Height"/>, a fence's its display's grid rows): the title in Body Strong at the 12 side inset, cut with
/// an ellipsis, the kind's own parts after it (<see cref="Trail"/>: a fence's count and chevron, a folder's ring, git badge
/// and buttons), the search icon at its right end with its glyph on the inset, a hairline at its foot. The icon turns the
/// head into the search input: the one inline box (<see cref="InlineBox"/>) stands in the title's own box, in its type, so the
/// row keeps its height and nothing under it moves ([S-13950]), and the icon into the cross that ends it ([S-20110]); Escape, the cross or a box left empty closes it and
/// empties the search (<see cref="HeadSearch"/>). The same box renames the title where the kind lets it (<see cref="Rename"/>).
/// The sources' state (the kit's problem glyph and ring) stands in the row before the search icon (<see cref="KitStatus"/>),
/// the title ending before it.
/// </summary>
public sealed partial class HeadView : Grid, IStatusRoom
{
    private readonly TextBlock _title = Family.Text(FamilyType.BodyStrong);
    private readonly Border _trail = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _search;
    private readonly FontIcon _glyph;
    private readonly Rectangle _divider = new() { Height = FamilyShape.Hairline, VerticalAlignment = VerticalAlignment.Bottom };
    private readonly HeadSearch _state = new();

    /// <summary>The box standing in the title's place while it does: the search's or a rename's.</summary>
    private InlineBox? _box;

    /// <summary>The open box renames the title (else it searches).</summary>
    private Action<string?>? _renamed;

    public HeadView()
    {
        Padding = new Thickness(HeadLayout.Side, 0, HeadLayout.Side, 0);
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _title.VerticalAlignment = VerticalAlignment.Center;
        _title.TextTrimming = TextTrimming.CharacterEllipsis;
        _title.TextWrapping = TextWrapping.NoWrap;
        _title.DoubleTapped += (_, args) =>
        {
            if (Renames is { } rename && _box is null)
            {
                args.Handled = true;
                rename();
            }
        };
        Children.Add(_title);

        SetColumn(_trail, 1);
        Children.Add(_trail);

        _search = ToolLine.Button(_state.Glyph, Str.Kit_HeadSearch.Text(), Press);
        _search.PointerPressed += (_, _) => _state.Down();
        _glyph = (FontIcon)_search.Child;
        _glyph.Name = InlineFit.SearchName;
        _search.VerticalAlignment = VerticalAlignment.Center;
        _search.Margin = new Thickness(0, 0, -HeadLayout.ButtonOverhang, 0);
        SetColumn(_search, 2);
        Children.Add(_search);

        _divider.Fill = Family.Brush(ColourRole.Track);
        SetColumnSpan(_divider, 3);
        Children.Add(_divider);

        // Clear, not null: the row takes presses (the card's move, a fence's roll-up).
        Background = Family.Brush(ColourRole.Clear);
        Height = HeadLayout.NaturalBand;
        ItemMark.Mark(this);
    }

    /// <summary>The title: the kind's own words (a fence's name, a folder's, a list's).</summary>
    public string Title
    {
        get => _title.Text;
        set => _title.Text = value ?? string.Empty;
    }

    /// <summary>The title's words: what the search and a rename stand in for.</summary>
    public TextBlock Words => _title;

    /// <summary>The search icon (the kit's status stands before it).</summary>
    public FrameworkElement SearchButton => _search;

    /// <summary>
    /// The kind's own parts after the title (a fence's count and chevron, a folder's <see cref="LineParts"/>), standing
    /// before the search icon. A <see cref="LineParts"/> folds to the row's width as on a tool line, the title cut last.
    /// </summary>
    public FrameworkElement? Trail
    {
        get => _trail.Child as FrameworkElement;
        set
        {
            _trail.Child = value;
            if (value is LineParts parts)
            {
                parts.Overhangs = false;
                parts.Changed += InvalidateMeasure;
            }

            InvalidateMeasure();
        }
    }

    /// <summary>[S-18800] The row's height: the kind's head band (whole grid cells), a fence's its display's title rows.</summary>
    public double Band
    {
        set
        {
            if (double.IsFinite(value) && value >= 0 && Height != value)
            {
                Height = value;
            }
        }
    }

    /// <summary>
    /// [S-19904] Whether the row runs from the card's edge to its edge with no side inset (owner, 2026-12-22, WR-118: "the header
    /// is also off when there is a space in the items. then the header should go edge to edge without any padding"): over
    /// items that stand apart as cards of their own the head has no card under it, so its title begins on the card's left
    /// edge, its search icon's glyph ends on the right edge and its hairline runs from edge to edge, in line with the items'
    /// cards (<see cref="HeadLayout.SideInset"/>). False (the default): the fence's 12 inset. A list's head follows its list
    /// (<see cref="Over"/>).
    /// </summary>
    private bool EdgeToEdge
    {
        get => _edgeToEdge;
        set
        {
            if (_edgeToEdge != value)
            {
                _edgeToEdge = value;
                var side = HeadLayout.SideInset(value);
                Padding = new Thickness(side, 0, side, 0);
                InvalidateMeasure();
            }
        }
    }

    private bool _edgeToEdge;

    /// <summary>
    /// [S-20061] The head stands over <paramref name="list"/>, the one rule for every item list with a head (contacts, email):
    /// edge to edge ([S-19904]) while the items stand apart as cards of their own (<see cref="ItemList.Apart"/>), at its inset
    /// while they touch, followed as the list's arrangement and its ground change.
    /// </summary>
    public void Over(ItemList list)
    {
        ArgumentNullException.ThrowIfNull(list);
        EdgeToEdge = list.Apart;
        list.GroundsChanged += () => EdgeToEdge = list.Apart;
    }

    /// <summary>The hairline at the row's foot (a rolled-up fence has none).</summary>
    public bool Divided
    {
        set => _divider.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Whether the search icon is there (a picture of a fence still drawing its sample shows it too).</summary>
    public bool Searchable
    {
        set
        {
            _search.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            if (!value)
            {
                CloseSearch();
            }
        }
    }

    // ---- the search ([S-18803]) -----------------------------------------------------------------

    /// <summary>Whether the search input stands in the title's place.</summary>
    public bool Searching => _state.Open;

    /// <summary>What the search holds (empty: the kind shows everything).</summary>
    public string Query => _state.Query;

    /// <summary>The search's words changed (typed, or emptied by its closing): the kind filters its items again.</summary>
    public event Action<string>? Searched;

    /// <summary>Enter or Down in the search: the first item found takes the cursor (the kind's; null: nothing).</summary>
    public Action? PickFirst { get; set; }

    /// <summary>The text input the surface must hand over while a box has the keys (<c>IWidgetSurface.RequestTextInput</c>).</summary>
    public Action<bool>? Keys { get; set; }

    /// <summary>[S-18803] [S-20111] The button: the magnifier opens the search (the keys in it), the cross ends it.</summary>
    private void Press()
    {
        // The state's own say on what the tap means; the box follows it.
        if (_renamed is not null || !_state.Press())
        {
            return;
        }

        if (_state.Open)
        {
            ShowSearch(string.Empty, takeKeys: true);
        }
        else
        {
            SearchClosed();
        }
    }

    /// <summary>
    /// [S-18803] Open the search with <paramref name="text"/> in it: the box in the title's place; <paramref name="takeKeys"/>
    /// puts the keys in it (a picture's state holds it open without them).
    /// </summary>
    public void OpenSearch(string text, bool takeKeys)
    {
        if (_renamed is null && _state.OpenIt())
        {
            ShowSearch(text, takeKeys);
        }
    }

    /// <summary>The search just opened: its box in the title's place, the cross on the button.</summary>
    private void ShowSearch(string text, bool takeKeys)
    {
        var box = Box(string.Empty);
        box.PlaceholderText = Str.Kit_HeadSearch.Text();
        box.TextChanged += (_, _) =>
        {
            if (_state.Typed(box.Text))
            {
                Searched?.Invoke(_state.Query);
            }
        };
        box.KeyDown += (_, args) =>
        {
            switch (args.Key)
            {
                case VirtualKey.Escape:
                    args.Handled = true;
                    CloseSearch();
                    break;
                case VirtualKey.Enter or VirtualKey.Down when PickFirst is not null:
                    args.Handled = true;
                    PickFirst();
                    break;
            }
        };
        box.GotFocus += (_, _) => Keys?.Invoke(true);
        box.LostFocus += (_, _) =>
        {
            Keys?.Invoke(false);
            if (_state.Left(box.Text))
            {
                SearchClosed();
            }
        };

        Show(box, takeKeys);
        SaySearch();

        if (text.Length > 0)
        {
            box.Text = text;
        }
    }

    /// <summary>[S-18803] Close the search: the title back where it stood, the search emptied.</summary>
    public void CloseSearch()
    {
        if (_state.Close())
        {
            SearchClosed();
        }
    }

    /// <summary>The search just closed: the title back, the magnifier on the button, every item shown again.</summary>
    private void SearchClosed()
    {
        StandOut();
        Searched?.Invoke(string.Empty);
    }

    // ---- the rename ([S-18802]) -----------------------------------------------------------------

    /// <summary>
    /// [S-18802] What a double-click on the title does where the kind lets it be renamed (its own <see cref="Rename"/>, the
    /// card menu's Rename the same); null: the title is not renamed here (a folder's name is the file system's).
    /// </summary>
    public Action? Renames { get; set; }

    /// <summary>Whether the title's rename box stands open.</summary>
    public bool Renaming => _renamed is not null;

    /// <summary>
    /// [S-18802] The title becomes a box holding <paramref name="current"/>, all of it selected: Enter or the box losing the keys
    /// keeps what it holds (<paramref name="done"/> with the words), Escape takes it back (<paramref name="done"/> with null). A
    /// search open is closed first. <paramref name="takeKeys"/>: a picture's state holds it open without the keys.
    /// </summary>
    public void Rename(string current, Action<string?> done, bool takeKeys = true)
    {
        ArgumentNullException.ThrowIfNull(done);
        if (_renamed is not null)
        {
            return;
        }

        CloseSearch();
        _renamed = done;
        var box = Box(current ?? string.Empty);
        box.MaxLength = HeadLayout.MaxTitle;
        box.KeyDown += (_, args) =>
        {
            if (args.Key == VirtualKey.Enter)
            {
                args.Handled = true;
                EndRename(box.Text);
            }
            else if (args.Key == VirtualKey.Escape)
            {
                args.Handled = true;
                EndRename(null);
            }
        };
        box.GotFocus += (_, _) => Keys?.Invoke(true);
        box.LostFocus += (_, _) => EndRename(box.Text);
        box.Loaded += (_, _) => box.SelectAll();
        Show(box, takeKeys);
    }

    /// <summary>Close the rename box: <paramref name="kept"/> the words kept, null taken back.</summary>
    public void EndRename(string? kept)
    {
        if (_renamed is not { } done)
        {
            return;
        }

        _renamed = null;
        StandOut();
        done(kept);
    }

    // ---- the box in the title's place ([S-13950]) -----------------------------------------------------

    private InlineBox Box(string text) => new(_title, text) { IsSpellCheckEnabled = false };

    private void Show(InlineBox box, bool takeKeys)
    {
        _box = box;
        box.StandIn();
        if (takeKeys)
        {
            box.TakeKeys();
        }
    }

    /// <summary>The title back in its place, the keys let go.</summary>
    private void StandOut()
    {
        if (_box is { } box)
        {
            _box = null;
            box.StandOut();
            Keys?.Invoke(false);
        }

        SaySearch();
    }

    /// <summary>
    /// [S-20110] The button says what a tap does now, from the search's state alone: the magnifier and "Search", or the cross
    /// and "Close search". The glyph changes in its own box, so the button keeps its size, place and fills (WR-12).
    /// </summary>
    private void SaySearch()
    {
        _glyph.Glyph = _state.Glyph;
        UiLanguage.Mirrored(_glyph);
        ToolLine.Retip(_search, (_state.Open ? Str.Kit_HeadCloseSearch : Str.Kit_HeadSearch).Text());
    }

    /// <summary>The words again in the language now current.</summary>
    public void Relabel()
    {
        SaySearch();
        if (_box is { } box && _renamed is null)
        {
            box.PlaceholderText = Str.Kit_HeadSearch.Text();
        }
    }

    /// <summary>
    /// [S-18801] Stand a kind's message (its state panel, the message base in place of its list) in the body under a head:
    /// the message base lifts itself onto a card's top edge (<see cref="ListEdge"/>), which under a head is the head's band,
    /// so the panel stands the inset lower and the message begins at the head's foot.
    /// </summary>
    public static void Under(FrameworkElement state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Margin = new Thickness(0, FamilySpace.Inset, 0, 0);
    }

    // ---- the row ------------------------------------------------------------------------------------

    /// <summary>[S-18800] The kit's status stands in the row before the search icon; the title ends before it.</summary>
    public void StatusRoom(double width)
    {
        KitStatus.Before(this, width > 0 ? _search : null);
        var margin = new Thickness(0, 0, double.IsFinite(width) ? Math.Max(0, width) : 0, 0);
        if (_trail.Margin != margin)
        {
            _trail.Margin = margin;
        }
    }

    /// <summary>[S-6710] A trail of line parts folds to the row's width as a tool line's does; the gap before the icon follows the trail's end.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        var overhang = HeadLayout.Overhang(_edgeToEdge);
        var search = _search.Visibility == Visibility.Visible ? FamilyShape.LineButton - overhang : 0;
        if (Trail is LineParts parts && double.IsFinite(availableSize.Width))
        {
            // The parts end before the search icon, not on the inset: a last button keeps the padding a tool line lets run past
            // it, a last label the gap before the icon, both the overhang; uncounted, the title was cut beside a part that stayed.
            var room = availableSize.Width - Padding.Left - Padding.Right - search - _trail.Margin.Right - HeadLayout.ButtonOverhang;
            parts.Fold(Math.Max(0, room), TitleWidth());
        }

        var afterButton = Trail is LineParts { EndsInButton: true };
        var hasTrail = Trail is { Visibility: Visibility.Visible } trail && (trail is not LineParts lp || lp.Any);
        var gap = hasTrail ? HeadLayout.GapBeforeSearch(afterButton) : HeadLayout.PartGap - HeadLayout.ButtonOverhang;
        var margin = new Thickness(Math.Max(0, gap), 0, -overhang, 0);
        if (_search.Margin != margin)
        {
            _search.Margin = margin;
        }

        return base.MeasureOverride(availableSize);
    }

    /// <summary>The title's whole width, as it would stand with room to spare.</summary>
    private double TitleWidth()
    {
        if (_title.Text.Length == 0)
        {
            return 0;
        }

        var copy = new TextBlock { Text = _title.Text, FontSize = _title.FontSize, FontWeight = _title.FontWeight, FontFamily = _title.FontFamily };
        copy.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return copy.DesiredSize.Width;
    }
}
