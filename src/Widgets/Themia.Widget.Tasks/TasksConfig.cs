using System.Text.Json.Serialization;
using Themia.App.Shell;
using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Sync;
using Themia.Core.Tasks;
using Themia.Core.Widgets;
using Themia.Sdk;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.Tasks;
using Themia.Sdk.Parts;

namespace Themia.Core.Model;

/// <summary>[S-6074] The Tasks rows that only an account's tasks use: a list on this PC has no due dates or importance.</summary>
public enum TasksSetting
{
    /// <summary>Filter by due date.</summary>
    DueFilter,

    /// <summary>Important only.</summary>
    ImportantOnly,
}

/// <summary>
/// [S-590] A task list: from a Microsoft or Google account through Themia's own sign-in, or a list
/// kept on this PC.
/// <para>
/// No account and no list named is not "nothing chosen": it means every account that holds tasks and each one's
/// default list, merged ([S-18855], WR-107), so a widget dropped on the desktop of someone already signed in shows
/// their tasks without a trip to settings. A named account that has since been signed out is <i>not</i>
/// quietly swapped for another: a widget that names no other says so instead.
/// </para>
/// </summary>
public sealed class TasksConfig : WidgetConfig, IShownSettings<TasksSetting>, ISetupRule, IInterests, IKitRows, IListLayout, IListDensity, IHasParts<TasksPart>, IHeaded, IShowsFormats
{
    /// <summary>[S-24370] Which tasks are due this week, while an account's list keeps those.</summary>
    WidgetFormats IShowsFormats.Formats => Source != TaskSource.Local && DueFilter == TaskDueFilter.ThisWeek ? WidgetFormats.WeekStart : WidgetFormats.None;

    /// <summary>[S-20044] The tasks a new card stands; its size alone decides how many are seen (root [S-19929]).</summary>
    public const int NaturalItems = 7;

    int IKitRows.Rows => NaturalItems;

    /// <summary>
    /// [S-602] [S-17330] The tasks' density: Compact (one line: the check, the title, the list's name after it, the due at its
    /// end) by default, or Dense (the list's name and the date on a second line). A stored Regular draws Dense ([S-22083]).
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    /// <summary>[S-22083] A third line would say nothing: Compact or Dense. A list on this PC has no second fact at all: Compact.</summary>
    IReadOnlyList<ItemDensity> IListDensity.Densities => Source == TaskSource.Local ? [ItemDensity.Compact] : [ItemDensity.Compact, ItemDensity.Dense];

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    /// <summary>[S-20044] The rows as drawn, in their density.</summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => KitRowsChoice.Of(NaturalItems, this.Drawn());

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    string? ISetupRule.SetupSentence => TasksStr.Tasks_Setup_Sentence.Text();

    /// <summary>[S-20660] The accounts' shared cadence, while a list of an account is shown.</summary>
    CadenceUse? IInterests.Cadence => Source == TaskSource.Local ? null : new(HostCadences.Accounts);

    /// <summary>
    /// [S-2608] [S-18855] What the background sync keeps fresh for it: each list of each account it names; over every account
    /// each one's default list (an empty account and list), and the lists named besides.
    /// </summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (Source == TaskSource.Local)
        {
            return;
        }

        void Add(string account, string list) => interests.Of<TaskInterest>().Add(new TaskInterest(account, list, ShowCompleted, interests.AccountInterval));
        if (AccountIds.Count == 0)
        {
            Add(string.Empty, string.Empty);
        }

