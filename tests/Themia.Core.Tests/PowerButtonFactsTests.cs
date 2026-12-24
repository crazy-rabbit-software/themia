using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-21062]..[S-21066] What a power button's card says in each state.</summary>
public sealed class PowerButtonFactsTests
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 14, 9, 0, 0, TimeSpan.Zero);

    private static readonly PowerFeeds All = new(new BatteryPower(true, 78, false, false, TimeSpan.FromMinutes(221)), new TimeSpan(2, 5, 17, 0), ["Edge and 2 more", "3 apps"]);

    private static PressCard Card(PowerAction action, PowerLook look = PowerLook.Rest, PowerFeeds? feeds = null, Locale locale = Locale.En)
        => PowerButtonFacts.Card(locale, action, look, PowerOutcome.Error(PowerActionRules.AccessDenied), feeds ?? All);

    [Fact]
    public void S21062_every_action_says_what_a_press_does_and_the_ones_that_arm_that_it_takes_two_clicks()
    {
        foreach (var action in PowerActionRules.All)
        {
            var facts = Card(action).Facts;
            Assert.NotEqual(string.Empty, facts.Short);
            Assert.Equal(PowerActionRules.NeedsArming(action), facts.Long.Contains("needs 2 clicks", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void S21063_the_rows_of_each_action_and_none_where_there_is_nothing_to_say()
    {
        string[] Rows(PowerAction action, PowerFeeds? feeds = null) => [.. Card(action, feeds: feeds).Facts.Rows.Select(r => $"{r.Name}: {r.Values[0].Text}")];

        Assert.Equal(["Will stop playing: Edge and 2 more", "Running for: 2d 5h"], Rows(PowerAction.Shutdown));
        Assert.Equal(Rows(PowerAction.Shutdown), Rows(PowerAction.Restart));
        Assert.Equal(["Will stop playing: Edge and 2 more"], Rows(PowerAction.SignOut));
        Assert.Equal(["Keeps playing: Edge and 2 more"], Rows(PowerAction.Lock));
        Assert.Equal(["Keeps playing: Edge and 2 more"], Rows(PowerAction.ScreenOff));
        Assert.Equal(["Battery: 78%, 3h 41m left"], Rows(PowerAction.Sleep));
        Assert.Equal("78%", Assert.Single(Card(PowerAction.Hibernate).Facts.Rows).Values[1].Text);

        // The time left and the time running are the app's one wording, in any language.
        foreach (var locale in new[] { Locale.En, Locale.De })
        {
            Assert.Contains(Formatting.Duration(locale, TimeSpan.FromMinutes(221)), Assert.Single(Card(PowerAction.Sleep, locale: locale).Facts.Rows).Values[0].Text);
            Assert.Contains(LocaleFormat.Percent(locale, 78), Assert.Single(Card(PowerAction.Sleep, locale: locale).Facts.Rows).Values[1].Text);
            Assert.Equal(Formatting.Duration(locale, All.Uptime!.Value, 2), Card(PowerAction.Shutdown, locale: locale).Facts.Rows[1].Values[0].Text);
        }

        // Nothing plays: the next row moves up. No battery: no row.
        Assert.Equal(["Running for: 2d 5h"], Rows(PowerAction.Shutdown, All with { Playing = [] }));
        Assert.Empty(Rows(PowerAction.Sleep, new PowerFeeds(new BatteryPower(false, null, true, false, null))));
    }

    [Fact]
    public void S21064_armed_in_a_language_without_the_split_sentence_the_tile_names_the_action_under_it()
    {
        Assert.Equal(
            [("Click again to restart", 0, null), ("Click again", 0, "to restart"), ("Click again", 1, null), ("Again?", 2, null)],
            Card(PowerAction.Restart, PowerLook.Armed).Names.Ways.Select(w => (w.Text, w.Rank, w.Tail)));
        var german = Card(PowerAction.Restart, PowerLook.Armed, locale: Locale.De).Names.Ways[1];
        Assert.Equal(("Erneut klicken", PowerActionRules.Label(Locale.De, PowerAction.Restart)), (german.Text, german.Tail));

        // Every language asks again in its own words.
        foreach (var locale in Enum.GetValues<Locale>())
        {
            Assert.NotNull(StringCatalog.Raw(locale, Str.WidgetsC_Power_ClickAgain));
            Assert.NotNull(StringCatalog.Raw(locale, Str.WidgetsC_Power_Again));
        }
    }

    [Fact]
    public void S21066_a_failure_is_its_title_and_its_reason_as_a_sentence()
    {
        var failed = Card(PowerAction.Lock, PowerLook.Failed);
        Assert.Equal([("Could not lock", 0), ("Lock", 1), ("Failed", 3)], failed.Names.Ways.Select(w => (w.Text, w.Rank)));
        Assert.Equal(["Access denied", "Denied"], failed.Facts.Words.Select(w => w.Text));
        Assert.False(failed.WordFirst);

        // A tile says the reason in a few words, the wider card the whole of it.
        foreach (var (failure, code, words) in new[]
        {
            (PowerFailure.HibernateUnavailable, 0, "Off on this PC"), (PowerFailure.NotAllowed, 0, "Not allowed"), (PowerFailure.SleepRefused, 0, "Windows refused"),
            (PowerOutcome.Error(1300).Failure, 1300, "Not allowed"), (PowerOutcome.Error(1115).Failure, 1115, "Shutting down"),
        })
        {
            var outcome = new PowerOutcome(failure, code);
            Assert.Equal(words, PowerActionRules.ShortReasons(Locale.En, outcome)[0]);
            Assert.NotEqual(words, PowerActionRules.FailureReason(Locale.En, outcome));
        }

        foreach (var locale in Enum.GetValues<Locale>())
        {
            Assert.DoesNotContain("{", PowerActionRules.FailureTitle(locale, PowerAction.Lock), StringComparison.Ordinal);
            Assert.False(PowerActionRules.FailureTitle(locale, PowerAction.Lock).TrimEnd().EndsWith(':'));
        }
    }

    [Fact]
    public void S21062_on_its_way_it_says_so_and_keeps_its_rows()
    {
        var running = Card(PowerAction.Shutdown, PowerLook.Running).Facts;
        Assert.Equal(("Working", "Working", 2), (running.Long, running.Short, running.Rows.Count));
    }

    [Fact]
    public void S21066_a_reason_never_ends_in_the_air()
        => Assert.Equal("This account is not allowed to do it", PowerActionRules.FailureReason(Locale.En, new PowerOutcome(PowerFailure.NotAllowed, 0)));

    [Fact]
    public void S21062_where_it_cannot_it_says_so_with_no_rows()
    {
        var off = Card(PowerAction.Hibernate, PowerLook.Unavailable);
        Assert.Equal(("Off on this PC", 0), (off.Facts.Short, off.Facts.Rows.Count));
    }

    private sealed class Backend : IPowerBackend
    {
        public PowerOutcome Outcome { get; set; } = PowerOutcome.Ok;

        public bool CanHibernate { get; set; } = true;

        public PowerOutcome Run(PowerAction action) => Outcome;
    }

    [Fact]
    public async Task S21062_what_a_button_shows_through_a_press()
    {
        var backend = new Backend { Outcome = PowerOutcome.Error(5) };
        var button = new PowerButton(PowerAction.Hibernate, backend);
        Assert.Equal(PowerLook.Rest, PowerButtonFacts.Look(button, T0));

        await button.PressAsync(T0);
        Assert.Equal(PowerLook.Armed, PowerButtonFacts.Look(button, T0.AddSeconds(1)));
        Assert.Equal(PowerLook.Rest, PowerButtonFacts.Look(button, T0.AddSeconds(6)));

        await button.PressAsync(T0.AddSeconds(1));
        Assert.Equal(PowerLook.Failed, PowerButtonFacts.Look(button, T0.AddSeconds(2)));

        // Armed again after a failure: the question, not the old failure.
        await button.PressAsync(T0.AddSeconds(10));
        Assert.Equal(PowerLook.Armed, PowerButtonFacts.Look(button, T0.AddSeconds(11)));

        backend.CanHibernate = false;
        button.Refresh();
        Assert.Equal(PowerLook.Unavailable, PowerButtonFacts.Look(button, T0.AddSeconds(11)));
    }
}
