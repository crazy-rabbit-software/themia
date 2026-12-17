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
/// Empty account and list ids are not "nothing chosen": they mean every account that holds tasks and each one's
/// default list, merged ([S-18855], WR-107), so a widget dropped on the desktop of someone already signed in shows
/// their tasks without a trip to settings. A named account that has since been signed out is <i>not</i>
/// quietly swapped for another — that widget says so instead.
/// </para>
/// </summary>
public sealed class TasksConfig : WidgetConfig, IShownSettings<TasksSetting>, ISetupRule, IInterests, IKitRows, IListDensity, IHasParts<TasksPart>
{
    /// <summary>[S-2440] How many tasks the list shows; more scroll. Its height follows.</summary>
    public int Rows { get; set; } = KitSizing.DefaultRows;

    /// <summary>
    /// [S-602] [S-17330] The tasks' density: Compact (one line: the check, the title, the list's name after it under Today, the
    /// due at its end) by default, or Regular (the check at 28, the title over the list's name). It took the place of the
    /// widget's List and Compact styles and of its Lines per task.
    /// </summary>
    public ItemDensity Density { get; set; } = ItemDensity.Compact;

    /// <summary>[S-17330] The lines follow the density: no Lines line, none shared.</summary>
    int IKitRows.Lines
    {
        get => ItemDensities.Lines(Density);
        set => Density = ItemDensities.WithLines(Density, value);
    }

    bool IKitRows.OffersLines => false;

    /// <summary>[S-2440] The rows as drawn: the chosen count in its density.</summary>
    [JsonIgnore]
    public KitRowsChoice RowsShown => KitRowsChoice.Of(Rows, Density);

    /// <summary>[S-1862] What its Set up row says it waits for.</summary>
    string? ISetupRule.SetupSentence => TasksStr.Tasks_Setup_Sentence.Text();

    /// <summary>[S-2608] [S-18855] What the background sync keeps fresh for it: an empty account is every task account's list.</summary>
    public void AddInterests(InterestsBuilder interests)
    {
        if (Source == TaskSource.Account)
        {
            interests.Of<TaskInterest>().Add(new TaskInterest(AccountId ?? string.Empty, ListId ?? string.Empty, ShowCompleted, interests.AccountInterval));
        }
    }

    /// <summary>A list kept on this PC needs no account; it starts from the widget itself ([S-604]).</summary>
    public bool NeedsSetup(FeatureSet signedIn) => Source == TaskSource.Account && !signedIn.Has(HostFeatures.Tasks);

    private List<string> _taskOrder = [];

    public TaskSource Source { get; set; } = TaskSource.Account;

    /// <summary>[S-18855] The account, or empty for every account that holds tasks.</summary>
    public string AccountId { get; set; } = string.Empty;

    /// <summary>
    /// [S-592] The list on that account, <see cref="TaskRules.TodayListId"/>, or empty for its default list. Under every
    /// account ([S-18855]) only empty (each account's default list) or Today (each account's Today) are possible.
    /// </summary>
    public string ListId { get; set; } = string.Empty;

    /// <summary>[S-18857] Under every account: the account a typed task goes to, or empty for the first that takes tasks.</summary>
    public string AddToAccountId { get; set; } = string.Empty;

    /// <summary>The list's name when it was picked: the header's title while the lists load.</summary>
    public string ListName { get; set; } = string.Empty;

    /// <summary>[S-603] Which list on this PC, when <see cref="Source"/> is <see cref="TaskSource.Local"/>.</summary>
    public string LocalListId { get; set; } = string.Empty;

    /// <summary>[S-595] List finished tasks alongside the open ones.</summary>
    public bool ShowCompleted { get; set; }

    /// <summary>[S-19000] The parts left out.</summary>
    [JsonConverter(typeof(PartsJsonConverter<TasksPart>))]
    public List<TasksPart> HiddenParts { get; set; } = [];

    /// <summary>[S-6074] [S-19002] Due dates exist only on an account's tasks.</summary>
    bool IHasParts<TasksPart>.Offers(TasksPart part) => Source == TaskSource.Account;

    /// <summary>[S-610] A task added here, or one this widget has not seen before, goes to the top rather than the bottom.</summary>
    public bool NewOnTop { get; set; }

    /// <summary>[S-611] Which due dates the list keeps.</summary>
    public TaskDueFilter DueFilter { get; set; } = TaskDueFilter.Any;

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
    public IReadOnlyList<TasksSetting> ShownSettings => Source == TaskSource.Account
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

    /// <summary>[S-591] [S-3780] How often an account list is asked: the shared accounts cadence (settings › Online updates).</summary>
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
        AccountId ??= string.Empty;
        ListId ??= string.Empty;
        AddToAccountId ??= string.Empty;
        ListName ??= string.Empty;
        LocalListId ??= string.Empty;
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

        // [S-18855] A list is one account's: every account shows each one's default list or Today, never a named list.
        if (Source == TaskSource.Account && AccountId.Length == 0 && ListId.Length > 0 && !TaskRules.IsToday(ListId))
        {
            (ListId, ListName) = (string.Empty, string.Empty);
            repairs.Add("a Tasks widget over every account named one account's list; it shows each account's default list again");
        }

        if (Rows != KitSizing.ClampRows(Rows) || !Enum.IsDefined(Density))
        {
            (Rows, Density) = (KitSizing.ClampRows(Rows), Enum.IsDefined(Density) ? Density : ItemDensity.Compact);
            repairs.Add("a Tasks widget's rows or density were out of range");
        }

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
        AccountId = AccountId,
        ListId = ListId,
        AddToAccountId = AddToAccountId,
        ListName = ListName,
        LocalListId = LocalListId,
        ShowCompleted = ShowCompleted,
        HiddenParts = [.. HiddenParts ?? []],
        NewOnTop = NewOnTop,
        DueFilter = DueFilter,
        ImportantOnly = ImportantOnly,
        TextFilter = TextFilter,
        TaskOrder = [.. TaskOrder],
        Rows = Rows,
        Density = Density,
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
