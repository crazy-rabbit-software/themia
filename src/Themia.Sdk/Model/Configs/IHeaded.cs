using System.Text.Json.Serialization;

namespace Themia.Core.Model;

/// <summary>
/// [S-20160] [S-20290] The config of a widget with a head (<c>Bases/Head</c>): one object holds everything its head remembers, so a
/// kind that gets the head adds this property and copies it, nothing else. Its settings are the Layout tab's (<c>ListLayoutLines.Head</c>, added by the host),
/// its repair every list's (<c>ListLayouts.Repair</c>), what its values mean together <see cref="Themia.Sdk.Bases.Head.RollUps"/>.
/// </summary>
public interface IHeaded
{
    HeadConfig Head { get; set; }

    /// <summary>[S-24837] The title the person gave it, empty for none: the head's, but for a kind that keeps it elsewhere.</summary>
    string OwnTitle
    {
        get => Head.Title;
        set => Head.Title = value;
    }

    /// <summary>[S-24837] The module has a line of its own for the title, a name or a text the widget keeps: the host adds none.</summary>
    bool HasTitleLine => false;
}

/// <summary>
/// [S-20290] Where a widget's head stands (owner, 2026-12-22: "the position of the header should be changeable. options are
/// top like now, or bottom. it should also be hideable").
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<HeadPlace>))]
public enum HeadPlace
{
    /// <summary>On the card's top edge.</summary>
    Top = 0,

    /// <summary>On the card's foot edge, its hairline over it.</summary>
    Bottom = 1,

    /// <summary>Not at all: no band in the sizing, no search, no rolling up.</summary>
    Hidden = 2,
}

/// <summary>
/// [S-20160] [S-20290] What a widget's head remembers. A height is never among it: every layout keeps the open box (WR-94), and
/// where a rolled-up widget stands is the host's one rule (<c>FenceCells.Standing</c>).
/// </summary>
public sealed class HeadConfig
{
    /// <summary>[S-20290] Where it stands.</summary>
    public HeadPlace Place { get; set; }

    /// <summary>[S-20161] The option: a click on the title rolls the widget up. Off (every new widget), nothing rolls it up and it stands open.</summary>
    public bool RollUp { get; set; }

    /// <summary>[S-13012] It is rolled up: its head alone shows, on every layout of its view.</summary>
    public bool RolledUp { get; set; }

    /// <summary>[S-20300] [S-24837] The title as the user named it; empty: what the kind says there ([S-18802]).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>[S-23800] The icon the user put before the title, one glyph of the icon picker; empty: none, or the mark the kind itself leads its title with.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// [S-20163] Rolled up and open for now (its search open). Never stored and never copied: a widget the
    /// app was closed on, or whose view was left, while it stood open for now is rolled up.
    /// </summary>
    [JsonIgnore]
    public bool Peeking { get; set; }

    public HeadConfig Clone() => new() { Place = Place, RollUp = RollUp, RolledUp = RolledUp, Title = Title, Icon = Icon };
}
