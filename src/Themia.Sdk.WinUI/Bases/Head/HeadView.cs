using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;
using Windows.System;

namespace Themia.Sdk.WinUI.Bases.Head;

/// <summary>
/// [S-18800] [S-18803] The head base's view: the fence's title bar as it was built, for every kind that has one (fence, folder,
/// contacts, email, tasks and every list since; owner, 2026-12-17, WR-108). A kind never places one: its <see cref="HeadFrame"/>
/// does, on the card's top edge or its foot ([S-20290]). One row, its height the kind's
/// (<see cref="HeadLayout.Height"/>, a fence's its display's grid rows): the title in Body Strong at the 12 side inset, cut with
/// an ellipsis, the kind's own parts after it (<see cref="Trail"/>: a folder's ring, git badge
/// and buttons), the search icon at its right end with its glyph on the inset, a hairline at its foot. The icon turns the
/// head into the search input: the one inline box (<see cref="InlineBox"/>) stands in the title's own box, in its type, so the
/// row keeps its height and nothing under it moves ([S-13950]), and the icon into the cross that ends it ([S-20110]); Escape, the cross or a box left empty closes it and
/// empties the search (<see cref="HeadSearch"/>). The same box renames the title where the kind lets it (<see cref="Rename"/>).
/// The sources' state (the kit's problem glyph and ring) stands in the row before the search icon (<see cref="KitStatus"/>),
/// the title ending before it. [S-20160] A widget that rolls up has a chevron at the end of the parts and, rolled up, an overview
/// of what it holds in the parts' place ([S-20165]). [S-20295] Each part stands right with the search left out
/// (<see cref="Searchable"/>): the row then ends with its last part, that part's glyph on the inset.
/// </summary>
public sealed partial class HeadView : Grid, IStatusRoom, ITitleBar
{
    private readonly TextBlock _title = Family.Text(FamilyType.BodyStrong);
    private readonly Border _trail = new() { VerticalAlignment = VerticalAlignment.Center };

