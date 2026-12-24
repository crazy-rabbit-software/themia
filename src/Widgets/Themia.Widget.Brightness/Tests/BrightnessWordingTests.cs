using Themia.App.Services.Brightness;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Modules.Tests;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Brightness.Tests;

/// <summary>[S-21012] A percent, a time left and a clock time on the brightness card are the app's own wordings, in every language.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class BrightnessWordingTests
{
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21012_figures_times_and_lengths_are_the_formatters(Locale locale)
        => OtherLanguage.Run(locale, () =>
        {
            var at = new DateTime(2026, 12, 23, 7, 30, 0, DateTimeKind.Local);
            var left = new TimeSpan(3, 41, 0);
            var facts = new BrightnessFacts(new BatteryPower(true, 62, false, false, left), ToggleReading.Of(true, new ToggleDetail { Since = new DateTimeOffset(at) }), new DateTimeOffset(at).AddHours(2));
            var screens = BrightnessCard.Screens([new BrightnessDisplay("d", BrightnessPath.BuiltIn, 70)], "d", BrightnessScreens.All, d => d.Level);
            var plan = BrightnessCard.Of(400, 300, PlacedParts.Wide, false, new ShownBrightness(false, screens, false, facts));

            Assert.Contains(Formatting.Percent(locale, 0.7), plan.Levels[0].Texts.Select(t => t.Says.Text));
            var rows = plan.Rows.SelectMany(r => r.Rows).ToList();
            Assert.Contains(Formatting.Duration(locale, left), rows[0].Values[0].Text, StringComparison.Ordinal);
            Assert.Contains(LocaleFormat.Time(locale, at), rows[1].Values[0].Text, StringComparison.Ordinal);
        });
}
