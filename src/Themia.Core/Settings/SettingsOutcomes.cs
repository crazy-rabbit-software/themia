using Themia.Core.Licensing;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3572] [S-3576] How something a line of the settings started went, said under that line: an export saved,
/// an import refused, the Store asked. <see cref="Busy"/> draws the ring before the words (it is still
/// being done); <see cref="Failed"/> draws them in the critical colour.
/// </summary>
public sealed record MenuOutcome(string Text, bool Busy = false, bool Failed = false)
{
    /// <summary>[S-24776] What helps after a purchase that did not come about, a button each under it.</summary>
    public IReadOnlyList<PurchaseHelp> Helps { get; init; } = [];

    /// <summary>[S-24776] How a purchase ended, with what helps.</summary>
    public static MenuOutcome Of(PurchaseResult result) => new(LicenseText.Purchase(result), Failed: !result.HasPro)
    {
        Helps = result.Outcome switch
        {
            PurchaseOutcome.Purchased or PurchaseOutcome.AlreadyOwned => [],
            PurchaseOutcome.StoreMissing or PurchaseOutcome.StoreBlocked or PurchaseOutcome.NotConfigured or PurchaseOutcome.Unavailable => [PurchaseHelp.Support],
            _ => [PurchaseHelp.OpenStore, PurchaseHelp.Support],
        },
    };

    /// <summary>[S-24777] How "Restore purchases" ended, with what helps.</summary>
    public static MenuOutcome Restored(LicenseStatus status, StoreAnswer answer, StoreApp app)
    {
        var unanswered = LicenseText.Unanswered(status, answer, app);
        return new(LicenseText.Restored(status, answer, app), Failed: unanswered)
        {
            Helps = !unanswered && status.Tier != LicenseTier.Free ? []
                : unanswered && PurchaseRules.Refuses(app) is not null ? [PurchaseHelp.Support]
                : [PurchaseHelp.OpenStore, PurchaseHelp.Support],
        };
    }
}

/// <summary>[S-24776] What a purchase that did not come about offers.</summary>
public enum PurchaseHelp
{
    /// <summary>The Microsoft Store app, where one signs in or changes the account.</summary>
    OpenStore,

    /// <summary>A mail to the support.</summary>
    Support,
}

/// <summary>
/// [S-3572] [S-3576] What stands under the lines of the Licence tab and of Data, by the
/// line's key: one for the app, so every display's menu says the same. Kept while a settings menu
/// is open; emptied when the last one closes (<see cref="Clear"/>), so the settings opened again says nothing
/// of what was done before, as Karpo's does.
/// </summary>
public sealed class SettingsOutcomes
{
    private readonly Dictionary<string, MenuOutcome> _said = new(StringComparer.Ordinal);

    /// <summary>Raised when what stands under a line changed: the open menus draw it.</summary>
    public event Action? Changed;

    /// <summary>What stands under the line of <paramref name="row"/>, or null.</summary>
    public MenuOutcome? Of(string row) => _said.GetValueOrDefault(row);

    /// <summary>Whether something started from <paramref name="row"/> is still being done.</summary>
    public bool Busy(string row) => Of(row) is { Busy: true };

    /// <summary>Say <paramref name="outcome"/> under the line of <paramref name="row"/> (null takes it away), and draw it.</summary>
    public void Say(string row, MenuOutcome? outcome)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (outcome is null)
        {
            _said.Remove(row);
        }
        else
        {
            _said[row] = outcome;
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// The last menu closed: nothing stands under any line any more, but what is still being done
    /// (the Store's dialog still up): its line says so when the settings open again, and how it ended once it has.
    /// </summary>
    public void Clear()
    {
        var done = _said.Where(s => !s.Value.Busy).Select(s => s.Key).ToList();
        if (done.Count == 0)
        {
            return;
        }

        foreach (var row in done)
        {
            _said.Remove(row);
        }

        Changed?.Invoke();
    }
}
