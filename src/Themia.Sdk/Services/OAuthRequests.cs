using System.Globalization;
using System.Text.Json;

namespace Themia.Sdk.Services;

/// <summary>
/// [S-9918] The requests of a browser sign-in and its renewal, built from the provider's data alone, so one host path
/// runs every provider's. Pure.
/// </summary>
public static class OAuthRequests
{
    /// <summary>
    /// The sign-in page: <c>response_type=code</c>, the client, the redirect, the scopes, the state and
    /// the S256 challenge, then the member's own extras in order.
    /// </summary>
    public static Uri AuthorizeUrl(OAuthPkceLoopback member, string redirectUri, string state, string challenge)
    {
        ArgumentNullException.ThrowIfNull(member);

        List<KeyValuePair<string, string>> query =
        [
            new("response_type", "code"),
            new("client_id", member.ClientId),
            new("redirect_uri", redirectUri),
            new("scope", Scopes.Join(member.Scopes, member.Separator)),
            new("state", state),
            new("code_challenge", challenge),
            new("code_challenge_method", "S256"),
        ];
        query.AddRange(member.AuthorizeExtras ?? []);

        var root = member.AuthorizeUrl.GetLeftPart(UriPartial.Path);
        return new Uri(root + "?" + Encode(query));
    }

    /// <summary>The code exchange: grant, code, client, the secret when the member needs one, the verifier, the same redirect, and the scopes when it sends them.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Exchange(OAuthPkceLoopback member, string code, string verifier, string redirectUri, string? secret)
    {
        ArgumentNullException.ThrowIfNull(member);

        List<KeyValuePair<string, string>> fields =
        [
            new("grant_type", "authorization_code"),
            new("code", code),
            new("client_id", member.ClientId),
        ];

        if (member.ClientSecret == ClientSecretRule.BuildTime)
        {
            fields.Add(new("client_secret", secret ?? throw new ArgumentNullException(nameof(secret), "the member needs its build-time secret")));
        }

        fields.Add(new("code_verifier", verifier));
        fields.Add(new("redirect_uri", redirectUri));

        if (member.ScopeOnToken)
        {
            fields.Add(new("scope", Scopes.Join(member.Scopes, member.Separator)));
        }

        return fields;
    }

    /// <summary>A refresh: the client, the secret when the member needs one, the grant and the token, and the scopes when it sends them.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Refresh(OAuthPkceLoopback member, string refreshToken, string? secret)
    {
        ArgumentNullException.ThrowIfNull(member);

        List<KeyValuePair<string, string>> fields = [new("client_id", member.ClientId)];
        if (member.ClientSecret == ClientSecretRule.BuildTime)
        {
            fields.Add(new("client_secret", secret ?? throw new ArgumentNullException(nameof(secret), "the member needs its build-time secret")));
        }

        fields.Add(new("grant_type", "refresh_token"));
        fields.Add(new("refresh_token", refreshToken));

        if (member.ScopeOnToken)
        {
            fields.Add(new("scope", Scopes.Join(member.Scopes, member.Separator)));
        }

        return fields;
    }

    public static string Encode(IEnumerable<KeyValuePair<string, string>> pairs)
        => string.Join('&', pairs.Select(p => string.Create(CultureInfo.InvariantCulture, $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}")));
}

/// <summary>Who signed in: the provider's own id for the account, its address, its display name.</summary>
public sealed record ServiceIdentity(string Id, string Address, string Name);

/// <summary>[S-9916] Reading an <see cref="IdentityEndpoint"/>'s answer.</summary>
public static class IdentityAnswers
{
    /// <summary>
    /// The account the answer names, or null when it names none (no object, no id). The id gets the
    /// endpoint's prefix; the address is the first non-empty address field, else the id; the name
    /// the name field, else the address.
    /// </summary>
    public static ServiceIdentity? Read(IdentityEndpoint endpoint, string? body)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Text(root, endpoint.IdField) is not { Length: > 0 } id)
            {
                return null;
            }

            var address = endpoint.AddressFields.Select(f => Text(root, f)).FirstOrDefault(a => a is { Length: > 0 }) ?? id;
            var name = Text(root, endpoint.NameField) is { Length: > 0 } named ? named : address;
            return new ServiceIdentity(endpoint.IdPrefix + id, address, name);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // An id may be a number (a numeric user id); it is read as its text.
    private static string? Text(JsonElement root, string name)
        => root.TryGetProperty(name, out var value)
            ? value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null,
            }
            : null;
}
