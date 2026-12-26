using Themia.App.Shell;
using Themia.Core.Localization;
using Themia.Core.Model;

namespace Themia.Core.Settings;

/// <summary>
/// [S-3536] The language Themia speaks ([S-1109]), the General tab's first setting ([S-24374]): a choice with a box that finds a
/// language as it is typed. The regional formats are no setting of this page: each stands on the widgets that write it
/// (<see cref="FormatLines"/>, [S-24372]).
/// </summary>
public static partial class SettingsMenu
{
    /// <summary>
    /// [S-1109] The forty languages in the order the page listed them, each by its own name ("Deutsch",
    /// "日本語", the same in every language, so someone landed in a language they cannot read still
    /// finds theirs), with its English name and code, which a search finds it by too.
    /// </summary>
    internal static readonly (AppLanguage Language, Str Name, string Also)[] Languages =
    [
        (AppLanguage.English, Str.Settings_Language_English, "English en"),
        (AppLanguage.German, Str.Settings_Language_German, "German de"),
        (AppLanguage.Spanish, Str.Settings_Language_Spanish, "Spanish es"),
        (AppLanguage.French, Str.Settings_Language_French, "French fr"),
        (AppLanguage.Portuguese, Str.Settings_Language_Portuguese, "Portuguese pt"),
        (AppLanguage.Italian, Str.Settings_Language_Italian, "Italian it"),
        (AppLanguage.Polish, Str.Settings_Language_Polish, "Polish pl"),
        (AppLanguage.Japanese, Str.Settings_Language_Japanese, "Japanese ja"),
        (AppLanguage.Chinese, Str.Settings_Language_Chinese, "Chinese Simplified zh zh-Hans"),
        (AppLanguage.ChineseTraditional, Str.Settings_Language_ChineseTraditional, "Chinese Traditional zh-Hant"),
        (AppLanguage.Hindi, Str.Settings_Language_Hindi, "Hindi hi"),
        (AppLanguage.Arabic, Str.Settings_Language_Arabic, "Arabic ar"),
        (AppLanguage.Bengali, Str.Settings_Language_Bengali, "Bengali Bangla bn"),
        (AppLanguage.Russian, Str.Settings_Language_Russian, "Russian ru"),
        (AppLanguage.Indonesian, Str.Settings_Language_Indonesian, "Indonesian id"),
        (AppLanguage.Urdu, Str.Settings_Language_Urdu, "Urdu ur"),
        (AppLanguage.Marathi, Str.Settings_Language_Marathi, "Marathi mr"),
        (AppLanguage.Vietnamese, Str.Settings_Language_Vietnamese, "Vietnamese vi"),
        (AppLanguage.Korean, Str.Settings_Language_Korean, "Korean ko"),
        (AppLanguage.Dutch, Str.Settings_Language_Dutch, "Dutch nl"),
        (AppLanguage.Turkish, Str.Settings_Language_Turkish, "Turkish tr"),
        (AppLanguage.Telugu, Str.Settings_Language_Telugu, "Telugu te"),
        (AppLanguage.Hausa, Str.Settings_Language_Hausa, "Hausa ha"),
        (AppLanguage.Punjabi, Str.Settings_Language_Punjabi, "Punjabi pa"),
        (AppLanguage.Swahili, Str.Settings_Language_Swahili, "Swahili sw"),
        (AppLanguage.Filipino, Str.Settings_Language_Filipino, "Filipino Tagalog fil"),
        (AppLanguage.Tamil, Str.Settings_Language_Tamil, "Tamil ta"),
        (AppLanguage.Persian, Str.Settings_Language_Persian, "Persian Farsi fa"),
        (AppLanguage.Thai, Str.Settings_Language_Thai, "Thai th"),
        (AppLanguage.Gujarati, Str.Settings_Language_Gujarati, "Gujarati gu"),
        (AppLanguage.Malay, Str.Settings_Language_Malay, "Malay ms"),
        (AppLanguage.Ukrainian, Str.Settings_Language_Ukrainian, "Ukrainian uk"),
        (AppLanguage.Romanian, Str.Settings_Language_Romanian, "Romanian ro"),
        (AppLanguage.Greek, Str.Settings_Language_Greek, "Greek el"),
        (AppLanguage.Czech, Str.Settings_Language_Czech, "Czech cs"),
        (AppLanguage.Kannada, Str.Settings_Language_Kannada, "Kannada kn"),
        (AppLanguage.Malayalam, Str.Settings_Language_Malayalam, "Malayalam ml"),
        (AppLanguage.Amharic, Str.Settings_Language_Amharic, "Amharic am"),
        (AppLanguage.Yoruba, Str.Settings_Language_Yoruba, "Yoruba yo"),
        (AppLanguage.Burmese, Str.Settings_Language_Burmese, "Burmese Myanmar my"),
    ];

    /// <summary>
    /// [S-1109] [S-3536] The app's display language: Windows' own first ("Windows (Deutsch)",
    /// naming the language Windows gives Themia), then the thirty in their own words; its submenu has
    /// a box on top that keeps the languages whose name, English name or code holds what is typed. A
    /// pick switches the whole app at once ([S-1110]).
    /// </summary>
    public static SettingsChoice Language(ISettingsMenuHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        var current = host.State.Preferences.Language;
        const string key = Keys.Display;

        SettingsRadio Option(AppLanguage language, string text, string also)
        {
            var holds = language == current;
            return new SettingsRadio(key + "/" + language, text, holds, () =>
            {
                if (!holds)
                {
                    host.SetLanguage(language);
                }
            })
            {
                Keywords = also,
            };
        }

        var windows = LanguageName(LanguageResolver.Setting(host.WindowsLanguage));
        // [S-2372] Following Windows it says so, with what that comes to ("Windows (English)").
        var spoken = current == AppLanguage.System ? FollowWindows(windows) : LanguageName(current);
        var options = new List<SettingsRadio>(Languages.Length + 1)
        {
            Option(AppLanguage.System, FollowWindows(windows), "Windows system default"),
        };

        foreach (var (language, name, also) in Languages)
        {
            options.Add(Option(language, name.Text(), also));
        }

        // [S-3536] The line says the language spoken, in its own words; its submenu, where it comes from.
        return new SettingsChoice(key, Str.Settings_Language_Label.Text(), Glyphs.Language, options)
        {
            Value = spoken,
            Filter = Str.SettingsMenu_FindLanguage.Text(),
        };
    }

    /// <summary>A language by its own name; Windows' own setting by the language it gives.</summary>
    internal static string LanguageName(AppLanguage language)
    {
        foreach (var (known, name, _) in Languages)
        {
            if (known == language)
            {
                return name.Text();
            }
        }

        // Windows' own setting resolves to one of the thirty, English where it is none of them.
        return Str.Settings_Language_English.Text();
    }

    /// <summary>[S-2372] "Windows (…)", naming what Windows gives now, in the one wording (<see cref="FormatLines.FollowWindows"/>).</summary>
    internal static string FollowWindows(string value) => FormatLines.FollowWindows(value);

    /// <summary>
    /// [S-3536] Whether a choice's option is kept by what is typed in its submenu's box: its words or
    /// its keywords hold the typed text, whatever the case; every option for an empty box.
    /// </summary>
    public static bool Matches(string text, string? keywords, string typed)
    {
        ArgumentNullException.ThrowIfNull(text);
        var wanted = (typed ?? string.Empty).Trim();
        return wanted.Length == 0
            || text.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            || (keywords?.Contains(wanted, StringComparison.OrdinalIgnoreCase) ?? false);
    }
}
