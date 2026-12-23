using Themia.Core.Shell;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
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
        KitItem Row(bool merged) => TaskSpec.Item(Open, new DateOnly(2026, 12, 23), showDueDate: true, "Work", merged, doneCount: 0);

        Assert.Equal(("Work", true), (Row(true).Subtitle, Row(true).SmallSubtitle));
        Assert.False(Row(false).SmallSubtitle);

        // The kit's item rules hand it on to the row as it is.
        Assert.True(Assert.Single(KitItems.Clean([Row(true)])).SmallSubtitle);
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
