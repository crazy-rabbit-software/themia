using Themia.Core.Localization;
using Xunit;

namespace Themia.Modules.Tests;

/// <summary>Tests that set the app's language: it is one for the whole process, so they run alone, after the others.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class OtherLanguage
{
    public const string Name = "sets the language";

    /// <summary>Runs <paramref name="test"/> in <paramref name="locale"/>, then goes back to English.</summary>
    internal static void Run(Locale locale, Action test)
    {
        Strings.SetLocale(locale);
        try
        {
            test();
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
