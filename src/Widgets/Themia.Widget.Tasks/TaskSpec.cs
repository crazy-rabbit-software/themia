using System.Globalization;
using Themia.Core.Localization;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk.Bases.Head;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Sdk.Lists;
using Themia.Sdk.Readings;

namespace Themia.Widget.Tasks;

/// <summary>
/// [S-616] Tasks on the kit: a task's actions as the kit's one menu builder and key map read them
/// ([S-7011], [S-7020]). Pure, so the menu's lines are tested here and not in a view.
/// </summary>
public static class TaskSpec
{
    /// <summary>The action ids the view's handler carries out.</summary>
    public const string ToggleId = "toggle";

    public const string RenameId = "rename";
    public const string DeleteId = "delete";

    /// <summary>The done group's key: the finished tasks, under their heading ([S-784]).</summary>
    public const string DoneGroup = "done";

    /// <summary>[S-616] The kit's check look ([S-7037]), its add row's words ([S-3850]).</summary>
    public static KitSpec Spec { get; } = new(KitRowLook.Check, KitShow.All, () => Str.WidgetsC_Tasks_UntitledTask.Text(), () => string.Empty, KitTime.None)
    {
        AddLabel = () => TasksStr.WidgetsC_Tasks_AddTask.Text(),
        Flow = Sdk.Items.ItemFlow.Across,
    };

    /// <summary>
    /// [S-616] [S-22080] A task as a row: its check (the ring in the critical tone while it is late and due dates show), its
    /// title, strong while important, the list it is from ([S-789]), its due day in its words with the date they leave open
    /// ([S-22081]), the critical tone while late, the done group under its heading, and its tooltip.
    /// </summary>
    /// <param name="listName">The list it is from, for Today's rows; null otherwise.</param>
    /// <param name="merged">[S-18856] The row is one of a list over every account: its list's name is small.</param>
    /// <param name="doneHeading">The heading over the finished tasks (<see cref="DoneHeading"/>).</param>
    public static KitItem Item(TaskItem task, DateOnly today, bool showDueDate, string? listName, bool merged, string doneHeading)
    {
        ArgumentNullException.ThrowIfNull(task);

        var due = TaskDue.Resolve(task.DueRaw, today, TimeZoneInfo.Local);
        var late = due is { IsPast: true } && !task.Completed;

        var words = showDueDate && due is { } resolved ? Due(Strings.Current, resolved, task.Completed) : null;

        return new KitItem(
            task.Id,
            task.DisplayTitle,
            listName,
            Lead: KitLead.Check(task.Completed, late && showDueDate ? KitTone.Critical : KitTone.Neutral),
            Tone: late ? KitTone.Critical : KitTone.Neutral,
            Emphasis: task.Important,
            Group: task.Completed ? new KitGroup(DoneGroup, doneHeading) : null,
            Tooltip: Tooltip(task, due),
            Due: words,
            SmallSubtitle: merged);
    }

    /// <summary>
    /// [S-22086] The heading over the finished tasks in <paramref name="room"/>: "Completed · 2", else the shorter "Done · 2", else that word cut.
    /// The count is a figure: it stands whole in every width.
    /// </summary>
    /// <param name="wide">A text's width as the heading draws it.</param>
    public static string DoneHeading(Locale locale, int count, double room, Func<string, double> wide)
    {
        ArgumentNullException.ThrowIfNull(wide);
        var said = LocaleFormat.Integer(locale, count);
        var full = TasksStr.WidgetsC_Tasks_CompletedHeading.Format(locale, ("count", said));
        if (wide(full) <= room)
        {
            return full;
        }

        var brief = TasksStr.Tasks_Heading_Done.Format(locale, ("count", said));
        if (wide(brief) <= room)
        {
            return brief;
        }

        // By whole letters as the reader sees them: a mark is never parted from its letter.
        var at = brief.LastIndexOf(ReadingTexts.Separator, StringComparison.Ordinal);
        var letters = new StringInfo(brief[..Math.Max(0, at)]);
        for (var kept = letters.LengthInTextElements - 1; kept > 0; kept--)
        {
            var cut = letters.SubstringByTextElements(0, kept).TrimEnd() + "\u2026" + brief[at..];
            if (wide(cut) <= room)
            {
                return cut;
            }
        }

        return said;
    }

    /// <summary>
    /// [S-22081] When a task is due, and the date those words leave open: "1 day late" (with "Tue, Dec 22"), "Today",
    /// "Tomorrow", a weekday (with "Dec 26"), from a week on the date alone. A finished task that was due says its date.
    /// </summary>
    public static KitDue Due(Locale locale, Due due, bool completed)
    {
        var date = TaskDue.ShortDate(locale, due.Day);
        if (due.IsPast)
        {
            return completed ? new KitDue(date, string.Empty, false) : new KitDue(Late(locale, -due.Days), TaskDue.LongText(locale, due), true);
        }

        return new KitDue(TaskDue.Text(locale, due), due.Label == DueLabel.Weekday ? date : string.Empty, TaskDue.IsUrgent(due));
    }

