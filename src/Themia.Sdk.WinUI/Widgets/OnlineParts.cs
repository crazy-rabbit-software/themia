using Microsoft.UI.Xaml;
using Themia.App.Services.Web;
using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Message;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.WinUI.Bases.Message;
using Themia.Sdk.WinUI.Kit;

namespace Themia.App.Widgets;

/// <summary>
/// [S-5160] [S-7042] What the online widgets share: their one answer as the kit's one stale rule
/// reads it. While the answer on screen is one the last attempt could not improve on, the status's
/// problem glyph (<c>KitStatus</c>, [S-12481]) says so ("No network · updated 10:42"); the card menu's
/// Refresh line says how old it is. The age itself is never drawn on the widget: an old answer keeps the face (WR-54). With no
/// answer at all, a list shows the message base in place of its items (<see cref="State"/>, WR-46); a face that is no list does
/// on a real error alone (<see cref="Fault"/>, WR-53); both by the one rule, <see cref="MessageRules"/> ([S-18672]).
/// </summary>
public static class OnlineParts
{
    /// <summary>How the answer last went, as a kit source's outcome (one source, no owner).</summary>
    public static KitOutcome Outcome<T>(Fetched<T> held)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(held);
        return new KitOutcome(null, held.Status, null, held.Value is null ? null : held.At);
    }

    /// <summary>The status's problem lines: none while the answer on screen is the last attempt's, or nothing is on screen.</summary>
    public static IReadOnlyList<string> Problems<T>(Fetched<T>? held)
        where T : class
        => held is { Value: not null } ? KitFreshness.Lines(Strings.Current, [Outcome(held)], DateTimeOffset.Now) : [];

    /// <summary>
    /// [S-15711] The status's problem lines while nothing is on screen: the sentence for <paramref name="status"/> where it is a
    /// problem (<see cref="FetchState.Look"/>: out of reach, timed out, refused), so a failure is never quieter than a stale
    /// answer; none while not set up (the card's Set up row says it), loading, offline or empty.
    /// </summary>
    public static IReadOnlyList<string> Failure(FetchStatus status)
        => FetchState.Look(status).Kind == StatusKind.Problem ? [FetchState.Message(status)] : [];

    /// <summary>[S-21969] When an answer kept through a failed refresh was read (<see cref="Problems"/>); null for a good one.</summary>
    public static TimeOnly? Since<T>(Fetched<T> held)
        where T : class
        => Problems(held).Count == 0 ? null : TimeOnly.FromDateTime(held.At.ToLocalTime().DateTime);

    /// <summary>The card menu's Refresh line: "Refresh · updated 4 min ago", or "Refresh" while nothing is held.</summary>
    public static string RefreshLabel<T>(Fetched<T>? held)
        where T : class
        => KitFreshness.RefreshLabel(Strings.Current, held is null ? [] : [Outcome(held)], DateTimeOffset.Now);

    /// <summary>
    /// [S-12813] No answer to draw: the readout stays, "--" (with <paramref name="unit"/>) and disabled, the reason its
    /// line under (the sentence for <paramref name="status"/>, or <paramref name="sentence"/>), never a status row in
    /// its place. Not set up says nothing more: the card's Set up row says it ([S-1862]).
    /// </summary>
    public static void ShowDefault(ReadoutBlock readout, FetchStatus status, string unit = "", string? sentence = null)
    {
        ArgumentNullException.ThrowIfNull(readout);
        var caption = sentence ?? Caption(status);
        readout.Show("--", unit, caption, valueRole: ColourRole.TextDisabled);
        readout.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// [S-6753] A graph's caption with no answer to draw: the sentence for <paramref name="status"/> written small with
    /// the chart at its baseline, never in its place; not set up says nothing (the card's Set up row says it).
    /// </summary>
    public static string Caption(FetchStatus status)
        => FetchState.Look(status).Kind == StatusKind.Setup ? string.Empty : FetchState.Message(status);

    /// <summary>
    /// [S-6734] [S-18672] Why a list has no answer, as the message base's record, by the one rule (<see cref="MessageRules"/>):
    /// the sentence for <paramref name="status"/> (<see cref="FetchState.Message(FetchStatus)"/>), the widget's
    /// <paramref name="glyph"/>; a failed load (offline too) a problem with Retry running <paramref name="retry"/> where it may be
    /// asked again, loading and empty quiet; null while not set up (the card's Set up message says it, [S-1862]).
    /// </summary>
    public static ItemListState? State(FetchStatus status, string glyph, Action retry)
        => Stated(MessageRules.Of(status, held: false, list: true), status, glyph, retry);

    /// <summary>
    /// [S-18672] [S-18673] Why a face that is no list (one item, a gauge, a graph) has no answer, by the one rule: the message
    /// only for a real error (owner, 2026-12-10, WR-53: loading or offline "Keep face with "--""; WR-48: an answer with nothing
    /// in it keeps the face too); null otherwise.
    /// </summary>
    public static ItemListState? Fault(FetchStatus status, string glyph, Action retry)
        => Stated(MessageRules.Of(status, held: false, list: false), status, glyph, retry);

    private static ItemListState? Stated(MessageCase @case, FetchStatus status, string glyph, Action retry)
    {
        ArgumentNullException.ThrowIfNull(glyph);
        ArgumentNullException.ThrowIfNull(retry);
        if (status == FetchStatus.NotConfigured || !MessageRules.ShowsMessage(@case))
        {
            return null;
        }

        var retries = @case == MessageCase.Problem && (FetchState.Look(status).OffersRetry || status == FetchStatus.Offline);
        return new ItemListState(MessageRules.Tone(@case), glyph, FetchState.Message(status), retries ? new ItemStateAction(Str.Common_Retry.Text(), retry) { Glyph = Glyphs.Refresh } : null)
        {
            Shorter = FetchState.Shorter(status),
            Picture = MessageRules.Picture(status == FetchStatus.Offline),
            Nameless = @case == MessageCase.Problem,
        };
    }

    /// <summary>
    /// WR-47: say why there is no answer in <paramref name="message"/> in place of a face that is no list: the
    /// <see cref="Fault"/> of <paramref name="status"/>, with its Retry; true when it shows (the face is hidden then).
    /// </summary>
    public static bool ShowFault(MessageView message, FetchStatus status, string glyph, Action retry)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (Fault(status, glyph, retry) is not { } fault)
        {
            message.Hide();
            return false;
        }

        message.Show(fault);
        return true;
    }
}
