using Themia.App.Widgets;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Widgets;
using Themia.Sdk.Items;
using Themia.Sdk.Kit;
using Themia.Widget.ScreenTime.Tests;
using Xunit;

namespace Themia.Widget.ScreenTimeApps.Tests;

/// <summary>[S-21166] The busiest app's cards in a language with longer times; the language is one for the whole process, so this runs alone.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class ScreenTimeAppsLanguageTests
{
    [Theory]
    [InlineData(ScreenTimePeriod.Day)]
    [InlineData(ScreenTimePeriod.Week)]
    [InlineData(ScreenTimePeriod.Month)]
    public void S21166_in_german_the_busiest_apps_time_never_meets_its_icon(ScreenTimePeriod period)
        => InGerman(() =>
        {
            var shown = ScreenTimeAppsShown.Of(FaceChecks.Sample(), period, null, null);
            FaceChecks.Every((width, height) =>
            {
                var face = ScreenTimeAppsArrangement.Arrange(shown, width, height, false, false, ItemDensity.Compact, ItemGrid.Default(), FaceChecks.Measure);
                Assert.All(face.Rows, row => FaceChecks.Whole(row.Face, width, height, $"{period} {width}x{height}", FamilyShape.Icon));
            });
        });

    /// <summary>The walks of the English cards: a larger one says no less and sets its time no smaller.</summary>
    [Theory]
    [InlineData(Locale.De, ItemDensity.Compact)]
    [InlineData(Locale.De, ItemDensity.Regular)]
    [InlineData(Locale.Pl, ItemDensity.Compact)]
    [InlineData(Locale.Ru, ItemDensity.Compact)]
    public void S21162_in_a_long_language_a_larger_card_never_loses_a_name_or_a_time(Locale locale, ItemDensity density)
        => In(locale, () => new ScreenTimeAppsTests().S21162_a_larger_card_never_loses_a_name_or_a_time(density));

    [Theory]
    [InlineData(ItemDensity.Compact, 190)]
    [InlineData(ItemDensity.Compact, 400)]
    [InlineData(ItemDensity.Regular, 400)]
    public void S21165_in_german_a_wider_list_never_says_less_of_an_item(ItemDensity density, double height)
        => InGerman(() => new ScreenTimeAppsTests().S21165_a_wider_list_never_says_less_of_an_item(density, height));

    [Theory]
    [InlineData(Locale.De)]
    [InlineData(Locale.Fa)]
    public void S21166_in_a_long_language_a_wider_card_never_cuts_a_name_a_narrower_one_has_whole(Locale locale)
        => In(locale, () => new ScreenTimeAppsTests().S21166_a_wider_card_never_cuts_a_name_a_narrower_one_has_whole());

    [Theory]
    [InlineData(Locale.De)]
    [InlineData(Locale.Fa)]
    [InlineData(Locale.Ru)]
    public void S21166_in_a_long_language_from_60_to_200_wide_a_wider_card_never_shows_less_of_a_name(Locale locale)
        => In(locale, () =>
        {
            new ScreenTimeAppsTests().S21166_from_60_to_200_wide_a_wider_card_never_shows_less_of_a_name(false);
            new ScreenTimeAppsTests().S21166_from_60_to_200_wide_a_wider_card_never_shows_less_of_a_name(true);
        });

    private static void InGerman(Action check) => In(Locale.De, check);

    private static void In(Locale locale, Action check)
    {
        try
        {
            Strings.SetLocale(locale);
            check();
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