        foreach (var account in AccountIds.Count == 0 ? [.. Lists.Keys] : AccountIds)
        {
            foreach (var list in ListsOf(account).DefaultIfEmpty(string.Empty))
            {
                Add(account, list);
            }
        }
    }

    /// <summary>A list kept on this PC needs no account; it starts from the widget itself ([S-604]).</summary>
    public bool NeedsSetup(FeatureSet signedIn) => Source == TaskSource.Account && !signedIn.Has(HostFeatures.Tasks);

    private List<string> _taskOrder = [];

    public TaskSource Source { get; set; } = TaskSource.Account;

    /// <summary>[S-18855] [S-20031] The accounts, or empty for every account that holds tasks.</summary>
    public List<string> AccountIds { get; set; } = [];

    /// <summary>
    /// [S-592] [S-20040] The lists shown of an account, by its id: list ids, or <see cref="TaskRules.TodayListId"/> alone. An
    /// account without an entry shows its default list.
    /// </summary>
    public Dictionary<string, List<string>> Lists { get; set; } = [];

    /// <summary>
    /// [S-18857] Over several sources: where a typed task goes, an account or <see cref="TaskSources.ThisPc"/>; empty for the
    /// first that takes tasks.
    /// </summary>
    public string AddToAccountId { get; set; } = string.Empty;

    /// <summary>The list's name when it was picked: the header's title while the lists load.</summary>
    public string ListName { get; set; } = string.Empty;

    /// <summary>[S-603] [S-20041] Which lists on this PC, where they are shown; empty for every one.</summary>
    public List<string> LocalListIds { get; set; } = [];

    /// <summary>[S-20031] The accounts and this PC as the Accounts block holds them; another choice starts another order.</summary>
    [JsonIgnore]
    public AccountChoice Choice
    {
        get => Source == TaskSource.Local ? new(false, [], true) : AccountChoice.Of(AccountIds) with { Own = Source == TaskSource.Both };
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Source = !value.Own ? TaskSource.Account : value.Every || value.Ids.Count > 0 ? TaskSource.Both : TaskSource.Local;
            AccountIds = [.. value.Ids];
            ShowsAnother();
        }
    }

    /// <summary>[S-598] It shows another list now: the hand order and the held title were the last one's.</summary>
    public void ShowsAnother(string listName = "") => (TaskOrder, ListName) = ([], listName);

    /// <summary>[S-20040] The lists named of an account; none is its default list.</summary>
    public IReadOnlyList<string> ListsOf(string accountId) => Lists.TryGetValue(accountId, out var lists) ? lists : [];

    /// <summary>[S-20040] Keep an account's lists; none takes the entry out.</summary>
    public void SetLists(string accountId, List<string> lists)
    {
        ArgumentNullException.ThrowIfNull(lists);
        if (lists.Count == 0)
        {
            Lists.Remove(accountId);
        }
        else
        {
            Lists[accountId] = lists;
        }
    }

    /// <summary>[S-20041] The lists on this PC it shows, of the ones there are: those named, or every one; none where it shows none of this PC.</summary>
    public IReadOnlyList<LocalTaskList> LocalShown(IReadOnlyList<LocalTaskList> pool)
        => Source == TaskSource.Account ? [] : LocalListIds.Count == 0 ? pool : [.. pool.Where(l => LocalListIds.Contains(l.Id))];

    /// <summary>
    /// [S-20043] The one account list it shows (an empty list id its default), which has a hand order, a name to rename and a
    /// picker; null where it merges several lists or shows this PC's.
    /// </summary>
    [JsonIgnore]
    public (string AccountId, string ListId)? OneList
        => Source == TaskSource.Account && AccountIds.Count == 1 && ListsOf(AccountIds[0]) is { Count: < 2 } lists
            ? (AccountIds[0], lists.Count == 0 ? string.Empty : lists[0])
            : null;

    /// <summary>[S-20043] It merges several lists, sorted by due date; every account is always merged, one signed in or five.</summary>
    public bool Merges(IReadOnlyList<LocalTaskList> pool) => Source == TaskSource.Local ? LocalShown(pool).Count > 1 : OneList is null;

    /// <summary>[S-595] [S-22084] List finished tasks under the open ones: on for a new widget, a stored choice stays.</summary>
    public bool ShowCompleted { get; set; } = true;

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<TasksPart>))]
    public List<TasksPart> HiddenParts { get; set; } = [];

    /// <summary>[S-6074] [S-19002] Due dates exist only on an account's tasks.</summary>
    bool IHasParts<TasksPart>.Offers(TasksPart part) => Source != TaskSource.Local;

    /// <summary>[S-610] A task added here, or one this widget has not seen before, goes to the top rather than the bottom.</summary>
    public bool NewOnTop { get; set; }

    /// <summary>[S-611] Which due dates the list keeps.</summary>
    public TaskDueFilter DueFilter { get; set; } = TaskDueFilter.Any;

    /// <summary>[S-20160] [S-20290] What its head remembers: where it stands, whether and how it rolls up.</summary>
    public HeadConfig Head { get; set; } = new();

    /// <summary>[S-611] Only important tasks (Microsoft To Do's star).</summary>
    public bool ImportantOnly { get; set; }

    /// <summary>[S-611] Only tasks whose title holds these words, in any case; empty for every task.</summary>
    public string TextFilter { get; set; } = string.Empty;

    /// <summary>
    /// [S-598] The user's own row order for an account list, as task ids. Neither provider stores a
    /// hand-sorted order, so it lives here. A list on this PC keeps its order in the list itself.
    /// </summary>
    public List<string> TaskOrder
    {
        get => _taskOrder;

        // A hand-edited "taskOrder": null must not leave the widget holding a null list.
        set => _taskOrder = value ?? [];
    }

    /// <summary>[S-6074] The due-date filter and importance rows: an account's tasks only (<see cref="Filter"/>).</summary>
    [JsonIgnore]
    public IReadOnlyList<TasksSetting> ShownSettings => Source != TaskSource.Local
        ? [TasksSetting.DueFilter, TasksSetting.ImportantOnly]
        : [];

    /// <summary>The most a text filter holds: a few words, not a document.</summary>
    public const int TextFilterMax = 100;

    /// <summary>
    /// [S-595] [S-611] [S-612] What the list keeps. Under Today ([S-596]) "Show completed" means the
    /// tasks finished today, as To Do's own My Day does. A list on this PC has no due dates or
    /// importance, so only its text filter applies: a due filter left from an account cannot empty it.
    /// An account without importance (<paramref name="importance"/> false, <see cref="HasImportance"/>)
    /// drops "Important only" the same way, so a value kept from another account cannot empty it.
    /// </summary>
    public TaskFilter Filter(bool today, bool importance) => Source == TaskSource.Local
        ? new(ShowCompleted, Text: TextFilter)
        : new(ShowCompleted, DueFilter, ImportantOnly && importance, TextFilter, FinishedTodayOnly: today);

    /// <summary>
    /// [S-7516] Whether an account's tasks can be important: Microsoft To Do's star (Graph's
    /// importance; [S-619] a CalDAV task's PRIORITY 1 to 4). Google Tasks has no such field, so "Important only" there would only ever empty
    /// the list. An account that is gone (null) is given the benefit of the doubt.
    /// </summary>
    public static bool HasImportance(ProviderId? provider) => provider is not { } known || known == HostProviders.Microsoft || known == HostProviders.CalDav;

    /// <summary>[S-591] [S-3780] How often an account list is asked: the shared accounts cadence.</summary>
    [JsonIgnore]
    public TimeSpan RefreshInterval => Sync.UpdateCadence.Interval(Sync.HostCadences.Accounts);

    /// <summary>
    /// Fold a hand-edited or corrupt config back inside the invariants: nulls a hand edit can put
    /// where the model promises a value, an unknown enum, a broken row order.
    /// </summary>
    public override IReadOnlyList<string> Repair()
    {
        var repairs = new List<string>();
        repairs.AddRange(PartRules.Repair<TasksPart, TasksParts>(this, "tasks"));

        // System.Text.Json writes a JSON null straight through a non-nullable string property.
        AddToAccountId ??= string.Empty;
        ListName ??= string.Empty;
        AccountIds ??= [];
        LocalListIds ??= [];
        Lists ??= [];
        TextFilter ??= string.Empty;

        if (TextFilter.Length > TextFilterMax)
        {
            TextFilter = TextFilter[..TextFilterMax];
            repairs.Add("a Tasks widget's text filter was cut to its length");
        }

        if (!Enum.IsDefined(DueFilter))
        {
            DueFilter = TaskDueFilter.Any;
            repairs.Add("a Tasks widget named an unknown due filter; it shows every due date again");
        }

        if (!Enum.IsDefined(Source))
        {
            Source = TaskSource.Account;
            repairs.Add("a Tasks widget named an unknown source; it reads an account again");
        }

        var (accounts, local) = (TaskRules.CleanOrder(AccountIds), TaskRules.CleanOrder(LocalListIds));
        if (accounts.Count != AccountIds.Count || local.Count != LocalListIds.Count)
        {
            (AccountIds, LocalListIds) = (accounts, local);
            repairs.Add("a Tasks widget's accounts or lists held blank or repeated entries");
        }

        // [S-20040] Today stands alone, and an entry with no list is no entry.
        foreach (var (account, held) in Lists.ToList())
        {
            var lists = TaskRules.CleanOrder(held);
            lists = lists.Any(TaskRules.IsToday) ? [TaskRules.TodayListId] : lists;
            if (held is null || lists.Count == 0 || lists.Count != held.Count)
            {
                SetLists(account, lists);
                repairs.Add("a Tasks widget's lists of an account held blank or repeated entries, or Today beside a list");
            }
        }

        repairs.AddRange(ListLayouts.Repair(this, "tasks", ItemDensity.Compact));

        var order = TaskRules.CleanOrder(TaskOrder);
        if (order.Count != TaskOrder.Count)
        {
            TaskOrder = order;
            repairs.Add("a Tasks widget's row order held blank or repeated entries");
        }

        return repairs;
    }

    public override WidgetConfig Clone() => new TasksConfig
    {
        Source = Source,
        AccountIds = [.. AccountIds],
        Lists = Lists.ToDictionary(p => p.Key, p => p.Value.ToList()),
        AddToAccountId = AddToAccountId,
        ListName = ListName,
        LocalListIds = [.. LocalListIds],
        ShowCompleted = ShowCompleted,
        HiddenParts = [.. HiddenParts ?? []],
        NewOnTop = NewOnTop,
        DueFilter = DueFilter,
        ImportantOnly = ImportantOnly,
        TextFilter = TextFilter,
        TaskOrder = [.. TaskOrder],
        Density = Density,
        Head = Head.Clone(),
    };
}

/// <summary>[S-19000] A part of a task's row that can be left out.</summary>
public enum TasksPart
{
    /// <summary>Each task's due date.</summary>
    DueDate = 0,
}

/// <summary>[S-19001] The tasks' part table: the due date is a detail.</summary>
public sealed class TasksParts : IPartTable<TasksPart>
{
    private TasksParts()
    {
    }

    public static PartGroup Group(TasksPart part) => part switch
    {
        TasksPart.DueDate => PartGroup.Details,
    };

    public static string Name(TasksPart part) => part switch
    {
        TasksPart.DueDate => TasksStr.WidgetsC_Tasks_Settings_ShowDue_Label.Text(),
    };
}
