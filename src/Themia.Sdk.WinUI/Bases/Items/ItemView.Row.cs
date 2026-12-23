using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk.Bases;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.Sdk.WinUI.Items;

/// <summary>
/// [S-20604] The row and the thin row as a single item's face, alone in its card: the form <see cref="RowForms"/> picks for the
/// box, drawn as one at its scale. The parts are the row's own (nothing is made twice): a form hides those it leaves out and
/// lays the rest on the row's line or under each other. A row of a list is never fitted: its height is its list's.
/// </summary>
public sealed partial class ItemView
{
    /// <summary>What was drawn by the last <see cref="Show"/>, before a form hid any of it; null: not read yet.</summary>
    private RowParts? _parts;
    private RowFit? _fit;
    private ItemDraw? _drawn;
    private bool _drawnLead, _drawnTitle, _drawnSubtitle, _drawnBlock, _drawnBar, _drawnArrow, _drawnSlider;
    private readonly ScaleTransform _grown = new();
    private readonly ScaleTransform _leadGrown = new();

    /// <summary>The form it is drawn in; null in a list, whose rows have none.</summary>
    internal RowFit? Fitted => _fit;

    /// <summary>Remember what <see cref="Show"/> drew: the next <see cref="FitRow"/> starts from it.</summary>
    private void Drawn(ItemDraw draw)
    {
        _drawn = draw;
        _parts = null;
        _drawnLead = _lead.Visibility == Visibility.Visible;
        _drawnTitle = _title.Visibility == Visibility.Visible && _title.Text.Length > 0;
        _drawnSubtitle = _subtitle.Visibility == Visibility.Visible;
        _drawnBlock = _block.Visibility == Visibility.Visible;
        _drawnBar = _bar.Visibility == Visibility.Visible;
        _drawnArrow = _arrow.Visibility == Visibility.Visible;
        _drawnSlider = _slider is { Visibility: Visibility.Visible };
    }

    /// <summary>
    /// [S-20604] Take the form a card of <paramref name="width"/> by <paramref name="height"/> holds; returns the scale it is drawn
    /// at. Its list measures and arranges it in the card over that scale.
    /// </summary>
    internal double FitRow(double width, double height)
    {
        var read = _parts is null;
        var parts = _parts ??= ReadParts();
        var fit = RowForms.Fit(parts, width, height);
        if (!(fit.Scale > 0))
        {
            fit = fit with { Scale = 1 };
        }

        if (read || _fit != fit)
        {
            _fit = fit;
            Lay(fit);
        }

        return fit.Scale;
    }

    /// <summary>The parts' widths at scale 1, every one whole.</summary>
    private RowParts ReadParts()
    {
        var whole = new Size(double.PositiveInfinity, double.PositiveInfinity);
        Parts(new RowFit(RowForm.Full, 1));
        double Wide(FrameworkElement part, bool drawn)
        {
            if (!drawn)
            {
                return 0;
            }

            part.Measure(whole);
            // One more than it asks: at a scale of no whole number a rounded column could cut its last letter.
            return Math.Ceiling(part.DesiredSize.Width - part.Margin.Left - part.Margin.Right) + 1;
        }

        var end = _drawnBlock && ShownEnd() is not null;
        var reading = end && _figure.Visibility == Visibility.Visible;
        var line = Wide(_line, end);
        var lineHeight = end ? _line.DesiredSize.Height : 0;
        var number = 0.0;
        if (reading)
        {
            Figure(RowForm.Number);
            _figure.Measure(whole);
            number = _figure.DesiredSize.Width;
            Figure(RowForm.Full);
        }

        var controls = _controls is { Shown.Count: > 0 } shown ? Wide(shown, true) : 0;
        var natural = ItemLayout.ListNatural(_drawn!.Shape);
        natural = _style == ItemStyle.ColumnList ? ItemLayout.CompactNatural(_drawn.Shape) : natural;
        natural = ItemGrid.Default().Whole(natural);
        var parts = new RowParts
        {
            Thin = _style == ItemStyle.ColumnList,
            Lead = _drawnLead ? _lead.Width : 0,
            Glyph = !_drawnLead ? 0 : _lead.ShowsPicture ? _lead.Width : ItemLayout.LeadGlyph(ItemDensities.Of(_style)),
            Title = Wide(_title, _drawnTitle),
            Subtitle = Wide(_subtitle, _drawnSubtitle),
            End = line,
            EndHeight = lineHeight,
            EndText = reading ? _figure.FontSize : _action.Visibility == Visibility.Visible ? _action.FontSize : _end.FontSize,
            Reading = reading,
            Action = end && _action.Visibility == Visibility.Visible,
            Number = number,
            Arrow = end && _drawnArrow ? ItemLayout.ArrowRoom : 0,
            Bar = _drawnBar && _atValue ? _bar.Width : 0,
            Under = _drawnBar && !_atValue ? FamilySpace.S3 + FamilyShape.Track : 0,
            Controls = controls,
            ControlsHeight = controls > 0 ? _controls!.DesiredSize.Height : 0,
            Slider = _drawnSlider ? ItemSliders.Least : 0,
            Line = FamilySpace.Within(natural),
        };

        // Measured whole here, out of their panels' own pass: the panels measure them again in the room the form gives.
        foreach (var part in new UIElement?[] { _line, _block, _texts, _controls, _slider?.Parent as UIElement, this })
        {
            part?.InvalidateMeasure();
        }

        return parts;
    }

