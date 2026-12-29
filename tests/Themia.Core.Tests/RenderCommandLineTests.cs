using Themia.Core.Model;
using Themia.Core.Shell;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-69] The renders' and checks' one command surface: <c>--render &lt;name&gt;</c> and <c>--check &lt;name&gt;</c>.</summary>
public sealed class RenderCommandLineTests
{
    private const string Exe = @"C:\Themia\Themia.exe";

    [Fact]
    public void S69_a_render_is_its_verb_its_name_and_the_rest()
    {
        var invocation = RenderCommandLine.Parse([Exe, "--render", "widget", "clock", "out.png", "--theme", "dark"]);
        Assert.NotNull(invocation);
        Assert.Equal(RenderVerb.Render, invocation.Verb);
        Assert.Equal("widget", invocation.Name);
        Assert.Equal(["clock", "out.png", "--theme", "dark"], invocation.Args);
    }

    [Fact]
    public void S24779_windows_theme_is_its_own_beside_themias()
    {
        string[] line = [Exe, "--render", "menu", "out", "--theme", "dark", "--windows-theme", "Light"];
        Assert.Equal(AppTheme.Light, RenderCommandLine.WindowsTheme(line));
        Assert.Equal(AppTheme.Dark, RenderCommandLine.Theme(line));
        Assert.Null(RenderCommandLine.WindowsTheme([Exe, "--render", "menu", "out", "--theme", "dark"]));
        Assert.Null(RenderCommandLine.WindowsTheme([Exe, "--render", "menu", "out", "--windows-theme", "blue"]));
    }

    [Fact]
    public void S69_a_check_is_the_other_verb()
    {
        var invocation = RenderCommandLine.Parse([Exe, "--check", "displays", "out"]);
        Assert.Equal(RenderVerb.Check, invocation?.Verb);
        Assert.Equal("displays", invocation?.Name);
    }

    [Fact]
    public void S69_a_verb_without_a_name_parses_with_none()
    {
        var invocation = RenderCommandLine.Parse([Exe, "--render"]);
        Assert.NotNull(invocation);
        Assert.Equal(string.Empty, invocation.Name);
        Assert.Empty(invocation.Args);
    }

    [Theory]
    [InlineData]
    [InlineData("--widget-png", "clock", "out.png")]
    [InlineData("--autostart")]
    [InlineData("--Render", "widget")]
    [InlineData("notes.txt", "--render", "widget")]
    public void S69_only_a_verb_as_the_first_argument_is_a_render_command(params string[] args)
        => Assert.Null(RenderCommandLine.Parse([Exe, .. args]));

    [Fact]
    public void S69_the_verbs_are_the_render_flags_the_start_knows()
    {
        Assert.Equal(StartRequest.Render, StartArguments.Classify([Exe, "--render", "list"], RenderCommandLine.Flags).Request);
        Assert.Equal(StartRequest.Render, StartArguments.Classify([Exe, "--check", "gallery", "a.txt"], RenderCommandLine.Flags).Request);
        Assert.Equal(StartRequest.Unknown, StartArguments.Classify([Exe, "--widget-png", "clock", "a.png"], RenderCommandLine.Flags).Request);
    }

    [Fact]
    public void S69_an_option_is_the_value_after_it()
    {
        string[] args = ["clock", "out.png", "--state", "sample", "--transparent"];
        Assert.Equal("sample", RenderCommandLine.Option(args, "--state"));
        Assert.Null(RenderCommandLine.Option(args, "--transparent"));
        Assert.Null(RenderCommandLine.Option(args, "--theme"));
        Assert.True(RenderCommandLine.Has(args, "--transparent"));
        Assert.False(RenderCommandLine.Has(args, "--Transparent"));
    }

    [Theory]
    [InlineData("light", AppTheme.Light)]
    [InlineData("Dark", AppTheme.Dark)]
    public void S69_a_render_commands_theme_is_the_applications(string word, AppTheme theme)
        => Assert.Equal(theme, RenderCommandLine.Theme([Exe, "--render", "editbar", "out", "--theme", word]));

