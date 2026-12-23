#if DEBUG
using Themia.App.Shell.Gallery;

namespace Themia.App.Widgets;

/// <summary>Debug renders only ([S-1917]): the kind's own states, in its order.</summary>
public abstract partial class WordsView : IWidgetPreviewState
{
    /// <summary>The kind's own render states.</summary>
    protected virtual IReadOnlyList<string> OwnPreviewStates => [];

    /// <summary>Show one of <see cref="OwnPreviewStates"/>.</summary>
    protected virtual Task ShowOwnPreviewStateAsync(string state) => Task.CompletedTask;

    public IReadOnlyList<string> PreviewStates => OwnPreviewStates;

    public Task ShowPreviewStateAsync(string state) => ShowOwnPreviewStateAsync(state);
}
#endif
