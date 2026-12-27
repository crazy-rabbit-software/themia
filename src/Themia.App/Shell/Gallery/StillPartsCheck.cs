#if DEBUG
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Themia.App.Services;
using Themia.App.Shell.Motion;
using Themia.App.Widgets;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Sdk.WinUI;
using Themia.Sdk.WinUI.Kit;
using Windows.Foundation;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-24265] Debug only: <c>Themia.exe --check still-parts &lt;out.txt&gt;</c>. Every stock control Themia uses, made with the animations off
/// and made before they went off: its template holds nothing that moves. The same walk first finds moves with them on, so a pass means something.
/// </summary>
internal static class StillPartsCheck
{
    private const string Scope = "still-parts";

    public static RenderCommand Command { get; } = new(
        RenderVerb.Check,
        Scope,
        "<out.txt>",
        "every stock control of Windows with the animations off, made before and after they went off: nothing in it moves, a flyout opens at once, the busy mark stands; PASS or FAIL [S-24265] [S-24266]",
        RunAsync);

    private static async Task<int> RunAsync(RenderRun run)
    {
        var report = new CheckReport(Scope, run.PathArg(0));
        try
        {
            using var harness = RenderHarness.Open(run);
            var root = new StackPanel { Background = DesignApplier.Brush("SolidBackgroundFillColorBaseBrush", Colors.Black) };
            var window = harness.MakeWindow("Themia still parts check", root);
            window.Show(500, 900);
            if (!SystemMotion.WindowsAllows)
            {
                report.Say("     Windows' animations are off here: only the still half says something");
            }

            var design = new DesignState();
            DesignApplier.Apply(design);
            var early = Make();
            foreach (var control in early)
            {
                root.Children.Add(control);
            }

            await RenderHarness.SettleAsync(root, "the controls, moving").ConfigureAwait(true);
            var moved = early.Sum(static c => Moves(c).Count);
            report.Expect(moved > 10, $"with the animations on {moved} parts of them move");

            design.Animations = false;
            design.SmoothGraphs = true;
            DesignApplier.Apply(design);
            report.Expect(!SystemMotion.AnimationsEnabled && !Themia.Sdk.Kit.FamilyMotion.SmoothGraphs, "the switch off: nothing may move, smooth graphs neither");
            StillParts.Sweep(root);
            Judge("there before", early);

            var late = Make();
            foreach (var control in late)
            {
                root.Children.Add(control);
            }

            var busy = new BusyMark();
            root.Children.Add(busy);
            await RenderHarness.SettleAsync(root, "the controls, still").ConfigureAwait(true);
            Judge("made since", late);
            report.Expect(busy.Children.OfType<ProgressRing>().All(static r => !r.IsActive) && busy.Children.OfType<FontIcon>().Any(static i => i.Visibility == Visibility.Visible), "the busy mark stands still");

            var menu = ItemMenu.Build([new(Glyphs.Open, "Open", static () => { }), new(Glyphs.Copy, "Copy", static () => { }, Quick: QuickCommand.Copy)])!;
            report.Expect(!menu.AreOpenCloseAnimationsEnabled, "a menu opens and closes at once");
            menu.ShouldConstrainToRootBounds = true;
            menu.ShowAt(root, new FlyoutShowOptions { Position = new Point(200, 16), ShowMode = FlyoutShowMode.Standard });
            foreach (var popup in await RenderSettle.PopupsAsync(root.XamlRoot, 1, "the menu").ConfigureAwait(true))
            {
                foreach (var item in Under(popup.Child).OfType<AppBarButton>())
                {
                    Judge("in the menu", [item]);
                }
            }

            menu.Hide();
            design.Animations = true;
            DesignApplier.Apply(design);
            report.Expect(SystemMotion.AnimationsEnabled == SystemMotion.WindowsAllows, "on again: Windows' setting decides");

            void Judge(string when, IEnumerable<Control> controls)
            {
                foreach (var control in controls)
                {
                    var moves = Moves(control);
                    report.Expect(moves.Count == 0, $"{control.GetType().Name}, {when}: {(moves.Count == 0 ? "still" : string.Join(", ", moves.Take(6)))}");
                }
            }
        }
        catch (Exception ex)
        {
            report.Crash(ex);
        }

        return await report.FinishAsync().ConfigureAwait(true);
    }

    /// <summary>The stock controls with no style named.</summary>
    private const string Plain = """
        <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
            <Button Content="Button" /><ToggleButton Content="Toggle" /><ToggleSwitch /><Slider /><TextBox /><PasswordBox />
            <CheckBox Content="Check" /><RadioButton Content="Radio" /><ScrollBar Orientation="Horizontal" Maximum="10" />
        </StackPanel>
        """;

    private static List<Control> Make()
    {
        var accent = new Button { Content = "Done" };
        Fluent.ApplyStyle(accent, "AccentButtonStyle");
        var subtle = new Button { Content = "Subtle" };
        Fluent.ApplyStyle(subtle, "SubtleButtonStyle");
        var plain = (Panel)XamlReader.Load(Plain);
        List<Control> all = [accent, subtle, .. plain.Children.Cast<Control>()];
        plain.Children.Clear();
        return all;
    }

    /// <summary>What in <paramref name="control"/> would move.</summary>
    private static List<string> Moves(Control control)
    {
        var found = new List<string>();
        foreach (var part in Under(control))
        {
            var name = part is FrameworkElement { Name.Length: > 0 } named ? named.Name : part.GetType().Name;
            if (part is ContentPresenter { BackgroundTransition: not null } or Border { BackgroundTransition: not null } or Panel { BackgroundTransition: not null })
            {
                found.Add(name + ": its ground fades");
            }

            if (part is not FrameworkElement element)
            {
                continue;
            }

            foreach (var group in VisualStateManager.GetVisualStateGroups(element))
            {
                found.AddRange(group.Transitions.Select(t => $"{name}: {group.Name} from {t.From} to {t.To}"));
                found.AddRange(group.States.Where(static s => s.Storyboard is { } board && StillParts.IsMoving(board)).Select(s => $"{name}: {s.Name} ({Left(s.Storyboard)})"));
            }
        }

        return found;
    }

    /// <summary>What of a state's moves is left, by kind, so a finding says what to take out.</summary>
    private static string Left(Storyboard board)
        => $"{board.GetCurrentState()}: " + string.Join(" + ", board.Children.Where(StillParts.IsMoving).Select(static m => $"{m.GetType().Name} from {m.BeginTime} for {m.Duration}"));

    private static IEnumerable<DependencyObject> Under(DependencyObject root)
    {
        yield return root;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            foreach (var part in Under(VisualTreeHelper.GetChild(root, i)))
            {
                yield return part;
            }
        }
    }
}
#endif
