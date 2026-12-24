using Xunit;

// The namespace above every test's own, so a class names it as it is.
namespace Themia;

/// <summary>[S-1110] The tests that switch the app's language: it is one for the whole process, so they run alone. Each puts English back.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GlobalLocaleCollection
{
    public const string Name = "Global locale";
}
