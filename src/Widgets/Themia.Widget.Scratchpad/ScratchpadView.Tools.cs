using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Themia.App.Shell.Motion;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Themia.Widget.Scratchpad;

namespace Themia.App.Widgets;

/// <summary>
/// [S-21712] The pad's tools: 24 boxes of their own, one size on every card. An ink is a disc of 16 in its colour (a data colour, [S-6705])
/// with a hairline, so a pale one shows on a light card; the one drawn with keeps the 16 as a ring of the accent round a disc of 8. A nib is a
/// dot a little over its width, the chosen one in the primary role. The eraser, undo, clear and full screen are glyphs. Where the row has room for
/// the chosen ink or nib alone, a press on it opens the others. Picking an ink or a nib leaves the eraser.
/// </summary>
internal sealed partial class ScratchpadView
{
    /// <summary>The chosen ink's disc inside its ring.</summary>
    private const double ChosenDisc = FamilySpace.S2;

    /// <summary>A tool that says what is chosen: told again on every change (<see cref="UpdateTools"/>).</summary>
    private sealed record Mark(Border Button, Action Tell);

    /// <summary>The tools of one place: the card's, a flyout's, full screen's.</summary>
    private sealed class ToolSet
    {
        public List<Mark> Marks { get; } = [];
    }

    /// <summary>The card's own tools, each made as the plan first asks for it.</summary>
    private readonly Dictionary<(PadTool Tool, int Index), Border> _row = [];
    private readonly ToolSet _rowSet = new();
    private readonly ToolSet _headSet = new();
    private readonly ToolSet _flyoutSet = new();

    /// <summary>The title bar's: the way to another drawing ([S-24568]), clear and full screen.</summary>
    private readonly LineParts _headTools = new() { NameGivesWayFirst = true };
    private Border? _headButton;

    private void BuildHeadTools()
    {
        // [S-24594] A line has two parts with buttons at most (LineRules.MaxButtons), the way to another drawing is one: clear and full screen stay or give way as one.
        var tools = new StackPanel { Orientation = Orientation.Horizontal, Children = { Make(_headSet, PadTool.Clear, 0), Make(_headSet, PadTool.FullScreen, 0) } };
        _headButton = _headTools.Add(LinePartKind.Button, new Border { Child = tools, Width = tools.Children.Count * PadLayout.Tool });

        _frame.Head.Trail = _headTools;
    }

    /// <summary>The card's own <paramref name="tool"/>.</summary>
    private Border RowTool(PadTool tool, int index)
    {
        if (!_row.TryGetValue((tool, index), out var button))
        {
            button = _row[(tool, index)] = Make(_rowSet, tool, index);

            // Its box is the plan's: the family's 24, less on a card that is lower.
            button.Width = double.NaN;
            button.Height = double.NaN;
            _rowSet.Marks[^1].Tell();
        }

        return button;
    }

    /// <summary>A new button of <paramref name="tool"/> in <paramref name="set"/>.</summary>
    private Border Make(ToolSet set, PadTool tool, int index)
    {
        var chosen = index == PadToolBox.Chosen;
        var mark = tool switch
        {
            PadTool.Ink => InkMark(chosen ? null : InkPalette.Inks[index]),
            PadTool.Nib => NibMark(chosen ? null : InkPalette.Widths[index]),
            PadTool.Eraser => EraserMark(),
            PadTool.Undo => GlyphMark(Glyphs.Undo, static () => ScratchpadStr.WidgetsC_Scratchpad_Undo.Text(), Undo, () => _undo.CanUndo),
            PadTool.Clear => GlyphMark(Glyphs.Delete, static () => ScratchpadStr.WidgetsC_Scratchpad_ClearAll.Text(), ClearAll, () => Drawing.Strokes.Count > 0),
            PadTool.FullScreen => GlyphMark(Glyphs.FullScreen, static () => Str.Kit_FullScreen.Text(), EnterFullScreen, static () => true),
        };
        set.Marks.Add(mark);
        return mark.Button;
    }

    /// <summary>An ink; with none given, the one drawn with, which opens the six.</summary>
    private Mark InkMark(ColorPreset? ink)
    {
        var line = new Ellipse { Width = FamilyShape.Icon, Height = FamilyShape.Icon };
        var disc = new Ellipse();
        Border button = null!;
        button = ToolLine.Tool(
            new Grid { Width = FamilyShape.Icon, Height = FamilyShape.Icon, Children = { disc, line } },
            PadLayout.Tool,
            string.Empty,
            () =>
            {
                if (ink is { } picked)
                {
                    PickInk(picked);
                }
                else
                {
                    OpenChoices(button, PadTool.Ink, InkPalette.Inks.Count);
                }
            });
        return new Mark(button, () =>
        {
            var on = ink is not { } own || InkPalette.Matches(own, _config.EffectivePenColor);
            line.Stroke = Family.Brush(on ? ColourRole.Accent : ColourRole.Track);
            line.StrokeThickness = on ? FamilyShape.Stroke : FamilyShape.Hairline;
            disc.Fill = InkBrush(ink?.Hex ?? _config.EffectivePenColor);
            disc.Width = disc.Height = on ? ChosenDisc : FamilyShape.Icon;
            ToolLine.Retip(button, ink?.Name ?? ScratchpadStr.Scratchpad_PenColorLabel.Text());
        });
    }

