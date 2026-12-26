using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk;

namespace Themia.Core.Shell;

/// <summary>[S-24391] One view add-view mode offers: a prefilled one, or the empty one (no template).</summary>
public sealed record AddViewTile(string Id, string Name, string About, string Glyph, ViewTemplate? Template);

/// <summary>[S-24393] What a key does in add-view mode.</summary>
public enum AddViewKey
{
    /// <summary>Nothing: the mode takes it, so nothing behind it hears it.</summary>
    None,

    /// <summary>Another view is chosen: preview it.</summary>
    Chosen,
    Add,
    Cancel,

    /// <summary>The bar's own buttons': Tab between them, Enter and Space on the one with the keyboard.</summary>
    Bar,
}

/// <summary>
/// [S-24390]..[S-24393] Add-view mode (owner, 2026-12-26: "it should go into add view mode where the topmenu is hidden and on the bottom
/// there comes up a selector of the different premade views and also hte empy one"): which views the selector offers and in what
/// order, which one is chosen (previewed), what the keys do, and that it ends once, by Add or by Cancel. Nothing here knows the
/// state: until Add nothing is stored ([S-24398]). Pure.
/// </summary>
public sealed class AddViewMode
{
    /// <summary>The empty view's id, beside the templates'.</summary>
    public const string Empty = "empty";

    /// <summary>[S-24391] The views offered: the prefilled ones in their order, then the empty one; the first is previewed as the mode begins.</summary>
    public AddViewMode()
        : this(ViewTemplates.Offered())
    {
    }

    internal AddViewMode(IReadOnlyList<ViewTemplate> templates)
        => Tiles =
        [
            .. templates.Select(t => new AddViewTile(t.Id, t.Name.Text(), t.About.Text(), t.Glyph, t)),
            new AddViewTile(Empty, Str.ViewTemplates_Empty.Text(), Str.ViewTemplates_EmptyAbout.Text(), Glyphs.View, null),
        ];

    public IReadOnlyList<AddViewTile> Tiles { get; }

    /// <summary>The place of the view chosen.</summary>
    public int Index { get; private set; }

    public AddViewTile Chosen => Tiles[Index];

    /// <summary>Added or cancelled: nothing is chosen any more.</summary>
    public bool Ended { get; private set; }

    /// <summary>Choose the view at <paramref name="index"/>; whether it is another than before.</summary>
    public bool Choose(int index)
    {
        if (Ended || index < 0 || index >= Tiles.Count || index == Index)
        {
            return false;
        }

        Index = index;
        return true;
    }

    /// <summary>Add or cancel: whether this is what ended the mode (a second one does nothing).</summary>
    public bool End()
    {
        var ends = !Ended;
        Ended = true;
        return ends;
    }

    /// <summary>
    /// [S-24393] What <paramref name="key"/> does: the arrows to the next view (<paramref name="mirrored"/> in a language written from the
    /// right), Home and End to the first and the last, Enter adds, Escape cancels. <paramref name="onButton"/>: the keyboard is on
    /// Add or Cancel, which Enter and Space then press. Every other key does nothing at all.
    /// </summary>
    public AddViewKey Press(WidgetKey? key, bool mirrored = false, bool onButton = false)
    {
        if (Ended)
        {
            return AddViewKey.None;
        }

        AddViewKey To(int index) => Choose(Math.Clamp(index, 0, Tiles.Count - 1)) ? AddViewKey.Chosen : AddViewKey.None;
        var forward = mirrored ? -1 : 1;
        return key switch
        {
            WidgetKey.Left => To(Index - forward),
            WidgetKey.Right => To(Index + forward),
            WidgetKey.Home => To(0),
            WidgetKey.End => To(Tiles.Count - 1),
            WidgetKey.Escape => AddViewKey.Cancel,
            WidgetKey.Tab or WidgetKey.ShiftTab => AddViewKey.Bar,
            WidgetKey.Enter => onButton ? AddViewKey.Bar : AddViewKey.Add,
            WidgetKey.Space => onButton ? AddViewKey.Bar : AddViewKey.None,
            _ => AddViewKey.None,
        };
    }
}
