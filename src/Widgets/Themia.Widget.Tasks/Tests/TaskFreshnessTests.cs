using Themia.Core.Accounts;
using Themia.Core.Localization;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Widget.Tasks.Tests;

/// <summary>[S-615] Tasks' one stale rule: an account list's last refresh as the kit's outcome.</summary>
public sealed class TaskFreshnessTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 14, 15, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public void S615_a_list_whose_refresh_failed_is_the_headers_one_line_with_its_age_on_refresh()
    {
        var at = Now.AddMinutes(-20);
        var outcomes = TaskFreshness.Outcomes("Work", loaded: true, new AccountException(AccountError.Offline, "no network"), at);

        Assert.Equal(
            [$"Work: {FetchState.Message(Locale.En, FetchStatus.Offline)} · updated {KitFreshness.When(Locale.En, at, Now)}"],
            KitFreshness.Lines(Locale.En, outcomes, Now));
        Assert.EndsWith("20 min. ago", KitFreshness.RefreshLabel(Locale.En, outcomes, Now), StringComparison.Ordinal);
    }

    [Fact]
    public void S615_a_list_that_refreshed_says_nothing_but_its_age_and_a_list_on_this_pc_has_none()
    {
        var at = Now.AddMinutes(-3);
        var ok = TaskFreshness.Outcomes("Work", loaded: true, failure: null, at);

        Assert.Empty(KitFreshness.Lines(Locale.En, ok, Now));
        Assert.EndsWith("3 min. ago", KitFreshness.RefreshLabel(Locale.En, ok, Now), StringComparison.Ordinal);

        // Nothing held yet: no stale line (the screen says it), and a plain Refresh.
        Assert.Empty(KitFreshness.Lines(Locale.En, TaskFreshness.Outcomes("Work", loaded: false, new AccountException(AccountError.Offline, "x"), null), Now));
        Assert.Empty(TaskFreshness.Outcomes(null, loaded: false, failure: null, fetchedAt: null));
    }

    [Fact]
    public void S18858_each_account_over_every_account_is_one_outcome()
    {
        var offline = new AccountException(AccountError.Offline, "no network");
        var at = Now.AddMinutes(-5);

        Assert.Equal(new KitOutcome("Old", FetchStatus.SignInRequired), TaskFreshness.Outcome(new TaskAccountRead("Old", NeedsSignIn: true)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Offline), TaskFreshness.Outcome(new TaskAccountRead("Work", ListsFailure: offline)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Empty), TaskFreshness.Outcome(new TaskAccountRead("Work", NoLists: true)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Loading), TaskFreshness.Outcome(new TaskAccountRead("Work")));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Loading), TaskFreshness.Outcome(new TaskAccountRead("Work", Held: true)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Offline), TaskFreshness.Outcome(new TaskAccountRead("Work", Held: true, Failure: offline)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Offline, HeldAt: at), TaskFreshness.Outcome(new TaskAccountRead("Work", Held: true, Loaded: true, Failure: offline, FetchedAt: at)));
        Assert.Equal(new KitOutcome("Work", FetchStatus.Ok, HeldAt: at), TaskFreshness.Outcome(new TaskAccountRead("Work", Held: true, Loaded: true, FetchedAt: at)));
    }

    [Fact]
    public void S617_without_a_network_a_card_with_no_title_bar_names_itself_and_has_the_networks_picture()
    {
        var sentence = FetchState.Message(Locale.En, FetchStatus.Offline);
        var screen = TaskFreshness.Unread(Locale.En, new AccountException(AccountError.Offline, "no network"), sentence, TaskFreshness.Retry(Locale.En, () => { }));
        Assert.True(screen.Offline);
        Assert.Equal(("Retry", Themia.App.Shell.Glyphs.Refresh), (screen.Fix?.Label, screen.Fix?.Glyph));

        var state = new ItemListState(StatusKind.Problem, screen.Sentence) { Nameless = screen.Nameless, Shorter = screen.ShorterIn(Locale.En) };
        Assert.Equal([$"Errands: {sentence}", .. state.Wordings], state.Said(Locale.En, "Errands"));
        Assert.Equal(state.Wordings, state.Said(Locale.En, null));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(AccountError.Forbidden, false)]
    [InlineData(AccountError.NotFound, false)]
    [InlineData(AccountError.Unreachable, true)]
    [InlineData(AccountError.TimedOut, true)]
    public void S617_only_a_sentence_every_widget_shares_needs_the_name(AccountError? error, bool nameless)
    {
        var screen = TaskFreshness.Unread(Locale.En, error is { } e ? new AccountException(e, "x") : null, "a sentence", TaskFreshness.Retry(Locale.En, () => { }));
        Assert.Equal((nameless, false), (screen.Nameless, screen.Offline));
    }

    [Fact]
    public void S18858_with_no_rows_held_the_screen_is_set_up_sign_in_loading_or_the_problem_of_every_account()
    {
        var offline = new AccountException(AccountError.Offline, "no network");
        KitScreenKind Kind(params TaskAccountRead[] reads) => TaskFreshness.Screen(Locale.En, reads, "empty").Kind;

        Assert.Equal(KitScreenKind.NoAccounts, Kind());
        Assert.Equal(KitScreenKind.SignInRequired, Kind(new TaskAccountRead("Old", NeedsSignIn: true), new TaskAccountRead("Older", NeedsSignIn: true)));
        Assert.Equal(KitScreenKind.Loading, Kind(new TaskAccountRead("Work", ListsFailure: offline), new TaskAccountRead("Home", Held: true)));

        var problem = TaskFreshness.Screen(Locale.En, [new TaskAccountRead("Work", ListsFailure: offline), new TaskAccountRead("Home", Held: true, Failure: offline), new TaskAccountRead("Old", NeedsSignIn: true)], "empty");
        Assert.Equal(KitScreenKind.Problem, problem.Kind);
        Assert.Equal(3, problem.Details.Count);
        Assert.StartsWith("Work", problem.Sentence, StringComparison.Ordinal);

        Assert.Equal(KitScreenKind.Empty, Kind(new TaskAccountRead("Work", NoLists: true)));
    }

    [Fact]
    public void S22088_a_missing_list_is_said_as_one_in_every_language_never_as_nothing()
    {
        var screen = TaskFreshness.NoList(Locale.En, "Pick or start a list kept on this PC");
        Assert.Equal((KitScreenKind.Empty, "No list"), (screen.Kind, Assert.Single(screen.ShorterIn(Locale.En))));
        var start = TaskFreshness.Start(Locale.En, () => { });
        Assert.Equal(("Start a list", Themia.App.Shell.Glyphs.Add), (start.Label, start.Glyph));
        Assert.All(LanguageResolver.All, l => Assert.NotEqual(Strings.Get(l, Str.Message_Nothing), Assert.Single(TaskFreshness.NoList(l, "a sentence").ShorterIn(l))));
    }

    [Fact]
    public void S22088_a_message_of_one_sentence_has_no_full_stop_in_any_language()
    {
        foreach (var l in LanguageResolver.All)
        {
            string[] said =
            [
                TasksStr.WidgetsC_Tasks_AllDone.Text(l), TasksStr.WidgetsC_Tasks_ListEmpty.Text(l), TasksStr.WidgetsC_Tasks_NoListsThisAccount.Text(l),
                TasksStr.WidgetsC_Tasks_NoMatch.Text(l), TasksStr.WidgetsC_Tasks_NothingDueToday.Text(l), TasksStr.WidgetsC_Tasks_PickLocal.Text(l),
                TasksStr.WidgetsC_Tasks_ReadFailed.Text(l), TasksStr.WidgetsC_Tasks_ThisAccountNeedsSignIn.Text(l), TasksStr.WidgetsC_OneDrive_AccountGone.Text(l),
                TasksStr.WidgetsC_OneDrive_Starting.Text(l), TasksStr.WidgetsC_Tasks_NoLists.Format(l, ("account", "Ada")), TasksStr.WidgetsC_OneDrive_AccountNeedsSignIn.Format(l, ("account", "Ada")),
            ];
            Assert.All(said, s => Assert.DoesNotMatch("[.\u3002\u0964\u06D4\u1362\u104B]", s));
        }
    }
}
