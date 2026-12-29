using System.Security.Cryptography;
using Microsoft.UI.Dispatching;
using Themia.App.Interop;
using Themia.App.Services.Accounts;
using Themia.Core.Diagnostics;
using Themia.Core.Licensing;
using Themia.Core.Storage;
using Windows.Services.Store;

namespace Themia.App.Services.Licensing;

/// <summary>
/// [S-1063] Themia's licence, from the Microsoft Store and nowhere else.
/// <para>
/// One instance, owned by the host. A packaged copy asks <see cref="StoreContext"/> for the app's
/// licence and the durable Pro add-on (<see cref="StoreIds.ProAddOn"/>); a copy without package
/// identity (F5, a loose publish folder) never touches the Store and is unrestricted, labelled
/// "Developer build" ([S-1064]). The tier itself comes from <see cref="LicenseRules.Decide"/>, so every
/// rule is pinned by tests and this class only gathers the facts.
/// </para>
/// <para>
/// [S-24703] Two lists are asked: the app's licence, and the user's collection, since the first can lack an add-on that was bought.
/// </para>
/// <para>
/// Live: <see cref="Changed"/> fires (on the UI thread) after a refresh, a purchase, and whenever
/// Windows reports that the Store's licences changed (<see cref="StoreContext.OfflineLicensesChanged"/>,
/// e.g. a purchase made in the Store app or a refund). Refreshes are single-flight.
/// </para>
/// </summary>
internal sealed class LicenseService : IDisposable
{
    private const string Scope = "license";

    private readonly bool _packaged;
    private readonly DispatcherQueue? _ui;
    private readonly string _cachePath;

    private StoreContext? _store;
    private Task? _refreshing;
    private StoreAnswer _answer = StoreAnswer.NotAsked;
    private DateTimeOffset? _confirmedPro;
    private bool _bought;
    private bool _disposed;

    public LicenseService(bool packaged)
    {
        _packaged = packaged;
        _ui = DispatcherQueue.GetForCurrentThread();
        _cachePath = DataFolders.Folder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "license.dat");

