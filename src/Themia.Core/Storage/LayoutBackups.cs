using System.Globalization;
using Themia.Core.Diagnostics;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Core.Storage;

/// <summary>[S-24985] Why a backup was saved: what its file is named for and what the list says.</summary>
public enum BackupReason
{
    /// <summary>[S-24986] The day's own, as the settings stood before that day's first change.</summary>
    Daily,

    /// <summary>[S-24989] The user asked for it.</summary>
    Asked,

    /// <summary>[S-497] Before an import.</summary>
    Import,

    /// <summary>[S-892] Before a reset.</summary>
    Reset,

    /// <summary>[S-24051] Before this version turns an older one's layout into its own.</summary>
    Upgrade,

    /// <summary>[S-24988] Before another backup is restored.</summary>
    Restore,
}

/// <summary>[S-24985] One backup: its file, when it was saved (this PC's time) and why.</summary>
public sealed record LayoutBackup(string Path, DateTime At, BackupReason Reason);

/// <summary>
/// [S-24985]..[S-24989] The backups of the settings document: what an export holds ([S-494]) and nothing more, each a file
/// beside the state file named for its reason and its moment (<c>state.daily-….json</c>, <c>state.before-import-….json</c>).
/// Every one is saved here, whatever asks for it, and old ones are thinned out here.
/// <para>
/// The list is the folder's names, never their contents: a file that cannot be read is refused when it is restored, by the
/// same gate as an import, and keeps neither the list nor the start from working.
/// Called from the UI thread and from the store's writes, so every step holds one lock.
/// </para>
/// </summary>
public sealed class LayoutBackups
{
    private const string Scope = "backups";
    private const string Stamp = "yyyyMMdd-HHmmss";
    private const string Extension = ".json";

    private readonly string _statePath;
    private readonly bool _persists;
    private readonly Func<DateTime> _now;
    private readonly Lock _gate = new();

    private IReadOnlyList<LayoutBackup>? _all;
    private DateOnly? _dayDone;

    /// <param name="persists">False over a store that writes nothing: nothing is saved or removed.</param>
    /// <param name="now">The clock (tests); null for this PC's.</param>
    public LayoutBackups(string statePath, bool persists = true, Func<DateTime>? now = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statePath);
        _statePath = statePath;
        _persists = persists;
        _now = now ?? (static () => DateTime.Now);
    }

    /// <summary>A backup was saved or removed. Raised on the thread that did it.</summary>
    public event Action? Changed;

    /// <summary>Every backup, the newest first. Read from the folder once, then followed.</summary>
    public IReadOnlyList<LayoutBackup> All()
    {
        lock (_gate)
        {
            return _all ??= List();
        }
    }

    /// <summary>The folder is read again when the list is next asked for: the user may have tidied it.</summary>
    public void Forget()
    {
        lock (_gate)
        {
            _all = null;
        }
    }

    /// <summary>
    /// Save <paramref name="state"/> as it is now, on the thread that owns it. Null on success, otherwise what went wrong in
    /// the user's words: whoever is about to rewrite the layout leaves it alone then.
    /// </summary>
    /// <param name="kept">The backup; null where none was saved.</param>
    public string? Keep(AppState state, BackupReason reason, out LayoutBackup? kept)
    {
        ArgumentNullException.ThrowIfNull(state);

        kept = null;
        if (!_persists)
        {
            return null;
        }

        lock (_gate)
        {
            var backup = Next(reason);
            if (SettingsTransfer.WriteFile(state, backup.Path) is { } problem)
            {
                return problem;
            }

            kept = backup;
            Saved(backup);
        }

        Changed?.Invoke();
        return null;
    }

    /// <summary>
    /// [S-24051] Save the state file itself as it stands on disk, whole or not at all. Throws where it cannot be written: what
    /// is not kept is not written over.
    /// </summary>
    internal void KeepFile(BackupReason reason)
    {
        if (!_persists)
        {
            return;
        }

        lock (_gate)
        {
            var backup = Next(reason);
            var temp = backup.Path + ".tmp";
            File.Copy(_statePath, temp, overwrite: true);
            AtomicFile.Replace(temp, backup.Path);
            Saved(backup);
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// [S-24986] Before a write over the state file: the first one of a day keeps the file as it stands, so the day's backup is
    /// the layout from before anything was changed that day. None where the day has one, where the newest backup holds the
    /// same, or where there is no file yet. A day's backup that cannot be written is said in the log and holds no save up.
    /// </summary>
    internal void BeforeWrite()
    {
        if (!_persists)
        {
            return;
        }

        var today = DateOnly.FromDateTime(_now());
        lock (_gate)
        {
            if (_dayDone == today)
            {
                return;
            }

            // Once a day, also where it fails: a full disk is not asked again with every save.
            _dayDone = today;
        }

        try
        {
            var all = All();
            if (!File.Exists(_statePath)
                || all.Any(b => b.Reason == BackupReason.Daily && DateOnly.FromDateTime(b.At) == today)
                || (all.Count > 0 && SameBytes(all[0].Path, _statePath)))
            {
                return;
            }

            KeepFile(BackupReason.Daily);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn(Scope, "could not save the day's backup", ex);
        }
    }

    /// <summary>[S-24985] The name of a backup's file: <c>state.before-import-20261004-090507.json</c>.</summary>
    public static string PathFor(string statePath, DateTime at, BackupReason reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statePath);
        return Path.Combine(
            Path.GetDirectoryName(statePath) ?? string.Empty,
            $"{Path.GetFileNameWithoutExtension(statePath)}.{Word(reason)}-{at.ToString(Stamp, CultureInfo.InvariantCulture)}{Extension}");
    }

    /// <summary>The backup a file of this name is, or null: nothing else beside the state file is ever listed or removed.</summary>
    public static LayoutBackup? Read(string statePath, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statePath);
        ArgumentNullException.ThrowIfNull(path);

        var name = Path.GetFileName(path);
        var lead = Path.GetFileNameWithoutExtension(statePath) + ".";
        if (!name.StartsWith(lead, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var said = name[lead.Length..^Math.Min(Extension.Length, name.Length - lead.Length)];
        foreach (var reason in Enum.GetValues<BackupReason>())
        {
            var word = Word(reason) + "-";
            if (said.StartsWith(word, StringComparison.OrdinalIgnoreCase)
                && DateTime.TryParseExact(said[word.Length..], Stamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
            {
                return new LayoutBackup(path, at, reason);
            }
        }

        return null;
    }

    private static string Word(BackupReason reason) => reason switch
    {
        BackupReason.Daily => "daily",
        BackupReason.Asked => "asked",
        BackupReason.Import => "before-import",
        BackupReason.Reset => "before-reset",
        BackupReason.Upgrade => "before-upgrade",
        BackupReason.Restore => "before-restore",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "not a reason"),
    };

    /// <summary>A name no backup has yet: two within a second stand a second apart, none is ever written over.</summary>
    private LayoutBackup Next(BackupReason reason)
    {
        var at = _now();
        at = new DateTime(at.Year, at.Month, at.Day, at.Hour, at.Minute, at.Second);
        while (File.Exists(PathFor(_statePath, at, reason)))
        {
            at = at.AddSeconds(1);
        }

        return new LayoutBackup(PathFor(_statePath, at, reason), at, reason);
    }

    private void Saved(LayoutBackup backup)
    {
        Log.Info(Scope, $"saved {Path.GetFileName(backup.Path)}");
        _all = List();
        Thin(backup);
    }

    private IReadOnlyList<LayoutBackup> List()
    {
        try
        {
            var folder = Path.GetDirectoryName(_statePath);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return [];
            }

            return
            [
                .. Directory.EnumerateFiles(folder, Path.GetFileNameWithoutExtension(_statePath) + ".*")
                    .Select(path => Read(_statePath, path))
                    .OfType<LayoutBackup>()
                    .OrderByDescending(b => b.At)
                    .ThenBy(b => b.Reason),
            ];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn(Scope, "could not list the backups", ex);
            return [];
        }
    }

    /// <summary>[S-24987] Remove what <see cref="BackupThinning"/> lets go; one that cannot be removed is tried again at the next backup.</summary>
    private void Thin(LayoutBackup saved)
    {
        var all = _all ?? [];
        var gone = new HashSet<LayoutBackup>();
        foreach (var backup in BackupThinning.Gone([.. all.Select(b => (b, Size(b.Path)))], saved))
        {
            try
            {
                File.Delete(backup.Path);
                gone.Add(backup);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn(Scope, $"could not remove the old backup {Path.GetFileName(backup.Path)}", ex);
            }
        }

        _all = [.. all.Where(b => !gone.Contains(b))];
    }

    private static long Size(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // ignore: gone since the folder was read; it takes no room
            return 0;
        }
    }

    private static bool SameBytes(string one, string other)
        => Size(one) == Size(other) && File.ReadAllBytes(one).AsSpan().SequenceEqual(File.ReadAllBytes(other));
}

