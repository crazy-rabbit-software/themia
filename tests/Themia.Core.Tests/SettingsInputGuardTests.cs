using System.Text.RegularExpressions;
using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-20130] Every setting is asked by one of the reusable inputs (owner, 2026-12-22, WR-128: "if possible create a test that
/// ensures that all of them use reusable components"): a page or a widget's menu code asks for a line by what it holds, and
/// only a component in <c>Shell/Pages/Inputs/</c> builds the control that draws it.
/// </summary>
public sealed partial class SettingsInputGuardTests
{
    private const string Inputs = "src/Themia.App/Shell/Pages/Inputs/";

    private const string Pages = "src/Themia.App/Shell/Pages/";

    /// <summary>
    /// What a widget draws on the desktop, no settings surface: the SDK's faces, the note's own editor, a module's views (<c>*View*.cs</c>), its
    /// samples and its preview states. A module's every other file (its menu lines first) is held to the rule.
    /// </summary>
    private static readonly string[] Faces = ["src/Themia.Sdk.WinUI/Bases/", "src/Themia.Sdk.WinUI/Kit/", "src/Widgets/Themia.Widget.Notes/MarkdownEditor.cs"];

    /// <summary>The SDK's components that are inputs themselves.</summary>
    private static readonly Dictionary<string, string> Components = new(StringComparer.Ordinal)
    {
        ["src/Themia.Sdk.WinUI/Shell/SearchBox.cs"] = "the one search box: a lookup's, the pickers', the gallery's",
        ["src/Themia.Sdk.WinUI/Widgets/RenameFlyout.cs"] = "the rename of a desktop item, asked on the desktop, no setting",
    };

    /// <summary>What still builds an input of its own, each with what takes it off: only shrinks.</summary>
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.Ordinal)
    {
        ["src/Themia.App/Shell/LayoutEditorWindow.cs"] = "the app-layout editor, a window of its own: the widgets' stage (the desktop icon's lines open it)",
        ["src/Themia.Sdk.WinUI/Shell/FluentLayout.cs"] = "the app-layout editor's rows: goes with it",
        [Pages + "UnplacedPageView.cs"] = "the unplaced icons' search: the Displays, Views and Accounts stage",
        [Pages + "WidgetGalleryView.Editor.cs"] = "the owner's layout editor in the gallery, Debug only: no stage, no setting",
        [Pages + "WidgetGalleryView.Review.cs"] = "the owner's widget review, Debug only: no stage, no setting",
    };

    [GeneratedRegex(@"\bnew\s+(?:[\w.]+\.)?(?:TextBox|PasswordBox|RichEditBox|AutoSuggestBox|ComboBox|ToggleSwitch|CheckBox|RadioButtons?|Slider|NumberBox|DatePicker|CalendarDatePicker|CalendarView|TimePicker|ColorPicker)\b(?!\(host\))|\b(?:TextBox|PasswordBox|RichEditBox|AutoSuggestBox|ComboBox|ToggleSwitch|CheckBox|RadioButtons?|Slider|NumberBox|DatePicker|CalendarDatePicker|CalendarView|TimePicker|ColorPicker)\??\s+\w+\s*(?:\{[^}]*\}\s*)?=\s*new\s*\(")]
    private static partial Regex Control();

    /// <summary>On a page a button is a row, a head or a row's tool: a component's too.</summary>
    [GeneratedRegex(@"\bnew\s+(?:[\w.]+\.)?(?:Button|HyperlinkButton|RepeatButton|ToggleButton|DropDownButton|SplitButton)\b|\b(?:Button|HyperlinkButton|RepeatButton|ToggleButton)\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex Pressed();

    [Fact]
    public void S20130_only_the_input_components_build_a_settings_control()
    {
        var offenders = RepoFiles.Sources("src")
            .Where(f => Surface(RepoFiles.Relative(f)))
            .Where(f => Offends(RepoFiles.Relative(f), File.ReadAllText(f)));

        Assert.Empty(RepoFiles.AllowList(offenders, Allowed.Keys));
        Assert.All(Components.Keys, c => Assert.Matches(Control(), File.ReadAllText(RepoFiles.At(c.Split('/')))));
    }

    /// <summary>The guard sees each way of building one, and takes no line, component or widget view for one.</summary>
    [Theory]
    [InlineData(Pages + "PageView.cs", "var box = new TextBox { };", true)]
    [InlineData(Pages + "PageView.cs", "private Slider _volume = new();", true)]
    [InlineData(Pages + "PageView.cs", "var row = Plain(new Button { });", true)]
    [InlineData("src/Themia.Core/Settings/SettingsMenu.cs", "new Microsoft.UI.Xaml.Controls.CalendarDatePicker()", true)]
    [InlineData("src/Widgets/Themia.Widget.Alarm/AlarmMenu.cs", "new TimePicker()", true)]
    [InlineData("src/Widgets/Themia.Widget.Alarm/AlarmMenu.cs", "menu.Lines.Add(menu.Time(null, name, time, set));", false)]
    [InlineData(Pages + "PageView.cs", "StepSlider.Row(row)", false)]
    [InlineData("src/Themia.App/Shell/EditBar.cs", "_add = new Button { };", false)]
    public void S20130_the_guard_reads_a_control_built(string file, string code, bool offends)
        => Assert.Equal(offends, Surface(file) && Offends(file, code));

    [Theory]
    [InlineData(Inputs + "TextField.cs")]
    [InlineData("src/Widgets/Themia.Widget.DesktopItem/DesktopItemView.cs")]
    [InlineData("src/Widgets/Themia.Widget.Alarm/Preview/AlarmView.Preview.cs")]
    [InlineData("src/Themia.Sdk.WinUI/Bases/Items/ItemControlsPanel.cs")]
    [InlineData("src/Themia.Sdk.WinUI/Shell/SearchBox.cs")]
    public void S20130_a_component_and_a_widgets_face_are_no_settings_surface(string file) => Assert.False(Surface(file));

    private static bool Surface(string file)
        => !file.StartsWith(Inputs, StringComparison.Ordinal)
            && !Components.ContainsKey(file)
            && !Faces.Any(f => file.StartsWith(f, StringComparison.Ordinal))
            && !(file.StartsWith("src/Widgets/", StringComparison.Ordinal) && (Path.GetFileName(file).Contains("View", StringComparison.Ordinal) || file.Contains("/Samples/", StringComparison.Ordinal) || file.Contains("/Preview/", StringComparison.Ordinal) || file.Contains("/Tests/", StringComparison.Ordinal)));

    private static bool Offends(string file, string code)
        => Control().IsMatch(code) || (file.StartsWith(Pages, StringComparison.Ordinal) && Pressed().IsMatch(code));
}
