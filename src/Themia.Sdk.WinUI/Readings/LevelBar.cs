using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.WinUI.Bases.Head;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Readings;

/// <summary>
/// [S-22840] The card of a level that is set by hand (volume, brightness): the lists' title bar (<see cref="HeadFrame"/>) with the level at its
/// end, over the thick bar every reading has (<see cref="SeekBar"/>) where <see cref="LevelLayout"/> puts it. It decides nothing itself.
/// </summary>
public sealed partial class LevelBar : Grid
{
    private readonly HeadFrame _frame = new();
    private readonly SeekBar _bar = new(1);
    private readonly MessageView _message = new();
    private readonly TextRuler _ruler = new();
    private readonly Body _body;
    private readonly Button _button;
    private readonly FontIcon _icon = Family.Glyph(string.Empty, FamilyShape.Icon, ColourRole.TextPrimary);
    private readonly Func<IReadOnlyList<string>> _titles;
    private HeadConfig _head = new();
    private LevelTold _told = new(string.Empty, [], 0) { Glyph = string.Empty };
    private WidgetArea _area;
    private double _band;
    private bool _bare;
    private bool _plated;

    /// <param name="titles">Its name, then its shorter wordings: the title bar says the longest that is whole beside the level.</param>
    public LevelBar(IWidgetHost host, Func<IReadOnlyList<string>> titles)
    {
        _titles = titles ?? throw new ArgumentNullException(nameof(titles));
        _button = ControlsBlock.IconButton(string.Empty, string.Empty, () => Pressed?.Invoke());
        _button.BorderThickness = new Thickness(0);
        Plate();
        _bar.Moved += value => Moved?.Invoke(value);
        _bar.HeldChanged += held => HeldChanged?.Invoke(held);
        _body = new Body(this);
        _frame.Head.Searchable = false;
        _frame.Titled(Title);
        _frame.Least(() => MeterLayout.Body(_area.Width, _area.Height - ListEdge.Margin.Top), host);
        _frame.BodySized = Stand;
        _frame.Add(_body);
        _frame.Message(_message);
        Children.Add(_frame);
    }

    /// <summary>The hand moved the bar: 0..100.</summary>
    public event Action<double>? Moved;

    /// <summary>The bar was taken (true) or let go.</summary>
    public event Action<bool>? HeldChanged;

    /// <summary>The button was pressed.</summary>
    public event Action? Pressed;

    /// <summary>[S-20164] The title bar's own commands for the card's menu.</summary>
    public IReadOnlyList<WidgetAction> Actions => _frame.Actions;

    /// <summary>[S-20056] On its card, or transparent: the bar then reaches the sides.</summary>
    public WidgetGround Ground
    {
        set
        {
            _bare = value == WidgetGround.Transparent;
            _frame.Ground = value;
            _frame.Apart = _bare;
            _body.Again();
        }
    }

    public void Attach(IWidgetSurface? surface) => _frame.Attach(surface);

    public void Detach() => _frame.Detach();

    /// <summary>What the title bar remembers: on every attach and config change.</summary>
    public void Use(HeadConfig head)
    {
        _head = head ?? throw new ArgumentNullException(nameof(head));
        _frame.Show(head);
        if (_area.IsMeasured)
        {
            Stand(_frame.Size(_area));
        }
    }

    public void Size(WidgetArea area)
    {
        _area = area;
        if (_told.Absent is null)
        {
            Say();
        }

        _frame.Retitle();
        Stand(_frame.Size(area));
    }

    /// <summary>The words again in the language now current; the kind shows its level again after it.</summary>
    public void Relabel() => _frame.Relabel();

    public void Show(LevelTold told)
    {
        ArgumentNullException.ThrowIfNull(told);
        _told = told;
        if (told.Absent is { } absent)
        {
            _message.Show(absent);
            _body.Visibility = Visibility.Collapsed;
            _frame.Head.Answer([], []);
            _frame.Head.Overview([]);
        }
        else
        {
            _message.Hide();
            _body.Visibility = Visibility.Visible;
            Say();
        }

        _frame.Retitle();
        _body.Again();
    }

    /// <summary>The level at the title bar's end, in the room it holds at this width.</summary>
    private void Say()
    {
        IReadOnlyList<MeterRun> now = [Run(_told.Says)], held = [Run(Held)];
        _frame.Head.Answer([now], [held]);
        _frame.Head.Overview([now], 0, [held]);
    }

    private static MeterRun Run(string text) => new(text, MeterStep.BodyStrong, ColourRole.TextPrimary, AtEnd: true);

    /// <summary>
    /// The widest thing the level can say, whose room is held; in a card too narrow for that beside the shortest name, what it says now, so a level
    /// is not left out for a word that does not stand there.
    /// </summary>
    private string Held
    {
        get
        {
            var widest = _told.Widest.Append(_told.Says).MaxBy(Wide) ?? string.Empty;
            return !_area.IsMeasured || Wide(_titles()[^1]) + Gaps + Wide(widest) <= Room ? widest : _told.Says;
        }
    }

    private static double Gaps => HeadForms.PhraseGap + HeadForms.PhraseEnd;

    /// <summary>The title bar's width for its name and its level.</summary>
    private double Room => _area.Width - (2 * HeadLayout.SideInset(_bare)) - HeadForms.IconRoom(_head) - (_head.RollUp ? FamilyShape.LineButton : 0);

    private double Wide(string text) => _ruler.Wide(text, FamilyType.BodyStrong);

    private string Title()
    {
        var titles = _titles();
        if (!_area.IsMeasured)
        {
            return titles[0];
        }

        var level = _told.Absent is null ? Gaps + Wide(Held) : 0;
        return MeterNames.Fit(titles, Room - level, Wide) ?? titles[^1];
    }

    private void Stand(WidgetArea slot)
    {
        _band = _area.IsMeasured ? Math.Max(0, _area.Height - slot.Height) : 0;
        _body.Again();
    }

    /// <summary>The button's own fill at rest: the track's, as the bar beside it, or none for a glyph alone; the pointer's fills are the family's.</summary>
    private void Plate()
    {
        var fill = Family.Brush(_plated ? ColourRole.Track : ColourRole.Clear);
        _button.Background = fill;
        foreach (var state in new[] { string.Empty, "Disabled" })
        {
            _button.Resources["ButtonBackground" + state] = fill;
        }
    }

    private sealed partial class Body(LevelBar owner) : PlacedPanel
    {
        public new void Again() => base.Again();

        protected override void Lay(double width, double height)
        {
            var told = owner._told;
            var face = LevelLayout.Fit(new MeterRoom(width, height + owner._band, owner._band, owner._head.Place != HeadPlace.Hidden, owner._bare), told.Press is not null);
            owner._bar.Show(told.Share, told.Drags, $"{owner._titles()[0]} {told.Says}", told.Quiet ? ColourRole.TextTertiary : ColourRole.Accent);
            Put(owner._bar, face.Bar);
            if (told.Press is not { } press)
            {
                if (face.Lead.Width > 0)
                {
                    owner._icon.Glyph = told.Glyph;
                    Put(owner._icon, face.Lead);
                }

                return;
            }

            if (owner._plated != face.Plated)
            {
                owner._plated = face.Plated;
                owner.Plate();
            }

            CardParts.Look(owner._button, told.Glyph, press);
            (owner._button.Width, owner._button.Height) = (face.Lead.Width, face.Lead.Height);
            var round = Math.Min(face.Lead.Height / 2, FamilySpace.S2);
            owner._button.CornerRadius = new CornerRadius(round);
            Put(owner._button, face.Lead);
        }
    }
}