    private static Visibility If(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>The texts' element among the row's children: their panel, or the line they share with a slider.</summary>
    private FrameworkElement Texts => _slider?.Parent as FrameworkElement ?? (FrameworkElement)_texts!;

    /// <summary>Show the parts of <paramref name="fit"/>'s form, hide the rest.</summary>
    private void Parts(RowFit fit)
    {
        var form = fit.Form;
        var end = _drawnBlock && ShownEnd() is not null;
        var controls = _controls is { Shown.Count: > 0 };
        var button = end && _action.Visibility == Visibility.Visible;
        _lead.Visibility = If(_drawnLead && fit.Lead);
        _title.Visibility = If(_drawnTitle && (fit.Title || (form == RowForm.Bare && (!end || button) && !controls)));
        _subtitle.Visibility = If(_drawnSubtitle && fit.Extras);
        _bar.Visibility = If(_drawnBar && fit.Extras);
        _arrow.Visibility = If(_drawnArrow && fit.Arrow && (fit.Across || _arrow.Opacity > 0));
        _block.Visibility = If(_drawnBlock && form != RowForm.Mark && (!button || fit.Controls) && (end || fit.Extras));
        if (_slider is not null)
        {
            _slider.Visibility = If(_drawnSlider && fit.Extras);
        }

        if (_controls is not null)
        {
            _controls.Visibility = If(controls && (fit.Controls || (form == RowForm.Bare && (!end || button))));
        }

        Texts.Visibility = If(_title.Visibility == Visibility.Visible || _subtitle.Visibility == Visibility.Visible || _slider is { Visibility: Visibility.Visible });
        Figure(form);
    }

    /// <summary>The reading's figure as <paramref name="form"/> draws it: its unit or not, the display size in a stack, its room held to the kind's widest either way (WR-15).</summary>
    private void Figure(RowForm form)
    {
        if (Item?.End is not { Kind: ItemEndKind.Reading } end)
        {
            return;
        }

        var number = form == RowForm.Number;
        Family.Step(_figure, new RowFit(form, 1).Stacked ? RowForms.StackValue : ItemLayout.ValueTypeOf(ItemLayout.ValueDensity(_style)));
        Runs(_figure, number ? RowForms.Number(end.Value) : end.Value, number ? string.Empty : end.Unit, !number);
        var held = _drawn?.Held;
        HoldValue(held is { } widest && number ? new ReadoutText(RowForms.Number(widest.Value)) : held, _figure);
    }

    private void Lay(RowFit fit)
    {
        Parts(fit);
        var across = fit.Across;
        RowDefinitions.Clear();
        RowDefinition Star() => new() { Height = new GridLength(1, GridUnitType.Star) };
        RowDefinitions.Add(Star());
        for (var i = 0; i < (across ? 2 : 5); i++)
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        RowDefinitions.Add(Star());

        // The parts stand centred down the card, so nothing keeps the inset there: the fit already did.
        Padding = new Thickness(fit.Inset.X / fit.Scale, 0, fit.Inset.X / fit.Scale, 0);
        var alignment = across ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        var text = across ? TextAlignment.Left : TextAlignment.Center;
        (_title.TextAlignment, _subtitle.TextAlignment) = (text, text);
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = alignment;
        }

        _figure.TextAlignment = across ? TextAlignment.Right : TextAlignment.Center;
        if (_texts is ItemLinePanel panel)
        {
            panel.Stacked = !across;
        }

        if (_slider?.Parent is ItemSliderLine shared)
        {
            shared.OneLine = across && _style == ItemStyle.ColumnList;
        }

        if (_atValue)
        {
            _bar.HorizontalAlignment = alignment;
        }

        LeadAt(fit.Form, across);
        _block.HorizontalAlignment = across ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
        var columns = ColumnDefinitions.Count;
        void At(FrameworkElement part, int row, int column, int span)
        {
            SetRow(part, row);
            SetColumn(part, column);
            SetColumnSpan(part, span);
        }

        if (across)
        {
            At(_lead, 1, 0, 1);
            At(Texts, 1, 1, 1);
            At(_block, 1, 2, 1);
            _block.Margin = new Thickness(FamilySpace.S3 + _room, 0, 0, 0);
            if (!_atValue)
            {
                At(_bar, 2, 0, columns);
                _bar.Margin = new Thickness(0, FamilySpace.S3, 0, 0);
            }

            if (_controls is not null)
            {
                At(_controls, 1, columns - 1, 1);
                _controls.HorizontalAlignment = HorizontalAlignment.Left;
                _controls.Margin = new Thickness(FamilySpace.S3, 0, 0, 0);
            }

            return;
        }

        At(_lead, 1, 0, columns);
        // A button stands under what it is for, a value over its name.
        var button = _action.Visibility == Visibility.Visible;
        At(_block, button ? 5 : 2, 0, columns);
        At(Texts, 3, 0, columns);
        _block.Margin = new Thickness(0, button ? FamilySpace.S3 : 0, 0, _atValue && _bar.Visibility == Visibility.Visible ? FamilySpace.S1 : 0);
        if (!_atValue)
        {
            At(_bar, 4, 0, columns);
            _bar.Margin = new Thickness(0, FamilySpace.S2, 0, 0);
        }

        if (_controls is not null)
        {
            At(_controls, 5, 0, columns);
            _controls.HorizontalAlignment = HorizontalAlignment.Center;
            _controls.Margin = new Thickness(0, fit.Stacked ? FamilySpace.S3 : 0, 0, 0);
        }
    }