    /// <summary>[S-22081] "1 day late": the one word for a task past its day.</summary>
    public static string Late(Locale locale, int days) => TasksStr.Tasks_Due_Late.Plural(locale, days);

    /// <summary>
    /// [S-22080] What a task says on its lines. Compact: its list's name behind the title, whole or not at all. Dense: that name
    /// under the title, the date under the due word. The ring leads and stays, so a task can always be ticked.
    /// </summary>
    public static ItemLines Lines(KitItem item, ItemDensity density)
    {
        ArgumentNullException.ThrowIfNull(item);
        var list = ItemFact.Of(item.Subtitle, ColourRole.TextTertiary);
        var lines = new ItemLines { Lead = ItemLeadKind.Mark, KeepsLead = true };
        return density == ItemDensity.Compact
            ? lines with { Also = list }
            : lines with { Second = new ItemLine(list, ItemFact.Of(item.Due?.Long, ColourRole.TextTertiary)) };
    }

    /// <summary>
    /// [S-22082] The title bar's phrase, "1 late · 1 today": the open tasks past their day, in the critical colour, and those due
    /// today, a count of none left out; with neither, or where due dates are not shown, how many are open.
    /// </summary>
    public static ItemFact Phrase(Locale locale, IReadOnlyList<TaskItem> tasks, DateOnly today, TimeZoneInfo viewer, bool dueDates)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var (late, now) = Dues(tasks, today, viewer, dueDates);
        return HeadPhrase.Of(
                late == 0 ? null : ItemFact.Of(TasksStr.Tasks_Phrase_Late.Format(locale, ("count", LocaleFormat.Integer(locale, late))), ColourRole.Critical),
                now == 0 ? null : ItemFact.Of(TasksStr.Tasks_Phrase_Today.Format(locale, ("count", LocaleFormat.Integer(locale, now)))))
            ?? new ItemFact(TasksStr.Tasks_Phrase_Open.Format(locale, ("count", LocaleFormat.Integer(locale, tasks.Count(t => !t.Completed)))));
    }

    /// <summary>
    /// [S-22087] What the title bar says rolled up: the open card's phrase in its own words and colours, and what it says in a narrower bar
    /// (root [S-22485]), longest first: "1 late · 1 today", "1 late", "2". A number without its word is every task due, as
    /// <see cref="RolledNumber"/> has it; it is critical only where all of them are late.
    /// </summary>
    /// <param name="number">The one number of a bar with no room for a word (<see cref="RolledNumber"/>).</param>
    public static IReadOnlyList<IReadOnlyList<MeterRun>> Rolled(Locale locale, ItemFact phrase, int number)
    {
        ArgumentNullException.ThrowIfNull(phrase);
        var words = HeadPhrase.Wordings(phrase, HeadPhrase.NoFigure).Words;
        var role = words.Count == 1 ? phrase.Runs[0].Role : ColourRole.TextSecondary;
        return [.. words.Append(new ItemFact(LocaleFormat.Integer(locale, number), role)).Select(w => (IReadOnlyList<MeterRun>)[.. w.Runs.Select(r => new MeterRun(r.Text, MeterStep.Caption, r.Role))])];
    }

    /// <summary>
    /// [S-22087] The one number of a rolled-up bar with no room for a word: the tasks due today or late where there is one, else the open ones;
    /// <c>Words</c> its tip.
    /// </summary>
    public static (int Number, Func<int, string> Words) RolledNumber(Locale locale, IReadOnlyList<TaskItem> tasks, DateOnly today, TimeZoneInfo viewer, bool dueDates)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        var due = dueDates ? TaskRules.DueCount(tasks, today, viewer) : 0;
        return due > 0
            ? (due, n => TasksStr.Tasks_Head_Due.Format(locale, ("count", LocaleFormat.Integer(locale, n))))
            : (tasks.Count(t => !t.Completed), n => TasksStr.Tasks_Phrase_Open.Format(locale, ("count", LocaleFormat.Integer(locale, n))));
    }

    /// <summary>How many open tasks are past their day and how many are due today; none where due dates are not shown.</summary>
    private static (int Late, int Today) Dues(IEnumerable<TaskItem> tasks, DateOnly today, TimeZoneInfo viewer, bool shown)
    {
        var dues = shown ? tasks.Where(t => !t.Completed).Select(t => TaskDue.Resolve(t.DueRaw, today, viewer)).OfType<Due>().ToList() : [];
        return (dues.Count(d => d.IsPast), dues.Count(d => d.Days == 0));
    }

    /// <summary>
    /// [S-22085] What the list's small forms say (root [S-22110]): "1 late", else "2 today", else "4 open"; the first task of those it
    /// counts, whatever the list's order, with when it is due, its list in Dense; the other open ones after it.
    /// </summary>
    /// <param name="tasks">The whole list, whatever a search finds.</param>
    /// <param name="items">Its rows, in their order.</param>
    public static ListFace Face(Locale locale, IReadOnlyList<TaskItem> tasks, IReadOnlyList<KitItem> items, DateOnly today, TimeZoneInfo viewer, bool dueDates, ItemDensity density, bool adds)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(items);
        var (late, now) = Dues(tasks, today, viewer, dueDates);
        var open = items.Where(i => !i.Lead.IsDone).ToList();

        // The task named is one the count is of: "1 late" never stands over a task due tomorrow.
        var first = open.Find(i => late > 0 ? i.Tone == KitTone.Critical : now == 0 || i.Due is { Urgent: true }) ?? open.FirstOrDefault();
        return new ListFace
        {
            Answer = late > 0 ? Said(late, n => TasksStr.Tasks_Phrase_Late.Format(locale, ("count", n)), ColourRole.Critical)
                : now > 0 ? Said(now, n => TasksStr.Tasks_Phrase_Today.Format(locale, ("count", n)))
                : Said(tasks.Count(t => !t.Completed), n => TasksStr.Tasks_Phrase_Open.Format(locale, ("count", n))),
            First = first is null ? null : new ListFaceItem(first.Title)
            {
                End = ItemFact.Of(first.Due?.Short, first.Tone == KitTone.Critical ? ColourRole.Critical : ColourRole.TextSecondary),
                EndFrom = density == ItemDensity.Compact ? ItemRows.Narrow : ItemRows.Slim,
                Second = density == ItemDensity.Compact ? null : ItemFact.Of(first.Subtitle, ColourRole.TextTertiary),
            },
            Others = [.. open.Where(i => !ReferenceEquals(i, first)).Select(i => i.Title)],
            Row = density == ItemDensity.Compact ? 30 : 40,
            Foot = adds ? 30 : 0,
        };

        ListAnswer Said(int count, Func<string, string> wording, ColourRole role = ColourRole.TextPrimary) => ListAnswer.Of(LocaleFormat.Integer(locale, count), wording, role);
    }

    private static string Tooltip(TaskItem task, Due? due)
    {
        var lines = new List<string> { task.DisplayTitle, (task.Completed ? TasksStr.WidgetsC_Tasks_StateCompleted : TasksStr.WidgetsC_Tasks_StateOpen).Text() };

        if (due is { } resolved)
        {
            lines.Add((resolved.IsPast && !task.Completed ? TasksStr.WidgetsC_Tasks_DueOnOverdue : TasksStr.WidgetsC_Tasks_DueOn).Format(("date", TaskDue.LongText(resolved))));
        }

        if (task.Important)
        {
            lines.Add(TasksStr.WidgetsC_Tasks_HighPriority.Text());
        }

        lines.Add(TasksStr.WidgetsC_Tasks_RowHint.Text());
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// [S-597] [S-600] A task's actions: tick it off (or open it again), rename it — a task opens for
    /// editing, so this is its double-click and Enter ([S-7011]) — and delete it. A task the provider
    /// has not confirmed yet cannot be renamed until it has.
    /// </summary>
    /// <param name="renamable">The task can be renamed now.</param>
    /// <param name="readOnly">
    /// [S-621] The list is read-only (a CalDAV account): the one line is the tick, disabled and saying
    /// why, which is also what its check's tooltip says; no rename, no delete.
    /// </param>
    public static IReadOnlyList<KitAction> Actions(TaskItem task, bool renamable, bool readOnly = false)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (readOnly)
        {
            return [new(KitActionKind.Toggle, TasksStr.WidgetsC_Tasks_ReadOnly.Text(), KitIcon.Check, Disabled: true, Id: ToggleId)];
        }

        return
        [
            new(KitActionKind.Toggle, task.Completed ? TasksStr.WidgetsC_Tasks_MarkNotDone.Text() : Str.WidgetsC_Tasks_MarkDone.Text(), task.Completed ? KitIcon.Undo : KitIcon.Check, Id: ToggleId),
            new(KitActionKind.Rename, Str.Common_Rename.Text(), Disabled: !renamable, Id: RenameId),
            new(KitActionKind.Delete, Str.Common_Delete.Text(), Id: DeleteId),
        ];
    }
}
