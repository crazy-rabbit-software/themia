using Themia.Core.Diagnostics;
using Themia.Core.Widgets;

namespace Themia.App.Services.Wallpaper;

/// <summary>
/// [S-24434] Which of the views' background images cannot be shown: gone, or not to be decoded as they are now. A file is looked at
/// off the UI thread (it may be on a network drive that sleeps) when a page that names it is drawn, so one that came back is found
/// then. UI thread only.
/// </summary>
internal sealed class PictureFiles
{
    private const string Scope = "background";

    /// <summary>What does not open, and when it was written: written again it is given another chance.</summary>
    private readonly Dictionary<string, DateTime> _refused = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _unusable = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _looking = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A picture became usable or stopped being so: what says it is drawn again, and what shows it asks for it again.</summary>
    public event Action<string>? Changed;

    /// <summary>Whether <paramref name="path"/> is known not to show. Asked, it is looked at again: <see cref="Changed"/> says a new answer.</summary>
    public bool Unusable(string path)
    {
        if (_looking.Add(path))
        {
            _ = LoadWatch.Of(LookAsync(path));
        }

        return _unusable.Contains(path);
    }

    /// <summary>The picture was loaded, or, <paramref name="shows"/> false, could not be: what <see cref="Unusable"/> says from now on.</summary>
    public async Task SayAsync(string path, bool shows)
    {
        if (shows)
        {
            _ = _refused.Remove(path);
        }
        else if (await WrittenAsync(path).ConfigureAwait(true) is { } written)
        {
            _refused[path] = written;
        }

        _ = Set(path, !shows);
    }

    private async Task LookAsync(string path)
    {
        try
        {
            var written = await WrittenAsync(path).ConfigureAwait(true);
            if (Set(path, written is null || (_refused.TryGetValue(path, out var refused) && refused == written)))
            {
                Log.Info(Scope, $"background image '{BackgroundImage.Name(path)}' {(_unusable.Contains(path) ? "is gone" : "is there")}");
                Changed?.Invoke(path);
            }
        }
        catch (Exception ex)
        {
            Log.Error(Scope, $"looking for background image '{BackgroundImage.Name(path)}' failed", ex);
        }
        finally
        {
            _ = _looking.Remove(path);
        }
    }

    private bool Set(string path, bool unusable) => unusable ? _unusable.Add(path) : _unusable.Remove(path);

    /// <summary>When the file was last written; null where it cannot be reached.</summary>
    private static Task<DateTime?> WrittenAsync(string path) => Task.Run(() =>
    {
        try
        {
            return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : (DateTime?)null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn(Scope, $"background image '{BackgroundImage.Name(path)}' cannot be looked at: {ex.Message}");
            return null;
        }
    });
}