    [Theory]
    [InlineData("--render", "editbar", "out", "--theme", "blue")]
    [InlineData("--render", "editbar", "out")]
    [InlineData("--widget-png", "clock", "out.png", "--theme", "light")]
    public void S69_no_theme_unless_a_render_command_names_one(params string[] args)
        => Assert.Null(RenderCommandLine.Theme([Exe, .. args]));

    [Fact]
    public void S69_a_commands_line_names_its_verb_and_name()
    {
        Assert.Equal("Themia.exe --render widget <Kind> <out.png>", RenderCommandLine.Line(RenderVerb.Render, "widget", "<Kind> <out.png>"));
        Assert.Equal("Themia.exe --check displays", RenderCommandLine.Line(RenderVerb.Check, "displays", string.Empty));
    }

    [Fact]
    public void S69_a_checks_exit_code_is_its_verdict()
    {
        Assert.Equal(RenderCommandLine.Passed, RenderCommandLine.Verdict(0, crashed: false));
        Assert.Equal(RenderCommandLine.Failed, RenderCommandLine.Verdict(3, crashed: false));
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Verdict(0, crashed: true));
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Verdict(2, crashed: true));
        Assert.Equal(0, RenderCommandLine.Passed);
        Assert.Equal(64, RenderCommandLine.UsageError);
    }

    [Fact]
    public void S1917_a_state_or_style_a_kind_does_not_have_is_refused_with_those_it_has()
    {
        string[] has = ["sample", "busy"];
        Assert.Equal("cpu has no state 'stale' (has: sample, busy)", RenderCommandLine.Unlisted("cpu", "state", "stale", has, StringComparer.Ordinal));
        Assert.Equal("divider has no state 'sample' (has: none)", RenderCommandLine.Unlisted("divider", "state", "sample", [], StringComparer.Ordinal));
        Assert.Null(RenderCommandLine.Unlisted("cpu", "state", "busy", has, StringComparer.Ordinal));
        Assert.NotNull(RenderCommandLine.Unlisted("cpu", "state", "Busy", has, StringComparer.Ordinal));
        Assert.Null(RenderCommandLine.Unlisted("cpu", "style", "Busy", has, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void S1917_a_value_an_option_cannot_read_is_refused()
    {
        string? Asked(params string[] args) => RenderCommandLine.Refusal(args, "--background", v => v == "default", "default or #RRGGBB");
        Assert.Null(Asked("cpu", "a.png"));
        Assert.Null(Asked("cpu", "a.png", "--background", "default"));
        Assert.Equal("--background cannot be 'blue' (takes default or #RRGGBB)", Asked("cpu", "a.png", "--background", "blue"));
        Assert.Equal("--background has no value (takes default or #RRGGBB)", Asked("cpu", "a.png", "--background"));
    }

    [Fact]
    public void S69_a_run_whose_UI_thread_threw_something_nobody_caught_is_crashed_whatever_it_drew()
    {
        Assert.Equal(RenderCommandLine.Passed, RenderCommandLine.Outcome(RenderCommandLine.Passed, unhandled: 0));
        Assert.Equal(RenderCommandLine.Failed, RenderCommandLine.Outcome(RenderCommandLine.Failed, unhandled: 0));
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Outcome(RenderCommandLine.Passed, unhandled: 1));
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Outcome(RenderCommandLine.Failed, unhandled: 3));
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Outcome(RenderCommandLine.Crashed, unhandled: 1));

        // [S-14340] So is a batch with a failed job; one ended at a job's timeout keeps saying so.
        Assert.Equal(RenderCommandLine.Crashed, RenderCommandLine.Outcome(RenderCommandLine.BatchFailed, unhandled: 1));
        Assert.Equal(RenderCommandLine.BatchFailed, RenderCommandLine.Outcome(RenderCommandLine.BatchFailed, unhandled: 0));
        Assert.Equal(RenderCommandLine.BatchTimedOut, RenderCommandLine.Outcome(RenderCommandLine.BatchTimedOut, unhandled: 1));

        // A wrong command line ran nothing: it stays a wrong command line.
        Assert.Equal(RenderCommandLine.UsageError, RenderCommandLine.Outcome(RenderCommandLine.UsageError, unhandled: 1));
    }
}
