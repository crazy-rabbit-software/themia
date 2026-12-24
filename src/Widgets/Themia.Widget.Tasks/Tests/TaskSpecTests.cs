using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Shell;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Tasks.Tests;

/// <summary>[S-616] A task's menu and keys, as the kit builds every item menu and key map.</summary>
public sealed class TaskSpecTests
{
    private static readonly TaskItem Open = new("t1", "l1", "Water the plants", Completed: false);

    [Fact]
    public void S616_a_tasks_menu_is_the_kits_one_order()
    {
        var lines = KitMenu.Lines(TaskSpec.Actions(Open, renamable: true));

        Assert.Equal([KitActionKind.Toggle, (KitActionKind?)null, KitActionKind.Rename, null, KitActionKind.Delete], lines.Select(l => l.Action?.Kind));
        Assert.Equal([QuickCommand.Rename, QuickCommand.Delete], lines.Where(l => l.Quick is not null).Select(l => l.Quick!.Value));
        Assert.Equal(KeyChord.Plain(ChordKey.F2), lines[2].Shortcut);
        Assert.Null(lines[0].Action!.Checked); // "Mark as done" says what it does: a plain line
    }

    [Fact]
    public void S616_done_offers_undo_and_an_unconfirmed_task_cannot_be_renamed_yet()
    {
        var done = TaskSpec.Actions(Open with { Completed = true }, renamable: false);

        Assert.Equal(KitIcon.Undo, done[0].Icon);
        Assert.False(done[1].Runnable);
        Assert.Null(KitMenu.Primary(done));
    }

    [Fact]
    public void S616_double_click_and_enter_rename_space_ticks_alt_shift_moves()
    {
        Assert.Equal(TaskSpec.RenameId, KitMenu.Primary(TaskSpec.Actions(Open, renamable: true))?.Id);
        Assert.Equal(KitKeyCommand.Open, KitKeys.Decide(WidgetKey.Enter, 0, 3).Command);
        Assert.Equal(KitKeyCommand.Toggle, KitKeys.Decide(WidgetKey.Space, 0, 3).Command);
        Assert.Equal(KitKeyCommand.MoveDown, KitKeys.Decide(WidgetKey.MoveDown, 0, 3).Command);
        Assert.Equal(new KitKeyResult(KitKeyCommand.Focus, 0), KitKeys.Decide(WidgetKey.Up, -1, 3)); // Up with nothing focused: the first
    }

    [Fact]
    public void S18856_a_merged_row_says_its_lists_name_small()
    {
        KitItem Row(bool merged) => TaskSpec.Item(Open, new DateOnly(2026, 12, 23), showDueDate: true, "Work", merged, doneHeading: string.Empty);

        Assert.Equal(("Work", true), (Row(true).Subtitle, Row(true).SmallSubtitle));
        Assert.False(Row(false).SmallSubtitle);

        // The kit's item rules hand it on to the row as it is.
        Assert.True(Assert.Single(KitItems.Clean([Row(true)])).SmallSubtitle);
    }

    private static readonly DateOnly Today = new(2026, 12, 23);

    private static string Raw(int days) => Today.AddDays(days).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private static Due In(int days) => TaskDue.Resolve(Raw(days), Today, TimeZoneInfo.Utc)!.Value;

    [Theory]
    [InlineData(-1, "1 day late", "Tue, Dec 22")]
    [InlineData(-3, "3 days late", "Sun, Dec 20")]
    [InlineData(0, "Today", "")]
    [InlineData(1, "Tomorrow", "")]
    [InlineData(3, "Sat", "Dec 26")]
    [InlineData(9, "Jan 1", "")]
    public void S22081_a_due_day_is_one_word_and_its_date_where_the_word_leaves_it_open(int days, string word, string date)
    {
        var due = TaskSpec.Due(Locale.En, In(days), completed: false);
        Assert.Equal((word, date, days <= 0), (due.Short, due.Long, due.Urgent));
    }

    [Fact]
    public void S22081_the_dates_are_the_languages_and_a_finished_task_says_its_date()
    {
        Assert.Equal(TaskDue.LongText(Locale.De, In(-1)), TaskSpec.Due(Locale.De, In(-1), completed: false).Long);
        Assert.Equal(LocaleFormat.WeekdayName(Locale.De, DayOfWeek.Saturday, NameWidth.Short), TaskSpec.Due(Locale.De, In(3), completed: false).Short);
        var done = TaskSpec.Due(Locale.De, In(-1), completed: true);
        Assert.Equal((TaskDue.ShortDate(Locale.De, Today.AddDays(-1)), string.Empty), (done.Short, done.Long));
    }

