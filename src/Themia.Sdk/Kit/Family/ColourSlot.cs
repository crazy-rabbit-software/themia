namespace Themia.Sdk.Kit;

/// <summary>
/// [S-24915] One colour of a widget the user can change for that widget alone: what it is in this widget
/// (<paramref name="Label"/>: "Download", "Bars", "Poor") and the role the widget draws it in. The role is the slot: its theme
/// colour is the default, and a view asks for the role as it always did (<c>Family.Brush</c>); the card draws it in the
/// user's colour where there is one. A widget lists its slots in its descriptor (<see cref="WidgetDescriptor.Colours"/>).
/// </summary>
public sealed record ColourSlot(ColourRole Role, LocalText Label);

/// <summary>[S-24915] The roles a widget's slot may be, each with the name it is stored by.</summary>
public static class ColourSlots
{
    /// <summary>
    /// What a graph, a meter, a mark or a state is drawn in. Never a text level or a surface (the card's and the items' own settings) and never
    /// what stands on the wallpaper.
    /// </summary>
    public static IReadOnlyList<ColourRole> Roles { get; } =
    [
        ColourRole.Accent, ColourRole.AccentSecond, ColourRole.Gain, ColourRole.Caution, ColourRole.Critical,
        ColourRole.LevelGood, ColourRole.LevelFair, ColourRole.LevelModerate, ColourRole.LevelPoor, ColourRole.LevelBad, ColourRole.LevelExtreme,
        ColourRole.Sun, ColourRole.Moon, ColourRole.PaperMark,
    ];

    /// <summary>The name a role's colour is stored by ("accentSecond").</summary>
    public static string Key(ColourRole role)
    {
        var name = role.ToString();
        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    /// <summary>The role stored as <paramref name="key"/>; null for a name that is none of <see cref="Roles"/>.</summary>
    public static ColourRole? Of(string? key)
    {
        foreach (var role in Roles)
        {
            if (string.Equals(Key(role), key, StringComparison.Ordinal))
            {
                return role;
            }
        }

        return null;
    }
}