    /// <summary>The lead at the side its form draws it, in a slot of that side: the slot it was made with, scaled.</summary>
    private void LeadAt(RowForm form, bool across)
    {
        var slot = _lead.Width;
        var side = RowForms.LeadSide(form, slot);
        var more = (side - slot) / 2;
        _leadGrown.ScaleX = _leadGrown.ScaleY = side / slot;
        _lead.RenderTransformOrigin = new Point(0.5, 0.5);
        _lead.RenderTransform = _leadGrown;
        _lead.HorizontalAlignment = across ? HorizontalAlignment.Left : HorizontalAlignment.Center;
        _lead.Margin = new Thickness(more, more, more + (across && Texts.Visibility == Visibility.Visible ? FamilySpace.GlyphGap : 0), more + (!across && form != RowForm.Mark ? FamilySpace.S2 : 0));
    }

    /// <summary>[S-20604] Arrange it over the whole card, drawn at its form's scale.</summary>
    internal void ArrangeRow(double width, double height)
    {
        var scale = _fit?.Scale ?? 1;
        _grown.ScaleX = _grown.ScaleY = scale;
        RenderTransform = _grown;
        Arrange(new Rect(0, 0, width / scale, height / scale));
    }

    /// <summary>
    /// [S-12834] The status mark's <paramref name="room"/> on a fitted row: before the value on the row's line; over the card's
    /// corner in a stack, whose parts stand down its middle.
    /// </summary>
    private FrameworkElement? RowRoom(double room, RowFit fit)
    {
        var end = fit.Across ? ShownEnd() : null;
        _room = end is null ? 0 : room / fit.Scale;
        if (end is not null)
        {
            _block.Margin = new Thickness(FamilySpace.S3 + _room, 0, 0, 0);
        }

        return room > 0 ? end : null;
    }
}
