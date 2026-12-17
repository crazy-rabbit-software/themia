using Themia.Core.Geometry;
using Themia.Core.Model;
using Themia.Modules.Tests.Modules;
using Themia.Sdk;
using Themia.Sdk.Kit;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-3566] An account widget reads every account by default (WR-107): no way a widget is made (the gallery's drop and
/// every Add widget, which make its default config; the first-run desktop; a ready-made group) names an account, so it
/// reads every account offering its data, and one signed in later, until accounts are picked on its page.
/// </summary>
public sealed class AccountWidgetDefaultsTests
{
    /// <summary>The accounts a config names, or null for a config that chooses none (not an account widget).</summary>
    private static IReadOnlyList<string>? Chosen(WidgetConfig config) => config switch
    {
        IChoosesAccounts accounts => accounts.ChosenAccounts,
        CalendarConfig calendar => calendar.AccountIds,
        TasksConfig { Source: Themia.Core.Tasks.TaskSource.Account } tasks => tasks.AccountId.Length == 0 ? [] : [tasks.AccountId],
        IKitConfig { Needs: not null } kit => kit.AccountIds,
        _ => null,
    };

    [Fact]
    public void S3566_every_kind_that_chooses_accounts_starts_on_every_account()
    {
        var choosing = new List<string>();
        foreach (var module in ModuleRegistry.Widgets)
        {
            if (Chosen(module.Descriptor.CreateDefault()) is { } chosen)
            {
                choosing.Add(module.Descriptor.Id.Value);
                Assert.True(chosen.Count == 0, $"a new {module.Descriptor.Id.Value} names accounts: {string.Join(", ", chosen)}");
            }
        }

        // The account widgets of mail, calendar, contacts and tasks are all among them.
        Assert.Superset(new HashSet<string>(["email", "contacts", "contact", "calendar", "meetings", "meeting", "tasks"], StringComparer.Ordinal), choosing.ToHashSet(StringComparer.Ordinal));
    }

    [Fact]
    public void S3566_no_first_run_seed_and_no_ready_made_widget_names_an_account()
    {
        var made = FirstRunDesktop.Home.Concat(FirstRunDesktop.Work)
            .Concat(ReadyMadeGroups.All.SelectMany(g => g.Widgets).Select(w => new FirstRunDesktop.Seed(w.Kind, new FracRect(0, 0, 0.1, 0.1), Config: w.Fragment)));

        foreach (var seed in made)
        {
            if (FirstRunDesktop.Build(seed) is { } widget && Chosen(widget.Config) is { } chosen)
            {
                Assert.True(chosen.Count == 0, $"{seed.Id} is made naming accounts: {string.Join(", ", chosen)}");
            }

            Assert.DoesNotContain("accountId", seed.Config ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }
}
