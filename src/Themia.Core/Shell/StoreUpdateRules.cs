namespace Themia.Core.Shell;

/// <summary>What the desktop is doing when a downloaded update waits to go in.</summary>
/// <param name="Running">How long this copy has run.</param>
/// <param name="Editing">Edit mode is on: a change is being made.</param>
/// <param name="FullScreen">A full-screen app holds a display.</param>
/// <param name="Away">The session is locked or no display is on.</param>
/// <param name="Idle">Since the last key or mouse input.</param>
public readonly record struct UpdateMoment(TimeSpan Running, bool Editing, bool FullScreen, bool Away, TimeSpan Idle);

/// <summary>
/// [S-24710] Themia runs all day, and the Store puts no update into an app that runs. So a Store copy asks for its own update, has it
/// downloaded, and lets it go in at a moment nobody is at the desktop: Windows closes Themia, replaces it and starts it again. Pure.
/// </summary>
public static class StoreUpdateRules
{
    /// <summary>The flag Windows starts the new version with (<c>RegisterApplicationRestart</c>).</summary>
    public const string Flag = "--updated";

    /// <summary>The first question after a start: past the start's own work.</summary>
    public static readonly TimeSpan FirstLook = TimeSpan.FromMinutes(5);

    /// <summary>Between two questions: a version comes out every few days at most.</summary>
    public static readonly TimeSpan LookAgain = TimeSpan.FromHours(6);

    /// <summary>How often a waiting update looks for its moment.</summary>
    public static readonly TimeSpan MomentAgain = TimeSpan.FromMinutes(1);

    /// <summary>Windows starts only a copy again that ran for 60 seconds; the rest is margin.</summary>
    public static readonly TimeSpan RanEnough = TimeSpan.FromSeconds(90);

    /// <summary>No key and no mouse for this long: nobody is at the desktop.</summary>
    public static readonly TimeSpan IdleEnough = TimeSpan.FromMinutes(5);

    /// <summary>Whether the update may go in now, which closes Themia for some seconds.</summary>
    public static bool MayInstall(UpdateMoment now)
        => now.Running >= RanEnough && !now.Editing && (now.Away || (!now.FullScreen && now.Idle >= IdleEnough));
}
