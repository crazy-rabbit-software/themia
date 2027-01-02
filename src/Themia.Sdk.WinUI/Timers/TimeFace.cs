using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.Readings;
using Themia.Sdk.Timers;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Timers;

/// <summary>
/// [S-21510] The body of the timers' card, drawn: it measures the texts, asks <see cref="TimeFrameLayout"/> what stands where, and puts it there. It
/// decides nothing about sizes or places itself.
/// </summary>
internal sealed partial class TimeFace : PlacedPanel
{
    private readonly Dictionary<(TimeSlot Slot, int Index), TextBlock> _texts = [];
    private readonly Dictionary<(int Index, bool Answer, bool Main, bool Switch), FrameworkElement> _buttons = [];
    private readonly TimeBarView _bar = new();
    private readonly FontIcon _warning = Family.Glyph(string.Empty);
    private readonly FontIcon _mark = Family.Glyph(string.Empty);
    private readonly FontIcon _markShade = WallpaperGlyph.ShadowOf(string.Empty, FamilyShape.Icon, ColourRole.InkShadow);
    private readonly Dictionary<TextBlock, LevelShade> _shades = [];
    private readonly TextRuler _ruler = new();
    private TimeShown? _shown;
    private double _band;
    private bool _named = true;
    private bool _bare;

    /// <summary>The title bar takes <paramref name="band"/> of the card; not <paramref name="named"/>: the user hid it; <paramref name="bare"/>: no card is under it.</summary>
    public void Stand(double band, bool named, bool bare)
    {
        if ((_band, _named, _bare) != (band, named, bare))
        {
            (_band, _named, _bare) = (band, named, bare);
            Again();
        }
    }

    public void Show(TimeShown shown)
    {
        _shown = shown ?? throw new ArgumentNullException(nameof(shown));
        // [S-24107] What a narrow title bar has no room to say, the pointer is told over the bar.
        var tip = shown.Tooltip.Length > 0 ? shown.Tooltip : shown.Draws ? shown.Line.FirstOrDefault() : null;
        if (!Equals(ToolTipService.GetToolTip(this), tip))
        {
            ToolTipService.SetToolTip(this, tip);
        }

        var said = shown.Tooltip.Length > 0 ? shown.Tooltip : string.Join(", ", new[] { shown.Names[0], shown.Figure, shown.Line.FirstOrDefault() }.Where(static s => !string.IsNullOrEmpty(s)));
        if (AutomationProperties.GetName(this) != said)
        {
            AutomationProperties.SetName(this, said);
        }

        Again();
    }

    protected override void Lay(double width, double height)
    {
        if (_shown is not { } shown)
        {
            return;
        }

        foreach (var spot in TimeFrameLayout.Fit(shown, new MeterRoom(width, height + _band, _band, _named, _bare), (text, step) => _ruler.Wide(text, MeterSteps.Of(step))))
        {
            var part = Part(shown, spot);
            Put(part, spot.Box);

            // [S-25146] On no card what warns has its shadow, in the same box.
            if (part is TextBlock text && Shade(text, spot) is { } under)
            {
                Put(under, spot.Box);
            }
            else if (_bare && spot.Slot == TimeSlot.Mark && ColourRoles.IsShaded(shown.Role))
            {
                _markShade.Glyph = _mark.Glyph;
                Put(_markShade, spot.Box);
            }
        }
    }

    /// <summary>The element a spot is drawn by, dressed for it.</summary>
    private FrameworkElement Part(TimeShown shown, TimeSpot spot)
    {
        switch (spot.Slot)
        {
            case TimeSlot.Bar:
                _bar.Show(shown.Bar!, spot.Box.Width, spot.Box.Height);
                return _bar;
            case TimeSlot.Warning:
                _warning.Glyph = shown.Warning ?? string.Empty;
                _warning.Foreground = Family.Brush(ColourRole.Caution);
                return _warning;
            case TimeSlot.Mark:
                _mark.Glyph = shown.Mark ?? string.Empty;
                _mark.Foreground = Family.Brush(shown.Role);
                return _mark;
            case TimeSlot.Button:
            case TimeSlot.Answer:
                return Pressed(shown, spot);
            default:
                return Text(spot);
        }
    }

    private TextBlock? Shade(TextBlock text, TimeSpot spot)
    {
        if (!_shades.TryGetValue(text, out var shade))
        {
            _shades[text] = shade = new LevelShade();
        }

        return shade.Of(text, spot.Runs.Select(static r => (MeterSteps.Of(r.Step), r.Role, r.Text)), _bare);
    }

    private TextBlock Text(TimeSpot spot)
    {
        if (!_texts.TryGetValue((spot.Slot, spot.Index), out var text))
        {
            text = Family.Text(FamilyType.Caption);
            Family.Figures(text);
            text.TextWrapping = TextWrapping.NoWrap;
            text.TextTrimming = TextTrimming.None;
            _texts[(spot.Slot, spot.Index)] = text;
        }

        text.TextAlignment = spot.Centred ? TextAlignment.Center : TextAlignment.Left;
        Family.Step(text, MeterSteps.Of(spot.Runs[0].Step));
        text.Inlines.Clear();
        foreach (var run in spot.Runs)
        {
            text.Inlines.Add(Family.Run(MeterSteps.Of(run.Step), run.Role, run.Text));
        }

        return text;
    }

    private FrameworkElement Pressed(TimeShown shown, TimeSpot spot)
    {
        var (index, answer) = (spot.Index, spot.Slot == TimeSlot.Answer);
        var action = (answer ? shown.Answers : shown.Actions)[index];
        var key = (index, answer, action.Main, action.On is not null);
        if (!_buttons.TryGetValue(key, out var element))
        {
            element = _buttons[key] = TimeButtons.Make(action, answer, () => Press(index, answer));
        }

        TimeButtons.Tell(element, action, spot);
        return element;
    }

    private void Press(int index, bool answer)
    {
        var actions = answer ? _shown?.Answers : _shown?.Actions;
        if (actions is not null && index < actions.Count && actions[index].Enabled)
        {
            actions[index].Run();
        }
    }
}
