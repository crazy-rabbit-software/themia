#if DEBUG
using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>
/// Debug renders only ([S-1917], [S-14936]): a family's own states (its sample, none, stale, ...), and <c>long</c>: a text
/// longer than most cards hold at the size of the sample's, so a render shows how it wraps and where it is cut; <c>word</c>: one short word.
/// </summary>
public abstract partial class TextView : IWidgetPreviewState
{
    /// <summary>The family's own render states, in its order.</summary>
    protected virtual IReadOnlyList<string> OwnPreviewStates => [];

    /// <summary>Show one of <see cref="OwnPreviewStates"/>.</summary>
    protected virtual Task ShowOwnPreviewStateAsync(string state) => Task.CompletedTask;

    public IReadOnlyList<string> PreviewStates => [.. OwnPreviewStates, "long", "word"];

    public async Task ShowPreviewStateAsync(string state)
    {
        if (state == "long")
        {
            if (OwnPreviewStates.Contains("sample"))
            {
                await ShowOwnPreviewStateAsync("sample");
            }

            var text = string.Join(' ', Enumerable.Repeat(_shown.Text.Length > 0 ? _shown.Text : "Northern Lights", 6));
            Present(_shown with { Text = text, Available = true });
            return;
        }

        if (state == "word")
        {
            Present(_shown with { Text = "Focus", Available = true });
            return;
        }

        await ShowOwnPreviewStateAsync(state);
    }
}
#endif
