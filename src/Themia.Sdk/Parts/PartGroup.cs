using Themia.App.Shell;
using Themia.Core.Localization;

namespace Themia.Sdk.Parts;

/// <summary>
/// [S-19003] The groups a widget's parts stand in on its page, one closed set for every widget, in the page's order (WR-81,
/// owner 2026-12-12: "i would like the settings to actually always have the same structure, for all the configuration
/// options"): what the face is about, the details beside it, how far along it is, the controls it carries.
/// </summary>
public enum PartGroup
{
    /// <summary>What the face is about: a track's cover and words, a list's icons.</summary>
    Content = 0,

    /// <summary>Details beside it: seconds, a date, an author, a streak, a market's state.</summary>
    Details = 1,

    /// <summary>How far along it is: a track's times and bar.</summary>
    Progress = 2,

    /// <summary>What it carries to act on it: the transport, a toolbar, a stream's controls.</summary>
    Controls = 3,
}

/// <summary>[S-19003] A group's shared words and glyph on every widget's page.</summary>
public static class PartGroups
{
    /// <summary>Every group, in the page's order.</summary>
    public static IReadOnlyList<PartGroup> All { get; } = Enum.GetValues<PartGroup>();

    /// <summary>The group's card title.</summary>
    public static string Name(PartGroup group) => (group switch
    {
        PartGroup.Content => Str.Parts_Group_Content,
        PartGroup.Details => Str.Parts_Group_Details,
        PartGroup.Progress => Str.Parts_Group_Progress,
        PartGroup.Controls => Str.Parts_Group_Controls,
    }).Text();

    /// <summary>The group's card glyph.</summary>
    public static string Glyph(PartGroup group) => group switch
    {
        PartGroup.Content => Glyphs.Preview,
        PartGroup.Details => Glyphs.Info,
        PartGroup.Progress => Glyphs.ProgressBar,
        PartGroup.Controls => Glyphs.Play,
    };
}
