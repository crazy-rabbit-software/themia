using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Sdk.Kit;
using Themia.Sdk.Schedule;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;
using Windows.UI.Text;

namespace Themia.Sdk.WinUI.Schedule;

/// <summary>
/// [S-21872] An event's row drawn (<see cref="EventRowLayout"/>) in the box it is given: 30, 40 or 60 high (20 for the quiet line of an entry of
/// whole days). It keeps its own sides, so its box is the card's (or a column's) whole width, unless it is <see cref="Bare"/>. Its owner takes the click and the hover.
/// </summary>
public sealed partial class EventRowView : SchedulePanel
{
    private readonly TextRuler _ruler = new();
    private readonly Dictionary<EventPart, TextBlock> _texts = [];
    private readonly Border _bar = new() { CornerRadius = Family.Round(FamilyShape.Stroke, FamilyShape.Row1) };
    private readonly Dictionary<bool, Button> _joins = [];
    private EventRow? _row;
    private bool _bare;
    private bool _folds;
    private Action<EventRow>? _joined;

    /// <summary>In a box without the insets: a list's item, which keeps its own, or a transparent card.</summary>
    public bool Bare
    {
        get => _bare;
        set
        {
            if (value != _bare)
            {
                _bare = value;
                Changed();
            }
        }
    }

    /// <summary>The one event its card is about, or a row of a narrow card with the room for it, and no list's: a long name takes a second line where the box has three.</summary>
    public bool Folds
    {
        get => _folds;
        set
        {
            if (value != _folds)
            {
                _folds = value;
                Changed();
            }
        }
    }

    /// <summary>[S-21872] Where the text of a row <paramref name="width"/> by <paramref name="height"/> starts in the language and on the clock in use.</summary>
    public static double TextStart(double width, double height)
        => EventRowLayout.TextStart(width, height, EventRowLayout.TimeColumn(Strings.Current, Themia.Sdk.WinUI.Items.ItemRuler.Measure.Wide), Themia.Sdk.WinUI.Items.ItemRuler.Measure.Wide);

    /// <summary>The row it shows.</summary>
    public EventRow? Row => _row;

    /// <summary>Show <paramref name="row"/>; <paramref name="join"/> runs on its Join (the host's launcher), null: no Join in this place.</summary>
    public void Show(EventRow row, Action<EventRow>? join = null)
    {
        ArgumentNullException.ThrowIfNull(row);
        _row = row;
        _joined = join;
        Changed();
    }

    protected override void Write(double width, double height)
    {
        if (_row is not { } row)
        {
            return;
        }

        var fit = EventRowLayout.Of(row, width, height, EventRowLayout.TimeColumn(Strings.Current, _ruler.Wide), _ruler.Wide, _joined is not null, _bare, _folds);
        _bar.Background = EventColours.Of(row);
        _bar.Opacity = row.Quiet ? DayTrack.OverShade : 1;
        Stand(_bar, fit.Bar);
        foreach (var text in fit.Texts)
        {
            Text(text);
        }

        if (fit.Join.Width > 0)
        {
            Stand(Join(row.Near), fit.Join);
        }
    }

    private void Text(EventText text)
    {
        if (!_texts.TryGetValue(text.Part, out var block))
        {
            _texts[text.Part] = block = Family.Text(text.Step);
            Family.Figures(block);
        }

        Family.Step(block, text.Step);
        block.TextAlignment = text.AtEnd ? TextAlignment.Right : TextAlignment.Left;
        block.TextWrapping = text.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        block.MaxLines = text.Lines;
        block.TextDecorations = text.Struck ? TextDecorations.Strikethrough : TextDecorations.None;
        block.Inlines.Clear();
        foreach (var piece in text.Pieces)
        {
            block.Inlines.Add(Family.Run(text.Step with { SemiBold = piece.Strong }, piece.Role, piece.Text));
        }

        Stand(block, text.Box);
    }

    /// <summary>The Join of its look: a button's style is set once, so the plain one and the one in the accent are two.</summary>
    private Button Join(bool near) => _joins.TryGetValue(near, out var button)
        ? button
        : _joins[near] = ScheduleParts.Join(near, () =>
        {
            if (_row is { } row)
            {
                _joined?.Invoke(row);
            }
        });
}
