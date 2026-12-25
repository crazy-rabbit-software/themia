using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Cards;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Readings;

/// <summary>[S-22840] Where a level's bar and the icon before it stand in the body, in whole DIPs; an empty box is not drawn.</summary>
/// <param name="Lead">The icon of what the bar changes, or the button that shows it (a volume's mute).</param>
/// <param name="Plated">Whether that button has a plate as high as the bar; else it is its glyph alone, as an icon always is.</param>
/// <param name="Bar">The thick bar.</param>
public readonly record struct LevelFace(GraphBox Lead, bool Plated, GraphBox Bar);

/// <summary>[S-22840] What a level's card shows now; every text is translated already.</summary>
/// <param name="Says">How far it is ("62%"), or the word that stands for it ("Muted").</param>
/// <param name="Widest">Everything that can stand there at its widest: the room is held, so nothing moves with the level.</param>
/// <param name="Share">0..1.</param>
/// <param name="Quiet">Whether it does nothing at the moment (muted): its bar is grey.</param>
/// <param name="Drags">Whether it can be set; else the bar is only read.</param>
public sealed record LevelTold(string Says, IReadOnlyList<string> Widest, double Share, bool Quiet = false, bool Drags = true)
{
    /// <summary>A level not known yet.</summary>
    public const string Unknown = "--";

    /// <summary>[S-22965] The icon of what the bar changes (the sun, the speaker), before the bar.</summary>
    public required string Glyph { get; init; }

    /// <summary>What pressing that icon does (Mute), which makes it a button; null: it is only an icon.</summary>
    public string? Press { get; init; }

    /// <summary>What stands in the bar's place where there is no level; null: there is one.</summary>
    public ItemListState? Absent { get; init; }
}

/// <summary>
/// [S-22840] A level that is set by hand (volume, brightness) by the system widgets' rules: the title bar says its name and how far it is, the
/// body is the one thick bar with their margins (<see cref="MeterLayout.Edge"/>). A larger card is the same one larger. Pure.
/// </summary>
public static class LevelLayout
{
    /// <summary>The widest a button's plate gets: over it a square would take the bar's room.</summary>
    public const double WidestButton = 44;

    /// <summary>The least length a bar has beside a button; under it the bar stands alone.</summary>
    public const double LeastBar = 40;

    private const double Gap = FamilySpace.S2;

    /// <summary>A new card, its title bar with it.</summary>
    public static WidgetSizing Natural(HeadConfig head) => HeadLayout.Over(WidgetSizing.Of(300, 60 - HeadLayout.NaturalBand), head);

    /// <summary>The body's parts in <paramref name="room"/>, from the body's own top left.</summary>
    /// <param name="button">Whether the icon before the bar is a button.</param>
    public static LevelFace Fit(MeterRoom room, bool button)
    {
        var (side, end) = MeterLayout.Edge(room);
        side = room.Edgeless ? 0 : side;
        var bar = new GraphBox(side, end, Math.Floor(room.Width) - (2 * side), Math.Floor(Math.Max(0, room.Height - room.Bar)) - (2 * end));
        if (bar.Width < 1 || bar.Height < 1)
        {
            return default;
        }

        // A plate that would leave the bar too short gives way to its glyph alone, before the icon goes.
        var plate = Math.Min(WidestButton, bar.Height);
        var plated = button && bar.Height >= FamilyShape.LineButton && bar.Width - plate - Gap >= LeastBar;
        var wide = plated ? plate : FamilyShape.Icon;
        if (bar.Width - wide - Gap < LeastBar)
        {
            return new(default, false, bar);
        }

        var beside = bar with { X = bar.X + wide + Gap, Width = bar.Width - wide - Gap };
        if (plated)
        {
            return new(bar with { Width = wide }, true, beside);
        }

        var body = end + bar.Height + end;
        if (!button)
        {
            return new(new GraphBox(side, Math.Floor((body - FamilyShape.Icon) / 2), FamilyShape.Icon, FamilyShape.Icon), false, beside);
        }

        // The glyph on the inset, its button reaching round it as a title bar's.
        var tall = Math.Min(FamilyShape.LineButton, body);
        var from = Math.Max(0, side - HeadLayout.ButtonOverhang);
        return new(new GraphBox(from, Math.Floor((body - tall) / 2), (2 * (side - from)) + FamilyShape.Icon, tall), false, beside);
    }
}
