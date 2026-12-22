using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-20485]..[S-20487] What a pane of an app layout opens, as the editor's settings lines.</summary>
public sealed class AppLayoutPaneTests
{
    private readonly List<LayoutAssignment?> _assigned = [];
    private readonly List<LayoutSource> _chosen = [];
    private readonly List<bool> _browsed = [];

    private AppLayoutPaneEdits Edits() => new(
        _chosen.Add,
        _assigned.Add,
        _ => Task.FromResult<IReadOnlyList<InstalledApp>>([new("Notepad", string.Empty, @"C:\Start\Notepad.lnk"), new("Paint", string.Empty, @"C:\Start\Paint.lnk")]),
        (folder, chosen) =>
        {
            _browsed.Add(folder);
            chosen(@"C:\Windows");
        });

    private static LayoutNode Pane(LayoutAssignment? assignment = null) => new() { Id = "p", Kind = LayoutNodeKind.Pane, Assignment = assignment };

    [Fact]
    public void S20485_an_empty_pane_has_its_kind_and_its_thing_only()
    {
        var lines = AppLayoutPane.Lines(Pane(), LayoutSource.App, Edits());

        Assert.Equal(2, lines.Count);
        var kind = Assert.IsType<SettingsChoice>(lines[0]);
        Assert.Equal(Str.Shortcut_KindApp.Text(), kind.Value);
        Assert.Null(Assert.IsType<SettingsSearch>(lines[1]).Value);

        kind.Options[0].Pick();
        Assert.Empty(_chosen);
        kind.Options[3].Pick();
        Assert.Equal([LayoutSource.Folder], _chosen);
    }

    [Fact]
    public async Task S20485_an_app_is_found_by_its_name_and_picking_it_keeps_the_reuse_choice()
    {
        var notepad = new LayoutAssignment { Source = LayoutSource.App, Target = @"C:\Start\Notepad.lnk", Label = "Notepad", ReuseIfRunning = false };
        var search = Assert.IsType<SettingsSearch>(AppLayoutPane.Lines(Pane(notepad), LayoutSource.App, Edits())[1]);
        Assert.Equal("Notepad", search.Value);

        var all = await search.Find(string.Empty, CancellationToken.None);
        Assert.Equal([true, false], all.Lines.Cast<SettingsRadio>().Select(r => r.Holds));

        var paint = Assert.IsType<SettingsRadio>(Assert.Single((await search.Find(" pai ", CancellationToken.None)).Lines));
        paint.Pick();
        var next = Assert.Single(_assigned)!;
        Assert.Equal((LayoutSource.App, @"C:\Start\Paint.lnk", "Paint", false), (next.Source, next.Target, next.Label, next.ReuseIfRunning));
    }

    [Theory]
    [InlineData(LayoutSource.App, true)]
    [InlineData(LayoutSource.File, true)]
    [InlineData(LayoutSource.Url, false)]
    [InlineData(LayoutSource.Folder, false)]
    public void S20485_only_an_app_or_a_file_may_move_its_open_window_and_every_pane_that_opens_something_can_be_cleared(LayoutSource source, bool reuse)
    {
        var assignment = new LayoutAssignment { Source = source, Target = source == LayoutSource.Url ? "https://github.com" : @"C:\Windows" };
        var lines = AppLayoutPane.Lines(Pane(assignment), source, Edits());

        Assert.Equal(reuse, lines.OfType<SettingsToggle>().Any());
        if (lines.OfType<SettingsToggle>().FirstOrDefault() is { } toggle)
        {
            toggle.Set(false);
            Assert.False(Assert.Single(_assigned)!.ReuseIfRunning);
            Assert.True(assignment.ReuseIfRunning); // the state's own is written by the editor alone
            _assigned.Clear();
        }

        Assert.IsType<SettingsCommand>(lines[^1]).Run();
        Assert.Null(Assert.Single(_assigned));
    }

    [Fact]
    public void S20485_a_path_is_typed_or_browsed_for_and_an_address_only_typed()
    {
        var folder = Assert.IsType<SettingsAsk>(AppLayoutPane.Lines(Pane(), LayoutSource.Folder, Edits())[1]);
        folder.Browse!(folder.Done);
        folder.Done(string.Empty);
        Assert.Equal([true], _browsed);
        Assert.Equal((LayoutSource.Folder, @"C:\Windows"), (_assigned[0]!.Source, _assigned[0]!.Target));
        Assert.Null(_assigned[1]); // an emptied box clears the pane

        Assert.Null(Assert.IsType<SettingsAsk>(AppLayoutPane.Lines(Pane(), LayoutSource.Url, Edits())[1]).Browse);
    }

    [Fact]
    public void S20485_a_pane_s_lines_are_keyed_by_the_pane_and_the_kind()
    {
        var other = new LayoutNode { Id = "q", Kind = LayoutNodeKind.Pane };
        var keys = new[] { Pane(), other }
            .SelectMany(p => new[] { LayoutSource.Url, LayoutSource.File, LayoutSource.Folder }.Select(s => AppLayoutPane.Lines(p, s, Edits())[1].Key));
        Assert.Equal(6, keys.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void S20486_the_pane_chosen_stands_while_the_layout_has_it_else_the_first()
    {
        var (root, _) = LayoutTree.Split(Pane(), "p", SplitDirection.Vertical);
        var second = root.B!.Id;

        Assert.Equal("p", AppLayoutPane.Chosen(root, null).Id);
        Assert.Equal(second, AppLayoutPane.Chosen(root, second).Id);
        Assert.Equal("p", AppLayoutPane.Chosen(LayoutTree.Remove(root, second).Root, second).Id);
    }

    [Fact]
    public void S20487_a_target_of_another_kind_is_refused_with_why()
    {
        Assert.Null(AppLayoutPane.Refusal(LayoutSource.Url, "https://github.com"));
        Assert.Null(AppLayoutPane.Refusal(LayoutSource.Folder, @"C:\Windows"));
        Assert.Null(AppLayoutPane.Refusal(LayoutSource.File, " "));
        Assert.Equal(Str.WidgetsC_Shortcuts_LayoutEditor_NeedWeb.Text(), AppLayoutPane.Refusal(LayoutSource.Url, @"C:\Windows"));
        Assert.Equal(Str.WidgetsC_Shortcuts_LayoutEditor_NeedPath.Text(), AppLayoutPane.Refusal(LayoutSource.Folder, "https://github.com"));
        Assert.False(string.IsNullOrEmpty(AppLayoutPane.Refusal(LayoutSource.File, "javascript:alert(1)")));
    }
}
