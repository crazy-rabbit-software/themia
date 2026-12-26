using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk;

/// <summary>[S-24020] A tile's number: what is large on it and the unit it counts in, small beside it.</summary>
/// <param name="Value">"38", "2:40", "18"; never a sentence.</param>
/// <param name="Unit">"GB", "%", "ms", "°"; empty where it has none.</param>
/// <param name="Widest">What its room is measured with, so its size never changes as it counts ("100" for a share); null: the value itself.</param>
public sealed record TileNumber(string Value, string Unit = "", string? Widest = null)
{
    /// <summary>The number a text of a figure and its unit says ("38 GB", "80%", Turkish "%80"), as every readout parts it.</summary>
    /// <param name="widest">The widest such a text gets ("100%"); null: this one.</param>
    public static TileNumber Of(string text, string? widest = null)
    {
        var parts = ReadoutRules.Split(text);
        return new(parts.Value, parts.Unit.Trim(), widest is null ? null : ReadoutRules.Split(widest).Value);
    }
}

/// <summary>
/// [S-24020] What the tile of a live desktop icon is a picture of (owner, 2026-12-26: "they dont actually have to look the same way as the
/// other "icons", they should just behave the same way. for example you can show a full-icon sparkline chart"), and nothing of
/// where it comes from: a closed set, laid out by <see cref="DeskThingTile"/> and drawn by <c>ThingTile</c>. Whether the thing is away and
/// whether the figure is an old one is the face's (<see cref="Devices.DeskThingFace"/>).
/// </summary>
/// <param name="Glyph">What the thing is.</param>
public abstract record DeskTile(string Glyph)
{
    /// <summary>The number the tile says; null: none, its answer is the label's.</summary>
    public TileNumber? Number { get; init; }

    /// <summary>
    /// The number is the thing itself (the processor's load, the volume) and not a fact of a thing (a drive's free space): where only
    /// one of the two has room, a reading shows its number, a thing its glyph.
    /// </summary>
    public bool Reading { get; init; }

    /// <summary>The glyph of the one thing more to know of it: that it can be taken out, that it charges.</summary>
    public string? Mark { get; init; }

    /// <summary>It works right now (a drive that is read or written): its glyph is lit.</summary>
    public bool Busy { get; init; }
}

/// <summary>The thing alone, its glyph large: nothing is known of it but that it is there, or not.</summary>
public sealed record PlainTile(string Glyph) : DeskTile(Glyph);

/// <summary>A share: the tile filled from its foot.</summary>
/// <param name="Share">0..1.</param>
/// <param name="Role">The fill's colour: the accent, Caution, Critical.</param>
public sealed record LevelTile(string Glyph, double Share, ColourRole Role = ColourRole.Accent) : DeskTile(Glyph);

/// <summary>A course from edge to edge: an area or a line, or columns, one series or two (<see cref="ItemGraph.Second"/>).</summary>
public sealed record GraphTile(string Glyph, ItemGraph Course) : DeskTile(Glyph);

/// <summary>A strength in steps, each a column taller than the one before: a network's signal.</summary>
/// <param name="On">How many are lit, of <paramref name="Of"/>.</param>
public sealed record StepsTile(string Glyph, int On, int Of) : DeskTile(Glyph);

/// <summary>A switch: the whole tile lit while it is on.</summary>
public sealed record LitTile(string Glyph, bool On) : DeskTile(Glyph);

/// <summary>Two numbers over one another, the second in the accent: a clock's hours and minutes.</summary>
public sealed record LinesTile(string Glyph, string First, string Second) : DeskTile(Glyph);

/// <summary>A calendar's leaf: a word on a coloured head, a number under it.</summary>
public sealed record LeafTile(string Glyph, string Head, string Body) : DeskTile(Glyph);

/// <summary>The sky at a place, the temperature on it.</summary>
public sealed record SkyTile(string Glyph, WeatherLook Look, bool Night = false) : DeskTile(Glyph);

/// <summary>A picture from edge to edge (a cover, a photo), which the view hands to the drawing: the glyph stands until it is there.</summary>
/// <param name="Key">Which picture: another key is another picture.</param>
public sealed record PictureTile(string Glyph, string Key) : DeskTile(Glyph)
{
    /// <summary>[S-24162] A person's initials, which stand in the glyph's place; null: the glyph does.</summary>
    public string? Initials { get; init; }
}
