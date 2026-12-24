using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Cards;

/// <summary>
/// [S-21661] A card's face drawn (<see cref="CardFace"/>): the parts its kind's pure rule places for the box, and nothing it does not name. The
/// parts are kept and written again, so a reading that comes round builds nothing.
/// </summary>
public sealed partial class CardFaceView : PlacedPanel
{
    private readonly TextRuler _ruler = new();
    private readonly List<Written> _texts = [];
    private readonly List<FontIcon> _glyphs = [];
    private readonly List<ChartBar> _bars = [];
    private readonly List<(Border Track, Border Fill)> _quiet = [];
    private readonly List<Border> _rules = [];
    private readonly List<Border> _plates = [];
    private readonly List<Disc> _discs = [];
    private readonly Dictionary<(string Key, bool Worded, bool Small), Button> _buttons = [];
    private Func<double, double, Func<string, TypeStep, double>, IReadOnlyList<CardPart>>? _plan;

    /// <summary>A button was pressed, by its key.</summary>
    public event Action<string>? Pressed;

    /// <summary>Lay the parts <paramref name="plan"/> gives for the card's width and height, measuring texts with what it is handed; asked on every new size too.</summary>
    public void Show(Func<double, double, Func<string, TypeStep, double>, IReadOnlyList<CardPart>> plan)
    {
        _plan = plan ?? throw new ArgumentNullException(nameof(plan));
        Again();
    }

    protected override void Lay(double width, double height)
    {
        if (_plan is not { } plan)
        {
            return;
        }

        var (texts, glyphs, bars, quiet, rules, plates, discs) = (0, 0, 0, 0, 0, 0, 0);
        foreach (var part in plan(width, height, _ruler.Wide))
        {
            switch (part)
            {
                case CardText text:
                    var written = Next(_texts, ref texts, static () => new Written());
                    written.Show(text);
                    Put(written.Text, Room(text));
                    break;
                case CardGlyph glyph:
                    var icon = Next(_glyphs, ref glyphs, static () => Family.Glyph(string.Empty));
                    icon.Glyph = glyph.Glyph;
                    icon.FontSize = icon.Width = icon.Height = glyph.Box.Width;
                    icon.Foreground = Family.Brush(glyph.Role);
                    Put(icon, glyph.Box);
                    break;
                case CardBar { Quiet: false } bar:
                    var drawn = Next(_bars, ref bars, static () => new ChartBar());
                    drawn.Role(bar.Role);
                    drawn.Show(Share(bar));
                    Put(drawn, bar.Box);
                    break;
                case CardBar bar:
                    var (track, fill) = Next(_quiet, ref quiet, static () => (Track(), Track()));
                    track.Background = Family.Brush(ColourRole.Track);
                    fill.Background = Family.Brush(bar.Role);
                    fill.Opacity = bar.Role == ColourRole.Accent ? FamilyShape.SecondShade : 1;
                    Put(track, bar.Box);
                    Put(fill, bar.Box with { Width = Share(bar) <= 0 ? 0 : Math.Max(bar.Box.Height, Math.Round(bar.Box.Width * Share(bar))) });
                    break;
                case CardRule rule:
                    var line = Next(_rules, ref rules, static () => new Border { IsHitTestVisible = false });
                    line.Background = Family.Brush(ColourRole.Track);
                    Put(line, rule.Box);
                    break;
                case CardPlate plate:
                    var under = Next(_plates, ref plates, Plate);
                    under.Background = Family.Brush(plate.Role);
                    Put(under, plate.Box);
                    break;
                case CardDisc disc:
                    var ground = Next(_discs, ref discs, static () => new Disc());
                    ground.Show(disc);
                    Put(ground.Root, disc.Box);
                    break;
                case CardButton button:
                    Put(Of(button), button.Box);
                    break;
            }
        }
    }

    private static double Share(CardBar bar) => double.IsFinite(bar.Share) ? Math.Clamp(bar.Share, 0, 1) : 0;

    /// <summary>A letter's side may stand past its width: a text that is whole is never cut by a part of a DIP.</summary>
    private static GraphBox Room(CardText text)
    {
        const double spare = 2;
        return text.Cut || text.Lines > 1 ? text.Box : text.Align switch
        {
            CardAlign.End => text.Box with { X = text.Box.X - spare, Width = text.Box.Width + spare },
            CardAlign.Middle => text.Box with { X = text.Box.X - spare, Width = text.Box.Width + (2 * spare) },
            _ => text.Box with { Width = text.Box.Width + spare },
        };
    }

