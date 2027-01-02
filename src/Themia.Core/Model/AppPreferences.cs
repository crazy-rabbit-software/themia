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

    /// <summary>[S-24967] What a double-click on the empty desktop does.</summary>
    public DesktopDoubleClick DesktopDoubleClick { get; set; } = DesktopDoubleClick.HideEverything;

    /// <summary>[S-24970] What it opens where it opens something: a program, a file, a folder or any other target of an icon. A fact about this PC, never taken from an import.</summary>
    public string DesktopOpens { get; set; } = string.Empty;

    /// <summary>[S-24970] What the program is started with. Only a program takes any (<see cref="Themia.Core.Widgets.LaunchTargets.IsProgram"/>).</summary>
    public string DesktopOpensWith { get; set; } = string.Empty;

    /// <summary>[S-24971] How many clicks open an item.</summary>
    public OpenItemsWith OpenItems { get; set; } = OpenItemsWith.Windows;

    /// <summary>[S-25086] The system-wide key that shows the desktop over the open windows.</summary>
    public PeekKey PeekKey { get; set; } = PeekKey.WinShiftW;

    public AppPreferences Clone() => new()
    {
        PeekKey = PeekKey,
        DesktopDoubleClick = DesktopDoubleClick,
        DesktopOpens = DesktopOpens,
        DesktopOpensWith = DesktopOpensWith,
        OpenItems = OpenItems,
        RunAtStartup = RunAtStartup,
        Language = Language,
        GameModeSuspend = GameModeSuspend,
        Region = Region.Clone(),
        Refresh = Refresh.Clone(),
        RecentColours = [.. RecentColours],
    };
}
