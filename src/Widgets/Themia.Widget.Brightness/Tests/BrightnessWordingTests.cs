using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Modules.Tests;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Brightness.Tests;

/// <summary>[S-21010] A percent on the brightness card is the app's own wording, in every language.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class BrightnessWordingTests
{
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21010_the_level_is_the_formatters_percent(Locale locale)
        => OtherLanguage.Run(locale, () =>
        {
            Assert.Equal(Formatting.Percent(locale, 0.7), BrightnessCard.Told(new ShownBrightness(false, 70, false)).Says);
        });
}
