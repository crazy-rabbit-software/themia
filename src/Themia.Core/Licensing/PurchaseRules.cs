using System.Globalization;

namespace Themia.Core.Licensing;

/// <summary>What the Store said when its purchase window closed (<c>StorePurchaseStatus</c>).</summary>
public enum StoreSaid
{
    Succeeded,
    AlreadyPurchased,

    /// <summary>"The purchase request did not succeed": closed by the user, or by the Store itself with an account that cannot buy. It does not say which.</summary>
    NotPurchased,
    NetworkError,
    ServerError,

    /// <summary>Nothing: asking it failed.</summary>
    Nothing,
}

/// <summary>[S-24775] Whether the Microsoft Store app, which shows the purchase, is here.</summary>
public enum StoreApp
{
    /// <summary>Windows did not say: the Store is asked as if it were there.</summary>
    Unknown,
    Installed,

    /// <summary>Not installed for this user: removed, or a Windows that comes without it.</summary>
    Missing,

    /// <summary>Turned off by whoever manages the PC (a policy).</summary>
    Blocked,
}

/// <summary>How a Store purchase ended, as settings › Licence reports it. [S-3572] [S-24776]</summary>
public enum PurchaseOutcome
{
    Purchased,
    AlreadyOwned,

    /// <summary>Nothing was bought: the user closed the Store's window, or the Store did, as its account cannot buy. Said as both.</summary>
    NotFinished,

    /// <summary>Nobody is signed in to the Store.</summary>
    NotSignedIn,
    NetworkError,
    ServerError,

    /// <summary>The Microsoft Store app is not installed.</summary>
    StoreMissing,

    /// <summary>The Microsoft Store is turned off by whoever manages the PC.</summary>
    StoreBlocked,

    /// <summary>The Store's purchase window could not be opened.</summary>
    NotOpened,

    /// <summary>The add-on's Store id is still the placeholder.</summary>
    NotConfigured,

    /// <summary>No Store for this copy (a developer build).</summary>
    Unavailable,
}

/// <param name="Outcome">How it ended.</param>
/// <param name="Code">The error Windows gave (an <c>HRESULT</c>), 0 for none: shown, so a user can tell the support.</param>
public readonly record struct PurchaseResult(PurchaseOutcome Outcome, int Code = 0)
{
    /// <summary>Pro is had.</summary>
    public bool HasPro => Outcome is PurchaseOutcome.Purchased or PurchaseOutcome.AlreadyOwned;

    /// <summary>The error as Windows and its help pages write it, "0x80072EE7"; null for none.</summary>
    public string? CodeText => Code == 0 ? null : "0x" + Code.ToString("X8", CultureInfo.InvariantCulture);
}

/// <summary>
/// [S-24776] What the end of a purchase means. The Store answers "not purchased" for a user who closed its window and for an account it
/// does not let buy alike, and without the Store app at all; taken for "cancelled", each of those read as the user's own doing.
/// </summary>
public static class PurchaseRules
{
    /// <summary>ERROR_CANCELLED: the user closed the window.</summary>
    private const int Cancelled = unchecked((int)0x800704C7);

    /// <summary>Why no purchase can be tried at all, or null to go on.</summary>
    public static PurchaseOutcome? Refuses(StoreApp app) => app switch
    {
        StoreApp.Missing => PurchaseOutcome.StoreMissing,
        StoreApp.Blocked => PurchaseOutcome.StoreBlocked,
        _ => null,
    };

    /// <summary>What <paramref name="said"/> with the error <paramref name="code"/> (0 for none) means.</summary>
    public static PurchaseResult Judge(StoreSaid said, int code)
    {
        if (said is StoreSaid.Succeeded or StoreSaid.AlreadyPurchased)
        {
            return new PurchaseResult(said == StoreSaid.Succeeded ? PurchaseOutcome.Purchased : PurchaseOutcome.AlreadyOwned);
        }

        if (code == Cancelled)
        {
            return new PurchaseResult(PurchaseOutcome.NotFinished);
        }

        var outcome = IsSignIn(code) ? PurchaseOutcome.NotSignedIn
            : IsNetwork(code) ? PurchaseOutcome.NetworkError
            : said switch
            {
                StoreSaid.NotPurchased => PurchaseOutcome.NotFinished,
                StoreSaid.NetworkError => PurchaseOutcome.NetworkError,
                StoreSaid.ServerError => PurchaseOutcome.ServerError,
                _ => PurchaseOutcome.NotOpened,
            };
        return new PurchaseResult(outcome, code);
    }

    /// <summary>ERROR_NO_SUCH_USER, ERROR_NO_SUCH_LOGON_SESSION, ERROR_NOT_LOGGED_ON and HTTP 401: there is no account to buy with.</summary>
    private static bool IsSignIn(int code)
        => (uint)code is 0x80070525 or 0x80070520 or 0x800704DD or 0x80190191;

    /// <summary>
    /// The connection's own errors: WinINet's and WinHTTP's (12001 to 12175), Winsock's (10050 to 10065 and 11001 to 11004), and the
    /// network unreachable, the host unreachable and the connection refused (1231, 1232, 1225).
    /// </summary>
    private static bool IsNetwork(int code)
    {
        if ((uint)code >> 16 != 0x8007)
        {
            return false;
        }

        return (code & 0xFFFF) is (>= 12001 and <= 12175) or (>= 10050 and <= 10065) or (>= 11001 and <= 11004) or 1231 or 1232 or 1225;
    }
}