    /// <summary>A nib; with none given, the chosen one, which opens the three.</summary>
    private Mark NibMark(double? nib)
    {
        var dot = new Ellipse();
        Border button = null!;
        button = ToolLine.Tool(dot, PadLayout.Tool, string.Empty, () =>
        {
            if (nib is { } picked)
            {
                PickNib(picked);
            }
            else
            {
                OpenChoices(button, PadTool.Nib, InkPalette.Widths.Count);
            }
        });
        return new Mark(button, () =>
        {
            var nearest = InkPalette.NearestWidth(_config.EffectivePenWidth);
            var width = nib ?? nearest;

            // A nib is drawn a little over its width, so the finest still reads as a dot.
            dot.Width = dot.Height = width + FamilyShape.Stroke;
            dot.Fill = Family.Brush(width == nearest ? ColourRole.TextPrimary : ColourRole.TextTertiary);
            ToolLine.Retip(button, ScratchpadStr.WidgetsC_Scratchpad_PenSizeTip.Format(("size", LocaleFormat.Number(width, 0))));
        });
    }

    /// <summary>[S-1498] The eraser: on, the accent's fill with its glyph on it.</summary>
    private Mark EraserMark()
    {
        var glyph = Family.Glyph(Glyphs.EraseTool);
        var button = ToolLine.Tool(glyph, PadLayout.Tool, string.Empty, () => SetEraser(!_eraserOn));
        return new Mark(button, () =>
        {
            ToolLine.SetOn(button, _eraserOn);
            glyph.Foreground = Family.Brush(_eraserOn ? ColourRole.TextOnAccent : ColourRole.TextSecondary);
            ToolLine.Retip(button, _eraserOn ? ScratchpadStr.WidgetsC_Scratchpad_Draw.Text() : ScratchpadStr.WidgetsC_Scratchpad_EraseStrokes.Text());
        });
    }

    private static Mark GlyphMark(string glyph, Func<string> tip, Action run, Func<bool> acts)
    {
        var button = ToolLine.Tool(Family.Glyph(glyph), PadLayout.Tool, string.Empty, run);
        return new Mark(button, () =>
        {
            ToolLine.SetEnabled(button, acts(), ColourRole.TextSecondary);
            ToolLine.Retip(button, tip());
        });
    }

    /// <summary>[S-21712] The inks or the nibs over the chosen one, in a popup of their own, as every flyout of a widget ([S-1500]); a pick closes it.</summary>
    private void OpenChoices(FrameworkElement at, PadTool tool, int count)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = FamilySpace.S1 };
        var flyout = StillParts.Flyout(new Flyout { Content = line, Placement = FlyoutPlacementMode.Top, ShouldConstrainToRootBounds = false });

        // [S-3727] The popup is outside the tree that carries Themia's theme: without this it takes Windows'. [S-24885] Never the card's, whose colour may ask for the other mode's.
        flyout.FlyoutPresenterStyle = new Style(typeof(FlyoutPresenter)) { Setters = { new Setter(RequestedThemeProperty, ThemeBrush.Theme) } };
        _flyoutSet.Marks.Clear();
        for (var i = 0; i < count; i++)
        {
            var button = Make(_flyoutSet, tool, i);
            button.Tapped += (_, _) => flyout.Hide();
            line.Children.Add(button);
        }

        UpdateTools();
        flyout.Closed += (_, _) => _flyoutSet.Marks.Clear();
        FlyoutShow.At(flyout, at);
    }

    private void PickInk(ColorPreset ink)
    {
        _config.PenColor = ink.Hex;

        // Choosing an ink is choosing to draw.
        SetEraser(false);
        UpdateTools();
        _surface?.RequestSave();
    }

    private void PickNib(double width)
    {
        _config.PenWidth = width;

        // Choosing a nib is choosing to draw, as an ink is.
        SetEraser(false);
        UpdateTools();
        _surface?.RequestSave();
    }

    /// <summary>Every tool on show says what is chosen now, in the language now current.</summary>
    private void UpdateTools()
    {
        foreach (var mark in new[] { _rowSet, _headSet, _flyoutSet, _fullSet }.SelectMany(set => set.Marks))
        {
            mark.Tell();
        }
    }
}
