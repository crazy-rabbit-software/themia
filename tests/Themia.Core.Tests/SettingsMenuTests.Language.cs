using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Settings;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-3536] [S-3537] The General tab's language.</summary>
public sealed partial class SettingsMenuTests
{
    [Fact]
    public void S3536_the_languages_are_windows_setting_first_then_each_in_its_own_words()
    {
        var host = new FakeHost { WindowsLanguage = Locale.De };
        var display = At<SettingsChoice>(host, "language/display");

        Assert.Equal(41, display.Options.Count);
        Assert.Equal("Windows (Deutsch)", display.Options[0].Text);
        Assert.True(display.Options[0].Holds);

        // [S-2372] Following Windows, the line says so in the one form, with what it comes to.
        Assert.Equal("Windows (Deutsch)", display.Value);
        Assert.Contains(display.Options, o => o.Text == "日本語");
        Assert.Contains(display.Options, o => o.Text == "العربية");
        Assert.Equal(display.Options.Count, display.Options.Select(o => o.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.NotNull(display.Filter);

        // [S-1109] Each language is named in its own words in every language Themia speaks.
        try
        {
            Strings.SetLocale(Locale.Ja);
            Assert.Contains(At<SettingsChoice>(host, "language/display").Options, o => o.Text == "Deutsch");
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }

    [Fact]
    public void S3536_a_language_picked_is_spoken_and_the_one_that_holds_changes_nothing()
    {
        var host = new FakeHost();
        At<SettingsChoice>(host, "language/display").Options.Single(o => o.Text == "Deutsch").Pick();

        Assert.Equal([AppLanguage.German], host.LanguagesSet);
        Assert.Equal(AppLanguage.German, host.State.Preferences.Language);

        At<SettingsChoice>(host, "language/display").Options.Single(o => o.Holds).Pick();
        Assert.Equal([AppLanguage.German], host.LanguagesSet);
    }

    [Theory]
    [InlineData("deu", "Deutsch")]
    [InlineData("GERMAN", "Deutsch")]
    [InlineData("ja", "日本語")]
    [InlineData("farsi", "فارسی")]
    [InlineData("zh-hant", "繁體中文")]
    public void S3537_the_languages_box_finds_a_language_by_its_name_english_name_or_code(string typed, string found)
    {
        var display = At<SettingsChoice>(new FakeHost(), "language/display");
        var kept = display.Options.Where(o => SettingsMenu.Matches(o.Text, o.Keywords, typed)).Select(o => o.Text).ToList();

        Assert.Contains(found, kept);
        Assert.True(kept.Count < display.Options.Count);
    }

    [Fact]
    public void S3537_an_empty_box_keeps_every_option_and_words_that_match_nothing_keep_none()
    {
        var options = At<SettingsChoice>(new FakeHost(), "language/display").Options;

        Assert.All(options, o => Assert.True(SettingsMenu.Matches(o.Text, o.Keywords, "  ")));
        Assert.DoesNotContain(options, o => SettingsMenu.Matches(o.Text, o.Keywords, "klingon"));
    }
}
