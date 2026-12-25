using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-1500] [S-3727] Everything Themia asks before it does it is Windows' own dialog (owner, 2026-12-25: "these kinds of
/// confirmations should be done via system modals"), through the one way to ask. These tests read the repository.
/// </summary>
public sealed class ConfirmDialogTests
{
    /// <summary>
    /// A hand-built confirmation is a flyout with a Cancel button.
    /// </summary>
    [Fact]
    public void S1500_no_widget_builds_its_own_confirmation()
    {
        var handBuilt = RepoFiles.ViewSources()
            .Where(path =>
            {
                var source = File.ReadAllText(path);
                return source.Contains("new Flyout", StringComparison.Ordinal)
                    && source.Contains("Str.Common_Cancel", StringComparison.Ordinal);
            })
            .Select(Path.GetFileName)
            .ToArray();

        Assert.Empty(handBuilt);
    }

    [Theory]
    [InlineData("FenceView.cs", "ConfirmDialog.AskAsync(")]
    [InlineData("PageView.Asks.cs", "ConfirmDialog.AskAsync(")]
    [InlineData("ScratchpadView.cs", "ConfirmDialog.AskAsync(")]
    [InlineData("FolderView.Commands.cs", "ConfirmDialog.AskAsync(")]
    [InlineData("ClipboardView.cs", "ConfirmDialog.AskAsync(")]
    [InlineData("NotesView.Picker.cs", "ConfirmDialog.AskAsync(")]
    public void S1500_the_destructive_widget_actions_ask_through_the_one_confirmation(string file, string call)
    {
        var source = File.ReadAllText(RepoFiles.Source(file));

        Assert.Contains(call, source, StringComparison.Ordinal);
    }

    /// <summary>
    /// The countdown's remove, the clipboard's clear and the notes' delete asked through a
    /// <c>ContentDialog</c>: centred on the monitor-sized surface, far from the widget, and drawn
    /// inside the region that is cut to the cards. Neither a widget view nor the desktop surface may
    /// open one.
    /// </summary>
    [Fact]
    public void S1500_no_widget_view_or_surface_opens_a_content_dialog()
    {
        var shell = RepoFiles.At("src", "Themia.App", "Shell");
        var surface = Directory.GetFiles(shell, "DesktopWindow*.cs")
            .Concat(Directory.GetFiles(shell, "WidgetCard*.cs"));

        var offenders = RepoFiles.ViewSources()
            .Concat(surface)
            .Where(path => File.ReadAllText(path).Contains("ContentDialog", StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToArray();

        Assert.Empty(offenders);
    }

    /// <summary>
    /// A <c>Flyout</c>'s default is to stay inside the window, where the region clips it to the card:
    /// every one a widget opens says otherwise (a rename box, a note, the confirmation).
    /// </summary>
    [Fact]
    public void S1500_every_widget_flyout_opens_as_its_own_popup()
    {
        var constrained = RepoFiles.ViewSources()
            .SelectMany(path => System.Text.RegularExpressions.Regex
                .Matches(File.ReadAllText(path), @"new (Flyout|MenuFlyout|CommandBarFlyout)\b[^;]*;")
                .Where(m => !m.Value.Contains("ShouldConstrainToRootBounds = false", StringComparison.Ordinal))
                .Select(m => $"{Path.GetFileName(path)}: {m.Value.Split('\n')[0].Trim()}"))
            .ToArray();

        Assert.Empty(constrained);
    }
}
