using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.WinUI.Cards;
using Themia.Sdk.WinUI.Items;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Sdk.WinUI.Lists;

/// <summary>
/// [S-22112] A list's small forms drawn: one element for each part <see cref="ListFaces"/> places in the size it gets, its own insets with it.
/// A kind shows its words (<see cref="Show"/>) and hands it to its title bar's frame; it decides nothing itself.
/// </summary>
public sealed partial class ListFaceView : PlacedPanel, IStatusRoom
{
    private readonly Dictionary<(ListFaceAt At, int Index), TextBlock> _texts = [];
    private readonly Dictionary<TextBlock, ListFacePiece> _written = [];

    /// <summary>A holder for each side a lead was asked at, which outlives the lead in it.</summary>
    private readonly Dictionary<double, Grid> _leads = [];
    private ListFace _face = new();
    private Func<double, FrameworkElement?>? _lead;
    private object? _leadKey;
    private FontIcon? _glyph;
    private ChartBar? _level;
    private double _status;

    /// <summary>[S-12813] The mark over the card's top end (a failed refresh) came or went: the first line leaves it its room.</summary>
    public void StatusRoom(double width)
    {
        if (width != _status)
        {
            _status = width;
            Again();
        }
    }

    /// <summary>
    /// Say <paramref name="face"/>. <paramref name="lead"/> makes the first item's lead at a side; what it made stays while
    /// <paramref name="leadKey"/> does (the item and its state), so a picture never blinks.
    /// </summary>
    public void Show(ListFace face, Func<double, FrameworkElement?>? lead = null, object? leadKey = null)
    {
        ArgumentNullException.ThrowIfNull(face);
        _lead = lead;
        if (!Equals(leadKey, _leadKey))
        {
            _leadKey = leadKey;
            foreach (var holder in _leads.Values)
            {
                holder.Children.Clear();
            }
        }

        _face = face;
        Again();
    }

    protected override void Lay(double width, double height)
    {
        // [S-22111] The mark stands where the words leave it room, else nowhere.
        KitStatus.Holds(this, ListFaces.Marked(_face, width, height, ItemRuler.Measure, _status));
        foreach (var piece in ListFaces.Lay(_face, width, height, ItemRuler.Measure, _status))
        {
            if (Part(piece) is { } part)
            {
                Put(part, piece.Box);
            }
        }
    }

    private FrameworkElement? Part(ListFacePiece piece)
    {
        if (piece.At == ListFaceAt.Glyph)
        {
            _glyph ??= Family.Glyph(_face.Glyph!);
            (_glyph.Glyph, _glyph.FontSize) = (_face.Glyph!, piece.Box.Width);
            return _glyph;
        }

        if (piece.At == ListFaceAt.Level && _face.Reading is { Level: { } level } reading)
        {
            _level ??= new ChartBar();
            _level.Role(reading.LevelRole);
            _level.Show(double.IsFinite(level) ? Math.Clamp(level, 0, 1) : 0);
            return _level;
        }

        if (piece.At == ListFaceAt.Lead)
        {
            if (!_leads.TryGetValue(piece.Box.Width, out var holder))
            {
                _leads[piece.Box.Width] = holder = new Grid();
            }

            if (holder.Children.Count == 0 && _lead?.Invoke(piece.Box.Width) is { } lead)
            {
                holder.Children.Add(lead);
            }

            return holder;
        }

        if (!_texts.TryGetValue((piece.At, piece.Index), out var text))
        {
            _texts[(piece.At, piece.Index)] = text = Family.Text(piece.Step);
            text.TextTrimming = TextTrimming.CharacterEllipsis;
            text.VerticalAlignment = VerticalAlignment.Top;
            Family.Figures(text);
        }

        // Written on new words or a new step only: a card that is dragged larger lays the same texts anew at every pixel.
        if (!_written.TryGetValue(text, out var was) || !Same(was, piece))
        {
            _written[text] = piece;
            Write(text, piece);
        }

        return text;
    }

    /// <summary>The same words on the same step, wherever they stand.</summary>
    private static bool Same(ListFacePiece was, ListFacePiece now)
        => (was.Step, was.Lines, was.Align) == (now.Step, now.Lines, now.Align) && was.Words!.Runs.SequenceEqual(now.Words!.Runs);

    private static void Write(TextBlock text, ListFacePiece piece)
    {
        Family.Step(text, piece.Step);
        text.Inlines.Clear();
        foreach (var run in piece.Words!.Runs)
        {
            var part = Family.Run(piece.Step with { SemiBold = run.Strong || piece.Step.SemiBold }, run.Role, run.Text);
            if (run.Icon)
            {
                part.FontFamily = Family.IconFont;
            }

            text.Inlines.Add(part);
        }

        text.MaxLines = piece.Lines;
        text.TextWrapping = piece.Lines > 1 ? TextWrapping.Wrap : TextWrapping.NoWrap;
        text.TextAlignment = piece.Align switch { InkAlign.End => TextAlignment.Right, InkAlign.Center => TextAlignment.Center, _ => TextAlignment.Left };
    }
}
