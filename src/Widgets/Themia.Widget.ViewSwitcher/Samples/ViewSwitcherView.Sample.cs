using Themia.App.Shell;
using Themia.App.Widgets;
using Themia.Core.Localization;

namespace Themia.Widget.ViewSwitcher;

/// <summary>[S-11850] The gallery's picture of the view switcher, in every build: three views of nobody's, the first shown, held by this view alone.</summary>
internal sealed partial class ViewSwitcherView : IWidgetSample
{
    public Task ShowSampleAsync()
    {
        ShowViews(
        [
            new("home", Str.Shell_View_HomeName.Text(), Glyphs.Home, Shown: true, IsDefault: false),
            new("work", ViewSwitcherStr.ViewSwitcher_SampleWork.Text(), Glyphs.Work, Shown: false, IsDefault: false),
            new("music", ViewSwitcherStr.ViewSwitcher_SampleMusic.Text(), Glyphs.Music, Shown: false, IsDefault: false),
        ]);
        return Task.CompletedTask;
    }

    private void ShowViews(IReadOnlyList<ViewBarItem> views)
    {
        _sample = views;
        Render();
    }
}
