using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Devices;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;

namespace Themia.Widget.DesktopItem;

/// <summary>
/// [S-21770]..[S-21774] What the cell of a drive's or a device's icon says: its name on one line, its answer on the second
/// and its level, laid by <see cref="DeskThingCell"/> in the box as it is drawn. The words are measured, so the longest
/// wording that fits whole is drawn in every language.
/// </summary>
internal sealed partial class DesktopItemView
{
    /// <summary>What the words are measured with.</summary>
    private readonly TextBlock _probe = Family.Faced(new TextBlock());

    /// <summary>[S-21771] The name is drawn in a shorter wording: the tip says it in full.</summary>
    private bool _nameShort;

    /// <summary>Lay the name, the answer and the level out; for any other icon the name takes its own lines.</summary>
    private void LayFacts()
    {
        _nameShort = false;
        if (_face is not { } face || _config.Thing is not { } thing || Says)
        {
            _name.Wraps = true;
            _name.MaxLines = _look.NameLines(_config.LabelLines);
            _name.TextMaxWidth = _look.NameWidth(ActualWidth);
            if (_cell.Facts is { } old)
            {
                old.Visibility = Visibility.Collapsed;
                _name.Margin = NameMargin(DesktopCell.NameOverhangs(NamePlace), default);
            }

            return;
        }

        var facts = _cell.NeedFacts();
        facts.Visibility = Visibility.Visible;
        var cell = _look.CellOf(2);
        var (width, height) = (ActualWidth > 0 ? ActualWidth : cell.Width, ActualHeight > 0 ? ActualHeight : cell.Height);
        var full = ShownName;
        var overhangs = DesktopCell.NameOverhangs(NamePlace);
        if (overhangs)
        {
            // [S-13974] The plate on hover says both, the answer on a line of its own.
            _name.Wraps = true;
            _name.Text = face.Fact is { Length: > 0 } fact ? $"{full}\n{fact}" : full;
            facts.Show(face, DeskThingCell.Of(_look, width, height, face.Level is not null), null, fromStart: false, atEnd: false);
            return;
        }

        // [S-21771] A name the user gave is only ever cut.
        var names = _config.Label.Length > 0 ? [full] : DeskThings.Names(thing, full);
        double Answer(DeskThingWord word) => word.Measure.Length == 0 ? 0
            : Measured(word.Measure, IconFacts.Step(word, face.Alarm)) + (word.Bolt ? FamilySpace.S1 + FamilyType.CaptionSize : 0);
        var (places, name, answer) = DeskThingCell.Draw(_look, width, height, face.Level is not null, names, face.Words, text => Measured(text, _look.NameType), Answer);
        var oneLine = DeskThingCell.OneLine(_look);

        _name.Wraps = false;
        _name.MaxLines = 1;
        _name.Text = name;
        _name.TextMaxWidth = oneLine ? DeskThingCell.Share(places, answer is { } said ? Answer(said) : 0) : places.Name.Width;

        // The name stands on the first of the cell's two lines, so the answer's under it is the second.
        _name.Margin = NameMargin(overhangs, NamePlace == DesktopIconLayout.Beside && !oneLine ? new Thickness(0, 0, 0, FamilyType.CaptionLine) : default);
        _nameShort = name != full;
        facts.Show(face, places, answer, DeskThingCell.FromStart(_look), oneLine);
    }

    /// <summary>[S-24022] The picture says the thing's number, or [S-24104] there is nothing to say of it: the label is its name alone, as a file's.</summary>
    private bool Says => _face is { } face && !_look.IsRow && NamePlace != DesktopIconLayout.IconOnly && DeskThingCell.NameAlone(_look.IconSide, face);

    private double Measured(string text, TypeStep step)
    {
        Family.Step(_probe, step);
        _probe.Text = text;
        _probe.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
        return _probe.DesiredSize.Width;
    }

    /// <summary>[S-21772] [S-21774] The facts in the ink of what the icon stands on, hidden under the rename box.</summary>
    private void PaintFacts(IconSurface? ground, Brush? ink)
    {
        if (_face is { } face && _cell.Facts is { } facts)
        {
            facts.Ink(ground is not null, ink, face.LevelRole, _look.IsRow, renaming: _box is not null);
        }
    }

    /// <summary>[S-23770] The tile that is the thing's picture; null for any other icon and in a List's row, whose glyph and level stand apart.</summary>
    private ThingTile? _tile;

    /// <summary>[S-21764] The picture the user gave the icon, once it is read: it stands on the tile in the glyph's place.</summary>
    private ImageSource? _ownPicture;

    /// <summary>[S-24084] The song's cover, or a preview's.</summary>
    private ImageSource? Cover => _heldFace is null ? _live?.Cover : _heldCover;

    private ImageSource? _heldCover;

    /// <summary>The cover the tile has: one that is read after its song is drawn is put on the tile alone.</summary>
    private ImageSource? _coverDrawn;

    /// <summary>What draws the user's own picture or emoji on the tile, and of what it is made: the same one while that is the same.</summary>
    private (object? Of, Func<double, FrameworkElement>? Draw) _ownMark;

    /// <summary>
    /// Draw the tile as the face is now. [S-24025] A picture made anew is kept for a drag at once; one that only counted on is taken when the pointer
    /// comes to the icon, never with every reading.
    /// </summary>
    private void ShowTile()
    {
        if (_tile is not { } tile || _face is not { } face)
        {
            return;
        }

        object? of = _ownPicture is { } own ? own : _config.IconEmoji;
        if (!Equals(of, _ownMark.Of))
        {
            _ownMark = (of, of switch
            {
                ImageSource picture => _ => new Image { Source = picture, Stretch = Stretch.Uniform },
                string emoji => side => IconPictures.Emoji(emoji, side, ColourRole.TextPrimary),
                _ => null,
            });
        }

        _coverDrawn = Cover;
        if (tile.Show(face, _ownMark.Draw, _coverDrawn))
        {
            KeepDragIcon();
        }
        else
        {
            _dragIconOld = true;
        }
    }

    /// <summary>[S-24025] The tile counted on since its picture for a drag was taken.</summary>
    private bool _dragIconOld;

    /// <summary>[S-24025] The pointer came to the icon, so a drag may begin: its picture is as it is now.</summary>
    private void FreshenDragIcon()
    {
        if (_dragIconOld)
        {
            KeepDragIcon();
        }
    }
}
