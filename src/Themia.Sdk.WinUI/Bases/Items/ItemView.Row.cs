using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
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
    private bool _drawnLead, _drawnTitle, _drawnSubtitle, _drawnBlock, _drawnEnd, _drawnBar, _drawnArrow, _drawnSlider;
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
        _drawnEnd = _drawnBlock && ShownEnd() is not null;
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
        var parts = (_parts ?? ReadParts()) with { Bare = Bare };
        _parts = parts;
        var fit = Pick(parts, width, height);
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

    /// <summary>[S-20611] Whether its card is transparent and it stands over the card's edges.</summary>
    internal bool Bare
    {
        get => _bare;
        set
        {
            if (_bare == value)
            {
                return;
            }

            // Its card may be the size it was: what was measured on the other ground is measured again.
            _bare = value;
            InvalidateMeasure();
            foreach (var panel in Children.OfType<TilePanel>())
            {
                panel.InvalidateMeasure();
            }
        }
    }

    private bool _bare;

    /// <summary>The form for the card, asked for again only where the card or a part's room is another: a tick mostly changes neither.</summary>
    private RowFit Pick(RowParts parts, double width, double height)
    {
        if (_picked is { } last && last.Card == (width, height, _mark) && last.Parts with { Wrapped = null } == parts with { Wrapped = null }
            && (last.Parts.Wrapped ?? []).SequenceEqual(parts.Wrapped ?? []))
        {
            return last.Fit;
        }

        var fit = RowForms.Fit(parts, width, height, _mark);
        _picked = ((width, height, _mark), parts, fit);
        return fit;
    }

    private ((double, double, double) Card, RowParts Parts, RowFit Fit)? _picked;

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

        var end = _drawnEnd;
        var reading = end && _figure.Visibility == Visibility.Visible;
        var line = Wide(_line, end);
        var lineHeight = end ? _line.DesiredSize.Height : 0;
        var (number, brief, column, least) = (0.0, 0.0, default(Size), 0.0);
        if (Figured is { } figured)
        {
            number = FigureWidth(RowForm.Number);
            brief = reading ? 0 : FigureWidth(RowForm.Short);
            column = ReadColumn(figured);
            least = reading ? FigureWidth(RowForm.Least) : 0;
            Figure(RowForm.Full);
        }

        var controls = _controls is { Shown.Count: > 0 } shown ? Wide(shown, true) : 0;
        var natural = ItemLayout.ListNatural(_drawn!.Shape);
        natural = _style == ItemStyle.ColumnList ? ItemLayout.CompactNatural(_drawn.Shape) : natural;
        natural = ItemGrid.Default().Whole(natural);
        var parts = new RowParts
        {
            Bare = Bare,
            Thin = _style == ItemStyle.ColumnList,
            Inline = _oneLine is not null,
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
            Short = brief,
            ColumnWidth = column.Width,
            ColumnHeight = column.Height,
            ColumnUnit = _columnUnit,
            Least = least,
            LeastHeight = _leastLines > 1 ? _leastLines * RowForms.LeastLine * _figure.FontSize : lineHeight,
            Wrapped = _drawnTitle ? ReadWraps() : null,
            Arrow = end && _drawnArrow ? ItemLayout.ArrowRoom : 0,
            Bar = _drawnBar && _atValue ? _bar.Width : 0,
            Under = _drawnBar && !_atValue ? FamilySpace.S3 + FamilyShape.Track : 0,
            Controls = controls,

            // Without the gap a stack keeps over them, which its form counts itself: the next item is measured as the first was.
            ControlsHeight = controls > 0 ? _controls!.DesiredSize.Height - _controls.Margin.Top - _controls.Margin.Bottom : 0,
            Switch = _controls is { Shown: [{ IsSwitch: true }] },
            Slider = _drawnSlider ? ItemSliders.Least : 0,
            Line = FamilySpace.Within(natural),
        };

        parts = Held(parts);

        // Measured whole here, out of their panels' own pass: the panels measure them again in the room the form gives.
        foreach (var part in new UIElement?[] { _line, _block, _texts, _controls, _slider?.Parent as UIElement, this })
        {
            part?.InvalidateMeasure();
        }

        return parts;
    }

    /// <summary>
    /// [S-20610] A second line of figures ("3.41 GHz · 52 °C") holds the widest it was while its words stay, so a figure more never draws the
    /// card at another scale twice.
    /// </summary>
    private RowParts Held(RowParts parts)
    {
        var words = parts.Subtitle > 0 && _subtitle.Text.Any(char.IsDigit) ? $"{_style}\n{_title.Text}\n{Words(_subtitle.Text)}" : string.Empty;
        if (words.Length > 0 && words == _heldWords)
        {
            _heldLine = Math.Max(_heldLine, parts.Subtitle);
            _heldWraps = parts.Wrapped is { } now && _heldWraps is { } before && now.Count == before.Count
                ? [.. now.Zip(before, (a, b) => a with { SubtitleWidth = Math.Max(a.SubtitleWidth, b.SubtitleWidth), SubtitleHeight = Math.Max(a.SubtitleHeight, b.SubtitleHeight) })]
                : parts.Wrapped;
            return parts with { Subtitle = _heldLine, Wrapped = _heldWraps };
        }

        (_heldWords, _heldLine, _heldWraps) = (words, parts.Subtitle, parts.Wrapped);
        return parts;
    }

    private static string Words(string text) => string.Concat(text.Where(c => !char.IsDigit(c) && c is not ('.' or ',')));

    private string _heldWords = string.Empty;
    private double _heldLine;
    private IReadOnlyList<RowWrap>? _heldWraps;

    /// <summary>What the item's figure says: its reading, else its short word ([S-20607]); null for neither.</summary>
    private ReadoutText? Figured => !_drawnEnd ? Item?.Brief
        : Item?.End is { Kind: ItemEndKind.Reading } end ? new ReadoutText(end.Value, end.Unit) : Item?.Brief;

    /// <summary>The figure's width as <paramref name="form"/> draws it, not held to anything wider.</summary>
    private double FigureWidth(RowForm form)
    {
        Figure(form);
        _figure.MinWidth = 0;
        _figure.MaxLines = 0;
        _figure.Visibility = Visibility.Visible;
        _figure.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return Math.Ceiling(_figure.DesiredSize.Width) + (form == RowForm.Short ? 1 : 0);
    }

    /// <summary>[S-20608] The column's figure of the moment and its unit: read in a line of its own, so nothing drawn moves.</summary>
    private Size ReadColumn(ReadoutText now)
    {
        _columnProbe ??= new TextBlock { TextWrapping = TextWrapping.NoWrap };
        Family.Step(_columnProbe, RowForms.StackValue);
        Family.Figures(_columnProbe);
        double Wide(string text)
        {
            _columnProbe.Text = text;
            _columnProbe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return _columnProbe.DesiredSize.Width;
        }

        var (lines, unit) = RowForms.Column(now.Value, now.Unit);
        var figure = Math.Ceiling(lines.Select(Wide).DefaultIfEmpty(0).Max());
        if (figure <= 0)
        {
            return default;
        }

        var wide = unit.Length > 0 ? Wide(unit) : 0;
        // Never under Body: a smaller unit would be legible only in a column drawn larger than the forms round it.
        _columnUnit = unit.Length == 0 ? 0 : wide <= figure ? RowForms.StackValue.FontSize : Math.Max(FamilyType.Body.FontSize, RowForms.StackValue.FontSize * figure / wide);
        return new Size(
            Math.Ceiling(Math.Max(figure, wide * _columnUnit / RowForms.StackValue.FontSize)) + 1,
            (lines.Count + (unit.Length > 0 ? 1 : 0)) * RowForms.StackValue.LineHeight);
    }

    private TextBlock? _columnProbe;
    private double _columnUnit;

    /// <summary>[S-20609] The title and the subtitle wrapped at each width a stack may take, no word broken where one of them holds it.</summary>
    private List<RowWrap> ReadWraps()
    {
        var wraps = new List<RowWrap>(RowForms.Wraps.Count);
        Size At(TextBlock text, bool drawn, double most)
        {
            if (!drawn)
            {
                return default;
            }

            text.Measure(new Size(most, double.PositiveInfinity));
            return new Size(Math.Ceiling(text.DesiredSize.Width) + 1, text.DesiredSize.Height);
        }

        Wrap(0, 0);
        var (word, under) = (LongestWord(_title, _drawnTitle), LongestWord(_subtitle, _drawnSubtitle));

        // As narrow as its longest word too: a name in a narrow card is a word a line.
        foreach (var most in RowForms.Wraps.Prepend(Math.Max(RowForms.NameStart, word)))
        {
            if ((most < word || (most == word && word > RowForms.Wraps[0])) && most < RowForms.Wraps[^1])
            {
                continue;
            }

            var title = At(_title, _drawnTitle, most);

            // No narrower than its own longest word (an address): a form with it needs that much, or it is left out.
            var subtitle = At(_subtitle, _drawnSubtitle, Math.Max(most, Math.Min(under, RowForms.Wraps[^1])));
            wraps.Add(new RowWrap(most, title.Width, title.Height, subtitle.Width, subtitle.Height));
        }

        Wrap(1, 1);
        return wraps;
    }

    private static double LongestWord(TextBlock text, bool drawn)
    {
        if (!drawn)
        {
            return 0;
        }

        var probe = new TextBlock { FontFamily = text.FontFamily, FontSize = text.FontSize, FontWeight = text.FontWeight, TextWrapping = TextWrapping.NoWrap };
        var longest = 0.0;
        foreach (var word in text.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            probe.Text = word;
            probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            longest = Math.Max(longest, probe.DesiredSize.Width);
        }

        return Math.Ceiling(longest) + 1;
    }

    private void Wrap(RowFit fit)
    {
        // Two texts side by side have one line; one over the other have the lines the card's height leaves them.
        var (title, subtitle) = fit.Wraps ? (0, 0) : _texts is ItemLinePanel || _slider is not null ? (1, 1) : fit.Lines;
        Wrap(title, subtitle);
    }

    /// <summary>The lines the texts may take; 0: as many as they need.</summary>
    private void Wrap(int title, int subtitle)
    {
        foreach (var (text, lines) in new[] { (_title, title), (_subtitle, subtitle) })
        {
            text.TextWrapping = lines == 1 ? TextWrapping.NoWrap : TextWrapping.Wrap;
            text.MaxLines = lines;
        }
    }

    private static Visibility If(bool shown) => shown ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>The texts' element among the row's children: their panel, or the line they share with a slider.</summary>
    private FrameworkElement Texts => _slider?.Parent as FrameworkElement ?? (FrameworkElement)_texts!;

    /// <summary>Show the parts of <paramref name="fit"/>'s form, hide the rest.</summary>
    private void Parts(RowFit fit)
    {
        var form = fit.Form;
        var end = _drawnEnd;
        var controls = _controls is { Shown.Count: > 0 };
        _lead.Visibility = If(_drawnLead && fit.Lead);
        var reading = end && Item?.End is { Kind: ItemEndKind.Reading };
        var figure = Figured is not null && (reading ? form != RowForm.Mark : form is RowForm.Column or RowForm.Short or RowForm.Number);
        _title.Visibility = If(_drawnTitle && (fit.Title || (form == RowForm.Bare && !reading)));
        _subtitle.Visibility = If(_drawnSubtitle && fit.Extras);
        _bar.Visibility = If(_drawnBar && fit.Extras);
        _arrow.Visibility = If(_drawnArrow && fit.Arrow && (fit.Across || _arrow.Opacity > 0));
        _figure.Visibility = If(figure);

        // An end the item is not about stands beside its name with its buttons, never alone.
        var beside = end && !reading && form < RowForm.Column;
        _action.Visibility = If(beside && Item?.End is { Kind: ItemEndKind.Action });
        _ends.Visibility = If(beside && Item?.End is { Kind: ItemEndKind.Text });
        _block.Visibility = If(figure || beside || (_drawnBlock && !end && fit.Extras));
        if (_slider is not null)
        {
            _slider.Visibility = If(_drawnSlider && fit.Extras);
        }

        if (_controls is not null)
        {
            _controls.Visibility = If(controls && (fit.Controls || (form == RowForm.Bare && !reading && !_drawnTitle) || (form == RowForm.Mark && !_drawnLead)));
        }

        Texts.Visibility = If(_title.Visibility == Visibility.Visible || _subtitle.Visibility == Visibility.Visible || _slider is { Visibility: Visibility.Visible });
        Figure(form);
    }

    /// <summary>
    /// The figure as <paramref name="form"/> draws it: its unit or not, the display size in a stack, its room held to the kind's
    /// widest (WR-15), but for the figure alone ([S-20607]): that is as wide as it is now, or a short one would be left out.
    /// </summary>
    private void Figure(RowForm form)
    {
        if (Figured is not { } figure)
        {
            return;
        }

        var reading = _drawnEnd && Item?.End is { Kind: ItemEndKind.Reading };
        Family.Step(_figure, new RowFit(form, 1).Stacked ? RowForms.StackValue : reading ? ItemLayout.ValueTypeOf(ItemLayout.ValueDensity(_style)) : FamilyType.Title);
        if (!reading)
        {
            _figure.Foreground = Family.Brush(ColourRole.TextPrimary);
        }

        else
        {
            // [S-20607] A state its icon or its bar told in colour is the figure's where neither is drawn.
            var state = new RowFit(form, 1) is { Lead: false, Extras: false } && new[] { Item!.Lead?.Role, Item.Bar?.Role }.FirstOrDefault(r => r is ColourRole.Critical or ColourRole.Caution) is { } role
                ? role
                : Item!.End!.Role;
            _figure.Foreground = Family.Brush(state);
        }

        switch (form)
        {
            case RowForm.Least:
                var start = RowForms.Least(figure.Value);
                _leastLines = start.Count;
                Lines(start);
                if (start.Count > 1)
                {
                    _figure.LineHeight = RowForms.LeastLine * _figure.FontSize;
                }

                break;
            case RowForm.Number:
                Runs(_figure, RowForms.Number(figure.Value), string.Empty, false);
                break;
            case RowForm.Column:
                var (lines, unit) = RowForms.Column(figure.Value, figure.Unit);
                Lines(lines);
                if (unit.Length > 0 && form == RowForm.Column)
                {
                    var under = UnitRun(unit);
                    under.FontSize = _columnUnit;
                    _figure.Inlines.Add(new LineBreak());
                    _figure.Inlines.Add(under);
                }

                break;
            default:
                Runs(_figure, figure.Value, figure.Unit, true);
                break;
        }

        HoldValue(reading && form is not (RowForm.Number or RowForm.Column or RowForm.Least) ? _drawn?.Held : null, _figure);
    }

    private int _leastLines;

    private void Lines(IReadOnlyList<string> lines)
    {
        _figure.Inlines.Clear();
        foreach (var line in lines)
        {
            if (_figure.Inlines.Count > 0)
            {
                _figure.Inlines.Add(new LineBreak());
            }

            _figure.Inlines.Add(new Run { Text = line });
        }
    }

    /// <summary>A stack's rows after the first spare one: the lead, a gap, the value, a gap, the texts, the bar under them, a gap, the controls.</summary>
    private const int StackRows = 8, ValueRow = 3, TextsRow = 5, ControlsRow = 8;

    private void Lay(RowFit fit)
    {
        Parts(fit);
        Wrap(fit);
        _figure.MaxLines = fit.Form is RowForm.Column or RowForm.Least ? 0 : 1;
        var across = fit.Across;
        RowDefinitions.Clear();
        RowDefinition Star() => new() { Height = new GridLength(1, GridUnitType.Star) };
        RowDefinitions.Add(Star());
        if (across)
        {
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }
        else
        {
            // The lead, the value, the texts and a bar under them, the controls or the button, with their share of the height between them.
            var last = _controls is { Visibility: Visibility.Visible } || _action.Visibility == Visibility.Visible;
            var value = _block.Visibility == Visibility.Visible && _action.Visibility != Visibility.Visible;
            var groups = new[] { _lead.Visibility == Visibility.Visible, value, Texts.Visibility == Visibility.Visible, last };
            var between = fit.Between(groups.Count(g => g));
            for (var i = 0; i < StackRows; i++)
            {
                // Before a group that has one before it.
                var gap = i switch { 1 => 1, 3 => 2, 6 => 3, _ => 0 };
                var opens = gap > 0 && groups[gap] && groups.Take(gap).Any(g => g);
                RowDefinitions.Add(new RowDefinition { Height = gap == 0 ? GridLength.Auto : new GridLength(opens ? between : 0) });
            }
        }

        RowDefinitions.Add(Star());

        // The parts stand centred down the card, so nothing keeps the inset there: the fit already did.
        // [S-20612] The status mark's room: before the end on the row's line, else at the line's own end.
        var mark = fit is { Marked: true, Across: true } ? _mark / fit.Scale : 0;
        _room = ShownEnd() is null ? 0 : mark;
        Padding = new Thickness(fit.Inset.X / fit.Scale, 0, (fit.Inset.X / fit.Scale) + mark - _room, 0);
        var alignment = across ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        var text = across ? TextAlignment.Left : TextAlignment.Center;
        (_title.TextAlignment, _subtitle.TextAlignment) = (text, text);
        foreach (var part in new FrameworkElement[] { _figure, _ends, _action })
        {
            part.HorizontalAlignment = alignment;
        }

        _line.Margin = new Thickness(0, 0, !across && _arrow.Visibility == Visibility.Visible ? ItemLayout.ArrowRoom : 0, 0);
        _figure.TextAlignment = across ? TextAlignment.Right : TextAlignment.Center;
        if (_texts is ItemLinePanel panel)
        {
            panel.Stacked = !across || fit.Wraps;
        }

        if (_oneLine is { } inline)
        {
            inline.Stacked = !across || fit.Wraps;
        }

        if (_slider?.Parent is ItemSliderLine line)
        {
            line.OneLine = across && _style == ItemStyle.ColumnList;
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
        At(_block, button ? ControlsRow : ValueRow, 0, columns);
        At(Texts, TextsRow, 0, columns);
        _block.Margin = new Thickness(0, button ? FamilySpace.S3 : 0, 0, _atValue && _bar.Visibility == Visibility.Visible ? FamilySpace.S1 : 0);
        if (!_atValue)
        {
            At(_bar, TextsRow + 1, 0, columns);
            _bar.Margin = new Thickness(0, FamilySpace.S2, 0, 0);
        }

        if (_controls is not null)
        {
            At(_controls, ControlsRow, 0, columns);
            _controls.HorizontalAlignment = HorizontalAlignment.Center;
            _controls.Margin = new Thickness(0, fit.Stacked ? FamilySpace.S3 : 0, 0, 0);
        }
    }

    /// <summary>The lead at the side its form draws it, in a slot of that side: the slot it was made with, scaled.</summary>
    private void LeadAt(RowForm form, bool across)
    {
        var slot = _lead.Width;
        var side = RowForms.LeadSide(_parts ?? new RowParts { Lead = slot }, form);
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
    /// [S-12834] [S-20612] The status mark's <paramref name="room"/> on a fitted row, a part its form is picked with: before the value on
    /// the row's line; in the card's corner in a stack, whose parts stand down its middle; not drawn where neither holds it.
    /// </summary>
    private FrameworkElement? RowRoom(double room, RowFit fit)
    {
        if (Math.Abs(_mark - room) > LayoutMath.Tolerance)
        {
            // Fitted anew with it in the next pass; its list asks again then.
            _mark = room;
            InvalidateMeasure();
            (Parent as UIElement)?.InvalidateMeasure();
        }

        KitStatus.Holds(this, room <= 0 || fit.Marked);
        return room > 0 && fit is { Marked: true, Across: true } ? ShownEnd() : null;
    }

    private double _mark;

    /// <summary>[S-20612] The part of the mark's room that stands before the end.</summary>
    private double _room;
}