    /// <summary>[S-21603] The one phrase at the line's end.</summary>
    private readonly TextBlock _phrase = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);

    /// <summary>[S-25146] The phrase and the shadow of its words that warn on no card.</summary>
    private readonly Grid _phraseLine = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly LevelShade _phraseShade = new();

    /// <summary>What the phrase or the answer stands in.</summary>
    private readonly Border _phrased = new() { VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
    private ItemFact? _phraseSaid;

    /// <summary>[S-21130] The mark before the title, in the title's own cell.</summary>
    private readonly Border _lead = new()
    {
        Width = FamilyShape.Icon,
        Height = FamilyShape.Icon,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed,
    };

    /// <summary>[S-21130] The words after the title, in the title's own cell.</summary>
    private readonly TextBlock _more = Family.Text(FamilyType.Body, ColourRole.TextSecondary);

    /// <summary>[S-23960] The part of the answer that stands after the title, in the title's own cell; the rest stands at the bar's end.</summary>
    private readonly TextBlock _after = Family.Text(FamilyType.Caption);
    private readonly Grid _afterLine = new() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed };
    private readonly LevelShade _afterShade = new();

    /// <summary>What <see cref="_after"/> says now; null: nothing.</summary>
    private MeterRun? _afterSaid;

    /// <summary>[S-23960] Of each of the overview's wordings, what stands after the title.</summary>
    private readonly List<MeterRun?> _overviewAfter = [];

    /// <summary>Everything between the title and the search icon: the overview or the kind's parts, then the chevron.</summary>
    private readonly StackPanel _tail = new() { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>[S-20165] The rolled-up head's overview: small icons, or a glyph and a number.</summary>
    private readonly StackPanel _overview = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = HeadOverview.Gap,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(HeadLayout.PartGap, 0, OverviewEnd, 0),
        Visibility = Visibility.Collapsed,
    };

    /// <summary>What the overview keeps before the chevron.</summary>
    private const double OverviewEnd = HeadLayout.PartGap - HeadLayout.ButtonOverhang;

    /// <summary>[S-20792] What a rolled-up head too narrow for its title says in its place, in the row's middle.</summary>
    private readonly StackPanel _mark = new()
    {
        Orientation = Orientation.Horizontal,
        Spacing = HeadOverview.Gap,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Visibility = Visibility.Collapsed,
    };

    private Func<int, double, FrameworkElement>? _iconOf;
    private string _marked = string.Empty;

    /// <summary>[S-20160] Up while the widget is open, down while it is rolled up; none on one that does not roll up.</summary>
    private readonly FontIcon _chevron = Family.Glyph(Glyphs.ChevronUp, FamilyShape.Icon, ColourRole.TextSecondary);

    /// <summary>[S-20295] Where the kit's status stands in a head without the search icon: the row's end, over nothing.</summary>
    private readonly Border _edge = new()
    {
        Width = FamilyShape.Hairline,
        Height = FamilyShape.Icon,
        HorizontalAlignment = HorizontalAlignment.Right,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, 0, -FamilySpace.S2, 0),
        IsHitTestVisible = false,
        Visibility = Visibility.Collapsed,
    };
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
        DoubleTapped += (_, args) =>
        {
            if (Renames is { } rename && _box is null && !InButton(args.OriginalSource))
            {
                args.Handled = true;
                TakesBack?.Invoke();
                rename();
            }
        };
        Family.Name(_title);
        Children.Add(_title);
        Children.Add(_lead);
        _more.VerticalAlignment = VerticalAlignment.Center;
        _more.HorizontalAlignment = HorizontalAlignment.Left;
        _more.TextTrimming = TextTrimming.None;
        _more.Visibility = Visibility.Collapsed;
        Children.Add(_more);
        _after.TextTrimming = TextTrimming.None;
        Family.Figures(_after);
        _afterLine.Children.Add(_after);
        Children.Add(_afterLine);

        _chevron.Width = FamilyShape.LineButton;
        _chevron.VerticalAlignment = VerticalAlignment.Center;
        _chevron.Visibility = Visibility.Collapsed;
        _phrase.VerticalAlignment = VerticalAlignment.Center;
        _phraseLine.Children.Add(_phrase);
        _phrased.Child = _phraseLine;
        Family.Figures(_phrase);
        _tail.Children.Add(_overview);
        _tail.Children.Add(_phrased);
        _tail.Children.Add(_trail);
        _tail.Children.Add(_chevron);
        SetColumn(_tail, 1);
        Children.Add(_tail);
        SetColumnSpan(_mark, 3);
        Children.Add(_mark);
        SetColumnSpan(_edge, 3);
        Children.Add(_edge);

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
        get => _name;
        set
        {
            _said = value ?? string.Empty;
            Call(_given.Length > 0 ? _given : _said);
        }
    }

    /// <summary>[S-24837] The words the person gave this widget's bar: they stand over whatever the kind says there, until they are empty.</summary>
    public string Own
    {
        set
        {
            if (_given != (value ?? string.Empty))
            {
                _given = value ?? string.Empty;
                Call(_given.Length > 0 ? _given : _said);
                InvalidateMeasure();
            }
        }
    }

    private void Call(string name)
    {
        _name = name;
        _shortened = null;
        Write();
    }

    private string _name = string.Empty;

    /// <summary>What the kind says, and what the person gave in its place.</summary>
    private string _said = string.Empty;
    private string _given = string.Empty;

    /// <summary>
    /// [S-22484] The kind's shorter word for a title ("Air" for "Air quality"), asked with the title that stands: null for one it has none for, a name
    /// the user gave above all. It stands where the title does not fit whole; null: the title's type goes down and it is cut.
    /// </summary>
    public Func<string, string?>? ShortTitle
    {
        get => _shorter;
        set
        {
            _shorter = value;
            InvalidateMeasure();
        }
    }

    private Func<string, string?>? _shorter;

    /// <summary>The shorter word standing now, or null: the title itself.</summary>
    private string? _shortened;

    /// <summary>[S-21515] What stands after the title in the same line, regular and secondary ("2 of 4", "paused"): a state or a place, no part of the name; empty: none.</summary>
    public string Aside
    {
        get => _aside;
        set
        {
            if (_aside != (value ?? string.Empty))
            {
                _aside = value ?? string.Empty;
                Write();
                InvalidateMeasure();
            }
        }
    }

    private string _aside = string.Empty;

    private void Write()
    {
        var name = _shortened ?? _name;
        if (_aside.Length == 0)
        {
            _title.Text = name;
            return;
        }

        _title.Inlines.Clear();
        _title.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = name });
        _title.Inlines.Add(Family.Run(FamilyType.Body, ColourRole.TextSecondary, " " + _aside));
    }

    /// <summary>
    /// [S-21603] One phrase in Caption at the line's end, before its buttons ("3 of 8 done", "42.8 GB free"): the kind's answer over its items, at most
    /// one; [S-22485] in a narrower bar it says less, down to its figure, and is gone before a button leaves. None while the search is open, the widget rolled up or a message in the body's
    /// place; null for none. [S-22480] A plain text is <see cref="ItemFact.Of"/>'s one quiet run; several parts, one of them wrong ("1 late · 1 today"),
    /// are <see cref="HeadPhrase.Of"/>'s, each in its own role.
    /// </summary>
    public ItemFact? Phrase
    {
        get => _phraseSaid;
        set
        {
            if (!Equals(_phraseSaid, value))
            {
                _phraseSaid = value;
                Reword();
            }
        }
    }

    /// <summary>[S-21130] A 16 mark before the title (a company's logo); null: none. It leaves before the title gives anything up (<see cref="HeadForms.Say"/>).</summary>
    public FrameworkElement? Lead
    {
        get => _own;
        set
        {
            _own = value;
            StandLead();
        }
    }

    private FrameworkElement? _own;

    /// <summary>
    /// [S-25057] The tabs in the title's place; null: the title alone. The title is the shown tab's still, which the line is laid by where no
    /// tab has room. The search's box stands before them, so they can say which of them holds what is looked for.
    /// </summary>
    public HeadTabs? Tabs
    {
        get => _tabs;
        set
        {
            if (ReferenceEquals(_tabs, value))
            {
                return;
            }

            if (_tabs is { } old)
            {
                Children.Remove(old);
            }

            _tabs = value;
            if (value is { } tabs)
            {
                tabs.AtFoot = AtFoot;
                Children.Insert(1, tabs);
            }

            TakeIcon();
            InvalidateMeasure();
        }
    }

    private HeadTabs? _tabs;

    /// <summary>
    /// [S-23800] The icon the user picked for the title bar, before the title; empty: none, the kind's own <see cref="Lead"/> stands. It outlasts the
    /// title's letters (<see cref="HeadForms.HoldsIcon"/>), in the title's own colour.
    /// </summary>
    internal string Icon
    {
        get => _icon?.Glyph ?? string.Empty;
        set
        {
            _picked = value ?? string.Empty;
            TakeIcon();
        }
    }

    private string _picked = string.Empty;

    /// <summary>[S-25057] The picked icon before the title; each tab has its own in it.</summary>
    private void TakeIcon()
    {
        var value = _tabs is null ? _picked : string.Empty;
        if (!string.Equals(Icon, value, StringComparison.Ordinal))
        {
            _icon = value.Length == 0 ? null : Inked(Family.Glyph(value, FamilyShape.Icon, ColourRole.TextPrimary));
            _marked = string.Empty;
            StandLead();
        }
    }

    private FontIcon? _icon;

    private void StandLead()
    {
        var lead = _icon ?? _own;
        if (!ReferenceEquals(_lead.Child, lead))
        {
            _lead.Child = lead;
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// [S-21130] What the title is short for, after it in the secondary text (a symbol's company): only where it stands whole beside all else the
    /// bar has, the first to leave (<see cref="HeadForms.Say"/>). An <see cref="Aside"/> is part of the title and is cut with it.
    /// </summary>
    public string More
    {
        get => _more.Text;
        set
        {
            if (!string.Equals(_more.Text, value ?? string.Empty, StringComparison.Ordinal))
            {
                _more.Text = value ?? string.Empty;
                InvalidateMeasure();
            }
        }
    }

    /// <summary>Whether the mark and the words after the title stand at this width.</summary>
    private bool _leads, _mores;

    /// <summary>What the mark before the title takes now.</summary>
    private double LeadRoom => _leads ? HeadForms.LeadRoom : 0;

    private ItemFact? _phraseFigure;

    /// <summary>
    /// [S-22485] The phrase's figure ("23h 8m" of "7 days, 23h 8m", "42.8 GB" of "42.8 GB free"): the least the phrase says before it leaves; a count's is
    /// <see cref="CountPhrase"/>'s. [S-22488] Null or <see cref="HeadPhrase.NoFigure"/>: the phrase has none, whatever numbers are in it, and is
    /// said whole or by its first part.
    /// </summary>
    public ItemFact? PhraseFigure
    {
        get => _phraseFigure;
        set
        {
            if (!Equals(_phraseFigure, value))
            {
                _phraseFigure = value;
                Reword();
            }
        }
    }

    /// <summary>[S-22485] A <paramref name="phrase"/> that opens with its count ("3 unread"): that number is its figure (<see cref="HeadPhrase.Count"/>).</summary>
    public void CountPhrase(ItemFact? phrase)
    {
        PhraseFigure = HeadPhrase.Count(phrase);
        Phrase = phrase;
    }

    /// <summary>[S-22485] How many buttons the bar has where all of them have their room: the kind's own, the search and the chevron. A phrase stands only beside every one.</summary>
    public int Buttons => (Trail is LineParts parts ? parts.Buttons : 0) + (_searchable ? 1 : 0) + (_rolled is null ? 0 : 1);

    /// <summary>
    /// [S-22608] A reading's answer in the phrase's place, in words of their own steps ("31%", "↓ 3.4 MB/s, ↑ 0.2 MB/s"): <paramref name="words"/> its
    /// wordings, fullest first, chosen by <paramref name="held"/>, the same at the widest they can become, so the one that stands never follows
    /// the value. None: no answer. [S-23960] A run that is <see cref="MeterRun.AfterName"/> stands right after the title.
    /// </summary>
    public void Answer(IReadOnlyList<IReadOnlyList<MeterRun>> words, IReadOnlyList<IReadOnlyList<MeterRun>> held)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(held);
        var rooms = AnswerRooms(words, held);
        var same = _answer.Count == words.Count && _answer.Zip(words, static (a, b) => a.SequenceEqual(b)).All(static s => s);
        if (!same || !rooms.SequenceEqual(_answerRooms))
        {
            (_answer, _answerHeld, _answerRooms, _answered) = ([.. words], [.. held], rooms, null);
            _answerType = FamilyLook.Type;
            InvalidateMeasure();
        }
    }

    /// <summary>The width each wording takes at its widest, in the type in force.</summary>
    private static double[] AnswerRooms(IReadOnlyList<IReadOnlyList<MeterRun>> words, IReadOnlyList<IReadOnlyList<MeterRun>> held)
    {
        static double Wide(IReadOnlyList<MeterRun> runs) => MeterLayout.Wide(runs, HeadValues.Ruler);
        return [.. words.Zip(held, (now, most) => Math.Max(Wide(now), Wide(most)))];
    }

    /// <summary>[S-24821] In another font the wordings stand in other rooms: measured again before the line is laid.</summary>
    private void FollowType()
    {
        if (_answer.Count > 0 && !ReferenceEquals(_answerType, FamilyLook.Type))
        {
            (_answerRooms, _answered, _answerType) = (AnswerRooms(_answer, _answerHeld), null, FamilyLook.Type);
        }
    }

    /// <summary>[S-23965] Whether the <see cref="Answer"/> is the last thing on the line: the title leaves before it.</summary>
    public bool AnswerLasts
    {
        get => _lasts;
        set
        {
            if (_lasts != value)
            {
                _lasts = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _lasts;

    private IReadOnlyList<IReadOnlyList<MeterRun>> _answer = [];
    private IReadOnlyList<IReadOnlyList<MeterRun>> _answerHeld = [];
    private double[] _answerRooms = [];
    private TypeLook? _answerType;
    private IReadOnlyList<MeterRun>? _answered;

    /// <summary>[S-24904] The answer's values where the phrase would stand, each as wide as it is.</summary>
    private void DrawAnswer(IReadOnlyList<MeterRun> words)
    {
        if (!ReferenceEquals(_answered, words))
        {
            (_answered, _phraseDrawn) = (words, null);

            // [S-23960] What stands after the title takes its room there, not here.
            _values.Show(MeterLayout.Placed(words).AtEnd, OnNone);
            Hold(_values);
        }
    }

    private readonly HeadValues _values = new();

    private void Hold(FrameworkElement said)
    {
        if (!ReferenceEquals(_phrased.Child, said))
        {
            _phrased.Child = said;
        }
    }

    /// <summary>[S-23960] What stands after the title now, its gap the one of a mark; a wording with one stands only beside a title that is whole.</summary>
    private void DrawAfter(MeterRun? said)
    {
        Shown(_afterLine, said is not null);
        if (said is not { } run)
        {
            _afterSaid = null;
            return;
        }

        if (_afterSaid != run || !ReferenceEquals(_afterType, FamilyLook.Type))
        {
            (_afterSaid, _afterType) = (run, FamilyLook.Type);
            _after.Inlines.Clear();
            _after.Inlines.Add(Family.Run(MeterSteps.Of(run.Step), run.Role, run.Text));
            _afterShade.Stand(_afterLine, _after, [(MeterSteps.Of(run.Step), run.Role, run.Text)], OnNone);
        }

        var at = new Thickness(LeadRoom + Math.Ceiling(TitleWidth()) + FamilySpace.GlyphGap, 0, 0, 0);
        if (_afterLine.Margin != at)
        {
            _afterLine.Margin = at;
        }
    }

    private object? _afterType;

    /// <summary>The phrase's wordings, fullest first, whether the last is a figure, and which stands now (-1: none).</summary>
    private IReadOnlyList<ItemFact> _wording = [];
    private bool _figured;
    private int _worded = -1;
    private ItemFact? _phraseDrawn;

    private void Reword()
    {
        (_wording, _figured) = HeadPhrase.Wordings(_phraseSaid, _phraseFigure);
        InvalidateMeasure();
    }

    private void DrawPhrase(ItemFact words)
    {
        if (Equals(_phraseDrawn, words))
        {
            return;
        }

        (_phraseDrawn, _answered) = (words, null);
        Hold(_phraseLine);
        _phrase.Inlines.Clear();
        foreach (var run in words.Runs)
        {
            _phrase.Inlines.Add(Family.Run(FamilyType.Caption with { SemiBold = run.Strong }, run.Role, run.Text));
        }

        _phraseShade.Stand(_phraseLine, _phrase, words.Runs.Select(static r => (FamilyType.Caption with { SemiBold = r.Strong }, r.Role, r.Text)), OnNone);
    }

    /// <summary>[S-21603] A message stands in the body's place: there is nothing the phrase could be about.</summary>
    internal bool Mute
    {
        set
        {
            if (_mute != value)
            {
                _mute = value;
                InvalidateMeasure();
            }
        }
    }

    private bool _mute;

    /// <summary>The title's words: what the search and a rename stand in for.</summary>
    public TextBlock Words => _title;

    /// <summary>The search icon (the kit's status stands before it).</summary>
    public FrameworkElement SearchButton => _search;

    /// <summary>
    /// The kind's own parts after the title (a folder's <see cref="LineParts"/>), standing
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

    /// <summary>
    /// [S-23302] Whether the kind's own part stays while the widget is rolled up: one that acts on the widget itself (an alarm's switch, a session's Start),
    /// where a list's tools act on what is not there. False: it goes with the body.
    /// </summary>
    public bool TrailStays { get; init; }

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
    internal bool EdgeToEdge
    {
        get => _edgeToEdge;
        set
        {
            if (_edgeToEdge != value)
            {
                _edgeToEdge = value;
                Side();
            }
        }
    }

    private bool _edgeToEdge;

    /// <summary>[S-20792] The card's width: a narrow one keeps the family's smaller inset (<see cref="FamilySpace.InsetAt"/>).</summary>
    internal double Across
    {
        set
        {
            if (_across != value)
            {
                _across = value;
                Side();
            }
        }
    }

    private double _across = double.PositiveInfinity;

    private void Side()
    {
        var side = Math.Min(HeadLayout.SideInset(_edgeToEdge), FamilySpace.InsetAt(_across));
        if (Padding.Left != side)
        {
            Padding = new Thickness(side, 0, side, 0);
            InvalidateMeasure();
        }
    }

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

    /// <summary>[S-20167] What the widget stands on: on no card the head has no hairline (<see cref="HeadLayout.Divided"/>).</summary>
    internal WidgetGround Ground
    {
        set
        {
            if (_ground != value)
            {
                // [S-25146] What warns has its shadow on no card alone: the texts are written again.
                _ground = value;
                (_answered, _phraseDrawn, _afterSaid, _overviewType) = (null, null, null, null);
                DrawOverview();
            }

            Divide();
            InvalidateMeasure();
        }
    }

    private WidgetGround _ground;

    private bool OnNone => _ground == WidgetGround.Transparent;

    /// <summary>[S-20290] The head stands on the card's foot: its hairline is on its upper edge, between it and the body over it.</summary>
    internal bool AtFoot
    {
        get => _divider.VerticalAlignment == VerticalAlignment.Top;
        set
        {
            _divider.VerticalAlignment = value ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            if (_tabs is { } tabs)
            {
                tabs.AtFoot = value;
            }
        }
    }

    /// <summary>
    /// [S-20160] How the widget stands: rolled up to this head (its overview shown, the kind's own parts not: they act on what
    /// is not there), open, or null for one that does not roll up (no chevron). Set by <see cref="HeadRoll"/>.
    /// </summary>
    internal bool? Rolled
    {
        get => _rolled;
        set
        {
            if (_rolled == value)
            {
                return;
            }

            _rolled = value;
            _chevron.Visibility = value is null ? Visibility.Collapsed : Visibility.Visible;
            _chevron.Glyph = value == true ? Glyphs.ChevronDown : Glyphs.ChevronUp;
            _trail.Visibility = value == true && !TrailStays ? Visibility.Collapsed : Visibility.Visible;
            Divide();
            DrawOverview();
            InvalidateMeasure();
        }
    }

    private bool? _rolled;

    private void Divide() => _divider.Visibility = HeadLayout.Divided(_ground, _rolled == true) ? Visibility.Visible : Visibility.Collapsed;

    // ---- the overview ([S-20165]) -------------------------------------------------------------------

    /// <summary>What the overview is of, told whether or not it is shown: drawn as the widget rolls up.</summary>
    private Action? _draw;

    /// <summary>What the overview was last drawn for: the same again draws nothing.</summary>
    private string _drawn = string.Empty;

    /// <summary>How many wordings of the same words the overview holds, one of them shown; 0: it is icons or a number.</summary>
    private int _wordings;

    /// <summary>How many of the last wordings are cut short.</summary>
    private int _brief;

    /// <summary>The overview is icons (fitted one by one), not a number.</summary>
    private bool _icons;

    /// <summary>
    /// [S-20165] The overview as some of the contents' icons, no names: <paramref name="keys"/> what they are of, in the widget's
    /// order, <paramref name="icon"/> one of them at the side given. Drawn only while the widget is rolled up; as many whole
    /// ones as the head has room for.
    /// </summary>
    public void Overview(IReadOnlyList<string> keys, Func<int, double, FrameworkElement> icon)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(icon);
        Told = (string.Empty, keys.Count, null);
        (_iconOf, _marked) = (icon, string.Empty);
        _draw = () =>
        {
            var count = Math.Min(keys.Count, HeadOverview.Most);
            if (Fresh("icons\n" + string.Join('\n', keys.Take(count)), icons: true))
            {
                for (var i = 0; i < count; i++)
                {
                    _overview.Children.Add(icon(i, HeadOverview.Icon));
                }
            }
        };
        DrawOverview();
    }

    /// <summary>
    /// [S-20165] The overview as a number led by <paramref name="glyph"/>, <paramref name="words"/> its tip ("3 unread"); nothing
    /// while the number is 0 or not known (null). Shown only while the widget is rolled up.
    /// </summary>
    public void Overview(string glyph, int? number, Func<int, string> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        Told = (glyph, number, words);
        (_iconOf, _marked) = (null, string.Empty);
        _draw = () =>
        {
            var shown = number is > 0 ? number.Value : 0;
            var tip = shown > 0 ? words(shown) : string.Empty;
            if (Fresh($"{glyph}\n{shown}\n{tip}", icons: false) && shown > 0)
            {
                var text = Family.Text(FamilyType.Caption, ColourRole.TextSecondary, LocaleFormat.Integer(shown));
                text.VerticalAlignment = VerticalAlignment.Center;
                _overview.Children.Add(Family.Glyph(glyph, HeadOverview.Icon, ColourRole.TextSecondary));
                _overview.Children.Add(text);
                ToolTipService.SetToolTip(_overview, tip);
            }
        };
        DrawOverview();
    }

    /// <summary>
    /// [S-20960] The overview in words of their own steps and colours ("↓ 3.4 MB/s"), no glyph: the title before it names it.
    /// <paramref name="words"/>: its wordings, longest first; the first that is whole beside the title stands. The last
    /// <paramref name="brief"/> of them are cut short: they never stand where the chevron leaving makes room for a whole one.
    /// </summary>
    /// <param name="held">The same wordings at the widest they can become: what they are chosen by, so the one that stands never follows the value. Null: as they are.</param>
    public void Overview(IReadOnlyList<IReadOnlyList<MeterRun>> words, int brief = 0, IReadOnlyList<IReadOnlyList<MeterRun>>? held = null)
    {
        ArgumentNullException.ThrowIfNull(words);
        Told = null;
        (_iconOf, _marked) = (null, string.Empty);
        _draw = () =>
        {
            // The texts standing say the new values: a tooltip open over one stays.
            var fresh = Fresh("words " + words.Count, icons: false);
            if (!fresh && ReferenceEquals(_overviewType, FamilyLook.Type) && _overviewSaid.Count == words.Count && _overviewSaid.Zip(words, static (a, b) => a.SequenceEqual(b)).All(static s => s))
            {
                return;
            }

            (_overviewSaid, _overviewType) = ([.. words], FamilyLook.Type);
            _overviewAfter.Clear();
            for (var i = 0; i < words.Count; i++)
            {
                if (fresh)
                {
                    _overview.Children.Add(new HeadValues());
                }

                var (after, atEnd) = MeterLayout.Placed(words[i]);
                ((HeadValues)_overview.Children[i]).Show(atEnd, OnNone);
                _overviewAfter.Add(after);
            }

            (_wordings, _brief) = (words.Count, brief);
            _wordingRooms = [.. (held ?? []).Select(static w => MeterLayout.Wide(w, HeadValues.Ruler))];
            InvalidateMeasure();
        };
        DrawOverview();
    }

    private IReadOnlyList<IReadOnlyList<MeterRun>> _overviewSaid = [];
    private TypeLook? _overviewType;

    /// <summary>[S-20793] What the overview was last told, shown or not: the headline of a card too small for the widget's items.</summary>
    internal (string Glyph, int? Number, Func<int, string>? Words)? Told { get; private set; }

    /// <summary>[S-20793] The overview was told again: the headline says the new one.</summary>
    internal event Action? Retold;

    private void DrawOverview()
    {
        Retold?.Invoke();
        if (_rolled == true && _draw is { } draw)
        {
            draw();
        }
        else
        {
            Fresh(string.Empty, icons: false);
        }
    }

    private bool Fresh(string of, bool icons)
    {
        if (string.Equals(_drawn, of, StringComparison.Ordinal))
        {
            return false;
        }

        (_drawn, _icons, _wordings) = (of, icons, 0);
        _overview.Children.Clear();
        _overviewAfter.Clear();
        ToolTipService.SetToolTip(_overview, null);
        InvalidateMeasure();
        return true;
    }

    /// <summary>[S-22490] Whether the mark stands in place of a title that is gone: the overview's icons, its glyph and number, or the title's first letter.</summary>
    private bool Marks(HeadLine line) => !line.Title && _worded < 0 && (Told is not null || _iconOf is not null || _overview.Children.Count == 0 || !line.Overview);

    /// <summary>
    /// [S-20165] The overview fitted to the <paramref name="room"/> it shares with the title: whole icons, or the whole number. [S-22490] Beside a title that
    /// is not <paramref name="whole"/> the least of it, which the title made room for.
    /// </summary>
    private void FitOverview(double room, bool stands, bool whole)
    {
        var shown = false;
        room = stands ? room : 0;
        if (stands && !whole && _overview.Children.Count > 0)
        {
            for (var i = 0; i < _overview.Children.Count; i++)
            {
                Shown(_overview.Children[i], _icons ? i == 0 : _wordings == 0 || i == _wordings - 1);
            }

            shown = true;
        }
        else if (_overview.Children.Count > 0 && _icons)
        {
            var count = HeadOverview.Icons(room, TitleWidth(), _overview.Children.Count);
            for (var i = 0; i < _overview.Children.Count; i++)
            {
                var visibility = i < count ? Visibility.Visible : Visibility.Collapsed;
                if (_overview.Children[i].Visibility != visibility)
                {
                    _overview.Children[i].Visibility = visibility;
                }
            }

            shown = count > 0;
        }
        else if (_wordings > 0)
        {
            for (var i = 0; i < _overview.Children.Count; i++)
            {
                var fits = !shown && HeadOverview.Fits(room, TitleWidth(), HeldWide(i));
                Shown((FrameworkElement)_overview.Children[i], fits);
                shown |= fits;
            }
        }
        else if (_overview.Children.Count > 0)
        {
            shown = HeadOverview.Fits(room, TitleWidth(), NumberWidth());
        }

        // [S-22493] A hair of rounding never costs the figure the line has decided on.
        if (stands && !shown && _overview.Children.Count > 0)
        {
            FitOverview(room, stands, whole: false);
            return;
        }

        Shown(_overview, shown);
    }

    /// <summary>Beside a title that is gone the overview keeps no gap: the figure ends on the inset.</summary>
    private void PlaceOverview(bool titled)
    {
        var at = new Thickness(titled ? HeadLayout.PartGap : 0, 0, OverviewEnd, 0);
        if (_overview.Margin != at)
        {
            _overview.Margin = at;
        }
    }

    /// <summary>The overview's glyph and number, its gap between them; 0 for icons or none.</summary>
    private double NumberWidth()
    {
        if (_icons || _overview.Children.Count == 0)
        {
            return 0;
        }

        return _wordings > 0 ? HeldWide(_wordings - 1) : HeadOverview.Gap + _overview.Children.Sum(Wide);
    }

    /// <summary>[S-20960] The held widths of the overview's wordings; empty: each as wide as it is.</summary>
    private double[] _wordingRooms = [];

    /// <summary>What the wording is given: its own width, at least its held one.</summary>
    private double HeldWide(int wording) => Math.Max(Wide(_overview.Children[wording]), wording < _wordingRooms.Length ? _wordingRooms[wording] : 0);

    /// <summary>A part of the overview at its own width, shown or not.</summary>
    private static double Wide(UIElement part)
    {
        var hidden = part.Visibility != Visibility.Visible;
        part.Visibility = Visibility.Visible;
        part.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = part.DesiredSize.Width;
        part.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
        return width;
    }

    /// <summary>[S-20792] The least of the overview worth its room beside the title, its gaps with it: its number, or one icon.</summary>
    private double OverviewLeast(double left)
    {
        if (_rolled != true || _overview.Children.Count == 0)
        {
            return 0;
        }

        var gaps = HeadLayout.PartGap + OverviewEnd;
        var least = gaps + (_icons ? HeadOverview.Icon : NumberWidth());
        return _brief > 0 && _wordings > _brief ? HeadForms.Overview(left - NaturalTitle(), gaps + HeldWide(_wordings - _brief - 1), least) : least;
    }

    /// <summary>[S-20792] The mark in <paramref name="room"/>: as many of the icons as fit, or the glyph and its number, the number, the glyph; with nothing told the title's first letter.</summary>
    private void Mark(double room)
    {
        var fits = (int)Math.Floor((room + HeadOverview.Gap) / (HeadOverview.Icon + HeadOverview.Gap));
        var icons = _iconOf is null ? 0 : Math.Min(Math.Max(1, fits), Told?.Number ?? 0);
        var of = $"{icons}|{fits}|{Told?.Glyph}|{Icon}|{Told?.Number}|{_title.Text}";
        if (_marked == of)
        {
            return;
        }

        _marked = of;
        _mark.Children.Clear();
        for (var i = 0; i < icons; i++)
        {
            _mark.Children.Add(_iconOf!(i, HeadOverview.Icon));
        }

        if (icons > 0)
        {
            return;
        }

        // [S-23802] The picked icon says which widget it is before the title's first letter does.
        var glyph = Told?.Glyph is { Length: > 0 } told ? Family.Glyph(told, HeadOverview.Icon, ColourRole.TextSecondary)
            : Icon is { Length: > 0 } picked ? Inked(Family.Glyph(picked, HeadOverview.Icon, ColourRole.TextPrimary)) : null;
        var words = Told?.Number is > 0 and var number ? LocaleFormat.Integer(number) : glyph is null ? Initial(_title.Text) : string.Empty;
        if (words.Length == 0)
        {
            if (glyph is not null)
            {
                _mark.Children.Add(glyph);
            }

            return;
        }

        var text = Family.Faced(Family.Text(FamilyType.BodyStrong, ColourRole.TextPrimary, words));
        if (words.Length > 0 && Told?.Number is not > 0)
        {
            // [S-25025] [S-25026] The title's first letter, as the title is.
            text.Foreground = _dress.Colour ?? text.Foreground;
            text.FontFamily = _dress.Font ?? text.FontFamily;
        }

        text.VerticalAlignment = VerticalAlignment.Center;
        text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        var width = text.DesiredSize.Width;
        if (glyph is not null && HeadOverview.Icon + HeadOverview.Gap + width <= room)
        {
            _mark.Children.Add(glyph);
        }
        else if (width > room)
        {
            text.FontSize = Math.Max(Themia.Core.Widgets.ScaleFloor.Text, Math.Floor(text.FontSize * room / width));
        }

        _mark.Children.Add(text);
    }

    private static string Initial(string title)
        => title.Length == 0 ? string.Empty : System.Globalization.StringInfo.GetNextTextElement(title);

    private static void Shown(UIElement part, bool shown)
    {
        var stands = shown ? Visibility.Visible : Visibility.Collapsed;
        if (part.Visibility != stands)
        {
            part.Visibility = stands;
        }
    }

    /// <summary>[S-20295] Whether the head searches (owner, 2026-12-22: "not all of the headers have to implement search"): its icon there or not.</summary>
    public bool Searchable
    {
        get => _searchable;
        set
        {
            _searchable = value;
            _search.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            _edge.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
            if (!value)
            {
                CloseSearch();
            }

            InvalidateMeasure();
            KitStatus.Ask(this);
        }
    }

    private bool _searchable = true;

    // ---- the search ([S-18803]) -----------------------------------------------------------------

    /// <summary>Whether the search input stands in the title's place.</summary>
    public bool Searching => _state.Open;

    /// <summary>What the search holds (empty: the kind shows everything).</summary>
    public string Query => _state.Query;

    /// <summary>The search's words changed (typed, or emptied by its closing): the kind filters its items again.</summary>
    public event Action<string>? Searched;

    /// <summary>Enter or Down in the search: the first item found takes the cursor (the kind's; null: nothing).</summary>
    public Action? PickFirst { get; set; }

    /// <summary>The search or the rename box came or went (<see cref="HeadRoll"/>: a rolled-up widget opens for its search).</summary>
    internal event Action? BoxChanged;

    /// <summary>[S-20164] A double-click that renames: the click before it rolled the widget, taken back (<see cref="HeadRoll"/>).</summary>
    internal Action? TakesBack { get; set; }

    /// <summary>The text input the surface must hand over while a box has the keys (<c>IWidgetSurface.RequestTextInput</c>).</summary>
    public Action<bool>? Keys { get; set; }

    /// <summary>[S-18803] [S-20111] The button: the magnifier opens the search (the keys in it), the cross ends it.</summary>
    private void Press()
    {
        // The state's own say on what the tap means; the box follows it.
        if (_renamed is not null || (!_state.Open && !HoldsSearch) || !_state.Press())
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
        // [S-20290] A hidden head has no box to type in.
        // [S-22492] Nor has one too narrow for the box and its cross: a search never stands open without the way out of it.
        if (Visibility == Visibility.Visible && _renamed is null && HoldsSearch && _state.OpenIt())
        {
            ShowSearch(text, takeKeys);
        }
    }

    /// <summary>[S-22492] Whether the bar as it was last measured holds an open search; one not measured yet does.</summary>
    private bool HoldsSearch => !(_across > 0) || !double.IsFinite(_across) || HeadForms.Searches(_across - Padding.Left - Padding.Right, Cross);

    /// <summary>The search button's room at the row's end, the gap before it with it.</summary>
    private double Cross => FamilyShape.LineButton - HeadLayout.Overhang(_edgeToEdge) + HeadLayout.PartGap - HeadLayout.ButtonOverhang;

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
    public Action? Renames
    {
        get => _given.Length > 0 && OwnRenames is { } own ? own : _renames;
        set => _renames = value;
    }

    private Action? _renames;

    /// <summary>[S-24837] Renames the words the person gave, while they stand: a double-click on them is never a rename of the list or the note under them.</summary>
    internal Action? OwnRenames { get; set; }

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
        if (_renamed is not null || Visibility != Visibility.Visible)
        {
            return;
        }

        CloseSearch();
        _renamed = done;
        Show(InlineBox.Naming(_title, current ?? string.Empty, HeadLayout.MaxTitle, EndRename, on => Keys?.Invoke(on)), takeKeys);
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

        ShowButtons();
        BoxChanged?.Invoke();
    }

    /// <summary>The title back in its place, the keys let go.</summary>
    private void StandOut()
    {
        if (_box is { } box)
        {
            _box = null;
            box.StandOut();
            Keys?.Invoke(false);
            ShowButtons();
            BoxChanged?.Invoke();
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
        _tabs?.Relabel();
        if (_box is { } box && _renamed is null)
        {
            box.PlaceholderText = Str.Kit_HeadSearch.Text();
        }
    }

    /// <summary>
    /// [S-18801] Stand a kind's message (its state panel, the message base in place of its list) in the body under a head:
    /// the message base lifts itself onto a card's top edge (<see cref="ListEdge"/>), which under a head is the head's band,
    /// so the panel stands the inset lower and the message begins at the head's foot. [S-21188] A message handed in itself, in no
    /// panel, has no lift to take back: it stands in the body's whole box, in its middle.
    /// </summary>
    public static void Under(FrameworkElement state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Margin = new Thickness(0, HeadLayout.MessageTop(lifted: state is not Message.MessageView), 0, 0);
    }

    // ---- the row ------------------------------------------------------------------------------------

    /// <summary>[S-18800] The kit's status stands in the row before the search icon; the title ends before it.</summary>
    public void StatusRoom(double width)
    {
        _told = null;

        // [S-20294] A hidden head takes no status: the list under it does.
        if (Visibility != Visibility.Visible)
        {
            return;
        }

        if (width > 0)
        {
            StatusBefore();
        }
        else
        {
            KitStatus.Before(this, null);
        }

        var room = double.IsFinite(width) ? Math.Max(0, width) : 0;
        if (_statusRoom != room)
        {
            _statusRoom = room;
            InvalidateMeasure();
        }
    }

    private double _statusRoom;

    /// <summary>[S-22623] Whether the status over the bar is drawn, told only when it changed: every measure searched the tree for it. Null: it spoke since.</summary>
    private void Holds(bool holds)
    {
        if (_told != holds)
        {
            _told = holds;
            KitStatus.Holds(this, holds);
        }
    }

    private bool? _told;

    /// <summary>The status stands before the search, or where there is none before the row's end.</summary>
    private void StatusBefore() => KitStatus.Before(this, _search.Visibility == Visibility.Visible ? _search : _edge);

    /// <summary>Whether a press landed on one of the row's buttons: its own, never the title's double-click.</summary>
    private bool InButton(object source)
    {
        for (var node = source as DependencyObject; node is not null && !ReferenceEquals(node, this); node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, _search) || ReferenceEquals(node, _trail) || (_tabs is not null && ReferenceEquals(node, _tabs.ListButton)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>[S-6710] A trail of line parts folds to the row's width as a tool line's does; the gap before the icon follows the trail's end.</summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        // By its own width: a kind that lays its head itself (a fence) keeps the narrow card's inset too.
        if (double.IsFinite(availableSize.Width))
        {
            Across = availableSize.Width;
        }

        var overhang = HeadLayout.Overhang(_edgeToEdge);
        var line = Line(availableSize.Width, overhang);
        var search = _search.Visibility == Visibility.Visible ? FamilyShape.LineButton - overhang : 0;
        var chevron = _chevron.Visibility == Visibility.Visible ? FamilyShape.LineButton : 0;
        // A chevron that has left ends nothing: the figure then ends on the inset.
        var endsInButton = _rolled == true || chevron > 0 || Trail is LineParts { EndsInButton: true };

        // [S-20295] Without the search icon the last part ends the row, a button's glyph on the inset as the icon's would be.
        // A status that is not drawn (a bar that gave something up) takes no room.
        var status = _held ? _statusRoom : 0;
        // [S-22487] On the card's edge the chevron, a glyph without a plate, reaches as far past it as on the inset; a button keeps its box and moves its glyph.
        var past = _edgeToEdge && _chevron.Visibility == Visibility.Visible ? HeadLayout.ButtonOverhang : overhang;
        var tail = new Thickness(0, 0, status > 0 || search > 0 || !endsInButton ? status : -past, 0);
        if (_tail.Margin != tail)
        {
            _tail.Margin = tail;
        }

        var free = availableSize.Width - Padding.Left - Padding.Right - LeadRoom - search - tail.Right - chevron;
        if (double.IsFinite(free))
        {
            // [S-23302] A part that stays while the widget is rolled up has its room before the overview.
            free -= _rolled == true && PartsStand ? _trail.DesiredSize.Width : 0;

            // [S-22490] A title that is gone leaves an overview in words where it is; another stands as the mark in the row's middle.
            var marks = Marks(line);
            Shown(_mark, marks);
            if (marks)
            {
                Mark(Math.Max(0, availableSize.Width - Padding.Left - Padding.Right));
                Shown(_overview, false);
            }
            else
            {
                FitOverview(Math.Max(0, free - OverviewEnd), line.Overview, whole: line.Title && _shortened is null && line.Type >= FamilyType.BodyStrong.FontSize);
                PlaceOverview(line.Title);
            }
        }

        if (Trail is LineParts parts && double.IsFinite(availableSize.Width))
        {
            // The parts end before the search icon, not on the inset: a last button keeps the padding a tool line lets run past
            // it, a last label the gap before the icon, both the overhang; uncounted, the title was cut beside a part that stayed.
            // [S-22486] Never more than the line was decided with: a part that left does not come back into the room of a button that left after it.
            parts.Fold(Math.Max(1, Math.Min(_folds.Width, free - HeadLayout.ButtonOverhang)), _state.Open && _box is not null ? 0 : NaturalTitle(), _folds.Labels, _phraseRoom);
        }

        // [S-22485] The wording the line has room for (Line). The parts bring a gap of their own to what stands before them: it counts towards the
        // phrase's 8, never on top of it.
        var phrased = _worded >= 0;
        if (phrased)
        {
            if (_answer.Count > 0)
            {
                DrawAnswer(_answer[_worded]);
            }
            else
            {
                DrawPhrase(_wording[_worded]);
            }
        }

        // [S-23960] Rolled up the overview's, else the answer's.
        DrawAfter(!line.Title ? null
            : phrased && _answer.Count > 0 ? MeterLayout.Placed(_answer[_worded]).AfterName
            : _overview.Visibility == Visibility.Visible && _overviewAfter.Count > 0 && Enumerable.Range(0, _overviewAfter.Count).FirstOrDefault(i => _overview.Children[i].Visibility == Visibility.Visible, -1) is >= 0 and var stands ? _overviewAfter[stands]
            : null);
        Shown(_phrased, phrased);
        var follows = PartsStand || chevron > 0 || search > 0 || status > 0;
        var phraseAt = new Thickness(line.Title ? HeadForms.PhraseGap : 0, 0, follows ? HeadForms.PhraseEnd - PartsGap : 0, 0);
        if (_phrased.Margin != phraseAt)
        {
            _phrased.Margin = phraseAt;
        }

        // [S-21130] The mark in the title's cell with the title behind it, the words behind the title; an open search shows a picked mark alone, a rename ([S-23702]) either.
        Shown(_lead, _leads);
        Shown(_more, _mores);
        var titleAt = new Thickness(LeadRoom, 0, 0, 0);
        if (_title.Margin != titleAt)
        {
            _title.Margin = titleAt;
        }

        // The box stands where the words would, [S-25059] a search's before the tabs.
        var boxAt = titleAt;
        if (_tabs is { } tabs)
        {
            var beside = _box is not null && _renamed is null && double.IsFinite(free) ? Math.Floor(Math.Max(0, free - HeadLayout.PartGap) / 2) : 0;
            Shown(tabs, line.Title && _renamed is null && (_box is null || beside >= HeadTabFit.Least));
            tabs.HorizontalAlignment = beside > 0 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            tabs.MaxWidth = beside > 0 ? beside : double.PositiveInfinity;

            // The shown one's name begins where a title would: its own inset is before it.
            var tabsAt = new Thickness(beside > 0 || _edgeToEdge ? 0 : -Math.Min(FamilySpace.S2, Padding.Left), 0, 0, 0);
            if (tabs.Margin != tabsAt)
            {
                tabs.Margin = tabsAt;
            }

            if (beside > 0 && tabs.Visibility == Visibility.Visible)
            {
                boxAt = new Thickness(LeadRoom, 0, tabs.Needed(beside) + HeadLayout.PartGap, 0);
            }
        }

        if (_box is { } box && box.Margin != boxAt)
        {
            box.Margin = boxAt;
        }

        var moreAt = new Thickness(LeadRoom + Math.Ceiling(TitleWidth()) + FamilySpace.GlyphGap, 0, 0, 0);
        if (_mores && _more.Margin != moreAt)
        {
            _more.Margin = moreAt;
        }

        ToolLine.Flush(_search, _edgeToEdge);
        (Trail as LineParts)?.EndsFlush(_edgeToEdge && search <= 0 && chevron <= 0 && status <= 0);

        // The chevron stands in a line button's box, right beside the icon as a button does.
        var afterButton = _rolled is not null || Trail is LineParts { EndsInButton: true };
        var hasTrail = _rolled is not null || Trail is { Visibility: Visibility.Visible } trail && (trail is not LineParts lp || lp.Any);
        var gap = hasTrail ? HeadLayout.GapBeforeSearch(afterButton) : phrased ? 0 : HeadLayout.PartGap - HeadLayout.ButtonOverhang;
        var margin = new Thickness(Math.Max(0, gap), 0, -overhang, 0);
        if (_search.Margin != margin)
        {
            _search.Margin = margin;
        }

        // A button that only just came stands as the others do.
        ShowButtons();
        return base.MeasureOverride(availableSize);
    }

    /// <summary>[S-22483] The phrase and the parts' own texts (a figure, an age) stand on the title's baseline, by what the fonts measure.</summary>
    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        if (_title.Visibility == Visibility.Visible)
        {
            OntoBaseline(ReferenceEquals(_phrased.Child, _values) ? _values.Line : _phrase, _phrased);
            OntoBaseline(_after, _afterLine);
            if (Trail is Panel { Visibility: Visibility.Visible } parts && _trail.Visibility == Visibility.Visible)
            {
                foreach (var part in parts.Children)
                {
                    if (part is TextBlock text)
                    {
                        OntoBaseline(text, text);
                    }
                }
            }
            else if (Trail is TextBlock { Visibility: Visibility.Visible } said && _trail.Visibility == Visibility.Visible)
            {
                // [S-22496] A kind's figure handed over as one text is a phrase like any other.
                OntoBaseline(said, said);
            }

            // [S-22496] Rolled up the overview's words too; a title that is gone has no baseline to share.
            var worded = _wordings > 0 && _title.Opacity > 0 ? (_overview.Children.FirstOrDefault(c => c.Visibility == Visibility.Visible) as HeadValues)?.Line : null;
            if (worded is not null)
            {
                OntoBaseline(worded, _overview);
            }
            else if (_overview.RenderTransform is TranslateTransform { Y: not 0 } moved)
            {
                moved.Y = 0;
            }
        }

        return size;
    }

    /// <summary>Drawn moved, with the <paramref name="box"/> it stands in: the text keeps its place in the line's layout.</summary>
    private void OntoBaseline(TextBlock? text, FrameworkElement box)
    {
        if (text is null || box.Visibility != Visibility.Visible)
        {
            return;
        }

        if (box.RenderTransform is not TranslateTransform moved)
        {
            box.RenderTransform = moved = new TranslateTransform();
        }

        var top = text.TransformToVisual(this).TransformPoint(default).Y - moved.Y;
        var titleTop = _title.TransformToVisual(this).TransformPoint(default).Y;
        var by = HeadForms.OntoBaseline(titleTop, _title.BaselineOffset, top, text.BaselineOffset, XamlRoot?.RasterizationScale ?? 1);
        if (moved.Y != by)
        {
            moved.Y = by;
        }
    }

    /// <summary>
    /// [S-20792] What this width leaves standing on the row (<see cref="HeadForms.Bar"/>), by the row's own parts alone: the
    /// ring comes and goes with a fetch, so it moves no part and no type, and a row that already gave something up shows none. [S-22489] A problem's
    /// mark is what the state calls for: its room is taken first, and the line is laid in the rest.
    /// </summary>
    private HeadLine Line(double width, double overhang)
    {
        FollowType();

        // [S-22485] The phrase leaves before a button does; the kind's other parts leave before it.
        double[] phrase = _mute || _box is not null || _rolled == true ? [] : _answer.Count > 0 ? _answerRooms : [.. _wording.Select(w => ItemRuler.Measure.Of(w, FamilyType.Caption))];
        _phraseRoom = phrase.Length > 0 ? HeadForms.PhraseGap + phrase[0] : 0;
        var stale = _statusRoom > 0 && _box is null && KitStatus.Stale(this);
        var room = double.IsFinite(width) ? HeadForms.Beside(width - Padding.Left - Padding.Right, stale ? _statusRoom : 0) : double.PositiveInfinity;
        var searches = !double.IsFinite(width) || HeadForms.Searches(width - Padding.Left - Padding.Right, Cross);
        if (_state.Open && _box is not null && double.IsFinite(room))
        {
            return SearchLine(room, searches);
        }

        // [S-22492] No button where what it opens has no room.
        var search = _searchable && searches ? Cross : 0;
        var chevron = _rolled is null ? 0 : FamilyShape.LineButton;
        var trail = 0.0;
        var icon = _icon is not null && HoldsIcon(room, phrase, search + chevron) ? HeadForms.LeadRoom : 0;
        room -= icon;
        if (_trail.Visibility == Visibility.Visible && Trail is { Visibility: Visibility.Visible } part)
        {
            if (part is LineParts parts && double.IsFinite(room))
            {
                _folds = HeadForms.Folds(room, search, chevron, _searchable ? FamilyShape.LineButton - overhang : 0, _lead.Child is not null && icon <= 0, parts.NameGivesWayFirst);
                parts.Fold(_folds.Width, NaturalTitle(), _folds.Labels, _phraseRoom);
            }

            // A part that is no line of parts brings no gap of its own: the title never touches it.
            _trail.Margin = new Thickness(part is LineParts ? 0 : Math.Max(0, HeadLayout.PartGap - part.Margin.Left), 0, 0, 0);
            part.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            trail = part.DesiredSize.Width + _trail.Margin.Left;
        }

        var word = _given.Length > 0 ? null : _shorter?.Invoke(_name) is { Length: > 0 } given ? given : null;
        var little = word is null ? 0 : Natural(word);
        var marked = _lead.Child is not null && _icon is null;
        HeadLine line;
        string? shorter;
        var roomy = true;
        if (_rolled != true)
        {
            var more = _box is null && Trail is not LineParts { Whole: false } ? ItemRuler.Measure.Wide(_more.Text, FamilyType.Body) : 0;
            var beside = PartsStand ? trail - (phrase.Length > 0 ? PartsGap : 0) : 0;
            var said = HeadForms.Say(room, NaturalTitle(), little, beside, search, chevron, phrase, _answer.Count > 0 || (_figured && Trail is not LineParts { Buttons: > 0 }), marked, more,
                Trail is LineParts { ButtonLeft: true }, Trail is LineParts { NameGivesWayFirst: true, ButtonLeft: true }, _lasts && _answer.Count > 0);
            (line, _worded, shorter, _leads, _mores) = (said.Line, said.Phrase, said.Short ? word : null, said.Lead, said.More);

            // The status comes and goes: beside a phrase it is drawn only where the whole line stands with its room to spare.
            roomy = phrase.Length > 0 ? said.Phrase == 0 && said.Spare >= FamilyShape.LineButton : !double.IsFinite(room) || said.Spare >= _statusRoom;
        }
        else
        {
            var letters = LettersWide();
            var least = OverviewLeast(room - trail - (marked ? HeadForms.LeadRoom : 0));
            var said = HeadForms.Up(room, NaturalTitle(), little, trail, search, chevron, least, _box is null, marked, letters, stale ? 0 : overhang);

            // A fetch's ring is drawn only where it takes nothing from the title or the figure.
            roomy = stale || !double.IsFinite(room) || NaturalTitle() + trail + least + search + chevron + (marked ? HeadForms.LeadRoom : 0) + _statusRoom <= room;
            (line, _worded, shorter, _leads, _mores) = (said.Line, said.Phrase, said.Short ? word : null, said.Lead, said.More);
        }

        _leads |= icon > 0;
        if (_shortened != shorter)
        {
            _shortened = shorter;
            Write();
        }

        // An open box keeps its button, the way out of it.
        Shown(_search, _searchable && (line.Search || _box is not null));
        Shown(_edge, _search.Visibility != Visibility.Visible);
        Shown(_chevron, line.Chevron);
        if (_box is null)
        {
            _title.Opacity = line.Title && _tabs is null ? 1 : 0;
        }

        if (_title.FontSize != line.Type)
        {
            _title.FontSize = line.Type;
        }

        var whole = line.Title && line.Type >= FamilyType.BodyStrong.FontSize && (line.Search || search <= 0) && shorter is null && roomy;
        _held = whole || _box is not null || (stale && !Marks(line));
        Holds(_held);
        if (_statusRoom > 0)
        {
            StatusBefore();
        }

        return line;
    }

    /// <summary>[S-22493] What the title's first letters take at the smallest type.</summary>
    private double LettersWide() => Wide(HeadForms.Letters(_name)) * Themia.Core.Widgets.ScaleFloor.Text / FamilyType.BodyStrong.FontSize;

    /// <summary>
    /// [S-23802] Whether the picked icon stands in <paramref name="room"/>, beside what stays on the line as long as it does: a part of the kind's
    /// that does not fold, the buttons of a line whose name gives way first, the overview's least of a rolled-up bar, and of one with no
    /// <paramref name="buttons"/> at all the figure.
    /// </summary>
    private bool HoldsIcon(double room, double[] phrase, double buttons)
    {
        if (!double.IsFinite(room))
        {
            return true;
        }

        var stays = 0.0;
        if (_trail.Visibility == Visibility.Visible && Trail is { Visibility: Visibility.Visible } part)
        {
            if (part is LineParts parts)
            {
                stays = parts is { NameGivesWayFirst: true, Buttons: > 0 and var count } ? (count * FamilyShape.LineButton) + HeadLayout.PartGap : 0;
            }
            else
            {
                part.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
                stays = part.DesiredSize.Width + Math.Max(0, HeadLayout.PartGap - part.Margin.Left);
            }
        }

        if (_rolled == true)
        {
            return HeadForms.HoldsIcon(room, NaturalTitle(), stays + OverviewLeast(0), LettersWide());
        }

        var figure = phrase.Length > 0 && buttons <= 0 && (_answer.Count > 0 || (_figured && Trail is not LineParts { Buttons: > 0 }));
        return HeadForms.HoldsIcon(room, NaturalTitle(), stays + (figure ? HeadForms.PhraseGap + phrase[^1] : 0));
    }

    /// <summary>[S-22492] The line of an open search: its box in the title's place and its cross, then what has room beside them. Too narrow a bar ends the search.</summary>
    private HeadLine SearchLine(double room, bool searches)
    {
        if (!searches)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!HoldsSearch)
                {
                    CloseSearch();
                }
            });
        }

        // [S-23802] The picked icon stays where it stands while the box and its cross have their least beside it: opening a search moves nothing.
        var icon = _icon is not null && HeadForms.Searches(room - HeadForms.LeadRoom, Cross);
        room -= icon ? HeadForms.LeadRoom : 0;
        var (marks, chevron, parts) = HeadForms.Searching(room, Cross, _statusRoom, _rolled is null ? 0 : FamilyShape.LineButton);
        (_phraseRoom, _folds, _worded, _leads, _mores) = (0, (parts, parts), -1, icon, false);
        if (_trail.Visibility == Visibility.Visible && Trail is LineParts { Visibility: Visibility.Visible } line)
        {
            line.Fold(parts, 0, parts);
        }

        Shown(_search, true);
        Shown(_edge, false);
        Shown(_chevron, chevron);
        _held = marks;
        Holds(marks);
        if (_statusRoom > 0)
        {
            StatusBefore();
        }

        return new HeadLine(true, chevron, false, true, _title.FontSize);
    }

    /// <summary>Whether the status is drawn over this width.</summary>
    private bool _held = true;

    /// <summary>[S-22486] The room the parts were folded to (<see cref="HeadForms.Folds"/>).</summary>
    private (double Width, double Labels) _folds;

    /// <summary>[S-22485] What the whole phrase takes after the title, the gap before it with it.</summary>
    private double _phraseRoom;

    /// <summary>Whether any of the kind's parts stands on the line now.</summary>
    private bool PartsStand => _trail.Visibility == Visibility.Visible && Trail is { Visibility: Visibility.Visible } some
        && (some is not LineParts told || told.Children.Any(p => p.Visibility == Visibility.Visible));

    /// <summary>The gap the parts bring to what stands before them, as far as it is the phrase's.</summary>
    private double PartsGap => PartsStand ? Math.Clamp(Trail!.Margin.Left, 0, HeadForms.PhraseEnd) : 0;

    private double NaturalTitle() => _tabs is { } tabs ? tabs.Natural : Natural(_name);

    /// <summary>A name's whole width at the title's natural type, its aside with it.</summary>
    private double Natural(string name) => WidthOf(name) * FamilyType.BodyStrong.FontSize / Math.Max(1, _title.FontSize);

    /// <summary>[S-20791] The title's whole width at its natural type.</summary>
    internal double TitleRoom => NaturalTitle();

    /// <summary>[S-25025] The whole width of <paramref name="name"/> as a title here, in the title's own font where it has one: a frame that picks among names asks it.</summary>
    internal double Wide(string name)
    {
        if (_dress.Font is null)
        {
            return ItemRuler.Measure.Wide(name, FamilyType.BodyStrong);
        }

        var copy = new TextBlock { Text = name, FontSize = FamilyType.BodyStrong.FontSize, FontWeight = _title.FontWeight, FontFamily = _title.FontFamily };
        copy.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(copy.DesiredSize.Width);
    }

    /// <summary>[S-21515] The whole width of the title's own name, and of <paramref name="aside"/> after it with its space, whether it stands or not.</summary>
    internal (double Name, double Aside) Rooms(string aside)
    {
        var name = Width(new TextBlock { Text = _name, FontSize = FamilyType.BodyStrong.FontSize, FontWeight = _title.FontWeight, FontFamily = _title.FontFamily });
        if (string.IsNullOrEmpty(aside))
        {
            return (name, 0);
        }

        var words = new TextBlock { FontFamily = _title.FontFamily };
        words.Inlines.Add(Family.Run(FamilyType.Body, ColourRole.TextSecondary, "\u00A0" + aside + "\u200B"));
        return (name, Width(words));

        static double Width(TextBlock text)
        {
            text.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            return Math.Ceiling(text.DesiredSize.Width);
        }
    }

    /// <summary>The title's whole width, as it would stand with room to spare.</summary>
    private double TitleWidth() => _tabs is { } tabs ? tabs.Natural : WidthOf(_name);

    private double WidthOf(string name)
    {
        var words = _aside.Length == 0 ? name : name + " " + _aside;
        if (words.Length == 0)
        {
            return 0;
        }

        // [S-22623] Kept while the type is the same: the bar is measured with every reading, its name stays.
        if (!ReferenceEquals(_widthsType, FamilyLook.Type) || _widths.Count >= 64)
        {
            _widthsType = FamilyLook.Type;
            _widths.Clear();
        }

        var size = _title.FontSize;
        if (!_widths.TryGetValue((words, size), out var width))
        {
            var copy = new TextBlock { Text = words, FontSize = size, FontWeight = _title.FontWeight, FontFamily = _title.FontFamily };
            copy.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            _widths[(words, size)] = width = copy.DesiredSize.Width;
        }

        return width;
    }

    private readonly Dictionary<(string Words, double Size), double> _widths = [];
    private object? _widthsType;
}