    private static KitItem Row(int? days, string? list = "Work", bool shows = true)
        => TaskSpec.Item(Open with { DueRaw = days is { } d ? Raw(d) : null }, Today, shows, list, merged: true, doneHeading: string.Empty);

    [Fact]
    public void S22080_compact_has_the_list_behind_the_title_dense_the_list_and_the_date_under_it()
    {
        var compact = TaskSpec.Lines(Row(-1), ItemDensity.Compact);
        Assert.Equal(("Work", null, ItemLeadKind.Mark, true), (compact.Also?.Text, compact.Second, compact.Lead, compact.KeepsLead));
        var dense = TaskSpec.Lines(Row(3), ItemDensity.Dense);
        Assert.Equal((null, "Work", "Dec 26"), (dense.Also, dense.Second!.Left[0].Text, dense.Second.Right!.Text));

        // Nothing to say is an empty place.
        Assert.True(TaskSpec.Lines(Row(null, list: null), ItemDensity.Dense).Second!.IsEmpty);
        Assert.Null(TaskSpec.Lines(Row(0), ItemDensity.Dense).Second!.Right);
        Assert.Null(Row(-1, shows: false).Due);
    }

    [Fact]
    public void S22082_the_phrase_counts_the_late_and_todays_open_tasks_and_colours_the_late_alone()
    {
        TaskItem At(int days, bool done = false) => Open with { DueRaw = Raw(days), Completed = done };
        string Of(params TaskItem[] tasks) => TaskSpec.Phrase(Locale.En, tasks, Today, TimeZoneInfo.Utc, dueDates: true).Text;

        Assert.Equal("1 late · 1 today", Of(At(-1), At(0), At(4), At(-2, done: true), Open));
        Assert.Equal("2 today", Of(At(0), At(0)));
        Assert.Equal("2 late", Of(At(-5), At(-1)));
        Assert.Equal("2 open", Of(At(4), Open));
        Assert.Equal("0 open", Of(At(0, done: true)));
        Assert.Equal("1 open", TaskSpec.Phrase(Locale.En, [At(-1)], Today, TimeZoneInfo.Utc, dueDates: false).Text);
        Assert.Equal([ColourRole.Critical, ColourRole.TextSecondary, ColourRole.TextSecondary], TaskSpec.Phrase(Locale.En, [At(-1), At(0)], Today, TimeZoneInfo.Utc, dueDates: true).Runs.Select(r => r.Role));
    }

    [Fact]
    public void S22085_the_small_forms_say_the_late_ones_else_todays_else_the_open_ones()
    {
        Themia.Sdk.Lists.ListFace Of(ItemDensity density, params int?[] days)
        {
            var tasks = days.Select((d, i) => Open with { Id = $"t{i}", Title = $"Task {i}", DueRaw = d is { } day ? Raw(day) : null }).ToList();
            return TaskSpec.Face(Locale.En, tasks, [.. tasks.Select(t => TaskSpec.Item(t, Today, true, "Work", merged: true, doneHeading: string.Empty))], Today, TimeZoneInfo.Utc, dueDates: true, density, adds: true);
        }

        Assert.Equal(("1 late", "1", "late", ColourRole.Critical), Of(ItemDensity.Compact, -1, 0).Answer is { } a ? (a.Said, a.Figure, a.Word, a.Role) : default);
        Assert.Equal("1 today", Of(ItemDensity.Compact, 0, 4).Answer!.Said);
        Assert.Equal("2 open", Of(ItemDensity.Compact, 4, null).Answer!.Said);
        var none = Of(ItemDensity.Compact);
        Assert.Equal(("0 open", null), (none.Answer!.Said, none.First));

        // The task named is one the count is of, whatever the list's order; the others keep theirs.
        var late = Of(ItemDensity.Compact, 4, null, -1, -3);
        Assert.Equal(("2 late", "Task 2", "1 day late"), (late.Answer!.Said, late.First!.Name, late.First.End!.Text));
        Assert.Equal(["Task 0", "Task 1", "Task 3"], Of(ItemDensity.Compact, 4, null, -1, 0).Others);
        Assert.Equal("Task 1", Of(ItemDensity.Compact, 4, 0, null).First!.Name);
        Assert.Equal("Task 0", Of(ItemDensity.Compact, 4, null).First!.Name);

        var compact = Of(ItemDensity.Compact, -1, 0);
        Assert.Equal(("Task 0", "1 day late", null, 30d), (compact.First!.Name, compact.First.End!.Text, compact.First.Second, compact.Row));
        Assert.Equal(["Task 1"], compact.Others);
        Assert.Equal("Work", Of(ItemDensity.Dense, -1).First!.Second!.Text);
    }

