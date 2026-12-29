#if DEBUG
using Microsoft.UI.Xaml.Markup;
using Themia.Core.Shell;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24690] Debug only: <c>Themia.exe --check kept-types &lt;out.txt&gt;</c>. WinUI itself makes one of each type of <see cref="Themia.Sdk.WinUI.KeptTypes"/>, and it comes as what it is.
/// It says something on a published build (<c>dotnet publish -c Debug -p:Optimize=true</c>): one that is not trimmed keeps every type.
/// </summary>
internal static class KeptTypesCheck
{
    private const string Scope = "kept-types";

    /// <summary>By their names alone: asked for by type here, the check would keep them itself. The abstract ones (a button's base) have no object of their own.</summary>
    private static readonly string[] Names =
    [
        "CalendarDatePicker", "ColorAnimation", "ColorAnimationUsingKeyFrames", "ColorPicker", "CommandBar", "CommandBarFlyoutCommandBar", "DataTemplate",
        "DatePicker", "DoubleAnimationUsingKeyFrames", "FlyoutPresenter", "GridViewItem", "ItemsPresenter", "ListViewItem", "MenuFlyoutPresenter",
        "NumberBox", "ObjectAnimationUsingKeyFrames", "PointAnimation", "ProgressBar", "RepeatButton", "ResourceDictionary", "RichTextBlock",
        "ScrollContentPresenter", "Thumb", "TimePicker", "UserControl", "XamlControlsResources",
    ];

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt>",
        "on a published build: every type of WinUI that Themia asks for and never makes comes as what it is; PASS or FAIL [S-24690]",
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var report = new CheckReport(Scope, run.PathArg(0));
        try
        {
            using var harness = RenderHarness.Open(run);
            var window = harness.MakeWindow("Themia kept types check", new Microsoft.UI.Xaml.Controls.Grid());
            window.Show(200, 200);
            foreach (var name in Names)
            {
                var made = XamlReader.Load($"""<{name} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" />""");
                report.Expect(made.GetType().Name == name, $"{name}: comes as {made.GetType().Name}");
            }

            var presenter = window.Window.AppWindow.Presenter;
            report.Expect(presenter.GetType().Name == "OverlappedPresenter", $"OverlappedPresenter: comes as {presenter.GetType().Name}");
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }
}
#endif
