using Themia.Sdk;

namespace Themia.Core.Model;

/// <summary>
/// [S-702] How the app behaves, as opposed to how widgets look (<see cref="DesignState"/>).
/// <para>
/// Kept apart from the design so an appearance preset or a design reset can never switch off, say,
/// game mode by accident.
/// </para>
/// </summary>
public sealed partial class AppPreferences
{
    public AppLanguage Language { get; set; } = AppLanguage.System;

    /// <summary>Hide the widgets while a full-screen game or presentation has the screen.</summary>
    public bool GameModeSuspend { get; set; }

    /// <summary>[S-3770] How every widget writes times and dates and measures temperature.</summary>
    public RegionPreferences Region { get; set; } = new();

    /// <summary>[S-3780] How often the widgets that ask an online service ask it.</summary>
    public RefreshPreferences Refresh { get; set; } = RefreshPreferences.WithDefaults();

    /// <summary>
    /// [S-1575] The colour picker's recent colours: what was last kept from its mixer, its hex box or
    /// the eyedropper, newest first, at most one line (<see cref="Themia.Core.Settings.ColourPicker.MostRecent"/>),
    /// <c>#RRGGBB</c>. A memory of this PC's, not a look: one list for every colour row.
    /// </summary>
    public List<string> RecentColours { get; set; } = [];

    /// <summary>[S-935] Launch with Windows, via the per-user Run key: what Windows was last asked, kept for when it cannot be read.</summary>
    public bool RunAtStartup { get; set; }

    public AppPreferences Clone() => new()
    {
        RunAtStartup = RunAtStartup,
        Language = Language,
        GameModeSuspend = GameModeSuspend,
        Region = Region.Clone(),
        Refresh = Refresh.Clone(),
        RecentColours = [.. RecentColours],
    };
}
