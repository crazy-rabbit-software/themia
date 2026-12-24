using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;

namespace Themia.Sdk.Bases.Message;

/// <summary>What a widget shows for the state its data is in.</summary>
public enum MessageCase
{
    /// <summary>Its face, from its data (or, with none, its "--" face: a reading only loading, offline or without data).</summary>
    Face,

    /// <summary>Its face from the data it had, and the small warning glyph in the card's corner saying why and how old.</summary>
    Stale,

    /// <summary>The message in the problem tone, its way out (Try again, Retry): nothing to keep and the load failed.</summary>
    Problem,

    /// <summary>The quiet message: a list empty, turned off or loading.</summary>
    Quiet,

    /// <summary>The set-up message: not set up, no account, access denied.</summary>
    Setup,
}

/// <summary>
/// [S-18672] [S-18673] The one rule every state path goes through: what a widget shows for its data and its last attempt.
/// <list type="bullet">
/// <item>Data from before and a refresh that failed, for any reason (offline, unreachable, rate limited, sign-in expired): the face
/// stays, drawn from the old data, with the small warning glyph in the card's corner (owner, 2026-12-10, WR-54: "if it is just a
/// stale cache lets say, i want the widget to show normally and just somewhere in the corner show that the network is unavailable
/// or similar. i dont want every widget to change if the network goes offline for example"). Never the message.</item>
/// <item>No data and not set up, no account or access denied: the set-up message (WR-44).</item>
/// <item>No data and the load failed: the message in the problem tone with its way out (the coordinator's call, 2026-12-10: there
/// is nothing to keep). For a face that is no list only a real error: loading and offline keep the face with "--" (WR-53: "Keep
/// face with "--""), and so does an answer with nothing in it (WR-48).</item>
/// <item>A list with nothing to show (empty, turned off, loading): the quiet message (WR-46).</item>
/// </list>
/// </summary>
public static class MessageRules
{
    /// <summary>
    /// [S-22521] The mark of a trouble with no room for its words: a failure's warning, else its own picture. Null for a message that is no
    /// trouble (loading, an empty list, a set-up): it has none at any size. Never the kind's own glyph, which would read as a face.
    /// </summary>
    public static string? Mark(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Kind == StatusKind.Problem ? Themia.App.Shell.Glyphs.Warning : state.Picture;
    }

    /// <summary>
    /// [S-22529] The picture beside a message's words says which trouble it is: the state's own, or a failure's warning. Null for one
    /// that is no trouble (loading, an empty list, a set-up): its words say it, a picture would only repeat them (D3).
    /// </summary>
    public static string? Picture(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Picture ?? Mark(state);
    }

    /// <summary>
    /// [S-22526] What the action's button shows where its words have no room: its own glyph, or for a set-up whose widget gave none the plus. It
    /// stands on the button alone, never beside a sentence. Null: no action, or one that waits for the room of its words.
    /// </summary>
    public static string? ActionGlyph(ItemListState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Action is not { } action ? null
            : action.Glyph is { Length: > 0 } own ? own
            : state.Kind == StatusKind.Setup ? Themia.App.Shell.Glyphs.Add
            : null;
    }

    /// <summary>[S-22529] A load's own picture: without a network the network's; null: the state's tone decides.</summary>
    public static string? Picture(bool offline) => offline ? Themia.App.Shell.Glyphs.Network : null;

    /// <summary>
    /// The case of a widget whose one source last answered <paramref name="status"/>, holding data from before
    /// (<paramref name="held"/>) or not; <paramref name="list"/>: its face is a list.
    /// </summary>
    public static MessageCase Of(FetchStatus status, bool held, bool list)
    {
        if (status == FetchStatus.NotConfigured)
        {
            return MessageCase.Setup;
        }

        if (held)
        {
            return status is FetchStatus.Ok or FetchStatus.Loading or FetchStatus.Empty ? MessageCase.Face : MessageCase.Stale;
        }

        return status switch
        {
            FetchStatus.SignInRequired or FetchStatus.Forbidden => MessageCase.Setup,
            FetchStatus.Ok or FetchStatus.Empty or FetchStatus.Loading => list ? MessageCase.Quiet : MessageCase.Face,
            FetchStatus.Offline => list ? MessageCase.Problem : MessageCase.Face,
            _ => MessageCase.Problem,
        };
    }

    /// <summary>
    /// The case of a kit list's screen (<see cref="KitScreens.Decide"/>): its items (with the corner glyph where a source's last
    /// attempt failed, <see cref="KitFreshness"/>), or the message: set up for no account, gone accounts, a sign-in again or access
    /// refused, the widget's own ([S-22533]), and an empty one with a way out of its own (a permission to give, a list to pick); problem for failed sources with nothing held; quiet for loading, empty and no match.
    /// </summary>
    public static MessageCase Of(KitScreen screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        return screen.Kind switch
        {
            KitScreenKind.Items => screen.HeaderProblems.Count > 0 ? MessageCase.Stale : MessageCase.Face,
            KitScreenKind.NoAccounts or KitScreenKind.AccountsGone or KitScreenKind.SignInRequired or KitScreenKind.Forbidden or KitScreenKind.Setup => MessageCase.Setup,
            KitScreenKind.Problem => MessageCase.Problem,

            // Nothing failed, and the user has a step to take: a permission to give, a list to pick.
            KitScreenKind.Empty when screen.Fix is not null => MessageCase.Setup,
            _ => MessageCase.Quiet,
        };
    }

    /// <summary>Whether the case draws the message in place of the face.</summary>
    public static bool ShowsMessage(MessageCase @case) => @case is MessageCase.Problem or MessageCase.Quiet or MessageCase.Setup;

    /// <summary>The message's tone for <paramref name="case"/> (the Status kind its glyph and action are drawn by).</summary>
    public static StatusKind Tone(MessageCase @case) => @case switch
    {
        MessageCase.Problem => StatusKind.Problem,
        MessageCase.Setup => StatusKind.Setup,
        _ => StatusKind.Empty,
    };
}