        _confirmedPro = _packaged ? ReadCache() : null;
        Status = LicenseRules.Decide(_packaged, _answer, _confirmedPro, DateTimeOffset.UtcNow);
    }

    /// <summary>The current tier and why. Read on the UI thread.</summary>
    public LicenseStatus Status { get; private set; }

    /// <summary>Whether the Pro add-on can be bought: packaged, and its Store id is a real one.</summary>
    public bool CanPurchase => _packaged && LicenseRules.IsStoreId(StoreIds.ProAddOn);

    /// <summary>What the Store said when it was last asked.</summary>
    public StoreAnswer Answer => _answer;

    /// <summary>Raised on the UI thread whenever <see cref="Status"/> may have changed.</summary>
    public event Action? Changed;

    /// <summary>[S-24705] Raised on the UI thread, after <see cref="Changed"/>, when Pro is confirmed on this PC for the first time.</summary>
    public event Action? TurnedPro;

    /// <summary>Ask the Store once at start, and listen for licence changes. Does nothing for a developer build.</summary>
    public void Start()
    {
        if (!_packaged)
        {
            Log.Info(Scope, "no package identity: developer build, unrestricted");
            return;
        }

        _ = RefreshAsync();
    }

    /// <summary>
    /// Ask the Store again ("Restore purchases"). Joins a refresh already under way rather than
    /// starting a second one.
    /// </summary>
    public Task RefreshAsync()
    {
        if (!_packaged)
        {
            return Task.CompletedTask;
        }

        // One that ended before it could be kept (the Store threw at once) is over, not under way.
        return _refreshing is { IsCompleted: false } running ? running : _refreshing = RunRefreshAsync();
    }

    /// <summary>[S-24706] The free limits are about to matter: a copy held to them asks again, so one bought in the Store app counts.</summary>
    public void AskAgainWhileLimited()
    {
        if (Status.IsLimited)
        {
            _ = RefreshAsync();
        }
    }

    private async Task RunRefreshAsync()
    {
        Apply(await AskStoreAsync().ConfigureAwait(true));
    }

    /// <summary>
    /// Open the Store's purchase dialog for Pro, owned by <paramref name="owner"/> (the window of the
    /// display whose settings it was asked from, [S-3572]): a desktop app must hand the Store a window before it can show any UI
    /// (<c>IInitializeWithWindow</c>).
    /// </summary>
    public async Task<PurchaseResult> PurchaseProAsync(nint owner)
    {
        if (!_packaged)
        {
            return new(PurchaseOutcome.Unavailable);
        }

        if (!LicenseRules.IsStoreId(StoreIds.ProAddOn))
        {
            Log.Warn(Scope, "the Pro add-on's Store id is still the placeholder; no purchase offered");
            return new(PurchaseOutcome.NotConfigured);
        }

        // [S-24775] Before the Store's interface is asked: without the app it shows nothing and says only "not purchased".
        if (PurchaseRules.Refuses(StoreAppState.Read()) is { } refused)
        {
            Log.Warn(Scope, $"no purchase offered: {refused}");
            return new(refused);
        }

        var result = await AskToBuyAsync(owner).ConfigureAwait(true);

        // [S-24704] Done, or had already, is the Store's own word: Pro is on now. After anything else it is asked.
        if (result.HasPro)
        {
            _bought = true;
            Apply(StoreAnswer.Owned);
            return result;
        }

        await RefreshAsync().ConfigureAwait(true);
        return Status.Basis == LicenseBasis.StorePro ? new(PurchaseOutcome.AlreadyOwned) : result;
    }

    /// <summary>The Store's window for Pro, and what its end means ([S-24776]).</summary>
    private async Task<PurchaseResult> AskToBuyAsync(nint owner)
    {
        try
        {
            var store = Context();
            WinRT.Interop.InitializeWithWindow.Initialize(store, owner);

            var answer = await store.RequestPurchaseAsync(StoreIds.ProAddOn);
            var said = answer.Status switch
            {
                StorePurchaseStatus.Succeeded => StoreSaid.Succeeded,
                StorePurchaseStatus.AlreadyPurchased => StoreSaid.AlreadyPurchased,
                StorePurchaseStatus.NotPurchased => StoreSaid.NotPurchased,
                StorePurchaseStatus.NetworkError => StoreSaid.NetworkError,
                _ => StoreSaid.ServerError,
            };
            var result = PurchaseRules.Judge(said, answer.ExtendedError?.HResult ?? 0);
            var line = $"purchase ended {answer.Status}: {result.Outcome}{(result.CodeText is { } code ? $" ({code})" : string.Empty)}";
            if (result.HasPro)
            {
                Log.Info(Scope, line);
            }
            else
            {
                Log.Warn(Scope, line);
            }

            return result;
        }
        catch (Exception ex)
        {
            var result = PurchaseRules.Judge(StoreSaid.Nothing, ex.HResult);
            Log.Error(Scope, $"could not start the Store purchase: {result.Outcome}", ex);
            return result;
        }
    }

    /// <summary>Pro's price as the Store shows it to this user ("CHF 19.00"), or null when it cannot say.</summary>
    public async Task<string?> ProPriceAsync()
    {
        if (!CanPurchase)
        {
            return null;
        }

        try
        {
            // [S-24699] Lists Windows made: the native build cannot hand it managed ones.
            var result = await Context().GetStoreProductsAsync(WindowsStrings.Of("Durable"), WindowsStrings.Of(StoreIds.ProAddOn));
            if (result.ExtendedError is { } error)
            {
                Log.Warn(Scope, "the Store did not list the Pro add-on", error);
                return null;
            }

            return result.Products.TryGetValue(StoreIds.ProAddOn, out var product) ? product.Price?.FormattedPrice : null;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not read the Pro price", ex);
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_store is { } store)
        {
            store.OfflineLicensesChanged -= OnLicencesChanged;
        }
    }

    private StoreContext Context()
    {
        if (_store is null)
        {
            _store = StoreContext.GetDefault();
            _store.OfflineLicensesChanged += OnLicencesChanged;
        }

        return _store;
    }

    private void OnLicencesChanged(StoreContext sender, object args)
    {
        try
        {
            Log.Info(Scope, "the Store reports a licence change");
            if (_ui is null || !_ui.TryEnqueue(() => _ = RefreshAsync()))
            {
                Log.Warn(Scope, "could not schedule a licence refresh on the UI thread");
            }
        }
        catch (Exception ex)
        {
            // A WinRT event callback: nothing may escape it.
            Log.Error(Scope, "licence change handler failed", ex);
        }
    }

    private async Task<StoreAnswer> AskStoreAsync()
    {
        try
        {
            var licence = await Context().GetAppLicenseAsync();
            if (licence is null)
            {
                Log.Warn(Scope, "the Store returned no app licence");
                return StoreAnswer.Unavailable;
            }

            var addOns = licence.AddOnLicenses.Values.Select(l => (l.SkuStoreId, l.IsActive)).ToList();
            var licensed = LicenseRules.OwnsAddOn(addOns, StoreIds.ProAddOn);
            var collected = licensed ? true : await InCollectionAsync().ConfigureAwait(true);
            var answer = LicenseRules.Weigh(licensed, collected);
            Log.Info(Scope, $"Store licence: app active {licence.IsActive}, {addOns.Count} add-on licence(s), in the collection {collected?.ToString() ?? "unknown"}: Pro {answer}");
            return answer;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not ask the Store for the licence", ex);
            return StoreAnswer.Unavailable;
        }
    }

    /// <summary>[S-24703] Whether the user's Store collection holds Pro; null when the Store could not say.</summary>
    private async Task<bool?> InCollectionAsync()
    {
        try
        {
            var result = await Context().GetUserCollectionAsync(WindowsStrings.Of("Durable"));
            if (result.ExtendedError is { } error)
            {
                Log.Warn(Scope, "the Store did not give the user's collection", error);
                return null;
            }

            return result.Products.TryGetValue(StoreIds.ProAddOn, out var product) && product.IsInUserCollection;
        }
        catch (Exception ex)
        {
            Log.Warn(Scope, "could not read the user's collection", ex);
            return null;
        }
    }

    private void Apply(StoreAnswer said)
    {
        var answer = LicenseRules.Settle(said, _bought);
        var first = LicenseRules.IsFirstPro(answer, _confirmedPro);
        _answer = answer;
        var now = DateTimeOffset.UtcNow;

        // [S-1069] The cache follows the Store's clear answers only; "unavailable" leaves it alone.
        if (answer == StoreAnswer.Owned)
        {
            _confirmedPro = now;
            WriteCache(now);
        }
        else if (answer == StoreAnswer.NotOwned && _confirmedPro is not null)
        {
            _confirmedPro = null;
            ClearCache();
        }

        var before = Status;
        Status = LicenseRules.Decide(_packaged, _answer, _confirmedPro, now);
        if (Status != before)
        {
            Log.Info(Scope, $"licence is now {Status.Tier} ({Status.Basis})");
        }

        Raise(Changed);
        if (first)
        {
            Raise(TurnedPro);
        }
    }

    private static void Raise(Action? listeners)
    {
        try
        {
            listeners?.Invoke();
        }
        catch (Exception ex)
        {
            Log.Error(Scope, "a licence listener failed", ex);
        }
    }

    private DateTimeOffset? ReadCache()
    {
        string stored;
        try
        {
            stored = File.ReadAllText(_cachePath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn(Scope, "could not read the licence cache; no offline grace", ex);
            return null;
        }

        var opened = Dpapi.Open(stored.Trim());
        if (opened.State != SecretState.Open)
        {
            Log.Warn(Scope, $"licence cache is {opened.State}; no offline grace");
            return null;
        }

        var (state, confirmed) = LicenseCache.Parse(opened.Value);
        if (state == LicenseCacheState.Corrupt)
        {
            Log.Warn(Scope, "licence cache is corrupt; no offline grace");
        }

        return confirmed;
    }

    private void WriteCache(DateTimeOffset confirmed)
    {
        var temp = _cachePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            File.WriteAllText(temp, Dpapi.Seal(LicenseCache.Format(confirmed)));
            File.Move(temp, _cachePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            // Only the offline grace is lost; the Store still answers on the next start.
            Log.Warn(Scope, "could not save the licence cache", ex);
        }
    }

    private void ClearCache()
    {
        try
        {
            File.Delete(_cachePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Harmless: a stale confirmation only matters when the Store is unreachable, and it expires.
            Log.Warn(Scope, "could not remove the licence cache", ex);
        }
    }
}