    private static Border Track() => new() { CornerRadius = Family.Round(FamilyShape.Track, FamilyShape.Track), IsHitTestVisible = false };

    /// <summary>Under every other part, whichever was made first.</summary>
    private static Border Plate()
    {
        var plate = new Border { CornerRadius = Family.Round(2 * FamilyShape.Radius, 2 * FamilyShape.Radius), IsHitTestVisible = false };
        Canvas.SetZIndex(plate, -1);
        return plate;
    }

    private static T Next<T>(List<T> parts, ref int at, Func<T> make)
    {
        if (at == parts.Count)
        {
            parts.Add(make());
        }

        return parts[at++];
    }

    private Button Of(CardButton part)
    {
        var small = part.Box.Height < FamilyShape.Button;
        if (!_buttons.TryGetValue((part.Key, part.Worded, small), out var button))
        {
            void Run() => Pressed?.Invoke(part.Key);
            button = part.Worded ? ControlsBlock.TextButton(part.Name, main: false, Run)
                : small ? CardParts.Square(part.Glyph, part.Name, Run)
                : ControlsBlock.IconButton(part.Glyph, part.Name, Run);

            // A button's own click is never the card's.
            button.Tapped += static (_, args) => args.Handled = true;
            button.IsTabStop = false;
            _buttons[(part.Key, part.Worded, small)] = button;
        }

        (button.Width, button.Height) = (part.Box.Width, part.Box.Height);
        if (part.Worded)
        {
            button.Padding = default;
            ControlsBlock.Relabel(button, part.Name);
        }
        else if (AutomationProperties.GetName(button) != part.Name)
        {
            ToolTipService.SetToolTip(button, part.Name);
            AutomationProperties.SetName(button, part.Name);
        }

        return button;
    }

    /// <summary>A text of several steps on one baseline, written again only where it says something else.</summary>
    private sealed class Written
    {
        private CardText? _shown;
        private object? _type;

        public TextBlock Text { get; } = Family.Text(FamilyType.Caption);

        public Written()
        {
            Family.Figures(Text);
            Text.IsHitTestVisible = false;
        }

        public void Show(CardText text)
        {
            if (ReferenceEquals(_type, FamilyLook.Type) && text.Equals(_shown))
            {
                return;
            }

            (_shown, _type) = (text, FamilyLook.Type);
            Text.TextTrimming = text.Cut || text.Lines > 1 ? TextTrimming.CharacterEllipsis : TextTrimming.None;
            Text.TextWrapping = text.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
            Text.MaxLines = text.Lines;
            Text.TextAlignment = text.Align switch { CardAlign.End => TextAlignment.Right, CardAlign.Middle => TextAlignment.Center, _ => TextAlignment.Left };
            Family.Step(Text, text.Step);
            Text.Inlines.Clear();
            foreach (var run in text.Runs)
            {
                Text.Inlines.Add(Family.Run(run.Step, run.Role, run.Text));
            }
        }
    }

    /// <summary>A person's initials on their round ground, their glyph where there are none.</summary>
    private sealed class Disc
    {
        private readonly TextBlock _initials = Family.Text(FamilyType.Caption, ColourRole.TextSecondary);
        private readonly FontIcon _glyph = Family.Glyph(string.Empty);

        public Border Root { get; } = new() { IsHitTestVisible = false };

        public Disc()
        {
            _initials.HorizontalAlignment = HorizontalAlignment.Center;
            _initials.VerticalAlignment = VerticalAlignment.Center;
            _glyph.HorizontalAlignment = HorizontalAlignment.Center;
            _glyph.VerticalAlignment = VerticalAlignment.Center;
            Root.Child = new Grid { Children = { _initials, _glyph } };
        }

        public void Show(CardDisc disc)
        {
            var named = disc.Initials.Length > 0;
            Root.Background = Family.Brush(ColourRole.Subtle);
            Root.CornerRadius = Family.Round(disc.Box.Width, disc.Box.Height);
            _initials.Text = disc.Initials;
            _initials.Visibility = named ? Visibility.Visible : Visibility.Collapsed;
            _glyph.Glyph = disc.Glyph;
            _glyph.Visibility = named ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
