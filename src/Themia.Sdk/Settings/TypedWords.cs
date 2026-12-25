namespace Themia.Core.Settings;

/// <summary>
/// [S-23820] What is typed is the user's (owner, 2026-12-25: "sometimes it misses a key or deleted entered text"): the one
/// rule of every text input. While a box has the keyboard and holds words its owner has not been given yet, nothing else
/// writes into it, replaces it or moves its caret; what changes meanwhile waits until the words are given (Enter, a pick),
/// taken back (Escape) or the keyboard leaves. Pure; the app asks it of a real box through <c>TypedBox</c>.
/// </summary>
public static class TypedWords
{
    /// <summary>
    /// Whether a box holds the user's words: it has the <paramref name="keyboard"/>, and an input method is still composing in
    /// it or it says something else (<paramref name="text"/>) than when its words were last given (<paramref name="given"/>;
    /// null: a box nobody watches, never held).
    /// </summary>
    public static bool Held(bool keyboard, string text, string? given, bool composing)
        => keyboard && given is not null && (composing || !string.Equals(text, given, StringComparison.Ordinal));
}
