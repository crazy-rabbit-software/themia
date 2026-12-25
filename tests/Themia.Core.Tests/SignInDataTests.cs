using Themia.Core.Accounts;
using Themia.Sdk.Services;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-9910]..[S-9917] The data a provider's browser sign-in is made of, and the build's secrets.</summary>
public sealed class SignInDataTests
{
    [Theory]
    [InlineData(LoopbackHost.Localhost, "/", "http://localhost:5050/")]
    [InlineData(LoopbackHost.Loopback4, "", "http://127.0.0.1:5050")]
    [InlineData(LoopbackHost.Loopback4, "/callback", "http://127.0.0.1:5050/callback")]
    public void S9913_a_loopback_redirect_is_written_as_its_rule_says(LoopbackHost host, string path, string expected)
        => Assert.Equal(expected, new LoopbackRule(host, path).RedirectUri(5050));

    [Fact]
    public void S9913_a_fixed_port_list_is_not_any_port()
    {
        Assert.True(new LoopbackRule(LoopbackHost.Loopback4, "/").AnyPort);
        Assert.False(new LoopbackRule(LoopbackHost.Loopback4, "/", [53682, 53683]).AnyPort);
    }

    [Fact]
    public void S9910_scopes_join_as_the_provider_wants()
    {
        Assert.Equal("read write", Scopes.Join(["read", "write"], ScopeSeparator.Space));
        Assert.Equal("data:read,user", Scopes.Join(["data:read", "user"], ScopeSeparator.Comma));
    }

    [Fact]
    public void S9917_build_secrets_parse_by_provider_key_and_a_broken_entry_fails_them_all()
    {
        var secrets = ClientSecretRules.Parse("google=GOCSPX-abc_DEF-123; todoist=0123456789abcdef", out var problem);
        Assert.Null(problem);
        Assert.Equal("GOCSPX-abc_DEF-123", secrets!["google"]);
        Assert.Equal("0123456789abcdef", secrets["todoist"]);
        Assert.Equal("google, todoist (2)", ClientSecretRules.Describe(secrets));

        Assert.Empty(ClientSecretRules.Parse(null, out _)!);
        Assert.Empty(ClientSecretRules.Parse("  ", out _)!);

        Assert.Null(ClientSecretRules.Parse("google=GOCSPX-abc;todoist", out problem));
        Assert.NotNull(problem);
        Assert.Null(ClientSecretRules.Parse("Google=GOCSPX-abcdefgh", out _));
        Assert.Null(ClientSecretRules.Parse("google=has space inside", out _));
        Assert.Null(ClientSecretRules.Parse("google=short", out _));
        Assert.Null(ClientSecretRules.Parse("google=GOCSPX-abcdefgh;google=GOCSPX-abcdefgh", out _));
    }

    [Fact]
    public void S9916_a_numeric_id_is_read_as_its_text()
    {
        var endpoint = new IdentityEndpoint(new("https://api.device.example/user"), "id", ["login"], "name", "x:");
        Assert.Equal(new ServiceIdentity("x:583231", "octo", "Octo Cat"), IdentityAnswers.Read(endpoint, """{"id":583231,"login":"octo","name":"Octo Cat"}"""));
    }
}
