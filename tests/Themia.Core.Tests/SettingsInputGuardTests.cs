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
    /// What a widget draws on the desktop, no settings surface: the SDK's faces and the cards' shared parts (cards, timers, schedule, readings), the note's own editor, a module's views (<c>*View.cs</c>, <c>*View.*.cs</c>), its
    /// samples and its preview states. A module's every other file (its menu lines first) is held to the rule.
    /// </summary>
    private static readonly string[] Faces =
    [
        "src/Themia.Sdk.WinUI/Bases/", "src/Themia.Sdk.WinUI/Kit/", "src/Themia.Sdk.WinUI/Cards/", "src/Themia.Sdk.WinUI/Timers/",
        "src/Themia.Sdk.WinUI/Schedule/", "src/Themia.Sdk.WinUI/Readings/", "src/Themia.Sdk.WinUI/Widgets/PressFace.cs", "src/Themia.Sdk.WinUI/Widgets/ToggleFace.cs",
        "src/Widgets/Themia.Widget.Notes/MarkdownEditor.cs",
    ];

    /// <summary>The SDK's components that are inputs themselves.</summary>
    private static readonly Dictionary<string, string> Components = new(StringComparer.Ordinal)
    {
        ["src/Themia.Sdk.WinUI/Shell/SearchBox.cs"] = "the one search box: a lookup's, the pickers', the gallery's",
    };

    /// <summary>What still builds an input of its own, each with what takes it off: only shrinks.</summary>
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.Ordinal)
    {
    };

    [GeneratedRegex(@"\bnew\s+(?:[\w.]+\.)?(?:TextBox|PasswordBox|RichEditBox|AutoSuggestBox|ComboBox|ToggleSwitch|CheckBox|RadioButtons?|Slider|NumberBox|DatePicker|CalendarDatePicker|CalendarView|TimePicker|ColorPicker)\b(?!\(host\))|\b(?:TextBox|PasswordBox|RichEditBox|AutoSuggestBox|ComboBox|ToggleSwitch|CheckBox|RadioButtons?|Slider|NumberBox|DatePicker|CalendarDatePicker|CalendarView|TimePicker|ColorPicker)\??\s+\w+\s*(?:\{[^}]*\}\s*)?=\s*new\s*\(")]
    private static partial Regex Control();

    /// <summary>[S-20468] Where a button would be a row, a head or a row's tool, so a component's too: the pages, a module's lines and the SDK's shared ones.</summary>
    private static readonly string[] Rows = [Pages, "src/Widgets/", "src/Themia.Sdk.WinUI/Shell/", "src/Themia.Sdk.WinUI/Items/", "src/Themia.Sdk.WinUI/Modules/"];

    [GeneratedRegex(@"/\w*Views?(\.\w+)*\.cs$")]
    private static partial Regex ViewFile();

    [GeneratedRegex(@"\bnew\s+(?:[\w.]+\.)?(?:Button|HyperlinkButton|RepeatButton|ToggleButton|DropDownButton|SplitButton)\b|\b(?:Button|HyperlinkButton|RepeatButton|ToggleButton)\??\s+\w+\s*=\s*new\s*\(")]
    private static partial Regex Pressed();

    [Fact]
    public void S20130_only_the_input_components_build_a_settings_control()
    {
        var offenders = RepoFiles.Sources("src")
            .Where(f => Surface(RepoFiles.Relative(f)) && !OwnerTool(File.ReadAllText(f)))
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
    [InlineData("src/Widgets/Themia.Widget.Alarm/AlarmMenu.cs", "var row = new Button { };", true)]
    [InlineData("src/Widgets/Themia.Widget.Alarm/AlarmViewLines.cs", "new TextBox()", true)]
    [InlineData("src/Themia.Sdk.WinUI/Items/ItemMenuLines.cs", "Button row = new();", true)]
    [InlineData("src/Themia.App/Shell/EditBar.cs", "_add = new Button { };", false)]
    public void S20130_the_guard_reads_a_control_built(string file, string code, bool offends)
        => Assert.Equal(offends, Surface(file) && Offends(file, code));

    [Theory]
    [InlineData(Inputs + "TextField.cs")]
    [InlineData("src/Widgets/Themia.Widget.DesktopItem/DesktopItemView.cs")]
    [InlineData("src/Widgets/Themia.Widget.Alarm/Preview/AlarmView.Preview.cs")]
    [InlineData("src/Themia.Sdk.WinUI/Bases/Items/ItemControlsPanel.cs")]
    [InlineData("src/Themia.Sdk.WinUI/Timers/TimeButtons.cs")]
    [InlineData("src/Themia.Sdk.WinUI/Shell/SearchBox.cs")]
    public void S20130_a_component_and_a_widgets_face_are_no_settings_surface(string file) => Assert.False(Surface(file));

    private static bool Surface(string file)
        => !file.StartsWith(Inputs, StringComparison.Ordinal)
            && !Components.ContainsKey(file)
            && !Faces.Any(f => file.StartsWith(f, StringComparison.Ordinal))
            && !(file.StartsWith("src/Widgets/", StringComparison.Ordinal) && (ViewFile().IsMatch(file) || file.Contains("/Samples/", StringComparison.Ordinal) || file.Contains("/Preview/", StringComparison.Ordinal) || file.Contains("/Tests/", StringComparison.Ordinal)));

    /// <summary>A file no shipped build has, whole inside <c>#if GALLERY_EDITOR</c>: the owner's tools in the gallery, no setting.</summary>
    private static bool OwnerTool(string code)
        => code.TrimStart('\uFEFF').StartsWith("#if GALLERY_EDITOR", StringComparison.Ordinal)
            && code.TrimEnd().EndsWith("#endif", StringComparison.Ordinal)
            && !code.Contains("#else", StringComparison.Ordinal);

    [Theory]
    [InlineData("#if GALLERY_EDITOR\nnew TextBox();\n#endif\n", true)]
    [InlineData("#if GALLERY_EDITOR\n#else\nnew TextBox();\n#endif\n", false)]
    [InlineData("new TextBox();\n#if GALLERY_EDITOR\n#endif\n", false)]
    public void S20468_only_a_file_whole_inside_the_editors_build_is_no_shipped_surface(string code, bool tool) => Assert.Equal(tool, OwnerTool(code));

    [Fact]
    public void S24000_the_stores_package_never_has_the_gallerys_editor()
        => Assert.DoesNotContain("GalleryEditor", File.ReadAllText(Path.Combine(RepoFiles.Root, "scripts", "package.ps1")), StringComparison.OrdinalIgnoreCase);

    private static bool Offends(string file, string code)
        => Control().IsMatch(code) || (Rows.Any(r => file.StartsWith(r, StringComparison.Ordinal)) && Pressed().IsMatch(code));
}