/// <summary>
/// [S-24987] Which backups go once another is saved. Of the daily ones each of the last seven stays, then one a week for
/// eight weeks; of the others the last ten, and the last before each kind of change however old it is. All together take
/// 50 MB at most: the oldest go first then. What was just saved always stays.
/// </summary>
public static class BackupThinning
{
    public const int Days = 7;
    public const int Weeks = 8;
    public const int Others = 10;
    public const long MaxBytes = 50L * 1024 * 1024;

    public static IReadOnlyList<LayoutBackup> Gone(IReadOnlyList<(LayoutBackup Backup, long Bytes)> all, LayoutBackup saved)
    {
        ArgumentNullException.ThrowIfNull(all);
        ArgumentNullException.ThrowIfNull(saved);

        var newestFirst = all.OrderByDescending(b => b.Backup.At).ToList();
        var stays = new HashSet<LayoutBackup> { saved };

        var daily = newestFirst.Where(b => b.Backup.Reason == BackupReason.Daily).Select(b => b.Backup).ToList();
        stays.UnionWith(daily.Take(Days));
        stays.UnionWith(daily.Skip(Days)
            .GroupBy(b => DateOnly.FromDateTime(b.At).DayNumber / 7)
            .Take(Weeks)
            .Select(week => week.First()));

        var others = newestFirst.Where(b => b.Backup.Reason != BackupReason.Daily).Select(b => b.Backup).ToList();
        stays.UnionWith(others.Take(Others));
        stays.UnionWith(others.GroupBy(b => b.Reason).Select(kind => kind.First()));

        // Newest first, so the room runs out at the old end.
        var room = MaxBytes - newestFirst.Where(b => b.Backup == saved).Sum(b => b.Bytes);
        foreach (var (backup, bytes) in newestFirst.Where(b => b.Backup != saved && stays.Contains(b.Backup)))
        {
            room -= bytes;
            if (room < 0)
            {
                stays.Remove(backup);
            }
        }

        return [.. newestFirst.Select(b => b.Backup).Where(b => !stays.Contains(b))];
    }
}
