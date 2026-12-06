using Themia.App.Widgets;

namespace Themia.Widget.Character;

/// <summary>
/// [S-11850] [S-10209] The gallery's character: awake and breathing, its eyes ahead until the pointer moves; it plays with the
/// pointer as it will on the desktop. It holds nothing and writes nothing.
/// </summary>
internal sealed partial class CharacterView : IWidgetSample
{
    public Task ShowSampleAsync() => Task.CompletedTask;
}
