using Themia.Sdk;
using Themia.Sdk.Services;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>
/// [S-9930] Over every provider this build registers (so a new one is checked by being there): its sign-in is data the
/// host can run, and the secret it asks the build for is one the one parsing rule accepts.
/// </summary>
public sealed class DescriptorConformanceTests
{
    public static TheoryData<string> Providers()
    {
        var data = new TheoryData<string>();
        foreach (var provider in ProviderCatalog.All)
        {
            data.Add(provider.Id.Value);
        }

        return data;
    }

    private static IProviderModule Of(string id) => ProviderCatalog.All.Single(p => p.Id.Value == id);

    private static bool Https(Uri? uri) => uri is { IsAbsoluteUri: true } && uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrEmpty(uri.UserInfo);

    [Theory]
    [MemberData(nameof(Providers))]
    public void S9930_every_sign_in_names_https_addresses_and_a_client(string id)
    {
        if (Of(id).SignIn is not { } browser)
        {
            return;
        }

        Assert.True(Https(browser.AuthorizeUrl) && Https(browser.TokenUrl), $"{id}: a sign-in's addresses are https");
        Assert.False(string.IsNullOrWhiteSpace(browser.ClientId));
        Assert.All(browser.Loopback.Ports ?? [], p => Assert.InRange(p, 1024, 65535));
        Assert.True(browser.Identity is null || Https(browser.Identity.Url));
    }

    [Theory]
    [MemberData(nameof(Providers))]
    public void S9930_a_build_time_secret_has_a_key_the_one_rule_accepts_and_only_then(string id)
    {
        var provider = Of(id);
        var needs = provider.SignIn is { ClientSecret: ClientSecretRule.BuildTime };

        Assert.Equal(needs, provider.BuildSecret is not null);
        if (needs)
        {
            Assert.True(ClientSecretRules.IsKey(provider.BuildSecret), $"{id}: '{provider.BuildSecret}' is not a key THEMIA_CLIENT_SECRETS can hold");
        }
    }

    [Fact]
    public void S9930_no_two_providers_share_a_cadence_row_or_a_build_secret()
    {
        var rows = ProviderCatalog.All.Select(p => p.Cadence?.Id.Value).OfType<string>().ToList();
        Assert.Equal(rows.Count, rows.Distinct(StringComparer.Ordinal).Count());

        var secrets = ProviderCatalog.All.Select(p => p.BuildSecret).OfType<string>().ToList();
        Assert.Equal(secrets.Count, secrets.Distinct(StringComparer.Ordinal).Count());
    }
}