    [Fact]
    public void S22086_the_done_heading_keeps_its_count_in_every_width_and_shortens_its_word()
    {
        string In(double room, int count = 2) => TaskSpec.DoneHeading(Locale.En, count, room, static text => text.Length);

        Assert.Equal(["Completed \u00b7 2", "Done \u00b7 2", "Do\u2026 \u00b7 2", "D\u2026 \u00b7 2", "2"], [In(13), In(12), In(7), In(6), In(3)]);
        Assert.Equal("Done \u00b7 14", In(13, 14));

        // Every language's two headings end in the count, so its word can be cut before it.
        foreach (var locale in LanguageResolver.All)
        {
            var said = LocaleFormat.Integer(locale, 12);
            foreach (var room in new[] { 100d, 12, 8, 6 })
            {
                Assert.EndsWith(said, TaskSpec.DoneHeading(locale, 12, room, static text => text.Length), StringComparison.Ordinal);
            }
        }
    }

    [Fact]
    public void S22087_rolled_up_the_bar_says_the_open_cards_phrase_and_shortens_to_its_figure()
    {
        TaskItem At(int days) => Open with { DueRaw = Raw(days) };
        IReadOnlyList<IReadOnlyList<Themia.Sdk.Readings.MeterRun>> Of(params TaskItem[] tasks) => TaskSpec.Rolled(Locale.En, TaskSpec.Phrase(Locale.En, tasks, Today, TimeZoneInfo.Utc, dueDates: true), TaskSpec.RolledNumber(Locale.En, tasks, Today, TimeZoneInfo.Utc, dueDates: true).Number);
        static string[] Said(IReadOnlyList<IReadOnlyList<Themia.Sdk.Readings.MeterRun>> words) => [.. words.Select(w => string.Concat(w.Select(r => r.Text)))];

        Assert.Equal(["1 late \u00b7 1 today", "1 late", "2"], Said(Of(At(-1), At(0), At(4))));
        Assert.Equal((ColourRole.TextSecondary, ColourRole.Critical), (Of(At(-1), At(0))[^1][0].Role, Of(At(-1), At(-2))[^1][0].Role));
        Assert.Equal([ColourRole.Critical, ColourRole.TextSecondary, ColourRole.TextSecondary], Of(At(-1), At(0))[0].Select(r => r.Role));
        Assert.Equal(["2 today", "2"], Said(Of(At(0), At(0))));
        Assert.Equal(["2 open", "2"], Said(Of(At(4), Open)));

        // With no room for a word: the due ones as one number, else the open ones.
        (int, string) Number(bool dueDates, params TaskItem[] tasks) => TaskSpec.RolledNumber(Locale.En, tasks, Today, TimeZoneInfo.Utc, dueDates) is var (n, words) ? (n, words(n)) : default;
        Assert.Equal((2, "2 due today or late"), Number(true, At(-1), At(0), Open));
        Assert.Equal((2, "2 open"), Number(true, At(4), Open));
        Assert.Equal((2, "2 open"), Number(false, At(-1), Open));
    }

    [Fact]
    public void S22083_a_stored_regular_draws_dense_and_stays_stored_and_this_pcs_list_is_compact()
    {
        var config = new TasksConfig { Density = ItemDensity.Regular };
        Assert.Empty(config.Repair());
        Assert.Equal((ItemDensity.Regular, ItemDensity.Dense, (ItemDensity?)ItemDensity.Dense), (config.Density, config.Drawn(), config.RowsShown.Density));
        config.Source = TaskSource.Local;
        Assert.Equal((ItemDensity?)ItemDensity.Compact, config.RowsShown.Density);
    }

    [Fact]
    public void S7517_a_read_only_task_offers_only_a_disabled_tick_that_says_why()
    {
        var actions = TaskSpec.Actions(Open, renamable: true, readOnly: true);

        var only = Assert.Single(actions);
        Assert.Equal(KitActionKind.Toggle, only.Kind);
        Assert.False(only.Runnable); // the check does nothing and Space ticks nothing
        Assert.Equal(TasksStr.WidgetsC_Tasks_ReadOnly.Text(), only.Label); // the menu line and the check's tooltip
        Assert.Null(KitMenu.Primary(actions)); // no rename on double-click or Enter
    }
}
