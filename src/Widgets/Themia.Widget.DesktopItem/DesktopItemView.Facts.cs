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
    private readonly TextBlock _probe = new();

    /// <summary>[S-21771] The name is drawn in a shorter wording: the tip says it in full.</summary>
    private bool _nameShort;

    /// <summary>Lay the name, the answer and the level out; for any other icon the name takes its own lines.</summary>
    private void LayFacts()
    {
        _nameShort = false;
        if (_face is not { } face || _config.Thing is not { } thing)
        {
            _name.Wraps = true;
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
        var places = DeskThingCell.Of(_look, ActualWidth > 0 ? ActualWidth : cell.Width, ActualHeight > 0 ? ActualHeight : cell.Height, face.Level is not null);
        var full = ShownName;
        var overhangs = DesktopCell.NameOverhangs(NamePlace);
        if (overhangs)
        {
            // [S-13974] The plate on hover says both, the answer on a line of its own.
            _name.Wraps = true;
            _name.Text = face.Fact is { Length: > 0 } fact ? $"{full}\n{fact}" : full;
            facts.Show(face, places, null, fromStart: false, atEnd: false);
            return;
        }

        // [S-21771] A name the user gave is only ever cut.
        var names = _config.Label.Length > 0 ? [full] : DeskThings.Names(thing, full);
        var answerStep = face.Alarm ? FamilyType.Caption with { SemiBold = true } : FamilyType.Caption;
        double Answer(DeskThingWord word) => word.Measure.Length == 0 ? 0
            : Measured(word.Measure, answerStep) + (word.Bolt ? FamilySpace.S1 + FamilyType.CaptionSize : 0);
        var (name, answer) = DeskThingCell.Say(_look, places, names, face.Words, text => Measured(text, _look.NameType), Answer);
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
            facts.Ink(ground is not null, ink, face.LevelRole, _look.IsRow);
            facts.Hide(answer: _box is not null);
        }
    }

    /// <summary>[S-21775] The device drawn, by what it is or the picture the user chose; null for a drive and an icon that waits.</summary>
    private DeviceKind? DeviceDrawn => _face is { State: not DeskThingState.Waiting, Picture.Device: { } kind } ? kind : null;
}
