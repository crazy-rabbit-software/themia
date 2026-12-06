using Themia.App.Shell.Gallery;

namespace Themia.Widget.Character;

/// <summary>[S-10209] Debug renders only: each mood as it stands, still (the sample is the character awake).</summary>
internal sealed partial class CharacterView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", .. Enum.GetValues<CharacterMood>().Select(m => m.ToString().ToLowerInvariant())];

    public Task ShowPreviewStateAsync(string state)
    {
        if (state == "sample")
        {
            return ShowSampleAsync();
        }

        if (Enum.TryParse<CharacterMood>(state, ignoreCase: true, out var mood))
        {
            ShowStill(mood);
        }

        return Task.CompletedTask;
    }
}
