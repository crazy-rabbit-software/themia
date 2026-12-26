using Themia.App.Shell;
using Themia.App.Shell.Gallery;
using Themia.App.Widgets;
using Themia.Core.Settings;

namespace Themia.Widget.ViewSwitcher;

/// <summary>
/// Debug renders only ([S-1917]): <c>sample</c> the gallery's three views, <c>one</c> a single one, <c>many</c> twelve with a late one
/// shown, <c>long</c> names longer than any part, <c>coloured</c> views with colours, one without an icon, <c>keys</c> the keyboard on the second.
/// </summary>
internal sealed partial class ViewSwitcherView : IWidgetPreviewState
{
    public IReadOnlyList<string> PreviewStates { get; } = ["sample", "one", "many", "long", "coloured", "keys"];

    public async Task ShowPreviewStateAsync(string state)
    {
        await ShowSampleAsync();
        var sample = Views;
        switch (state)
        {
            case "one":
                ShowViews([sample[0]]);
                break;
            case "many":
                string[] names = ["Home", "Work", "Music", "Games", "Holidays", "Study", "Photos", "Travel", "Garden", "Kids", "Evening", "Server"];
                ShowViews([.. names.Select((name, i) => new ViewBarItem($"v{i}", name, i % 4 == 3 ? null : sample[i % sample.Count].Icon, Shown: i == 9, IsDefault: i == 0))]);
                break;
            case "long":
                ShowViews(
                [
                    sample[0] with { Name = "Everything about the house and the garden" },
                    sample[1] with { Name = "Customer projects of the second quarter" },
                    sample[2] with { Name = "Donaudampfschifffahrtsgesellschaft" },
                ]);
                break;
            case "coloured":
                ShowViews([sample[0] with { Color = ColorPresets.Windows[^1].Hex }, sample[1] with { Color = ColorPresets.Windows[0].Hex, Icon = null }, sample[2] with { IsDefault = true }]);
                break;
            case "keys":
                _face.Mark(_stop = 1);
                break;
        }
    }
}
