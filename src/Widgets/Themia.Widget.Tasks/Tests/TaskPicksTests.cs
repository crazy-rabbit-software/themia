using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tasks;
using Themia.Sdk.Bases.Head;
using Xunit;

namespace Themia.Widget.Tasks.Tests;

/// <summary>[S-24563] The title bar's picker of the task lists: what it offers, what is checked, and that a pick writes the page's own settings.</summary>
public sealed class TaskPicksTests
{
    private static readonly TaskPickAccount Work = new("w", "Work", [new("w1", "Tasks", true), new("w2", "Invoices", false)]);

    private static readonly TaskPickAccount Home = new("h", "Home", [new("h1", "Tasks", true), new("h2", "Garden", false)]);

    private static readonly LocalTaskList[] Pc = [new("p1", "Shopping", []), new("p2", "", [])];

    private int _shown;

    private IReadOnlyList<HeadChoice> Lines(TasksConfig config, TaskPickAccount[] accounts, LocalTaskList[]? local = null, bool writable = true)
        => TaskPicks.Lines(config, accounts, local ?? [], writable, () => _shown++, () => "made");

    private static string[] Checked(IEnumerable<HeadChoice> lines) => [.. lines.Where(l => l.Shown).Select(l => (l.Group is { } group ? group + "/" : "") + l.Text)];

    private static HeadChoice Of(IEnumerable<HeadChoice> lines, string text, string? group = null) => Assert.Single(lines, l => l.Text == text && (group is null || l.Group == group) && l.Run is not null);

    private static string All => Str.AccountsBlock_All.Text();

    private static string Today => TasksStr.Todo_TodayList.Text();

    private static string ThisPc => TasksStr.WidgetsC_Tasks_Settings_ThisPc.Text();

    private static string Untitled => TasksStr.WidgetsC_Tasks_UntitledList.Text();

    [Fact]
    public void S24563_the_lists_stand_under_whose_they_are_and_new_list_last()
    {
        var lines = Lines(new(), [Work, Home], Pc);

        Assert.Equal(
            [All, "", "Work", Today, "Tasks", "Invoices", "", "Home", Today, "Tasks", "Garden", "", ThisPc, "Shopping", Untitled, LocalTaskLists.NewListName],
            lines.Select(l => l.Text));
        Assert.Equal(["Work", "Home", ThisPc], lines.Where(l => l.Kind == HeadChoiceKind.Heading).Select(l => l.Text));
        Assert.Equal(HeadChoiceKind.Make, lines[^1].Kind);
    }

    [Fact]
    public void S24563_one_source_needs_no_name_over_it()
    {
        Assert.Equal([Today, "Tasks", "Invoices"], Lines(new(), [Work], writable: false).Select(l => l.Text));
        Assert.Equal(["Shopping", Untitled, "", LocalTaskLists.NewListName], Lines(new() { Source = TaskSource.Local }, [], Pc).Select(l => l.Text));
        Assert.Empty(Lines(new(), [], writable: false));
    }

    [Fact]
    public void S24563_what_is_shown_is_checked_however_many_the_page_switched_on()
    {
        // A new widget: every account, one signed in or two.
        Assert.Equal([All], Checked(Lines(new(), [Work, Home])));
        Assert.Equal(["Work/Tasks"], Checked(Lines(new(), [Work])));

        // The page's own choices: two lists of an account, another's default, this PC beside them.
        var several = new TasksConfig { Source = TaskSource.Both, LocalListIds = ["p2"] };
        several.SetLists("w", ["w1", "w2"]);
        Assert.Equal(["Work/Tasks", "Work/Invoices", "Home/Tasks", ThisPc + "/" + Untitled], Checked(Lines(several, [Work, Home], Pc)));

        // Today stands alone; every list of this PC is all of them.
        var today = new TasksConfig { AccountIds = ["h"] };
        today.SetLists("h", [TaskRules.TodayListId]);
        Assert.Equal(["Home/" + Today], Checked(Lines(today, [Work, Home])));
        Assert.Equal([ThisPc + "/Shopping", ThisPc + "/" + Untitled], Checked(Lines(new() { Source = TaskSource.Local }, [Work], Pc)));
    }

    [Fact]
    public void S24563_a_pick_shows_that_list_alone_by_the_pages_settings()
    {
        var config = new TasksConfig { Source = TaskSource.Both, TaskOrder = ["t1"] };
        config.SetLists("w", ["w1", "w2"]);
        Of(Lines(config, [Work, Home], Pc), "Garden").Run!();

        Assert.Equal((TaskSource.Account, "Garden", ("h", "h2")), (config.Source, config.ListName, config.OneList!.Value));
        Assert.Empty(config.TaskOrder);
        Assert.Equal(1, _shown);
        Assert.Equal(["Home/Garden"], Checked(Lines(config, [Work, Home], Pc)));

        // The account's Today, a list on this PC, a new one there, and everything again.
        Of(Lines(config, [Work, Home], Pc), Today, "Work").Run!();
        Assert.Equal((("w", TaskRules.TodayListId), ""), (config.OneList!.Value, config.ListName));
        Of(Lines(config, [Work, Home], Pc), "Shopping").Run!();
        Assert.Equal((TaskSource.Local, "p1"), (config.Source, Assert.Single(config.LocalListIds)));
        Of(Lines(config, [Work, Home], Pc), LocalTaskLists.NewListName).Run!();
        Assert.Equal((TaskSource.Local, "made"), (config.Source, Assert.Single(config.LocalListIds)));
        Of(Lines(config, [Work, Home], Pc), All).Run!();
        Assert.Equal([All], Checked(Lines(config, [Work, Home], Pc)));
        Assert.Equal(5, _shown);
        Assert.Empty(config.Repair());
    }

    [Fact]
    public void S24563_all_accounts_keeps_this_pcs_lists_beside_them_where_they_were()
    {
        var config = new TasksConfig { Source = TaskSource.Both, AccountIds = ["w"], LocalListIds = ["p1"] };
        TaskPicks.ShowEvery(config);
        Assert.Equal((TaskSource.Both, 0, "p1"), (config.Source, config.AccountIds.Count, config.LocalListIds[0]));
        Assert.Equal([All, ThisPc + "/Shopping"], Checked(Lines(config, [Work, Home], Pc)));
    }

    [Fact]
    public void S24563_a_list_or_an_account_that_is_gone_checks_nothing_and_changes_nothing()
    {
        var gone = new TasksConfig { AccountIds = ["left"] };
        gone.SetLists("left", ["x"]);
        Assert.Empty(Checked(Lines(gone, [Work, Home], Pc)));

        // Deleted at the provider: not the default in its place, which is not what the widget shows.
        var removed = new TasksConfig { AccountIds = ["w"] };
        removed.SetLists("w", ["w9"]);
        Assert.Empty(Checked(Lines(removed, [Work, Home], Pc)));

        var deleted = new TasksConfig { Source = TaskSource.Local, LocalListIds = ["deleted"] };
        Assert.Empty(Checked(Lines(deleted, [Work], Pc)));
        Assert.Equal("deleted", Assert.Single(deleted.LocalListIds));
    }

    [Fact]
    public void S24563_an_account_with_no_lists_to_show_says_why_in_their_place()
    {
        var lines = Lines(new(), [Work, new("h", "Home", null, "Sign in again")]);
        var note = Assert.Single(lines, l => l.Kind == HeadChoiceKind.Note);
        Assert.Equal(("Sign in again", "Home", null), (note.Text, note.Group, note.Run));
    }
}
