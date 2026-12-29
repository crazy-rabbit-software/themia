using System.Text.Json;
using System.Text.Json.Nodes;
using Themia.Core.Diagnostics;
using Themia.Core.Habits;
using Themia.Core.Notes;
using Themia.Core.Tasks;
using Themia.Core.Widgets;

namespace Themia.Core.Storage;

/// <summary>[S-24714] A note of Themia 1, under the id the notes' store keeps it by.</summary>
public sealed record KeptNote(string Id, string Title, string Content);

/// <summary>[S-24714] A picture a Themia 1 scratchpad held in its settings, and the file it goes to.</summary>
public sealed record KeptPicture(string Path, byte[] Content)
{
    /// <summary>Write it whole or not at all; the name is made from the picture, so one there already is this one.</summary>
    public void Save()
    {
        if (File.Exists(Path))
        {
            return;
        }

        if (System.IO.Path.GetDirectoryName(Path) is { Length: > 0 } folder)
        {
            Directory.CreateDirectory(folder);
        }

        var temp = Path + ".tmp";
        File.WriteAllBytes(temp, Content);
        AtomicFile.Replace(temp, Path);
    }
}

/// <summary>
/// [S-24711] Where the import of a Themia 1 file finds and puts what the file names or holds and is not settings.
/// </summary>
/// <param name="Pictures">The folder the drawings of its scratchpads go to.</param>
/// <param name="Desktop">The folder a Themia 1 Folder widget without a path showed.</param>
/// <param name="OneDrive">This PC's OneDrive folder, for its OneDrive widget; null: there is none.</param>
/// <param name="OldData">Themia 1's own data folder, read and never written; null: do not look.</param>
public sealed record ThemiaOnePlaces(string Pictures, string Desktop, string? OneDrive, string? OldData)
{
    /// <summary>Themia 1's folder under the roaming application data (its Tauri identifier).</summary>
    public const string OldFolder = "com.themia.desktop";

    public static ThemiaOnePlaces OfThisPc(string statePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(statePath);
        return new(
            Path.Combine(Path.GetDirectoryName(statePath) ?? string.Empty, "pictures"),
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetEnvironmentVariable("OneDrive"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), OldFolder));
    }
}

/// <summary>A widget of Themia 1 that nothing in Themia 2 stands for. A closed set, so that the import can name each in the user's language.</summary>
public enum ThemiaOneMissing
{
    GitHub,
    ClaudeUsage,
    WebElement,
    Apps,
    Calculator,
    ColorSwatch,
    MoodTracker,
    WebSearch,
    OneDrive,

    /// <summary>A type this build has never heard of.</summary>
    Other,
}

/// <summary>[S-24714] What a Themia 1 file brings beside the settings, for the stores of their own, and what it could not bring.</summary>
public sealed record ThemiaOneData
{
    public IReadOnlyList<LocalTaskList> TaskLists { get; init; } = [];

    public IReadOnlyList<HabitList> HabitLists { get; init; } = [];

    public IReadOnlyList<KeptNote> Notes { get; init; } = [];

    public IReadOnlyList<KeptPicture> Pictures { get; init; } = [];

    /// <summary>The history of Themia 1's screen time, where its folder is still on this PC.</summary>
    public ScreenTimeTracker? ScreenTime { get; init; }

    /// <summary>The widgets with no counterpart, each once.</summary>
    public IReadOnlyList<ThemiaOneMissing> Missing { get; init; } = [];

    /// <summary>A placed Notes widget's text is neither in the file nor on this PC.</summary>
    public bool NotesLost { get; init; }

    /// <summary>A placed Habit tracker's habits are not in the file: Themia 1 never exported its lists.</summary>
    public bool HabitsLost { get; init; }
}

/// <summary>
/// [S-24714] What Themia 1 kept beside its settings and never exported, read from its own folder where that is still on this PC:
/// the notes and the screen time. Read only. Its accounts are not looked at: their secrets are Themia 1's.
/// </summary>
internal static class ThemiaOneFolder
{
    private const string Scope = "themia-1";

    /// <summary>The largest note and history taken, in bytes: more than Themia 1 ever wrote.</summary>
    private const long Largest = 16 * 1024 * 1024;

    public static IReadOnlyList<KeptNote> Notes(string? folder)
    {
        var notes = new List<KeptNote>();
        if (folder is null || ReadObject(Path.Combine(folder, "notes", "index.json")) is not { } index)
        {
            return notes;
        }

        foreach (var entry in StateUpgrade.Objects(index["notes"]))
        {
            // The id names the file, so it is checked before it is part of a path.
            if (StateUpgrade.Text(entry, "id") is { } id && NoteId(id) is { } ours && notes.All(n => n.Id != ours)
                && ReadText(Path.Combine(folder, "notes", id + ".md")) is { } content)
            {
                notes.Add(new KeptNote(ours, StateUpgrade.Text(entry, "title") ?? string.Empty, content));
            }
        }

        return notes;
    }

    /// <summary>Themia 1's note id (a GUID with its dashes) as the store of today writes one; null for anything else.</summary>
    public static string? NoteId(string? id) => Guid.TryParseExact(id, "D", out var guid) ? guid.ToString("n") : null;

    public static ScreenTimeTracker? ScreenTime(string? folder)
    {
        if (folder is null || ReadObject(Path.Combine(folder, "usage_stats.json")) is not { } file)
        {
            return null;
        }

        // The same file but for the name of its version.
        file["schemaVersion"] = file["schema_version"]?.DeepClone();
        file.Remove("schema_version");
        var history = ScreenTimeStore.Parse(file.ToJsonString());
        if (history is null)
        {
            Log.Warn(Scope, "its screen time could not be read; it is left where it is");
        }

        return history;
    }

    private static JsonObject? ReadObject(string path)
    {
        if (ReadText(path) is not { } text)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException ex)
        {
            Log.Warn(Scope, $"{Path.GetFileName(path)} is not valid JSON; it is left where it is", ex);
            return null;
        }
    }

    private static string? ReadText(string path)
    {
        try
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return null;
            }

            if (file.Length > Largest)
            {
                Log.Warn(Scope, $"{file.Name} is too large ({file.Length} bytes); it is left where it is");
                return null;
            }

            return File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn(Scope, $"{Path.GetFileName(path)} could not be read", ex);
            return null;
        }
    }
}
