namespace Themia.Sdk.Services;

/// <summary>
/// [S-9910] How a provider's accounts sign in, as data the provider fills in (addresses, client id, scopes, the loopback's
/// shape); the host runs it (<c>AccountService.SignInWithBrowserAsync</c>), no provider writes sign-in code. The browser flow ([S-1780]..[S-1784]): the system browser, a loopback listener, a fresh state and
/// PKCE S256, the code exchanged at <see cref="TokenUrl"/>.
/// </summary>
/// <param name="AuthorizeUrl">The provider's sign-in page (https).</param>
/// <param name="TokenUrl">Where the code and later the refresh token are exchanged (https).</param>
/// <param name="ClientId">The public client id; never a secret.</param>
/// <param name="Scopes">What is asked for, joined by <see cref="Separator"/>.</param>
/// <param name="Separator">Space (RFC 6749) or comma.</param>
/// <param name="Loopback">Where the browser comes back to.</param>
/// <param name="ClientSecret">None for a public client; <see cref="ClientSecretRule.BuildTime"/> when the provider insists on one.</param>
/// <param name="Refresh">How its refresh tokens behave.</param>
/// <param name="AuthorizeExtras">More pairs on the sign-in page (<c>prompt</c>, <c>access_type</c>), in order.</param>
/// <param name="ScopeOnToken">The scopes go to the token endpoint too, with the code and with every refresh.</param>
/// <param name="Identity">Who signed in, read once after the exchange.</param>
public sealed record OAuthPkceLoopback(
    Uri AuthorizeUrl,
    Uri TokenUrl,
    string ClientId,
    IReadOnlyList<string> Scopes,
    ScopeSeparator Separator,
    LoopbackRule Loopback,
    ClientSecretRule ClientSecret,
    RefreshRule Refresh,
    IReadOnlyList<KeyValuePair<string, string>>? AuthorizeExtras = null,
    bool ScopeOnToken = false,
    IdentityEndpoint? Identity = null);

/// <summary>How scopes are joined.</summary>
public enum ScopeSeparator
{
    Space,
    Comma,
}

/// <summary>Whether a browser flow needs a client secret.</summary>
public enum ClientSecretRule
{
    /// <summary>A public client: PKCE alone proves the exchange.</summary>
    None,

    /// <summary>
    /// The provider insists on a secret even for an installed app; it is compiled in from the build
    /// environment (<c>THEMIA_CLIENT_SECRETS</c>, the provider's <c>BuildSecret</c> key), never source.
    /// </summary>
    BuildTime,
}

/// <summary>Which loopback address a redirect names.</summary>
public enum LoopbackHost
{
    /// <summary><c>localhost</c> (the listener answers on 127.0.0.1 and ::1, [S-1784]).</summary>
    Localhost,

    /// <summary><c>127.0.0.1</c>.</summary>
    Loopback4,
}

/// <summary>
/// [S-9913] Where the browser comes back to: the host as written in the redirect, its path, and the
/// ports the listener may take: any free one (the provider ignores the port of a registered
/// loopback redirect) or the listed ones in order (the provider matches the registration exactly).
/// </summary>
public sealed record LoopbackRule(LoopbackHost Host, string Path, IReadOnlyList<int>? Ports = null)
{
    /// <summary>The listener takes any free port.</summary>
    public bool AnyPort => Ports is null or { Count: 0 };

    /// <summary>The redirect address for a listener on <paramref name="port"/>: <c>http://localhost:5050/</c>, <c>http://127.0.0.1:5050</c>.</summary>
    public string RedirectUri(int port)
    {
        var host = Host == LoopbackHost.Localhost ? "localhost" : "127.0.0.1";
        return $"http://{host}:{port.ToString(System.Globalization.CultureInfo.InvariantCulture)}{Path}";
    }
}

/// <summary>
/// [S-9914] How a provider's refresh tokens behave. A rotating one is written before the new access
/// token is used (inside the single-flight refresh, [S-530]); a provider that revokes everything on a
/// reuse outside <see cref="ReuseGrace"/> never sees the old one again after that.
/// </summary>
public sealed record RefreshRule(bool Rotates, TimeSpan ReuseGrace)
{
    /// <summary>A refresh token that stays the same, or is replaced only when the provider sends a new one.</summary>
    public static RefreshRule Stable { get; } = new(false, TimeSpan.Zero);
}

/// <summary>
/// [S-9916] Who signed in, for a provider whose identity is one GET with the new token: the id field,
/// the fields that may hold the address (first non-empty wins, else the id), the display name, and
/// the prefix the account id gets (<c>google:</c>), so signing in again replaces the account ([S-505]).
/// </summary>
public sealed record IdentityEndpoint(Uri Url, string IdField, IReadOnlyList<string> AddressFields, string NameField, string IdPrefix = "");

/// <summary>The scope list as a provider wants it written.</summary>
public static class Scopes
{
    public static string Join(IReadOnlyList<string> scopes, ScopeSeparator separator)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        return string.Join(separator == ScopeSeparator.Comma ? "," : " ", scopes);
    }
}
