using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24699] Regression: up to 2.0.0 Pro's price never showed. The Store was asked with collection expressions, which a Debug
/// build takes and the native build refuses ("Failed to create a CCW"), so only the source can say it before a release.
/// </summary>
public sealed class StoreCallTests
{
    [Fact]
    public void S24699_the_store_is_asked_with_lists_windows_made()
    {
        var calls = File.ReadLines(RepoFiles.At("src", "Themia.App", "Services", "Licensing", "LicenseService.cs"))
            .Where(line => line.Contains("GetStoreProductsAsync(", StringComparison.Ordinal))
            .ToList();

        var call = Assert.Single(calls);
        Assert.Equal(2, call.Split("WindowsStrings.Of(").Length - 1);
        Assert.DoesNotContain("[", call, StringComparison.Ordinal);
    }
}
