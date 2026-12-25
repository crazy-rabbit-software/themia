using Themia.App.Services;
using Themia.Core.Localization;
using Themia.Core.Model;
using Themia.Core.Tests;
using Themia.Core.Widgets;
using Themia.Modules.Tests;
using Themia.Sdk;
using Xunit;

namespace Themia.Widget.Volume.Tests;

/// <summary>[S-21013] A level on the volume card is the app's own wording of a percent, in every language.</summary>
[Collection(GlobalLocaleCollection.Name)]
public sealed class VolumeWordingTests
{
    [Theory]
    [InlineData(Locale.En)]
    [InlineData(Locale.De)]
    public void S21013_the_level_is_the_formatters_percent(Locale locale)
        => OtherLanguage.Run(locale, () =>
        {
            Assert.Equal(Formatting.Percent(locale, 0.62), VolumeCard.Told(new ShownVolume(AudioStatus.Ready, 0.62, false, true)).Says);
        });
}
