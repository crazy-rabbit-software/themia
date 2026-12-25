using System.Globalization;

namespace Themia.Sdk.Services;

/// <summary>
/// [S-9917] The build-time client secrets (<c>THEMIA_CLIENT_SECRETS</c>, <c>google=…;todoist=…</c>):
/// one parsing rule for the build and the app. A key is a provider's <c>BuildSecret</c> (a module id,
/// [S-6900]); a value is what a client secret is made of (letters, digits, <c>_ - .</c>, 8 to 256
/// characters). An entry that breaks the rule fails the whole value, so a typo never ships half
/// the secrets.
/// </summary>
public static class ClientSecretRules
{
    public const int MinLength = 8;
    public const int MaxLength = 256;

    /// <summary>The secrets by key, or null with <paramref name="problem"/> when the value breaks the rule. Empty for no value at all.</summary>
    public static IReadOnlyDictionary<string, string>? Parse(string? value, out string? problem)
    {
        problem = null;
        var secrets = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(value))
        {
            return secrets;
        }

        foreach (var raw in value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var equals = raw.IndexOf('=', StringComparison.Ordinal);
            if (equals <= 0)
            {
                problem = "an entry without a key (write key=secret)";
                return null;
            }

            var key = raw[..equals].Trim();
            var secret = raw[(equals + 1)..].Trim();

            if (!IsKey(key))
            {
                problem = $"'{key}' is not a provider key";
                return null;
            }

            if (!IsSecret(secret))
            {
                problem = $"the secret for '{key}' holds characters or a length a client secret does not have";
                return null;
            }

            if (!secrets.TryAdd(key, secret))
            {
                problem = $"'{key}' is given twice";
                return null;
            }
        }

        return secrets;
    }

    /// <summary>Whether <paramref name="key"/> may name a build secret: a module id ([S-6900]).</summary>
    public static bool IsKey(string? key)
        => key is { Length: > 0 and <= 64 } && key[0] is >= 'a' and <= 'z' && key.All(char.IsAsciiLetterOrDigit);

    public static bool IsSecret(string? secret)
        => secret is { Length: >= MinLength and <= MaxLength } && secret.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.');

    /// <summary>For the log: how many secrets a build holds, by key, never a value.</summary>
    public static string Describe(IReadOnlyDictionary<string, string> secrets)
    {
        ArgumentNullException.ThrowIfNull(secrets);
        return secrets.Count == 0
            ? "none"
            : string.Join(", ", secrets.Keys.Order(StringComparer.Ordinal)) + " (" + secrets.Count.ToString(CultureInfo.InvariantCulture) + ")";
    }
}
