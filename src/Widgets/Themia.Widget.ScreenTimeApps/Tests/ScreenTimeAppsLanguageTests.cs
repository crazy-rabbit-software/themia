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
    {
        try
        {
            Strings.SetLocale(Locale.De);
            var shown = ScreenTimeAppsShown.Of(FaceChecks.Sample(), period, null, null);
            FaceChecks.Every((width, height) =>
            {
                var face = ScreenTimeAppsArrangement.Arrange(shown, width, height, false, false, ItemDensity.Compact, ItemGrid.Default(), FaceChecks.Measure);
                Assert.All(face.Rows, row => FaceChecks.Whole(row.Face, width, height, $"{period} {width}x{height}", FamilyShape.Icon));
            });
        }
        finally
        {
            Strings.SetLocale(Locale.En);
        }
    }
}
