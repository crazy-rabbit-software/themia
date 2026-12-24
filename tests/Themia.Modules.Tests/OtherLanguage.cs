using Themia.Core.Localization;

namespace Themia.Modules.Tests;

/// <summary>A test in another language than English; its class is in the <see cref="GlobalLocaleCollection"/>.</summary>
internal static class OtherLanguage
{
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
